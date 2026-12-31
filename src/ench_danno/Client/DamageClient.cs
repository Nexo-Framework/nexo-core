using CitizenFX.Core;
using CitizenFX.Core.Native;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Applica i danni scelti in F10 (solo nelle modalità PvP in elenco), misura i colpi ricevuti, fa morire col colpo in testa
/// e disegna i numeri dei colpi messi a segno.
/// </summary>
public sealed class DamageClient : BaseScript
{
    private const int BoneHead = 31086, BoneNeck = 39317, BulletDamage = 3, ShowMs = 900, MaxShown = 24;

    private sealed class Shown { public Vector3 At; public float Side; public int From; public string Text; public int Flags; }

    private readonly Dictionary<int, DamageWeapon> _weapons = new();
    private readonly Dictionary<int, double> _game = new();   // danno del gioco, letto prima di toccarlo
    private readonly HashSet<int> _touched = new();
    private readonly HashSet<string> _told = new(StringComparer.Ordinal);
    private readonly List<Shown> _shown = new();
    private readonly LossMeter _loss = new();
    private readonly Random _rng = new();
    private string _pack, _mode = "";
    private string[] _modes = new string[0];
    private bool _on, _headsOnly; // _headsOnly: solo colpo in testa mortale, danno e numeri del gioco
    private int _ped;

    public DamageClient()
    {
        On.Event(EventHandlers, "gameEventTriggered", a => { if ((_on || _headsOnly) && a.Str(0) == "CEventNetworkEntityDamage" && a.Raw(1) is IList<object> args) OnDamage(args); });
        On.Event(EventHandlers, DamageNames.CNumber, a => AddNumber(a.Int(0), a.Int(1), a.Int(2), a.Int(3)));
        On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) Restore(); });
        Tick += Watch;
        Tick += Frame;
    }

    // ------------------------------------------------------------------ valori
    private async Task Watch()
    {
        await Delay(500);
        On.Try("danno", () =>
        {
            string mode = GetStateBagValue("player:" + GetPlayerServerId(PlayerId()), Ev.BagMode) as object as string ?? "";
            string pack = GetStateBagValue("global", DamageNames.Bag) as object as string ?? "";
            string heads = GetStateBagValue("global", DamageNames.HeadBag) as object as string ?? "";
            bool only = !_on && heads.Split(',').Contains(mode);
            if (only != _headsOnly) { _headsOnly = only; _loss.Reset(); }
            if (mode == _mode && pack == _pack) return;
            if (pack != _pack) Read(pack);
            _mode = mode;
            _pack = pack;
            bool on = _modes.Contains(mode);
            if (on != _on) { _loss.Reset(); _shown.Clear(); }
            _on = on;
            if (on) _headsOnly = false;
            Restore();
            if (on) Apply();
        });
    }

    private void Read(string pack)
    {
        var list = DamageBook.Unpack(pack, out _modes);
        Restore();
        _weapons.Clear();
        foreach (DamageWeapon w in list)
        {
            int hash = GetHashKey(w.Name);
            if (!IsWeaponValid(unchecked((uint)hash))) continue;
            _weapons[hash] = w;
            if (!_game.ContainsKey(hash)) _game[hash] = GetWeaponDamage(unchecked((uint)hash), 0);
            if (w.Gta && _game[hash] > 0 && Math.Abs(_game[hash] - w.Base) >= 0.05 && _told.Add(w.Name)) TriggerServerEvent(DamageNames.SBase, w.Name, DamageBook.Text(_game[hash]));
        }
    }

    /// <summary>Uguale su tutti i client della partita: vale chiunque sia a fare il conto del colpo.</summary>
    private void Apply()
    {
        foreach (var kv in _weapons)
        {
            float k = DamageBook.Modifier(kv.Value, _game[kv.Key]);
            if (k == 1f) continue;
            SetWeaponDamageModifier(unchecked((uint)kv.Key), k);
            _touched.Add(kv.Key);
        }
    }

    /// <summary>Fuori dal PvP le armi tornano come le vuole il gioco: RP e altre modalità non cambiano.</summary>
    private void Restore()
    {
        foreach (int hash in _touched) SetWeaponDamageModifier(unchecked((uint)hash), 1f);
        _touched.Clear();
    }

    // ------------------------------------------------------------------ colpi ricevuti
    private static int Life(int ped) => IsEntityDead(ped) ? 0 : Math.Max(0, GetEntityHealth(ped) - 100);

    private void Sample(int ped)
    {
        if (ped != _ped) { _ped = ped; _loss.Reset(); }
        _loss.Sample(Life(ped), GetPedArmour(ped), GetGameTimer());
    }

    private void OnDamage(IList<object> args)
    {
        int ped = PlayerPedId();
        if (args.Count < 3 || (int)Conv.Long(args[0]) != ped) return;
        int from = (int)Conv.Long(args[1]);
        if (from <= 0 || from == ped || !DoesEntityExist(from)) return;
        if (IsEntityAVehicle(from)) from = GetPedInVehicleSeat(from, -1);
        if (from == 0 || from == ped || !IsEntityAPed(from) || !IsPedAPlayer(from)) return;

        Sample(ped);
        long now = GetGameTimer();
        bool hurt = _loss.Recent(now);
        int lost = _loss.Take(now), bone = 0;
        if (!GetPedLastDamageBone(ped, ref bone)) bone = 0;

        // La posizione dell'arma tra gli argomenti cambia con la versione del gioco: si cerca il valore, non il posto.
        int weapon = 0;
        for (int i = 2; i < args.Count && weapon == 0; i++)
        {
            int v = unchecked((int)Conv.Long(args[i]));
            if (_weapons.ContainsKey(v) || (_headsOnly && IsWeaponValid(unchecked((uint)v)))) weapon = v;
        }

        // Chi si sporge piega la testa e il colpo finisce spesso tra testa e collo: per GTA e' la stessa zona.
        bool head = weapon != 0 && (bone == BoneHead || bone == BoneNeck);
        bool lethal = head && (_headsOnly ? GetWeaponDamageType(unchecked((uint)weapon)) == BulletDamage : _weapons[weapon].Head);
        int shooter = GetPlayerServerId(NetworkGetPlayerIndexFromPed(from));
        if (lethal && hurt && !IsEntityDead(ped) && !GetPlayerInvincible(PlayerId()))
        {
            lost += Life(ped);
            // Prima si dice chi e' stato, poi si muore: cosi' l'eliminazione va a chi ha sparato. ench_core controlla partita e distanza e ignora il doppione.
            TriggerServerEvent(Ev.Died, shooter, weapon, true);
            Function.Call(Hash.SET_ENTITY_HEALTH, ped, 0, from, weapon);
            _loss.Reset();
        }
        if (lost > 0) TriggerServerEvent(DamageNames.SHit, shooter, lost, bone, (head ? DamageNames.Head : 0) | (IsEntityDead(ped) || GetEntityHealth(ped) <= 100 ? DamageNames.Kill : 0));
    }

    // ------------------------------------------------------------------ numeri
    private void AddNumber(int victim, int amount, int bone, int flags)
    {
        if (_headsOnly) Debug.WriteLine("[ench_danno] colpo a segno: osso " + bone + ", danno " + amount + ((flags & DamageNames.Head) != 0 ? ", testa" : "") + ((flags & DamageNames.Kill) != 0 ? ", ucciso" : ""));
        int player = GetPlayerFromServerId(victim), ped = player < 0 ? 0 : GetPlayerPed(player);
        if (!_on || ped == 0 || !DoesEntityExist(ped)) return;
        int index = bone == 0 ? -1 : GetPedBoneIndex(ped, bone);
        Vector3 at = index < 0 ? GetEntityCoords(ped, true) + new Vector3(0f, 0f, 0.5f) : GetPedBoneCoords(ped, bone, 0f, 0f, 0f);
        if (_shown.Count >= MaxShown) _shown.RemoveAt(0);
        _shown.Add(new Shown { At = at + new Vector3(0f, 0f, 0.12f), Side = (float)(_rng.NextDouble() - 0.5) * 0.03f, From = GetGameTimer(), Text = amount.ToString(), Flags = flags });
    }

    private Task Frame()
    {
        if (!_on && !_headsOnly) return Delay(100);
        Sample(PlayerPedId());
        if (!_on) return Task.FromResult(0);
        int now = GetGameTimer();
        _shown.RemoveAll(s => now - s.From >= ShowMs);
        foreach (Shown s in _shown)
        {
            float t = (now - s.From) / (float)ShowMs, x = 0f, y = 0f;
            if (!World3dToScreen2d(s.At.X, s.At.Y, s.At.Z, ref x, ref y)) continue;
            bool head = (s.Flags & DamageNames.Head) != 0, kill = (s.Flags & DamageNames.Kill) != 0;
            int alpha = t < 0.5f ? 255 : (int)(255 * (1f - t) * 2f);
            SetTextFont(4);
            SetTextProportional(true);
            SetTextScale(0f, (head || kill ? 0.62f : 0.5f) * (t < 0.12f ? 1.35f - t * 2.9f : 1f));
            if (kill) SetTextColour(255, 70, 70, alpha); else if (head) SetTextColour(255, 205, 60, alpha); else SetTextColour(255, 255, 255, alpha);
            SetTextCentre(true);
            SetTextOutline();
            BeginTextCommandDisplayText("STRING");
            AddTextComponentSubstringPlayerName(s.Text);
            EndTextCommandDisplayText(x + s.Side, y - 0.02f - 0.07f * t);
        }
        return Task.FromResult(0);
    }
}
