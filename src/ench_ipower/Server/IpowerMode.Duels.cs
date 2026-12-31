using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Duelli in macchina: code, stanze (istanze 90001..90200), auto e invio dello stato. Le regole stanno in DuelMatch.
/// Dal client arriva solo l'intenzione (entra in coda, ritirati, dammi un'auto): posizioni e velocita' le legge il server.
/// </summary>
public sealed partial class IpowerMode
{
    private const int ActionCooldownMs = 400;
    private const int QueueCheckMs = 500;

    private sealed class Origin
    {
        public double[] Pose = { 0, 0, 0, 0 };
        public int Vehicle;
    }

    private readonly Dictionary<int, DuelMatch> _matches = new();
    private readonly Dictionary<int, DuelMatch> _playing = new();
    private readonly Dictionary<int, int> _cars = new();      // src -> auto della sfida
    private readonly Dictionary<int, int> _botPeds = new();   // src negativo del bot -> ped
    private readonly Dictionary<int, Origin> _origins = new();
    private readonly Dictionary<int, int> _freeCars = new();  // src -> auto personale in IPower
    private readonly List<(int Src, string Format)> _queue = new();
    private readonly Dictionary<int, long> _nextActionAt = new();
    private readonly Dictionary<int, long> _nextFreeCarAt = new();
    private readonly DuelCourse _course;
    private readonly DuelRing? _ring;
    private readonly Dictionary<string, long> _groupStartAt = new(); // formati da 2 a 8: quando si parte
    private long _nextQueueAt, _nextViewAt;

    private void RegisterDuels()
    {
        NetHook.Event(EventHandlers, DuelNames.ServerAction, new Action<Player, string>(OnDuelAction));
        On.Event(EventHandlers, "onResourceStop", a => { if (a.Str(0) == GetCurrentResourceName() && GetResourceState(a.Str(0)) != "started") StopDuels(); });
        Tick += OnDuelTick;
    }

    private static string Handle(int src) => src.ToString(CultureInfo.InvariantCulture);
    private static bool Online(int src) => !string.IsNullOrEmpty(GetPlayerName(Handle(src)));

    // ------------------------------------------------------------------ richieste del client
    private void OnDuelAction(Player sender, string action)
    {
        try
        {
            if (sender == null || action == null || action.Length > 16) return;
            if (!int.TryParse(sender.Handle, NumberStyles.Integer, CultureInfo.InvariantCulture, out int src) || src <= 0) return;
            long now = GetGameTimer();
            if (_nextActionAt.TryGetValue(src, out long next) && now < next) return;
            _nextActionAt[src] = now + ActionCooldownMs;
            if (!InMode(src)) return;

            if (action == "sync") SendView(src, now);
            else if (action == "leave")
            {
                if (_playing.ContainsKey(src)) LeaveMatch(src, now, restore: true);
                else if (RemoveFromQueue(src)) BroadcastQueue(now);
            }
            else if (action == "car") GiveFreeCar(src, now);
            else if (action.StartsWith("bot:", StringComparison.Ordinal))
            {
                string[] parts = action.Split(':');
                if (parts.Length != 3 || !DuelNames.IsFormat(parts[1]) || parts[2] is not ("1" or "2" or "3") || _playing.ContainsKey(src)) return;
                if (!Ready(parts[1], sender)) return;
                RemoveFromQueue(src);
                StartMatch(parts[1], new List<int> { src }, now, parts[2][0] - '0');
            }
            else if (action.StartsWith("join:", StringComparison.Ordinal) && DuelNames.IsFormat(action.Substring(5)))
            {
                if (_playing.ContainsKey(src) || !Ready(action.Substring(5), sender)) return;
                RemoveFromQueue(src);
                _queue.Add((src, action.Substring(5)));
                BroadcastQueue(now);
            }
        }
        catch (Exception ex) { Log("duelli, richiesta: " + ex.Message); }
    }

    /// <summary>La gara a RB Ring vuole il suo percorso e la mappa accesa (moduli.cfg).</summary>
    private bool Ready(string format, Player who)
    {
        if (format != DuelNames.FormatRing || _ring != null && GetResourceState("rbring") == "started") return true;
        Ui.Notify(who, "error", L.T("La pista RB Ring non è accesa su questo server"));
        return false;
    }

    private bool RemoveFromQueue(int src)
    {
        for (int i = 0; i < _queue.Count; i++)
            if (_queue[i].Src == src) { _queue.RemoveAt(i); return true; }
        return false;
    }

    // ------------------------------------------------------------------ ciclo
    private async Task OnDuelTick()
    {
        await Delay(DuelTuning.TickMs);
        long now = GetGameTimer();
        try
        {
            if (now >= _nextQueueAt)
            {
                _nextQueueAt = now + QueueCheckMs;
                DropAbsent(now);
                MatchMake(now);
            }
            if (_matches.Count == 0) return;
            bool views = now >= _nextViewAt;
            if (views) _nextViewAt = now + DuelTuning.ViewEveryMs;
            foreach (DuelMatch m in new List<DuelMatch>(_matches.Values)) TickMatch(m, now, views);
        }
        catch (Exception ex) { Log("duelli: " + ex.Message); }
    }

    private void TickMatch(DuelMatch m, long now, bool views)
    {
        try
        {
            foreach (DuelSeat s in m.Seats) ReadSeat(s);
            DuelPhase before = m.Phase;
            m.Tick(now);
            if (before != m.Phase) LogPhase(m, before);
            foreach (int src in SeatsGone(m)) FreePlayer(src, restore: true, L.T("Sfida lasciata: caricamento non riuscito"));
            if (m.CarsNeeded && !CreateCars(m))
            {
                Log($"duello #{m.Id}: auto non create, sfida annullata.");
                CloseMatch(m, L.T("Sfida annullata: non riesco a creare le auto"));
                return;
            }
            if (m.Phase == DuelPhase.Closed) { CloseMatch(m, null); return; }
            if (!views && before == m.Phase) return;
            foreach (DuelSeat s in m.Seats) if (!s.IsBot) SendView(s.Src, now);
        }
        catch (Exception ex)
        {
            Log($"duello #{m.Id}: {ex.Message}");
            CloseMatch(m, L.T("Sfida annullata per un errore"));
        }
    }

    /// <summary>Una riga a ogni cambio di fase: se una sfida non parte, qui si legge chi non era in auto.</summary>
    private static void LogPhase(DuelMatch m, DuelPhase before)
    {
        var seats = new List<string>();
        foreach (DuelSeat s in m.Seats) seats.Add($"{(s.IsBot ? "bot" : "#" + s.Src)} {(s.InCar ? "in auto" : "FUORI")}{(s.Result.Length > 0 ? " \"" + s.Result + "\"" : "")}");
        Log($"sfida {m.Id} {m.Format}: {before} -> {m.Phase}; {string.Join(", ", seats)}");
    }

    private void ReadSeat(DuelSeat s)
    {
        s.InCar = false;
        int ped;
        if (s.IsBot) ped = _botPeds.TryGetValue(s.Src, out int bot) && DoesEntityExist(bot) ? bot : 0;
        else ped = GetPlayerPed(Handle(s.Src));
        if (ped == 0 || !_cars.TryGetValue(s.Src, out int car) || !DoesEntityExist(car)) return;
        s.InCar = GetVehiclePedIsIn(ped, false) == car && GetEntityHealth(ped) > 0;
        int body = s.InCar ? car : ped;
        Vector3 p = GetEntityCoords(body);
        Vector3 v = GetEntityVelocity(body);
        s.X = p.X; s.Y = p.Y; s.Z = p.Z;
        s.Vx = v.X; s.Vy = v.Y;
        s.Heading = GetEntityHeading(body);
    }

    /// <summary>Giocatori ancora registrati qui ma gia' tolti dalle regole (caricamento scaduto).</summary>
    private List<int> SeatsGone(DuelMatch m)
    {
        var gone = new List<int>();
        foreach (var kv in _playing)
            if (ReferenceEquals(kv.Value, m) && m.Seat(kv.Key) == null) gone.Add(kv.Key);
        return gone;
    }

    // ------------------------------------------------------------------ code
    private void DropAbsent(long now)
    {
        bool changed = false;
        for (int i = _queue.Count - 1; i >= 0; i--)
        {
            int src = _queue[i].Src;
            if (Online(src) && InMode(src)) continue;
            _queue.RemoveAt(i);
            changed = true;
        }
        if (changed) BroadcastQueue(now);
        // Chi cambia modalita' durante la sfida si ritira: il bucket lo ha gia' cambiato ench_core.
        foreach (int src in new List<int>(_playing.Keys))
            if (!Online(src) || !InMode(src)) LeaveMatch(src, now, restore: false);
        foreach (int src in new List<int>(_freeCars.Keys))
            if (!Online(src) || !InMode(src)) DeleteFreeCar(src);
    }

    private List<int> Waiting(string format)
    {
        var list = new List<int>();
        foreach (var q in _queue) if (q.Format == format) list.Add(q.Src);
        return list;
    }

    private void MatchMake(long now)
    {
        foreach (string format in new[] { DuelNames.FormatRound, DuelNames.FormatChase })
        {
            List<int> ready = Waiting(format);
            for (int i = 0; i + 1 < ready.Count; i += 2) StartMatch(format, new List<int> { ready[i], ready[i + 1] }, now);
        }
        foreach (string format in new[] { DuelNames.FormatArena, DuelNames.FormatRing })
        {
            List<int> group = Waiting(format);
            bool waiting = _groupStartAt.TryGetValue(format, out long at);
            if (group.Count < DuelTuning.ArenaMin)
            {
                if (waiting) { _groupStartAt.Remove(format); BroadcastQueue(now); }
                continue;
            }
            if (!waiting) { _groupStartAt[format] = at = now + DuelTuning.ArenaWaitMs; BroadcastQueue(now); }
            if (group.Count < DuelTuning.ArenaMax && now < at) continue;
            _groupStartAt.Remove(format);
            StartMatch(format, group.GetRange(0, Math.Min(group.Count, DuelTuning.ArenaMax)), now);
        }
    }

    // ------------------------------------------------------------------ sfide
    /// <summary>botLevel 0 = solo giocatori; 1..3 = un giocatore contro i bot (nella demolizione tanti bot quanto il livello).</summary>
    private void StartMatch(string format, List<int> players, long now, int botLevel = 0)
    {
        int id = 0;
        for (int i = 1; i <= DuelTuning.MaxMatches; i++) if (!_matches.ContainsKey(i)) { id = i; break; }
        if (id == 0) return; // restano in coda finche' si libera una stanza
        var seats = new List<(int, string)>();
        foreach (int src in players)
        {
            RemoveFromQueue(src);
            string name = (GetPlayerName(Handle(src)) ?? string.Empty).Trim();
            seats.Add((src, name.Length == 0 ? L.T("Giocatore {0}", src) : name.Length > 32 ? name.Substring(0, 32) : name));
        }
        int bots = botLevel == 0 ? 0 : format == DuelNames.FormatArena ? botLevel : format == DuelNames.FormatRing ? DuelTuning.RingBots : 1;
        for (int i = 0; i < bots; i++) seats.Add((-(id * 10 + i), DuelTuning.BotNames[i]));
        var match = new DuelMatch(id, format, seats, _course, now, botLevel, _ring);
        Log($"sfida {id} {format}: {players.Count} giocatori, {bots} bot.");
        _matches[id] = match;
        int bucket = DuelTuning.BucketBase + id;
        SetRoutingBucketEntityLockdownMode(bucket, "strict");
        SetRoutingBucketPopulationEnabled(bucket, false);
        foreach (int src in players)
        {
            _playing[src] = match;
            _origins[src] = ReadOrigin(src);
            SetPlayerRoutingBucket(Handle(src), bucket);
        }
        BroadcastQueue(now);
    }

    private static Origin ReadOrigin(int src)
    {
        var origin = new Origin();
        int ped = GetPlayerPed(Handle(src));
        if (ped == 0) return origin;
        Vector3 p = GetEntityCoords(ped);
        origin.Pose = new double[] { p.X, p.Y, p.Z, GetEntityHeading(ped) };
        int veh = GetVehiclePedIsIn(ped, false);
        if (veh != 0 && GetPedInVehicleSeat(veh, -1) == ped) origin.Vehicle = veh;
        return origin;
    }

    private bool CreateCars(DuelMatch m)
    {
        m.CarsNeeded = false;
        string model = m.Format == DuelNames.FormatArena ? DuelTuning.ArenaCar : RoadCar;
        foreach (DuelSeat s in m.Seats)
        {
            if (s.IsBot) DeleteBotPed(s.Src);
            DeleteCar(s.Src);
            int car = CreateCar(model, s.Start, DuelTuning.BucketBase + m.Id);
            if (car == 0) return false;
            _cars[s.Src] = car;
            s.NetId = NetworkGetNetworkIdFromEntity(car);
            if (!s.IsBot) continue;
            // Il ped nasce dal server (lockdown strict); alla guida lo mette il client del giocatore, che ne ha il controllo.
            DuelPose beside = DuelMath.Offset(s.Start, 0, -2.5);
            int ped = CreatePed(4, unchecked((uint)GetHashKey(DuelTuning.BotPed)), (float)beside.X, (float)beside.Y, (float)beside.Z, (float)beside.Heading, true, true);
            if (ped == 0) return false;
            SetEntityRoutingBucket(ped, DuelTuning.BucketBase + m.Id);
            _botPeds[s.Src] = ped;
            s.PedNetId = NetworkGetNetworkIdFromEntity(ped);
        }
        return true;
    }

    private static string RoadCar => GetResourceState(DuelTuning.M2Resource) == "started" ? DuelTuning.M2Car : DuelTuning.DuelCar;

    private static int CreateCar(string model, DuelPose at, int bucket)
    {
        uint hash = unchecked((uint)GetHashKey(model));
        int car = CreateVehicleServerSetter(hash, "automobile", (float)at.X, (float)at.Y, (float)at.Z + 0.5f, (float)at.Heading);
        if (car == 0) return 0;
        TriggerEvent(Ev.LTempCar, Token.Get(), car);
        SetEntityRoutingBucket(car, bucket);
        try { SetVehicleNumberPlateText(car, "IPOWER"); } catch { /* solo estetica */ }
        return car;
    }

    private void DeleteCar(int src)
    {
        if (!_cars.TryGetValue(src, out int car)) return;
        _cars.Remove(src);
        try { if (DoesEntityExist(car)) DeleteEntity(car); } catch (Exception ex) { Log("auto: " + ex.Message); }
    }

    private void DeleteBotPed(int src)
    {
        if (!_botPeds.TryGetValue(src, out int ped)) return;
        _botPeds.Remove(src);
        try { if (DoesEntityExist(ped)) DeleteEntity(ped); } catch (Exception ex) { Log("bot: " + ex.Message); }
    }

    private void DeleteBots(int matchId)
    {
        for (int i = 0; i < DuelTuning.BotNames.Length; i++)
        {
            DeleteBotPed(-(matchId * 10 + i));
            DeleteCar(-(matchId * 10 + i));
        }
    }

    private void LeaveMatch(int src, long now, bool restore)
    {
        if (!_playing.TryGetValue(src, out DuelMatch? m)) return;
        m.Remove(src, now);
        FreePlayer(src, restore, null);
        if (m.Phase != DuelPhase.Closed) return;
        DeleteBots(m.Id);
        _matches.Remove(m.Id);
    }

    private void CloseMatch(DuelMatch m, string? message)
    {
        DeleteBots(m.Id);
        _matches.Remove(m.Id);
        foreach (int src in new List<int>(_playing.Keys))
            if (_playing.TryGetValue(src, out DuelMatch? of) && ReferenceEquals(of, m)) FreePlayer(src, restore: true, message);
    }

    /// <summary>Fine sfida per un giocatore: auto eliminata e, se e' ancora in IPower, ritorno dov'era.</summary>
    private void FreePlayer(int src, bool restore, string? message)
    {
        _playing.Remove(src);
        DeleteCar(src);
        _origins.TryGetValue(src, out Origin? origin);
        _origins.Remove(src);
        if (!Online(src)) return;
        Player? player = Players[src];
        if (player == null) return;
        double[]? back = null;
        int netId = 0;
        if (restore && InMode(src))
        {
            SetPlayerRoutingBucket(player.Handle, IpowerNames.Bucket);
            back = origin?.Pose;
            if (origin != null && origin.Vehicle != 0 && DoesEntityExist(origin.Vehicle)) netId = NetworkGetNetworkIdFromEntity(origin.Vehicle);
        }
        long now = GetGameTimer();
        player.TriggerEvent(DuelNames.ClientView, DuelJson.Serialize(new DuelView(QueueView(src, now), null, back, netId)));
        if (message != null) Ui.Notify(player, "info", message);
    }

    private void StopDuels()
    {
        foreach (DuelMatch m in new List<DuelMatch>(_matches.Values)) CloseMatch(m, L.T("Sfida interrotta: modulo riavviato"));
        foreach (int src in new List<int>(_freeCars.Keys)) DeleteFreeCar(src);
    }

    private void DropDuelPlayer(int src)
    {
        long now = GetGameTimer();
        if (RemoveFromQueue(src)) BroadcastQueue(now);
        LeaveMatch(src, now, restore: false);
        DeleteFreeCar(src);
        _nextActionAt.Remove(src);
        _nextFreeCarAt.Remove(src);
    }

    // ------------------------------------------------------------------ auto per girare liberi in IPower
    private void GiveFreeCar(int src, long now)
    {
        if (_playing.ContainsKey(src) || (_nextFreeCarAt.TryGetValue(src, out long next) && now < next)) return;
        int ped = GetPlayerPed(Handle(src));
        if (ped == 0 || GetEntityHealth(ped) <= 0) return;
        _nextFreeCarAt[src] = now + DuelTuning.FreeCarCooldownMs;
        Vector3 p = GetEntityCoords(ped);
        DeleteFreeCar(src);
        DuelPose at = DuelMath.Offset(new DuelPose(p.X, p.Y, p.Z, GetEntityHeading(ped)), 4.0, 0);
        int car = CreateCar(RoadCar, at, IpowerNames.Bucket);
        if (car == 0) { Ui.Notify(Players[src], "error", L.T("Non riesco a creare l'auto: riprova")); return; }
        _freeCars[src] = car;
        SeatLater(src, car);
    }

    /// <summary>Alla guida lo mette il suo client quando l'auto gli e' arrivata: dal server, appena creata, il comando andava perso e si restava a piedi.</summary>
    private async void SeatLater(int src, int car)
    {
        for (int i = 0; i < 40 && !DoesEntityExist(car); i++) await Delay(50);
        await Delay(50);
        On.Try("auto", () =>
        {
            if (!DoesEntityExist(car) || !_freeCars.TryGetValue(src, out int mine) || mine != car || _playing.ContainsKey(src)) return;
            Players[src]?.TriggerEvent(Ev.CVehicle, NetworkGetNetworkIdFromEntity(car), true);
        });
    }

    private void DeleteFreeCar(int src)
    {
        if (!_freeCars.TryGetValue(src, out int car)) return;
        _freeCars.Remove(src);
        try { if (DoesEntityExist(car)) DeleteEntity(car); } catch (Exception ex) { Log("auto: " + ex.Message); }
    }

    // ------------------------------------------------------------------ stato verso i client
    private DuelQueueView QueueView(int src, long now)
    {
        string joined = string.Empty;
        int round = 0, chase = 0, arena = 0, ring = 0;
        foreach (var q in _queue)
        {
            if (q.Src == src) joined = q.Format;
            if (q.Format == DuelNames.FormatRound) round++;
            else if (q.Format == DuelNames.FormatChase) chase++;
            else if (q.Format == DuelNames.FormatRing) ring++;
            else arena++;
        }
        int left(string format) => _groupStartAt.TryGetValue(format, out long at) ? (int)Math.Max(0, at - now) : 0;
        return new DuelQueueView(joined, round, chase, arena, ring, left(DuelNames.FormatArena), left(DuelNames.FormatRing));
    }

    private void SendView(int src, long now)
    {
        Player? player = Players[src];
        if (player == null) return;
        DuelMatchView? match = null;
        if (_playing.TryGetValue(src, out DuelMatch? m) && m.Seat(src) is { } seat) match = m.ViewFor(seat, now);
        player.TriggerEvent(DuelNames.ClientView, DuelJson.Serialize(new DuelView(QueueView(src, now), match, null, 0)));
    }

    private void BroadcastQueue(long now)
    {
        foreach (Player p in Players)
        {
            if (p != null && int.TryParse(p.Handle, NumberStyles.Integer, CultureInfo.InvariantCulture, out int src) && InMode(src)) SendView(src, now);
        }
    }

    // ------------------------------------------------------------------ EMP dentro le sfide
    /// <summary>In una sfida l'EMP vale solo a manche in corso e con un'attesa piu' lunga.</summary>
    private bool EmpAllowed(int src, out int cooldownMs)
    {
        cooldownMs = IpowerTuning.EmpServerCooldownMs;
        if (!_playing.TryGetValue(src, out DuelMatch? m)) return true;
        cooldownMs = DuelTuning.EmpCooldownMs;
        return m.Phase == DuelPhase.Running && m.Seat(src) is { Alive: true, InCar: true };
    }

    /// <summary>EMP di un giocatore sui bot della sua sfida: motore spento finche' dura lo stordimento.</summary>
    private int StunBots(int src, Vector3 origin, long now)
    {
        if (!_playing.TryGetValue(src, out DuelMatch? m)) return 0;
        int hit = 0;
        foreach (DuelSeat s in m.Seats)
        {
            if (!s.IsBot || !s.Alive || DuelMath.Distance(s.X, s.Y, origin.X, origin.Y) > IpowerTuning.EmpRadius) continue;
            s.StunnedUntil = now + DuelTuning.BotStunMs;
            hit++;
        }
        return hit;
    }

    /// <summary>L'EMP colpisce solo chi e' nella stessa stanza: stessa sfida oppure entrambi fuori dalle sfide.</summary>
    private bool SameRoom(int a, int b)
    {
        _playing.TryGetValue(a, out DuelMatch? ma);
        _playing.TryGetValue(b, out DuelMatch? mb);
        return ReferenceEquals(ma, mb);
    }
}
