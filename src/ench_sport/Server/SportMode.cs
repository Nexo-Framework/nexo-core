using System.Globalization;
using System.Text.Json;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Calcio al Broker Park. Il pallone e' del server, che ne segue la posizione e decide gol, uscite, falli e tempo:
/// i client lo calciano soltanto. Da soli ci si allena contro un portiere, senza premi.
/// </summary>
public sealed class SportMode : ModeBase
{
    private const int WatchMs = 50, KickoffSeconds = 4, GoalSeconds = 5, EndSeconds = 10, SetPieceMs = 20000;
    private const int GoalPay = 20, WinPay = 60, GoalXp = 80, WinXp = 400;
    private const int TouchMs = 90, TackleMs = 1400;
    /// <summary>Premi solo dopo un minuto di gioco vero: chi entra ed esce non li ripete.</summary>
    private const int PaidAfterSeconds = 60;

    private sealed class Foot { public long NextTouch, NextTackle; public int Points, Shots, Record = -1; public string Key = ""; }

    private readonly Spot _bench = new(782.51f, -210.57f, 66.11f, 243.72f);
    private readonly Dictionary<int, Foot> _feet = new();
    private readonly int[] _score = new int[2];
    private Pitch _pitch = Pitch.Training;
    private string _phase = SportPhase.Training, _note = "";
    private int _ball, _net, _turn = -1, _seconds = -1, _wait, _played, _lastTeam, _lastPlayer, _beforePlayer;
    private long _phaseEnd, _resetAt, _nextBallAt, _putAt;
    private Mark _from, _spot;
    private bool _seen;

    public SportMode() : base(SportNames.Mode, L.T("Calcio"), L.T("Passa, tira e para: partite da 1 contro 1 a 5 contro 5, o allenamento da soli."), 800, 10, false)
    {
        NetHook.Event(EventHandlers, SportNames.STouch, new Action<Player, string>(OnTouch));
        NetHook.Event(EventHandlers, SportNames.STackle, new Action<Player>(OnTackle));
        NetHook.Event(EventHandlers, SportNames.SHello, new Action<Player>(p => { if (Members.TryGetValue(int.Parse(p.Handle), out Member? m)) Send(m); }));
        On.Event(EventHandlers, "onResourceStop", a => { if (a.Str(0) == GetCurrentResourceName() && GetResourceState(a.Str(0)) != "started") RemoveBall(); });
        Tick += Watch;
    }

    // ------------------------------------------------------------------ giocatori (Tag = squadra)
    internal override void OnEnter(Member m)
    {
        int red = Members.Values.Count(o => o != m && o.Tag == SportNames.Red), blue = Members.Count - 1 - red;
        m.Tag = blue < red ? SportNames.Blue : SportNames.Red;
        string license = GetPlayerIdentifierByType(m.Id.ToString(), "license") ?? "";
        var foot = new Foot { Key = "record:" + license };
        foot.Record = int.TryParse(GetResourceKvpString(foot.Key) ?? "0", NumberStyles.None, CultureInfo.InvariantCulture, out int saved) ? saved : 0;
        _feet[m.Id] = foot;
        Spawn(m, _bench, 2000);
        Ui.Announce(P(m), L.T("Squadra {0}", TeamName(m.Tag)), L.T("E passa, tasto destro tira, Q para, F contrasta"), 5000, "enter");
        if (Members.Count == 1) StartTraining();
        else if (_phase == SportPhase.Training) StartMatch();
        else if (_phase != SportPhase.End && Members.Values.Count(o => o.Tag == m.Tag) > _pitch.Size) StartMatch(); // campo troppo piccolo: si ricomincia su quello giusto
    }

    internal override void OnSpawned(Member m)
    {
        Loadout(m, "", 0);
        if (_phase == SportPhase.Kickoff || _phase == SportPhase.Play || _phase == SportPhase.SetPiece) Place(m);
        else if (_phase == SportPhase.Training) PlaceAt(m, new Mark(_spot.S - 2.5, _spot.T), Pitch.HeadingRed);
        Send(m);
    }

    internal override void OnKilled(Member victim, Member killer, int weapon) => SpawnLater(victim, () => _bench, 3000, 2000);

    internal override void OnLeave(Member m)
    {
        _feet.Remove(m.Id);
        if (_lastPlayer == m.Id) _lastPlayer = 0;
        if (_beforePlayer == m.Id) _beforePlayer = 0;
        if (Members.Count == 0) { RemoveBall(); _phase = SportPhase.Training; _seconds = -1; return; }
        if (_phase == SportPhase.Training) return;
        if (Members.Count == 1) { StartTraining(); return; }
        if (Members.Values.Any(o => o.Tag != Members.Values.First().Tag)) return;
        // Una squadra e' rimasta vuota: si rifanno le squadre e si riparte da capo.
        int i = 0;
        foreach (Member o in Members.Values) o.Tag = i++ % 2;
        StartMatch();
    }

    private static string TeamName(int team) => team == SportNames.Red ? L.T("Rossi") : L.T("Blu");

    // ------------------------------------------------------------------ fasi
    private void StartTraining()
    {
        _score[0] = _score[1] = 0;
        _pitch = Pitch.Training;
        foreach (Member m in Members.Values) { m.Tag = SportNames.Red; if (_feet.TryGetValue(m.Id, out Foot? f)) f.Points = f.Shots = 0; }
        Set(SportPhase.Training, -1, "", -1);
        NextShot(true);
    }

    /// <summary>Allenamento: pallone in un punto a caso davanti alla porta blu.</summary>
    private void NextShot(bool move)
    {
        _spot = new Mark(_pitch.HalfL - 12 - Rng.NextDouble() * 9, (Rng.NextDouble() * 2 - 1) * 9);
        PutBall(_spot, false);
        if (move) foreach (Member m in Members.Values) if (m.Alive) PlaceAt(m, new Mark(_spot.S - 2.5, _spot.T), Pitch.HeadingRed);
        SendAll();
    }

    private void StartMatch()
    {
        _score[0] = _score[1] = 0;
        _played = 0;
        foreach (Member m in Members.Values) m.Score = 0;
        int red = Members.Values.Count(m => m.Tag == SportNames.Red);
        _pitch = Pitch.For(Math.Max(red, Members.Count - red));
        _seconds = _pitch.Seconds;
        AnnounceAll(L.T("Calcio {0} contro {0}", _pitch.Size), L.T("Si comincia"), 3000);
        Kickoff(Rng.Next(2));
    }

    private void Kickoff(int team)
    {
        Set(SportPhase.Kickoff, KickoffSeconds, L.T("Calcio d'inizio: {0}", TeamName(team)), team);
        _lastPlayer = _beforePlayer = 0;
        PutBall(new Mark(0, 0), true);
        foreach (Member m in Members.Values) if (m.Alive) Place(m);
        SendAll();
    }

    private void Place(Member m)
    {
        int index = Members.Values.Where(o => o.Tag == m.Tag).TakeWhile(o => o != m).Count();
        PlaceAt(m, _pitch.Line(m.Tag, index), m.Tag == SportNames.Red ? Pitch.HeadingRed : Pitch.HeadingBlue);
    }

    private void PlaceAt(Member m, Mark at, float heading)
    {
        Pitch.World(at.S, at.T, out float x, out float y);
        P(m).TriggerEvent(SportNames.CPlace, x, y, (float)Pitch.GroundZ, heading);
    }

    private void Set(string phase, int wait, string note, int turn)
    {
        _phase = phase;
        _wait = Math.Max(0, wait);
        _phaseEnd = wait > 0 ? GetGameTimer() + wait * 1000L : 0;
        _note = note;
        _turn = turn;
        _resetAt = 0;
    }

    protected override void OnSecond()
    {
        if (Members.Count == 0) return;
        if (_wait > 0) _wait--;
        if (_phase == SportPhase.Play || _phase == SportPhase.SetPiece)
        {
            _played++;
            if (_seconds > 0) _seconds--;
            // In parita' si va avanti finche' qualcuno segna.
            if (_seconds == 0 && _score[0] != _score[1]) { Finish(); return; }
        }
        SendAll();
        if (_phase != SportPhase.Training) PushAll(Board());
    }

    private string Board() => MatchJson(L.T("Calcio {0} contro {0}", _pitch.Size), _score[0] + " - " + _score[1], _seconds, Members.Values.OrderBy(m => m.Tag).ThenByDescending(m => m.Score), m => TeamName(m.Tag) + "  " + m.Score);

    private void Finish()
    {
        int win = _score[0] > _score[1] ? SportNames.Red : SportNames.Blue;
        Set(SportPhase.End, EndSeconds, L.T("Vincono i {0}", TeamName(win)), 2);
        AnnounceAll(L.T("Vincono i {0}", TeamName(win)), _score[0] + " - " + _score[1], 7000, m => m.Tag == win ? "win" : "lose");
        if (_played >= PaidAfterSeconds)
            foreach (Member m in Members.Values.Where(m => m.Tag == win)) { Pay(m, WinPay, L.T("Vittoria")); Xp(m, WinXp, L.T("Vittoria"), true); }
        SendAll();
    }

    // ------------------------------------------------------------------ pallone
    private async Task Watch()
    {
        await Delay(WatchMs);
        if (Members.Count > 0) On.Try("calcio", Follow);
    }

    private void Follow()
    {
        long now = GetGameTimer();
        if (_ball == 0 || !DoesEntityExist(_ball)) { if (now >= _nextBallAt) { _nextBallAt = now + 2000; MakeBall(); } return; }
        if (_phaseEnd > 0 && now >= _phaseEnd) { PhaseOver(now); return; }
        if (_resetAt > 0) { if (now >= _resetAt) { _resetAt = 0; NextShot(false); } return; }
        if (_phase == SportPhase.Goal || _phase == SportPhase.End) return;

        Vector3 p = GetEntityCoords(_ball);
        Mark at = Pitch.Local(p.X, p.Y, p.Z);
        if (_phase == SportPhase.Kickoff || _phase == SportPhase.SetPiece)
        {
            // Spinto da chi non tocca a lui: torna al suo posto.
            if (Far(at, _spot) > 1.2) PutBall(_spot, _phase == SportPhase.Kickoff);
            return;
        }
        // Dopo uno spostamento del server aspetta che la posizione nuova arrivi, senno' il salto sembrerebbe un'uscita.
        if (!_seen)
        {
            if (Far(at, _spot) > 1.5)
            {
                if (now - _putAt < 1500) return;
                if (Math.Abs(at.S) > _pitch.HalfL || Math.Abs(at.T) > _pitch.HalfW) { PutBall(_spot, false); return; } // spostamento perso: si riprova
            }
            _seen = true;
            _from = at;
            return;
        }
        Mark from = _from;
        _from = at;
        Exit exit = _pitch.Crossed(from, at, out Mark where);
        if (exit == Exit.None) return;
        if (_phase == SportPhase.Training) Tried(exit, where, now);
        else if (exit == Exit.Goal) Goal(where);
        else Out(exit, where);
    }

    private static double Far(Mark a, Mark b) => Math.Sqrt((a.S - b.S) * (a.S - b.S) + (a.T - b.T) * (a.T - b.T));

    private void PhaseOver(long now)
    {
        string was = _phase;
        if (was == SportPhase.Kickoff || was == SportPhase.SetPiece)
        {
            bool late = was == SportPhase.SetPiece;
            Set(SportPhase.Play, 0, "", late ? -1 : _turn);
            if (late) { NotifyAll("info", L.T("Troppo tempo: palla libera")); _turn = -1; }
            else { FreezeEntityPosition(_ball, false); SendBall(_spot, false); }
            _seen = false;
            _putAt = now;
            SendAll();
        }
        else if (was == SportPhase.Goal)
        {
            if (_seconds == 0) Finish();
            else Kickoff(_turn);
        }
        else if (was == SportPhase.End) StartMatch();
    }

    /// <summary>Allenamento: gol con i punti, altrimenti tiro sbagliato. Poi un altro pallone.</summary>
    private void Tried(Exit exit, Mark where, long now)
    {
        _resetAt = now + (exit == Exit.Goal ? 1500 : 900);
        Member? m = Members.Values.FirstOrDefault();
        if (m == null || !_feet.TryGetValue(m.Id, out Foot? f)) return;
        f.Shots++;
        if (exit == Exit.Goal && where.S > 0)
        {
            int points = _pitch.GoalPoints(where);
            f.Points += points;
            m.Score++;
            Ui.Announce(P(m), L.T("Gol!"), "+" + points, 1400, "win");
            P(m).TriggerEvent(SportNames.CScored, 0);
        }
        // Una serie dura dieci tiri: il record e' il totale migliore.
        if (f.Shots >= 10)
        {
            if (f.Points > f.Record)
            {
                f.Record = f.Points;
                SetResourceKvp(f.Key, f.Points.ToString(CultureInfo.InvariantCulture));
                Ui.Announce(P(m), L.T("Nuovo record!"), L.T("{0} punti in 10 tiri", f.Points), 4000, "record");
            }
            else Ui.Announce(P(m), L.T("Serie finita"), L.T("{0} punti in 10 tiri", f.Points), 3500);
            f.Points = f.Shots = 0;
        }
        SendAll();
    }

    private void Goal(Mark where)
    {
        int team = where.S > 0 ? SportNames.Red : SportNames.Blue;
        _score[team]++;
        // Autogol: il punto vale, il premio no. Il tocco che resta e' l'ultimo della squadra che segna.
        int scorerId = Members.TryGetValue(_lastPlayer, out Member? last) && last.Tag == team ? last.Id : 0;
        if (Members.TryGetValue(scorerId, out Member? scorer))
        {
            scorer.Score++;
            if (_played >= PaidAfterSeconds) Pay(scorer, GoalPay, L.T("Gol"));
            Xp(scorer, GoalXp, L.T("Gol"));
            if (Members.TryGetValue(_beforePlayer, out Member? helper) && helper != scorer && helper.Tag == team) Xp(helper, GoalXp / 2, L.T("Assist"));
        }
        string who = scorer != null ? scorer.Name : last != null ? L.T("Autogol di {0}", last.Name) : TeamName(team);
        Set(SportPhase.Goal, GoalSeconds, who, 1 - team);
        AnnounceAll(L.T("Gol dei {0}!", TeamName(team)), who + "  " + _score[0] + " - " + _score[1], 4000, m => m.Tag == team ? "win" : "lose");
        foreach (Member m in Members.Values) P(m).TriggerEvent(SportNames.CScored, scorerId);
        SendAll();
        PushAll(Board());
    }

    private void Out(Exit exit, Mark where)
    {
        Mark at = _pitch.Restart(exit, where, _lastTeam, out int team, out bool corner);
        SetPiece(at, team, exit == Exit.Side ? L.T("Rimessa: {0}", TeamName(team)) : corner ? L.T("Calcio d'angolo: {0}", TeamName(team)) : L.T("Rinvio dal fondo: {0}", TeamName(team)));
    }

    private void SetPiece(Mark at, int team, string note)
    {
        Set(SportPhase.SetPiece, SetPieceMs / 1000, note, team);
        PutBall(at, false);
        SendAll();
    }

    private void MakeBall()
    {
        Pitch.World(_spot.S, _spot.T, out float x, out float y);
        int e = CreateObjectNoOffset(unchecked((uint)GetHashKey(SportNames.BallModel)), x, y, (float)Pitch.GroundZ + 0.3f, true, false, false);
        if (e == 0) { Log(L.T("il pallone non si crea")); return; }
        _ball = e;
        SetEntityRoutingBucket(e, Bucket);
        FreezeEntityPosition(e, _phase == SportPhase.Kickoff);
        _net = NetworkGetNetworkIdFromEntity(e);
        _seen = false;
        SendAll();
    }

    private void RemoveBall()
    {
        if (_ball != 0 && DoesEntityExist(_ball)) DeleteEntity(_ball);
        _ball = _net = 0;
        _nextBallAt = 0;
    }

    private void PutBall(Mark at, bool still)
    {
        _spot = at;
        _seen = false;
        _putAt = GetGameTimer();
        if (_ball == 0 || !DoesEntityExist(_ball)) return;
        Pitch.World(at.S, at.T, out float x, out float y);
        FreezeEntityPosition(_ball, still);
        SetEntityCoords(_ball, x, y, (float)Pitch.GroundZ + 0.2f, false, false, false, false);
        SetEntityVelocity(_ball, 0f, 0f, 0f);
        SendBall(at, still);
    }

    /// <summary>Lo dice anche ai client: chi ha in mano la fisica del pallone lo sposta subito e annulla il tiro in corso.</summary>
    private void SendBall(Mark at, bool still)
    {
        Pitch.World(at.S, at.T, out float x, out float y);
        foreach (Member m in Members.Values) P(m).TriggerEvent(SportNames.CBall, x, y, (float)Pitch.GroundZ + 0.2f, still);
    }

    // ------------------------------------------------------------------ dai client
    private void OnTouch(Player player, string kind)
    {
        int id = int.Parse(player.Handle);
        if (!Members.TryGetValue(id, out Member? m) || !m.Alive || !_feet.TryGetValue(id, out Foot? f) || _ball == 0 || !DoesEntityExist(_ball)) return;
        long now = GetGameTimer();
        if (now < f.NextTouch || (_phase != SportPhase.Play && _phase != SportPhase.SetPiece)) return;
        f.NextTouch = now + TouchMs;
        if (_turn >= 0 && m.Tag != _turn) return;
        if (Vector3.Distance(Srv.Position(id), GetEntityCoords(_ball)) > SportNames.TouchRange) return;
        if (_phase == SportPhase.SetPiece)
        {
            if (kind != "pass" && kind != "shot") return;
            Set(SportPhase.Play, 0, "", -1);
            _from = _spot;
            _seen = true;
            SendAll();
        }
        else if (_turn >= 0) { _turn = -1; SendAll(); }
        _lastTeam = m.Tag;
        if (_lastPlayer == id) return;
        _beforePlayer = _lastPlayer;
        _lastPlayer = id;
    }

    /// <summary>Scivolata: con la palla vicina e' un contrasto pulito, lontano dalla palla e' fallo (rigore se in area).</summary>
    private void OnTackle(Player player)
    {
        int id = int.Parse(player.Handle);
        if (_phase != SportPhase.Play || !Members.TryGetValue(id, out Member? m) || !m.Alive || !_feet.TryGetValue(id, out Foot? f)) return;
        long now = GetGameTimer();
        if (now < f.NextTackle) return;
        f.NextTackle = now + TackleMs;
        Vector3 me = Srv.Position(id);
        Member? victim = Members.Values.Where(o => o.Tag != m.Tag && o.Alive).OrderBy(o => Vector3.Distance(Srv.Position(o.Id), me)).FirstOrDefault();
        if (victim == null) return;
        Vector3 at = Srv.Position(victim.Id);
        if (Vector3.Distance(at, me) > SportNames.TackleRange) return;
        P(victim).TriggerEvent(SportNames.CTackled, 900);
        if (_ball != 0 && DoesEntityExist(_ball) && Vector3.Distance(GetEntityCoords(_ball), at) <= 2.6f) return;
        Mark where = Pitch.Local(at.X, at.Y, at.Z);
        if (_pitch.InBox(where, m.Tag))
        {
            SetPiece(new Mark((m.Tag == SportNames.Red ? -1 : 1) * (_pitch.HalfL - Math.Min(8, _pitch.HalfL * 0.45)), 0), victim.Tag, L.T("Rigore: {0}", TeamName(victim.Tag)));
            NotifyAll("warn", L.T("Fallo di {0} in area", m.Name));
            return;
        }
        double l = _pitch.HalfL - 1, w = _pitch.HalfW - 1;
        SetPiece(new Mark(Math.Clamp(where.S, -l, l), Math.Clamp(where.T, -w, w)), victim.Tag, L.T("Punizione: {0}", TeamName(victim.Tag)));
        NotifyAll("warn", L.T("Fallo di {0}", m.Name));
    }

    // ------------------------------------------------------------------ stato ai client
    private void SendAll() { foreach (Member m in Members.Values) Send(m); }

    private void Send(Member m)
    {
        _feet.TryGetValue(m.Id, out Foot? f);
        P(m).TriggerEvent(SportNames.CState, JsonSerializer.Serialize(new SportView
        {
            Phase = _phase, Net = _net, Team = m.Tag, Turn = _turn, Size = _pitch.Size, Red = _score[0], Blue = _score[1], Seconds = _seconds, Wait = _wait, Note = _note,
            Reds = Members.Values.Where(o => o.Tag == SportNames.Red).Select(o => o.Id).ToArray(), Blues = Members.Values.Where(o => o.Tag == SportNames.Blue).Select(o => o.Id).ToArray(),
            Shots = f?.Shots ?? 0, Points = f?.Points ?? 0, Record = Math.Max(0, f?.Record ?? 0),
        }));
    }
}
