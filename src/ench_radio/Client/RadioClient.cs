using System.Collections;
using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// ench_radio (client): legge la stazione dei veicoli e dice alla pagina cosa si sente, da dove e quanto ovattato.
/// Il suono lo fa la pagina (web/src/modules/radio/engine.ts); la stazione la decide il server.
/// Dieci volte al secondo il suono, una volta al secondo la ricerca dei veicoli vicini, ogni frame solo con la sintonia aperta.
/// Tasti e sintonia: RadioClient.Tuner.cs.
/// </summary>
public sealed partial class RadioClient : BaseScript
{
    private const int MixMs = 100;
    private const int ScanMs = 1000;
    private const int VoiceMs = 200;
    private const int ResendMs = 1000;
    private const int OptimisticMs = 1500;
    private const int ResumeDelayMs = 1200;
    private const float HearDistance = 26f;
    private const float VoiceDistance = 20f;
    private const float ClosedCutoff = 320f;   // auto chiusa: da fuori passano quasi solo i bassi
    private const float OpenCutoff = 12000f;
    private const float FullCutoff = 20000f;
    private const string ModeSport = "sport";  // Calcio: la Q e' il tuffo del portiere

    private sealed record Source(string Id, double Gain, double Pan, double Cutoff);
    private sealed record MixMessage(string Action, string Own, double Duck, Source[] Sources);
    private sealed record InitMessage(string Action, List<Station> Stations, RadioPrefs Prefs);
    private sealed record TunedMessage(string Action, string Id);

    private readonly string _playerBag;
    private readonly List<Station> _stations;
    private readonly Dictionary<int, string> _local = new();   // veicoli non di rete: li sente solo chi e' a bordo
    private readonly List<int> _nearby = new();
    private RadioPrefs _prefs;

    private int _vehicle;
    private string? _seenStation;
    private bool _seenAny;
    private int _resumeAt;
    private int _optimisticVehicle;
    private string _optimisticId = string.Empty;
    private int _optimisticUntil;

    private int _nextMixAt, _nextScanAt, _nextVoiceAt, _resendAt;
    private bool _voices;
    private string _lastMix = string.Empty;
    private bool _nuiReady;

    public RadioClient()
    {
        _playerBag = "player:" + GetPlayerServerId(PlayerId()).ToString(CultureInfo.InvariantCulture);
        _stations = StationFile.Parse(LoadResourceFile(RadioNames.Resource, RadioNames.StationsFile));
        _prefs = Clean(RadioJson.Read<RadioPrefs>(GetResourceKvpString(RadioNames.PrefsKvp)));
        On.Event(EventHandlers, "ench_nui:client:ready", a => Greet());
        InitTuner();
        Tick += OnTick;
        Greet(); // se la pagina era gia' pronta; altrimenti ci pensa "ready"
    }

    private static void Log(string message) => Debug.WriteLine("[ench_radio] " + message);
    private static void Send(object message) => SendJson(RadioJson.Write(message));
    private static void SendJson(string json) => TriggerEvent(Ev.CPush, Json.Obj("action", "radio", "msg", new Json.Raw(json)));

    private void Greet()
    {
        _nuiReady = true;
        _lastMix = string.Empty;
        Send(new InitMessage("init", _stations, _prefs));
    }

    private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);

    private RadioPrefs Clean(RadioPrefs? prefs)
    {
        prefs ??= new RadioPrefs();
        prefs.Volume = Math.Clamp(prefs.Volume, 0, 100);
        if (prefs.Last == null || IndexOf(prefs.Last) < 0) prefs.Last = string.Empty;
        return prefs;
    }

    private int IndexOf(string? id) => string.IsNullOrEmpty(id) ? -1 : _stations.FindIndex(s => s.Id == id);

    private void SavePrefs()
    {
        try { SetResourceKvp(RadioNames.PrefsKvp, RadioJson.Write(_prefs)); }
        catch (Exception ex) { Log("preferenze: " + ex.Message); }
    }

    private Task OnTick()
    {
        int now = GetGameTimer();
        MuteGtaRadio(now);
        try
        {
            if (now >= _nextMixAt)
            {
                _nextMixAt = now + MixMs;
                WatchVehicle(now);
                Mix(now);
            }
            TickTuner(now);
        }
        catch (Exception ex)
        {
            Log("tick: " + ex.Message);
            _nextMixAt = now + 1000;
        }
        // A piedi non c'e' niente da spegnere o da leggere: basta guardare ogni tanto. La radio di GTA resta comunque spenta (SetUserRadioControlEnabled).
        return _gtaVehicle == 0 && _vehicle == 0 ? Delay(50) : Task.CompletedTask;
    }

    // ------------------------------------------------------------------ radio di GTA
    private const int HudRadio = 16;
    private const int GtaOffMs = 500;
    /// <summary>Ruota, stazione dopo e prima, traccia dopo e prima, ruota col mouse o con lo stick.</summary>
    private static readonly int[] GtaRadioControls = { ControlVehRadioWheel, 81, 82, 83, 84, 332, 333 };
    private int _gtaVehicle, _gtaOffAt;

    /// <summary>La radio di GTA non deve mai comparire ne' suonare: la Q e' di questa. La ruota si nasconde ogni frame, altrimenti lampeggia al tocco.</summary>
    private void MuteGtaRadio(int now)
    {
        int vehicle = GetVehiclePedIsUsing(PlayerPedId()); // anche mentre si sta salendo
        if (vehicle == 0) { _gtaVehicle = 0; return; }
        for (int i = 0; i < GtaRadioControls.Length; i++) DisableControlAction(0, GtaRadioControls[i], true);
        HideHudComponentThisFrame(HudRadio);
        if (vehicle == _gtaVehicle && now < _gtaOffAt) return;
        _gtaVehicle = vehicle;
        _gtaOffAt = now + GtaOffMs;
        SetUserRadioControlEnabled(false);
        SetVehRadioStation(vehicle, "OFF");
        SetVehicleRadioEnabled(vehicle, false);
    }

    // ------------------------------------------------------------------ stazione del veicolo
    /// <summary>null = radio mai toccata su questo veicolo, "" = spenta.</summary>
    private string? StationOf(int vehicle, int now)
    {
        if (vehicle == _optimisticVehicle && now < _optimisticUntil) return _optimisticId;
        if (!NetworkGetEntityIsNetworked(vehicle)) return _local.TryGetValue(vehicle, out string? id) ? id : null;
        object? raw = GetStateBagValue("entity:" + Text(NetworkGetNetworkIdFromEntity(vehicle)), RadioNames.StateStation);
        if (raw == null) return null;
        string value = Convert.ToString(raw, CultureInfo.InvariantCulture) ?? string.Empty;
        return IndexOf(value) < 0 ? string.Empty : value;
    }

    private void Tune(string id, bool remember)
    {
        if (_vehicle == 0) return;
        int now = GetGameTimer();
        if (NetworkGetEntityIsNetworked(_vehicle))
        {
            TriggerServerEvent(RadioNames.ServerTune, Text(NetworkGetNetworkIdFromEntity(_vehicle)), id);
            _optimisticVehicle = _vehicle;
            _optimisticId = id;
            _optimisticUntil = now + OptimisticMs;
        }
        else _local[_vehicle] = id;
        if (remember && id.Length > 0 && _prefs.Last != id)
        {
            _prefs.Last = id;
            SavePrefs();
        }
        _nextMixAt = 0;
    }

    private void WatchVehicle(int now)
    {
        int ped = PlayerPedId();
        int vehicle = GetVehiclePedIsIn(ped, false);
        if (vehicle != _vehicle)
        {
            _vehicle = vehicle;
            _seenAny = false;
            _resumeAt = vehicle != 0 && GetPedInVehicleSeat(vehicle, -1) == ped ? now + ResumeDelayMs : 0;
        }
        if (vehicle == 0) return;

        string? station = StationOf(vehicle, now);
        if (_resumeAt != 0 && now >= _resumeAt && GetIsVehicleEngineRunning(vehicle))
        {
            _resumeAt = 0;
            if (station == null && _prefs.Resume && _prefs.Last.Length > 0 && Mode() != ModeSport)
            {
                Tune(_prefs.Last, false);
                station = _prefs.Last;
            }
        }

        // Avviso breve quando si sale su un'auto con la radio accesa o qualcuno a bordo cambia stazione.
        string shown = station ?? string.Empty;
        if (_seenAny && shown == _seenStation) return;
        bool first = !_seenAny;
        _seenAny = true;
        _seenStation = shown;
        if (first && shown.Length == 0) return;
        if (!_tunerOpen && !_prefsOpen) Send(new TunedMessage("tuned", shown));
    }

    private string Mode() => GetStateBagValue(_playerBag, Ev.BagMode) as object as string ?? Ev.Lobby;

    // ------------------------------------------------------------------ cosa si sente
    private void Mix(int now)
    {
        if (!_nuiReady) return;
        if (now >= _nextScanAt) { _nextScanAt = now + ScanMs; Scan(now); }

        var heard = new List<Source>();
        string own = string.Empty;
        if (_vehicle != 0)
        {
            string station = StationOf(_vehicle, now) ?? string.Empty;
            if (station.Length > 0 && GetIsVehicleEngineRunning(_vehicle))
            {
                own = station;
                // Come una vera autoradio: in velocita' alza un po' per coprire il rumore della strada.
                double speed = Math.Min(1.0, GetEntitySpeed(_vehicle) / 45.0);
                heard.Add(new Source(station, Math.Round(0.82 + 0.18 * speed, 2), 0, FullCutoff));
            }
        }
        if (own.Length == 0 && _prefs.Outside)
        {
            Vector3 cam = GetFinalRenderedCamCoord();
            double yaw = GetFinalRenderedCamRot(2).Z * Math.PI / 180.0;
            foreach (int vehicle in _nearby)
            {
                if (vehicle == _vehicle || !DoesEntityExist(vehicle) || !GetIsVehicleEngineRunning(vehicle)) continue;
                string station = StationOf(vehicle, now) ?? string.Empty;
                if (station.Length == 0) continue;
                Source? s = FromOutside(vehicle, station, cam, yaw);
                if (s != null) heard.Add(s);
            }
        }

        // Al massimo due stazioni insieme: ogni stazione e' una sola connessione, anche se la suonano piu' auto.
        heard.Sort((a, b) => b.Gain.CompareTo(a.Gain));
        var sources = new List<Source>();
        foreach (Source s in heard)
        {
            if (sources.Count == 2) break;
            if (!sources.Exists(x => x.Id == s.Id)) sources.Add(s);
        }

        double duck = 1.0;
        if (sources.Count > 0)
        {
            if (IsPauseMenuActive()) duck = 0;
            else if (IsNuiFocused() && !_prefsOpen) duck = 0.3;
            else if (_prefs.Duck && VoicesNear(now)) duck = 0.35;
        }

        string json = RadioJson.Write(new MixMessage("mix", own, duck, sources.ToArray()));
        if (json == _lastMix && now < _resendAt) return;
        // Niente da sentire e gia' detto: la pagina resta ferma.
        if (json == _lastMix && sources.Count == 0) return;
        _lastMix = json;
        _resendAt = now + ResendMs;
        SendJson(json);
    }

    private static Source? FromOutside(int vehicle, string station, Vector3 cam, double yaw)
    {
        Vector3 pos = GetEntityCoords(vehicle, false);
        double dx = pos.X - cam.X, dy = pos.Y - cam.Y, dz = pos.Z - cam.Z;
        double distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        if (distance >= HearDistance) return null;
        double open = Openness(vehicle);
        double fall = 1.0 - distance / HearDistance;
        double gain = fall * fall * (0.28 + 0.47 * open);
        if (gain < 0.01) return null;
        // Destra della telecamera = (cos yaw, sin yaw).
        double pan = distance < 0.5 ? 0 : (dx * Math.Cos(yaw) + dy * Math.Sin(yaw)) / distance * 0.8;
        double cutoff = ClosedCutoff * Math.Pow(OpenCutoff / ClosedCutoff, open);
        return new Source(station, Math.Round(gain, 2), Math.Round(pan, 2), Math.Round(cutoff / 20.0) * 20.0);
    }

    /// <summary>0 = auto chiusa, 1 = moto, barca, tetto giu' o portiera spalancata.</summary>
    private static double Openness(int vehicle)
    {
        uint model = (uint)GetEntityModel(vehicle);
        if (IsThisModelABike(model) || IsThisModelABicycle(model) || IsThisModelAQuadbike(model) || IsThisModelABoat(model) || IsThisModelAJetski(model)) return 1.0;
        if (IsVehicleAConvertible(vehicle, false) && GetConvertibleRoofState(vehicle) == 2) return 1.0;
        double open = 0;
        for (int door = 0; door <= 5; door++)
        {
            if (door == 4) continue; // cofano: non apre l'abitacolo
            open = Math.Max(open, GetVehicleDoorAngleRatio(vehicle, door));
        }
        for (int window = 0; window <= 1; window++)
            if (!IsVehicleWindowIntact(vehicle, window)) open = Math.Max(open, 0.5);
        return Math.Clamp(open, 0.0, 1.0);
    }

    private void Scan(int now)
    {
        _nearby.Clear();
        Vector3 me = GetEntityCoords(PlayerPedId(), false);
        foreach (int vehicle in ToInts((object)GetGamePool("CVehicle")))
        {
            Vector3 pos = GetEntityCoords(vehicle, false);
            float dx = pos.X - me.X, dy = pos.Y - me.Y, dz = pos.Z - me.Z;
            const float reach = HearDistance + 25f; // margine: fra due ricerche un'auto puo' avvicinarsi
            if (dx * dx + dy * dy + dz * dz > reach * reach) continue;
            if (!string.IsNullOrEmpty(StationOf(vehicle, now))) _nearby.Add(vehicle);
        }
        if (_local.Count == 0) return;
        foreach (int vehicle in new List<int>(_local.Keys)) if (!DoesEntityExist(vehicle)) _local.Remove(vehicle);
    }

    private bool VoicesNear(int now)
    {
        if (now < _nextVoiceAt) return _voices;
        _nextVoiceAt = now + VoiceMs;
        _voices = false;
        int self = PlayerId();
        Vector3 me = GetEntityCoords(PlayerPedId(), false);
        foreach (int player in ToInts((object)GetActivePlayers()))
        {
            if (player == self || !(NetworkIsPlayerTalking(player) || MumbleIsPlayerTalking(player))) continue;
            Vector3 pos = GetEntityCoords(GetPlayerPed(player), false);
            float dx = pos.X - me.X, dy = pos.Y - me.Y, dz = pos.Z - me.Z;
            if (dx * dx + dy * dy + dz * dz > VoiceDistance * VoiceDistance) continue;
            _voices = true;
            break;
        }
        return _voices;
    }

    /// <summary>GetGamePool e GetActivePlayers tornano object: qui diventano numeri, di qualunque tipo arrivino.</summary>
    private static List<int> ToInts(object? raw)
    {
        var result = new List<int>();
        if (raw is not IEnumerable items || raw is string) return result;
        foreach (object? item in items)
        {
            if (item == null) continue;
            try { result.Add(Convert.ToInt32(item, CultureInfo.InvariantCulture)); }
            catch { /* voce non numerica */ }
        }
        return result;
    }
}
