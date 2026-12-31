using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Duelli in macchina, lato client: porta il giocatore nella sua auto, tiene ferma l'auto fino al via, disegna traguardi e
/// avversari. Punteggi, danni ed esiti arrivano dal server (IpowerMode.Duels.cs, DuelMatch).
/// Controllo 75 (F, uscita dal veicolo) disabilitato solo durante una sfida.
/// </summary>
public sealed partial class IpowerClient
{
    private const int ExitVehicleControl = 75;
    private const int PlaceEveryMs = 250;
    private const int RepairEveryMs = 500;
    private const int ReturnTimeoutMs = 4000;

    private DuelMatchView? _duel;
    private int _duelCar;          // netId dell'auto della manche corrente
    private bool _duelFrozen;
    private bool _duelFaded;
    private bool _duelGrounded;
    private int _areaFor;          // auto per cui la zona e' in caricamento o caricata
    private bool _areaReady;
    private bool _returnFaded, _returnLoading;
    private bool _duelTouched;     // ped invincibile o fermo per causa nostra
    private int _nextPlaceAt;
    private int _nextRepairAt;
    private int _duelEndsAt;       // fine della fase, sul timer locale
    private int _lastCountdown;
    private int _duelBlip;
    private string _blipKey = string.Empty;
    private bool _viewBroken;
    private int _goAt;             // via dato ma la strada sotto l'auto non e' ancora caricata
    private const int GroundWaitMs = 6000;
    private const int BotRingMs = 300;
    private readonly Dictionary<int, (string Key, int At)> _botOrders = new(); // src del bot -> ultimo ordine dato
    private const int BotRepeatMs = 3000;
    private const int BotStraightStyle = 16777216 | 4 | 8 | 16; // ForceStraightLine + evita veicoli, veicoli vuoti e pedoni
    private const int BotRoadStyle = 4 | 8 | 16 | 262144;       // UseShortCutLinks + evita ostacoli
    private const int BotRamStyle = 16777216;                    // dritto addosso
    private double[]? _return;
    private int _returnCar;
    private int _returnUntil;

    private void RegisterDuels()
    {
        On.Event(EventHandlers, DuelNames.ClientView, a => OnDuelView(a.Str(0) ?? ""));
        On.Event(EventHandlers, DuelNames.LocalAction, a =>
        {
            string what = a.Str(0) ?? "";
            if (!IsActiveMode || what.Length == 0) return;
            Log("menu: " + what);
            TriggerServerEvent(DuelNames.ServerAction, what);
        });
        On.Event(EventHandlers, "ench_nui:client:ready", a => { if (IsActiveMode) TriggerServerEvent(DuelNames.ServerAction, "sync"); });
        Tick += OnDuelTick;
    }

    private bool InDuel => _duel != null;
    private bool DuelRunning => _duel is { Phase: "running", Alive: true };

    private void OnDuelView(string json)
    {
        DuelView? view = DuelJson.Parse(json);
        if (view == null)
        {
            // Senza questo stato la sfida non comincia mai: meglio dirlo che restare a guardare lo schermo.
            if (!_viewBroken) { _viewBroken = true; Log("stato della sfida non leggibile: " + (json.Length > 300 ? json.Substring(0, 300) : json)); }
            return;
        }
        if (view.Match?.Phase != _duel?.Phase || view.Match?.NetId != _duel?.NetId)
            Log(view.Match is { } m ? $"sfida {m.Format}, {m.Phase}, auto {m.NetId}, {m.Result}" : "fuori dalle sfide");
        try { TriggerEvent(Ev.CPush, Json.Obj("action", "ipowerDuel", "data", new Json.Raw(json))); }
        catch (Exception ex) { Log("duello, HUD: " + ex.Message); }

        int now = GetGameTimer();
        if (view.Match == null)
        {
            if (view.Return is { Length: 4 }) { _return = view.Return; _returnCar = view.ReturnNetId; _returnUntil = now + ReturnTimeoutMs; }
            if (_duel != null) EndDuel();
            return;
        }
        if (_duel == null) { _return = null; TriggerEvent("ench_nui:client:closeMenu", "ipower"); } // la sfida parte: via il menu
        _duel = view.Match;
        _duelEndsAt = now + view.Match.TimeMs;
        if (_duel.NetId != 0 && _duel.NetId != _duelCar)
        {
            // Nuova manche, nuova auto: si riparte da capo.
            _duelCar = _duel.NetId;
            _duelGrounded = false;
            _duelFrozen = false;
            _areaFor = 0;
            _areaReady = false;
            _botOrders.Clear();
            _nextPlaceAt = 0;
            _lastCountdown = 0;
            _goAt = 0;
            ClearRing();
            ResetEnergy(DuelTuning.StartEnergy);
            if (!_duelFaded) { _duelFaded = true; DoScreenFadeOut(200); }
        }
    }

    private Task OnDuelTick()
    {
        try
        {
            if (_return != null) TickReturn();
            else if (_returnFaded && !_returnLoading) { _returnFaded = false; if (_duel == null) DoScreenFadeIn(300); }
            if (_duel != null) TickDuel(_duel);
        }
        catch (Exception ex) { Log("duello: " + ex.Message); }
        return _duel == null && _return == null && !_returnFaded ? Delay(50) : Task.CompletedTask;
    }

    private void TickDuel(DuelMatchView duel)
    {
        int now = GetGameTimer();
        int ped = PlayerPedId();
        if (ped == 0) return;
        DisableControlAction(0, ExitVehicleControl, true);
        int car = _duelCar != 0 && NetworkDoesNetworkIdExist(_duelCar) ? NetworkGetEntityFromNetworkId(_duelCar) : 0;
        bool inCar = car != 0 && GetVehiclePedIsIn(ped, false) == car;

        if (duel.Phase is "setup" or "countdown")
        {
            if (!inCar && now >= _nextPlaceAt)
            {
                _nextPlaceAt = now + PlaceEveryMs;
                PlaceInCar(ped, car, duel.Start);
            }
            if (inCar)
            {
                if (!_duelFrozen) { _duelFrozen = true; FreezeEntityPosition(ped, false); FreezeEntityPosition(car, true); }
                if (!_duelGrounded && HasCollisionLoadedAroundEntity(car))
                {
                    _duelGrounded = true;
                    SetVehicleOnGroundProperly(car);
                    SetVehicleEngineOn(car, true, true, false);
                    FadeInDuel();
                }
            }
            if (duel.Phase == "countdown")
            {
                FadeInDuel();
                int left = (Math.Max(0, _duelEndsAt - now) + 999) / 1000;
                if (left != _lastCountdown && left is > 0 and <= 3)
                {
                    _lastCountdown = left;
                    PlaySoundFrontend(-1, "3_2_1", "HUD_MINI_GAME_SOUNDSET", true);
                }
            }
        }
        else
        {
            FadeInDuel();
            if (_duelFrozen && _goAt == 0) _goAt = now;
            // Senza la strada sotto l'auto cadrebbe nel vuoto: si aspetta che sia caricata, ma non all'infinito.
            if (_duelFrozen && (car == 0 || HasCollisionLoadedAroundEntity(car) || now - _goAt > GroundWaitMs))
            {
                if (now - _goAt > 500) Log($"via in ritardo di {now - _goAt} ms: strada da caricare");
                _duelFrozen = false;
                _goAt = 0;
                if (car != 0) FreezeEntityPosition(car, false);
                if (duel.Phase == "running") PlaySoundFrontend(-1, "GO", "HUD_MINI_GAME_SOUNDSET", true);
            }
        }

        if (now >= _nextRepairAt)
        {
            _nextRepairAt = now + RepairEveryMs;
            _duelTouched = true;
            SetEntityInvincible(ped, true);
            if (inCar)
            {
                // I danni della sfida li conta il server: qui l'auto si ammacca ma non si ferma e non esplode.
                SetVehicleEngineHealth(car, 1000f);
                SetVehiclePetrolTankHealth(car, 1000f);
                if (!duel.Alive) SetVehicleEngineOn(car, false, true, true);
            }
        }
        if (duel.Bots != null) foreach (DuelBotView bot in duel.Bots) TickBot(duel, bot, now);
        DrawDuel(duel, ped);
        if (IsRing(duel) && _padBack.Step(FreeInput)) BackOnTrack();
    }

    // ------------------------------------------------------------------ bot
    private static int FromNet(int netId)
    {
        if (netId == 0 || !NetworkDoesNetworkIdExist(netId)) return 0;
        int entity = NetworkGetEntityFromNetworkId(netId);
        return entity != 0 && DoesEntityExist(entity) ? entity : 0;
    }

    /// <summary>Ped di un partecipante: giocatore (src positivo) o bot (src negativo).</summary>
    private static int SeatPed(DuelMatchView duel, int src)
    {
        if (src < 0)
        {
            if (duel.Bots != null) foreach (DuelBotView b in duel.Bots) if (b.Src == src) return FromNet(b.Ped);
            return 0;
        }
        int player = src > 0 ? GetPlayerFromServerId(src) : -1;
        return player >= 0 ? GetPlayerPed(player) : 0;
    }

    private void TickBot(DuelMatchView duel, DuelBotView bot, int now)
    {
        int ped = FromNet(bot.Ped), car = FromNet(bot.Car);
        if (ped == 0 || car == 0) return;
        string key = duel.Phase + bot.Task + bot.Against + (bot.Stunned ? "x" : "") + (bot.To is { Length: 3 } p ? ((int)p[0]) + "," + ((int)p[1]) : "");
        bool ring = duel.Format == DuelNames.FormatRing;
        if (_botOrders.TryGetValue(bot.Src, out var last))
        {
            if (ring && last.Key != key && now - last.At < (bot.Task == "reset" ? 0 : BotRingMs)) return;
            // Stesso ordine: si ripete ogni tanto. La rincorsa cambia punto di continuo: al massimo 2 volte al secondo.
            if (last.Key == key ? now - last.At < BotRepeatMs : !ring && now - last.At < 500 && !bot.Stunned) return;
        }
        if (!NetworkHasControlOfEntity(ped) || !NetworkHasControlOfEntity(car))
        {
            NetworkRequestControlOfEntity(ped);
            NetworkRequestControlOfEntity(car);
            return;
        }
        bool seated = GetVehiclePedIsIn(ped, false) == car;
        if (!seated)
        {
            _botOrders[bot.Src] = ("seat", now);
            SetEntityInvincible(ped, true);
            SetBlockingOfNonTemporaryEvents(ped, true);
            SetDriverAbility(ped, 1f);
            SetDriverAggressiveness(ped, 1f);
            SetPedIntoVehicle(ped, car, -1);
            return;
        }
        _botOrders[bot.Src] = (key, now);
        SetVehicleEngineHealth(car, 1000f);
        SetVehiclePetrolTankHealth(car, 1000f);
        bool waiting = duel.Phase is "setup" or "countdown";
        FreezeEntityPosition(car, waiting);
        if (waiting) { SetVehicleOnGroundProperly(car); SetVehicleEngineOn(car, true, true, false); return; }
        if (bot.Stunned || !bot.Alive) { ClearPedTasks(ped); SetVehicleEngineOn(car, false, true, true); return; }
        SetVehicleEngineOn(car, true, true, false);
        float speed = (float)bot.Speed;
        if (bot.Task == "reset" && bot.To is { Length: 4 } back)
        {
            // Bot fermo contro un muro: torna sulla linea della pista.
            SetEntityCoords(car, (float)back[0], (float)back[1], (float)back[2], false, false, false, false);
            SetEntityHeading(car, (float)back[3]);
            SetVehicleOnGroundProperly(car);
            return;
        }
        if (bot.Task == "drive" && bot.To is { Length: 3 } to)
        {
            TaskVehicleDriveToCoord(ped, car, (float)to[0], (float)to[1], (float)to[2], speed, 0, (uint)GetEntityModel(car), BotStraightStyle, 3f, -1f);
            return;
        }
        int against = bot.Against != 0 ? SeatPed(duel, bot.Against) : 0;
        if (against == 0 || bot.Task == "stop") { TaskVehicleTempAction(ped, car, 1, 1500); return; }
        // Missioni GTA: 2 = sperona, 7 = segui, 8 = fuggi.
        int mission = bot.Task == "ram" ? 2 : bot.Task == "flee" ? 8 : 7;
        int style = bot.Task == "ram" ? BotRamStyle : bot.Task == "flee" ? BotRoadStyle : BotStraightStyle;
        TaskVehicleMissionPedTarget(ped, car, against, mission, speed, style, 2f, 100f, true);
    }

    private void PlaceInCar(int ped, int car, double[] start)
    {
        if (start is not { Length: 4 }) return;
        _duelTouched = true;
        float x = (float)start[0], y = (float)start[1], z = (float)start[2];
        if (IsEntityDead(ped))
        {
            NetworkResurrectLocalPlayer(x, y, z, (float)start[3], true, false);
            ClearPedBloodDamage(PlayerPedId());
            return;
        }
        RequestCollisionAtCoord(x, y, z);
        Vector3 p = GetEntityCoords(ped, true);
        if (DuelMath.Distance(p.X, p.Y, x, y) > 25.0)
        {
            SetEntityCoordsNoOffset(ped, x, y, z + 1.0f, false, false, false);
            FreezeEntityPosition(ped, true);
        }
        // Prima la zona, poi in auto: il conto alla rovescia parte solo quando tutti sono seduti.
        if (_areaFor != _duelCar) { _areaFor = _duelCar; _areaReady = false; LoadArea(_duelCar, x, y, z); }
        if (_areaReady && car != 0 && DoesEntityExist(car)) SetPedIntoVehicle(ped, car, -1);
    }

    private async void LoadArea(int car, float x, float y, float z)
    {
        try { await MapLoad.Area(x, y, z, () => _duelCar == car && _duel != null); }
        catch (Exception ex) { Log("duello, zona: " + ex.Message); }
        if (_areaFor == car) _areaReady = true;
    }

    private void FadeInDuel()
    {
        if (!_duelFaded) return;
        _duelFaded = false;
        DoScreenFadeIn(300);
    }

    // ------------------------------------------------------------------ disegno
    private void DrawDuel(DuelMatchView duel, int ped)
    {
        double[]? t = duel.Target;
        if (duel.Format == DuelNames.FormatArena)
        {
            if (t is { Length: 4 }) Ring(t[0], t[1], t[2] - 1.5, t[3], 6f, 236, 72, 153, 70);
        }
        else if (duel.Format == DuelNames.FormatRound && t is { Length: 4 })
        {
            bool last = duel.Step == duel.Steps - 1;
            Ring(t[0], t[1], t[2] - 1.5, t[3] * 0.6, 7f, last ? 234 : 6, last ? 179 : 182, last ? 8 : 212, 110);
            Blip("cp" + duel.Step, () => AddBlipForCoord((float)t[0], (float)t[1], (float)t[2]), 5);
        }

        else if (IsRing(duel)) DrawRing(duel);

        int enemyPed = SeatPed(duel, duel.EnemySrc);
        if (enemyPed == 0 || enemyPed == ped || !DoesEntityExist(enemyPed)) return;
        Vector3 e = GetEntityCoords(enemyPed, true);
        DrawMarker(2, e.X, e.Y, e.Z + 2.2f, 0f, 0f, 0f, 180f, 0f, 0f, 0.7f, 0.7f, 0.6f, 236, 72, 153, 200, true, true, 2, false, null!, null!, false);
        if (duel.Format is DuelNames.FormatChase or DuelNames.FormatArena) Blip("p" + duel.EnemySrc, () => AddBlipForEntity(enemyPed), 1);
    }

    private static void Ring(double x, double y, double z, double radius, float height, int r, int g, int b, int a)
    {
        float d = (float)(radius * 2.0);
        DrawMarker(1, (float)x, (float)y, (float)z, 0f, 0f, 0f, 0f, 0f, 0f, d, d, height, r, g, b, a, false, false, 2, false, null!, null!, false);
    }

    private void Blip(string key, Func<int> create, int colour)
    {
        if (_blipKey == key) return;
        ClearDuelBlip();
        _blipKey = key;
        _duelBlip = create();
        SetBlipColour(_duelBlip, colour);
    }

    private void ClearDuelBlip()
    {
        if (_duelBlip != 0 && DoesBlipExist(_duelBlip)) RemoveBlip(ref _duelBlip);
        _duelBlip = 0;
        _blipKey = string.Empty;
    }

    // ------------------------------------------------------------------ fine sfida
    private void EndDuel()
    {
        _duel = null;
        _duelCar = 0;
        _botOrders.Clear();
        _duelFrozen = false;
        _goAt = 0;
        ClearDuelBlip();
        ClearRing();
        ResetEnergy(0.0);
        if (_duelTouched)
        {
            _duelTouched = false;
            int ped = PlayerPedId();
            if (ped != 0)
            {
                SetEntityInvincible(ped, false);
                FreezeEntityPosition(ped, false);
            }
        }
        FadeInDuel();
    }

    private async void LoadReturn(int ped, double[] back)
    {
        try
        {
            FreezeEntityPosition(ped, true);
            await MapLoad.Area((float)back[0], (float)back[1], (float)back[2], () => _return == back);
        }
        catch (Exception ex) { Log("ritorno, zona: " + ex.Message); }
        finally
        {
            _returnLoading = false;
            _returnUntil = GetGameTimer() + ReturnTimeoutMs;
            if (_duel == null) FreezeEntityPosition(ped, false);
        }
    }

    /// <summary>Ritorno al punto di partenza, nella propria auto se c'e' ancora.</summary>
    private void TickReturn()
    {
        double[] back = _return!;
        int now = GetGameTimer();
        if (_returnLoading || now < _nextPlaceAt) return;
        _nextPlaceAt = now + PlaceEveryMs;
        int ped = PlayerPedId();
        if (ped == 0) return;
        Vector3 p = GetEntityCoords(ped, true);
        if (DuelMath.Distance(p.X, p.Y, back[0], back[1]) > 25.0)
        {
            // Dalla pista di RB Ring il punto di partenza e' lontano: si torna a guardare quando la zona e' caricata.
            if (!_returnFaded && MapLoad.IsFar((float)back[0], (float)back[1], (float)back[2])) { _returnFaded = true; DoScreenFadeOut(0); }
            RequestCollisionAtCoord((float)back[0], (float)back[1], (float)back[2]);
            SetEntityCoords(ped, (float)back[0], (float)back[1], (float)back[2] + 0.3f, false, false, false, false);
            SetEntityHeading(ped, (float)back[3]);
            if (_returnFaded) { _returnLoading = true; LoadReturn(ped, back); }
            return;
        }
        if (_returnCar == 0) { _return = null; return; }
        if (NetworkDoesNetworkIdExist(_returnCar))
        {
            int car = NetworkGetEntityFromNetworkId(_returnCar);
            if (car != 0 && DoesEntityExist(car))
            {
                if (IsVehicleSeatFree(car, -1)) SetPedIntoVehicle(ped, car, -1);
                _return = null;
                return;
            }
        }
        if (now >= _returnUntil) _return = null;
    }
}
