namespace Nexo;

public enum DuelPhase { Setup, Countdown, Running, RoundEnd, End, Closed }

/// <summary>Un giocatore della sfida. Il server scrive la lettura (posizione, velocita', se e' nella sua auto) prima di ogni Tick.</summary>
public sealed class DuelSeat
{
    /// <summary>Negativo per i bot.</summary>
    public int Src;
    public bool IsBot => Src < 0;
    public int PedNetId;
    public long StunnedUntil;
    public long BackOffUntil;
    public string Name = string.Empty;
    public int NetId;
    public DuelPose Start;

    public double X, Y, Z, Heading, Vx, Vy;
    public bool InCar;

    public int Score;
    public long SurvivedMs;
    public bool Alive = true;
    public double Health = 100.0;
    public int NextCp;
    public long CpAt;
    public double CpX, CpY;
    public double Distance;
    public long OutSince;
    public string Result = string.Empty;
    // Gara a RB Ring
    public int Lap = 1;
    public long LapAt, BestLapMs, TotalMs;
    /// <summary>Ordine d'arrivo, 0 = ancora in gara.</summary>
    public int Arrived;
    public int LineAt = -1;
    /// <summary>Fin dove e' arrivato sulla linea e quando: se un bot non avanza lo si rimette in pista.</summary>
    public int MovedLine = -1;
    public long MovedAt;
    internal readonly Queue<(long At, double Vx, double Vy)> Speeds = new();
    public readonly Dictionary<int, long> HitAt = new();
}

/// <summary>
/// Regole di una sfida, senza native: il server passa le letture e applica il risultato. Punteggi, danni, catture ed
/// eliminazioni nascono solo qui; il client non puo' dichiararli.
/// </summary>
public sealed class DuelMatch
{
    public readonly int Id;
    public readonly string Format;
    public readonly List<DuelSeat> Seats = new();
    private readonly DuelCourse _course;
    private readonly DuelRing? _ring;
    private int _arrived;
    private readonly int _startedWith;
    private readonly int _botLevel;

    public DuelPhase Phase { get; private set; } = DuelPhase.Setup;
    public int Round { get; private set; }
    /// <summary>true a ogni nuova manche: il server crea le auto alle posizioni Start e lo rimette a false.</summary>
    public bool CarsNeeded { get; set; }
    public long PhaseUntil { get; private set; }
    public long RoundAt { get; private set; }
    private long _lastTick;
    private double _catchMs, _escapeMs;

    internal DuelMatch(int id, string format, IReadOnlyList<(int Src, string Name)> players, DuelCourse course, long now, int botLevel = 1, DuelRing? ring = null)
    {
        _botLevel = Math.Clamp(botLevel, 1, 3);
        Id = id;
        Format = format;
        _course = course;
        _ring = ring;
        foreach (var p in players) Seats.Add(new DuelSeat { Src = p.Src, Name = p.Name });
        _startedWith = Seats.Count;
        BeginRound(now);
    }

    public DuelSeat? Seat(int src)
    {
        foreach (DuelSeat s in Seats) if (s.Src == src) return s;
        return null;
    }

    private bool AnyHuman(bool aliveOnly)
    {
        foreach (DuelSeat s in Seats) if (!s.IsBot && (!aliveOnly || s.Alive)) return true;
        return false;
    }

    private DuelSeat? Other(DuelSeat s)
    {
        foreach (DuelSeat o in Seats) if (!ReferenceEquals(o, s)) return o;
        return null;
    }

    /// <summary>Inseguimento: nelle manche dispari scappa il primo, nelle pari il secondo.</summary>
    private DuelSeat Fugitive => Seats[(Round - 1) % 2];
    private DuelSeat Chaser => Seats[Round % 2];

    private DuelRing Ring => _ring ?? throw new InvalidOperationException("pista mancante");
    private bool IsRing => Format == DuelNames.FormatRing;
    private int SetupMs => IsRing ? DuelTuning.RingSetupMs : DuelTuning.SetupTimeoutMs;

    private int WinsNeeded => Format == DuelNames.FormatArena && _startedWith > 2 ? 1 : DuelTuning.RoundWins;

    private int LimitMs => Format switch
    {
        DuelNames.FormatChase => DuelTuning.ChaseLimitMs,
        DuelNames.FormatArena => DuelTuning.ArenaLimitMs,
        DuelNames.FormatRing => DuelTuning.RingLimitMs,
        _ => DuelTuning.RoundLimitMs,
    };

    // ------------------------------------------------------------------ fasi
    private void BeginRound(long now)
    {
        Round++;
        Phase = DuelPhase.Setup;
        PhaseUntil = now + SetupMs;
        CarsNeeded = true;
        _catchMs = 0;
        _escapeMs = 0;
        for (int i = 0; i < Seats.Count; i++)
        {
            DuelSeat s = Seats[i];
            s.Alive = true;
            s.InCar = false;
            s.Health = 100.0;
            s.NextCp = 0;
            s.OutSince = 0;
            s.StunnedUntil = 0;
            s.BackOffUntil = 0;
            s.Distance = 0;
            s.Result = string.Empty;
            s.Speeds.Clear();
            s.HitAt.Clear();
            s.Start = Format switch
            {
                // Corsia scambiata a ogni manche: nessuno ha sempre il lato migliore.
                DuelNames.FormatRound => DuelMath.Offset(_course.RoundStart, 0, (i + Round) % 2 == 0 ? 4.0 : -4.0),
                DuelNames.FormatChase => DuelMath.Offset(_course.ChaseStart, ReferenceEquals(s, Fugitive) ? DuelTuning.ChaseGap : 0.0, 0),
                DuelNames.FormatRing => Ring.Grid(Seats.Count - 1 - i), // i bot davanti: chi gioca li deve passare
                _ => DuelMath.ArenaStart(_course.ArenaCenter, i, Seats.Count),
            };
        }
    }

    public void Tick(long now)
    {
        double dt = _lastTick == 0 ? 0.0 : Math.Clamp((now - _lastTick) / 1000.0, 0.0, 0.5);
        _lastTick = now;
        switch (Phase)
        {
            case DuelPhase.Setup: TickSetup(now); break;
            case DuelPhase.Countdown when now >= PhaseUntil:
                Phase = DuelPhase.Running;
                RoundAt = now;
                PhaseUntil = now + LimitMs;
                foreach (DuelSeat s in Seats) { s.CpAt = s.LapAt = s.MovedAt = now; s.CpX = s.X; s.CpY = s.Y; }
                break;
            case DuelPhase.Running: TickRunning(now, dt); break;
            case DuelPhase.RoundEnd when now >= PhaseUntil: BeginRound(now); break;
            case DuelPhase.End when now >= PhaseUntil: Phase = DuelPhase.Closed; break;
        }
    }

    private void TickSetup(long now)
    {
        bool all = true;
        foreach (DuelSeat s in Seats) all &= s.InCar;
        if (all)
        {
            Phase = DuelPhase.Countdown;
            PhaseUntil = now + (IsRing ? DuelTuning.RingCountdownMs : DuelTuning.CountdownMs);
            return;
        }
        if (now < PhaseUntil) return;
        // Chi non e' riuscito a caricare esce dalla sfida; gli altri vincono o ripartono senza di lui.
        var missing = new List<int>();
        foreach (DuelSeat s in Seats) if (!s.InCar) missing.Add(s.Src);
        if (missing.Count == Seats.Count) { Finish(null, L.T("Sfida annullata: caricamento non riuscito"), now); return; }
        foreach (int src in missing)
            if (src < 0) { Finish(null, L.T("Sfida annullata: il bot non è partito"), now); return; }
        foreach (int src in missing) Remove(src, now);
        if (Phase == DuelPhase.Setup) PhaseUntil = now + SetupMs;
    }

    private void TickRunning(long now, double dt)
    {
        foreach (DuelSeat s in Seats)
        {
            if (s.InCar) { s.OutSince = 0; continue; }
            if (s.OutSince == 0) s.OutSince = now;
        }
        switch (Format)
        {
            case DuelNames.FormatRound: TickRace(now); break;
            case DuelNames.FormatChase: TickChase(now, dt); break;
            case DuelNames.FormatRing: TickRing(now); break;
            default: TickArena(now, dt); break;
        }
    }

    private static bool Abandoned(DuelSeat s, long now) => s.OutSince != 0 && now - s.OutSince >= DuelTuning.OutOfCarMs;

    // ------------------------------------------------------------------ duello a round
    private void TickRace(long now)
    {
        DuelSeat? winner = null;
        foreach (DuelSeat s in Seats)
        {
            if (Abandoned(s, now)) { EndRound(Other(s), L.T("Fuori dall'auto"), now); return; }
            if (s.NextCp >= _course.RoundPath.Length) continue;
            DuelPose cp = _course.RoundPath[s.NextCp];
            s.Distance = DuelMath.Distance(s.X, s.Y, cp.X, cp.Y);
            if (!s.InCar || s.Distance > DuelTuning.CheckpointRadius || Math.Abs(s.Z - cp.Z) > 25.0) continue;
            double leg = DuelMath.Distance(s.CpX, s.CpY, cp.X, cp.Y) - DuelTuning.CheckpointRadius;
            if ((now - s.CpAt) / 1000.0 < leg / DuelTuning.MaxPlausibleSpeedMs) continue; // teletrasporto
            s.NextCp++;
            s.CpAt = now;
            s.CpX = s.X;
            s.CpY = s.Y;
            if (s.NextCp >= _course.RoundPath.Length && (winner == null || s.Distance < winner.Distance)) winner = s;
        }
        if (winner != null) { EndRound(winner, L.T("Traguardo"), now); return; }
        if (now < PhaseUntil) return;
        DuelSeat a = Seats[0], b = Seats[1];
        EndRound(a.NextCp != b.NextCp ? (a.NextCp > b.NextCp ? a : b) : (a.Distance <= b.Distance ? a : b), L.T("Tempo scaduto"), now);
    }

    // ------------------------------------------------------------------ gara a RB Ring
    private void TickRing(long now)
    {
        DuelRing ring = Ring;
        bool racing = false;
        foreach (DuelSeat s in Seats)
        {
            if (!s.Alive) continue;
            s.LineAt = ring.Nearest(s.X, s.Y, s.LineAt);
            if (s.LineAt != s.MovedLine) { s.MovedLine = s.LineAt; s.MovedAt = now; }
            if (s.Arrived != 0) continue;
            if (Abandoned(s, now)) { s.Alive = false; continue; }
            DuelPose cp = ring.Checkpoints[s.NextCp];
            s.Distance = DuelMath.Distance(s.X, s.Y, cp.X, cp.Y);
            if (!s.IsBot) racing = true;
            if (!s.InCar || s.Distance > ring.Radius || Math.Abs(s.Z - cp.Z) > 25.0) continue;
            double leg = DuelMath.Distance(s.CpX, s.CpY, cp.X, cp.Y) - ring.Radius;
            if ((now - s.CpAt) / 1000.0 < leg / DuelTuning.MaxPlausibleSpeedMs) continue; // teletrasporto
            s.CpAt = now;
            s.CpX = s.X;
            s.CpY = s.Y;
            s.NextCp = (s.NextCp + 1) % ring.Checkpoints.Length;
            if (s.NextCp != 0) continue;
            long lap = now - s.LapAt;
            if (s.BestLapMs == 0 || lap < s.BestLapMs) s.BestLapMs = lap;
            s.LapAt = now;
            if (s.Lap < ring.Laps) { s.Lap++; continue; }
            s.Arrived = ++_arrived;
            s.TotalMs = now - RoundAt;
            if (_arrived == 1) PhaseUntil = Math.Min(PhaseUntil, now + DuelTuning.RingLastMs);
        }
        if (!racing || now >= PhaseUntil) EndRace(now);
    }

    private void EndRace(long now)
    {
        List<DuelSeat> order = RaceOrder();
        DuelSeat? winner = order.Count > 0 && order[0].Arrived == 1 ? order[0] : null;
        foreach (DuelSeat s in Seats)
        {
            string mine = s.Arrived == 0 ? L.T("Non sei arrivato in tempo") : L.T("Sei arrivato {0}° in {1}", s.Arrived, Race.Time(s.TotalMs));
            s.Result = winner == null ? L.T("Gara finita: nessuno è arrivato")
                : ReferenceEquals(s, winner) ? L.T("Hai vinto! {0}", Race.Time(s.TotalMs)) : L.T("Ha vinto {0}. {1}", winner.Name, mine);
        }
        if (winner != null) winner.Score++;
        Phase = DuelPhase.End;
        PhaseUntil = now + DuelTuning.MatchEndMs + 2000;
    }

    /// <summary>Prima chi e' arrivato, poi giro, checkpoint e distanza dal prossimo; in fondo chi e' fuori gara.</summary>
    private List<DuelSeat> RaceOrder()
    {
        var list = new List<DuelSeat>(Seats);
        list.Sort((a, b) =>
        {
            if (a.Arrived != 0 || b.Arrived != 0) return (a.Arrived == 0 ? int.MaxValue : a.Arrived).CompareTo(b.Arrived == 0 ? int.MaxValue : b.Arrived);
            if (a.Alive != b.Alive) return a.Alive ? -1 : 1;
            if (a.Lap != b.Lap) return b.Lap.CompareTo(a.Lap);
            return a.NextCp != b.NextCp ? b.NextCp.CompareTo(a.NextCp) : a.Distance.CompareTo(b.Distance);
        });
        return list;
    }

    /// <summary>Dove rimettere l'auto: il checkpoint appena preso, oppure il suo posto in griglia.</summary>
    private double[] BackFor(DuelSeat s)
    {
        DuelPose p = s.NextCp == 0 && s.Lap == 1 ? s.Start : Ring.Checkpoints[(s.NextCp + Ring.Checkpoints.Length - 1) % Ring.Checkpoints.Length];
        return new[] { p.X, p.Y, p.Z, p.Heading };
    }

    private DuelRaceView RaceView(DuelSeat s, int place, long now)
    {
        DuelPose[] cps = Ring.Checkpoints;
        int n = cps.Length;
        bool finish = s.Lap >= Ring.Laps && s.NextCp == n - 1;
        DuelPose from = s.NextCp == 0 && s.Lap == 1 ? s.Start : cps[(s.NextCp + n - 1) % n], after = cps[(s.NextCp + 1) % n];
        long time = s.Arrived != 0 ? s.TotalMs : Phase == DuelPhase.Running ? now - RoundAt : 0;
        return new DuelRaceView(place, s.Lap, Ring.Laps, (int)time, (int)s.BestLapMs, s.Arrived != 0, finish, s.Lap >= Ring.Laps && s.NextCp == n - 2,
            new[] { from.X, from.Y }, new[] { after.X, after.Y, after.Z }, BackFor(s));
    }

    // ------------------------------------------------------------------ inseguimento
    private void TickChase(long now, double dt)
    {
        DuelSeat f = Fugitive, c = Chaser;
        long elapsed = now - RoundAt;
        double d = DuelMath.Distance(f.X, f.Y, c.X, c.Y);
        f.Distance = d;
        c.Distance = d;
        if (Abandoned(f, now)) { EndLeg(elapsed, L.T("Fuggitivo fuori dall'auto"), now); return; }
        if (Abandoned(c, now)) { EndLeg(DuelTuning.ChaseLimitMs, L.T("Inseguitore fuori dall'auto"), now); return; }

        _catchMs = d <= DuelTuning.CatchDistance ? _catchMs + dt * 1000.0 : Math.Max(0.0, _catchMs - dt * 500.0);
        _escapeMs = d >= DuelTuning.EscapeDistance ? _escapeMs + dt * 1000.0 : 0.0;
        if (_catchMs >= DuelTuning.CatchHoldMs) { EndLeg(elapsed, L.T("Preso"), now); return; }
        if (_escapeMs >= DuelTuning.EscapeHoldMs) { EndLeg(DuelTuning.ChaseLimitMs, L.T("Seminato"), now); return; }
        // Seconda manche della coppia: superato il tempo dell'altro, e' gia' deciso.
        if (Round % 2 == 0 && elapsed > c.SurvivedMs) { EndLeg(elapsed, L.T("Tempo battuto"), now); return; }
        if (now >= PhaseUntil) EndLeg(DuelTuning.ChaseLimitMs, L.T("Tempo scaduto"), now);
    }

    private void EndLeg(long survivedMs, string why, long now)
    {
        DuelSeat f = Fugitive, c = Chaser;
        f.SurvivedMs = Math.Min(survivedMs, DuelTuning.ChaseLimitMs);
        f.Score = (int)(f.SurvivedMs / 1000);
        if (Round % 2 == 0)
        {
            if (f.SurvivedMs != c.SurvivedMs)
            {
                Finish(f.SurvivedMs > c.SurvivedMs ? f : c, why, now);
                return;
            }
            if (Round >= DuelTuning.ChaseMaxLegs) { Finish(null, L.T("Pareggio"), now); return; }
        }
        f.Result = L.T("{0}: hai resistito {1} s", why, f.Score);
        c.Result = L.T("{0}: l'avversario ha resistito {1} s", why, f.Score);
        Phase = DuelPhase.RoundEnd;
        PhaseUntil = now + DuelTuning.RoundEndMs;
    }

    // ------------------------------------------------------------------ arena
    private void TickArena(long now, double dt)
    {
        double radius = DuelMath.ArenaRadiusAt(now - RoundAt);
        foreach (DuelSeat s in Seats)
        {
            s.Speeds.Enqueue((now, s.Vx, s.Vy));
            while (s.Speeds.Count > 0 && now - s.Speeds.Peek().At > DuelTuning.ImpactMemoryMs) s.Speeds.Dequeue();
            s.Distance = DuelMath.Distance(s.X, s.Y, _course.ArenaCenter.X, _course.ArenaCenter.Y);
            if (s.Alive && s.Distance > radius) s.Health -= DuelTuning.ArenaOutsideDamagePerSec * dt;
        }
        for (int i = 0; i < Seats.Count; i++)
            for (int j = i + 1; j < Seats.Count; j++)
                Impact(Seats[i], Seats[j], now);

        DuelSeat? last = null, best = null;
        int alive = 0;
        foreach (DuelSeat s in Seats)
        {
            if (!s.Alive) continue;
            if (best == null || s.Health > best.Health) best = s;
            if (s.Health <= 0.0 || Abandoned(s, now)) { s.Health = 0.0; s.Alive = false; continue; }
            alive++;
            last = s;
        }
        // Tutti fuori nello stesso istante: vince chi stava meglio.
        if (alive <= 1) EndRound(last ?? best, L.T("Ultima auto in piedi"), now);
        else if (!AnyHuman(aliveOnly: true)) EndRound(best, L.T("Eliminato dai bot"), now);
        else if (now >= PhaseUntil) EndRound(best, L.T("Tempo scaduto: auto più intera"), now);
    }

    private static void Impact(DuelSeat a, DuelSeat b, long now)
    {
        if (!a.Alive || !b.Alive || !a.InCar || !b.InCar || Math.Abs(a.Z - b.Z) > 2.5) return;
        if (a.HitAt.TryGetValue(b.Src, out long at) && now - at < DuelTuning.ImpactCooldownMs) return;
        if (!DuelMath.CarsTouch(a.X, a.Y, a.Heading, b.X, b.Y, b.Heading)) return;
        double d = Math.Max(0.01, DuelMath.Distance(a.X, a.Y, b.X, b.Y));
        double nx = (b.X - a.X) / d, ny = (b.Y - a.Y) / d;
        // Velocita' prima dell'urto: si cerca l'istante recente in cui si stavano avvicinando di piu'.
        double closing = 0.0, pushA = 0.0, pushB = 0.0;
        var sa = a.Speeds.ToArray();
        var sb = b.Speeds.ToArray();
        int n = Math.Min(sa.Length, sb.Length);
        for (int k = 1; k <= n; k++)
        {
            var va = sa[sa.Length - k];
            var vb = sb[sb.Length - k];
            double pa = va.Vx * nx + va.Vy * ny, pb = -(vb.Vx * nx + vb.Vy * ny);
            if (pa + pb > closing) { closing = pa + pb; pushA = pa; pushB = pb; }
        }
        if (closing < DuelTuning.MinImpactMs) return;
        a.HitAt[b.Src] = now;
        a.BackOffUntil = now + DuelTuning.BotBackOffMs;
        b.BackOffUntil = now + DuelTuning.BotBackOffMs;
        // Subisce danno chi viene colpito, in base alla spinta dell'altro.
        b.Health -= DuelMath.ImpactDamage(Math.Min(pushA, closing));
        a.Health -= DuelMath.ImpactDamage(Math.Min(pushB, closing));
    }

    // ------------------------------------------------------------------ esiti
    private void EndRound(DuelSeat? winner, string why, long now)
    {
        if (winner == null) { Finish(null, why, now); return; }
        winner.Score++;
        if (winner.Score >= WinsNeeded) { Finish(winner, why, now); return; }
        foreach (DuelSeat s in Seats) s.Result = ReferenceEquals(s, winner) ? L.T("Manche vinta. {0}", why) : L.T("Manche persa. {0}", why);
        Phase = DuelPhase.RoundEnd;
        PhaseUntil = now + DuelTuning.RoundEndMs;
    }

    private void Finish(DuelSeat? winner, string why, long now)
    {
        foreach (DuelSeat s in Seats)
            s.Result = winner == null ? why : ReferenceEquals(s, winner) ? L.T("Hai vinto! {0}", why) : L.T("Ha vinto {0}. {1}", winner.Name, why);
        Phase = DuelPhase.End;
        PhaseUntil = now + DuelTuning.MatchEndMs;
    }

    /// <summary>Ritiro, disconnessione o cambio di modalita'.</summary>
    public void Remove(int src, long now)
    {
        DuelSeat? s = Seat(src);
        if (s == null) return;
        Seats.Remove(s);
        if (!AnyHuman(aliveOnly: false)) { Phase = DuelPhase.Closed; return; }
        if (Phase is DuelPhase.End or DuelPhase.Closed) return;
        if (Seats.Count == 1) Finish(Seats[0], L.T("{0} ha lasciato la sfida", s.Name), now);
    }

    // ------------------------------------------------------------------ bot
    private DuelBotView[]? BotViews(long now)
    {
        List<DuelBotView>? list = null;
        foreach (DuelSeat b in Seats)
        {
            if (!b.IsBot) continue;
            string task = "stop";
            double[]? to = null;
            int against = 0;
            double speed = 0.0;
            bool stunned = now < b.StunnedUntil;
            if (Phase == DuelPhase.Running && b.Alive && !stunned)
            {
                if (Format == DuelNames.FormatRound && b.NextCp < _course.RoundPath.Length)
                {
                    DuelPose cp = _course.RoundPath[b.NextCp];
                    (task, to, speed) = ("drive", new[] { cp.X, cp.Y, cp.Z }, DuelTuning.BotRaceSpeed[_botLevel - 1]);
                }
                else if (IsRing && b.LineAt >= 0)
                {
                    // Un punto della linea piu' avanti, tanto piu' lontano quanto piu' va forte. Dopo l'arrivo prosegue piano: non si ferma in mezzo alla pista.
                    double v = Math.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy);
                    DuelPose p = Ring.At(b.LineAt + 2 + (int)(v * 0.9 / DuelRing.Spacing));
                    bool stuck = b.Arrived == 0 && now - b.MovedAt > DuelTuning.BotStuckMs;
                    if (stuck) { b.MovedAt = now; p = Ring.At(b.LineAt + 1); }
                    double pace = 1.0 - 0.03 * (-b.Src % 10); // non tutti uguali: il gruppo si allunga
                    (task, to, speed) = (stuck ? "reset" : "drive", stuck ? new[] { p.X, p.Y, p.Z, p.Heading } : new[] { p.X, p.Y, p.Z }, Ring.SpeedAt(b.LineAt + 1, _botLevel) * pace * (b.Arrived != 0 ? 0.6 : 1.0));
                }
                else if (Format == DuelNames.FormatChase && Other(b) is { } rival)
                {
                    (task, against, speed) = (ReferenceEquals(b, Fugitive) ? "flee" : "chase", rival.Src, DuelTuning.BotChaseSpeed[_botLevel - 1]);
                }
                else if (Format == DuelNames.FormatArena)
                {
                    speed = DuelTuning.BotRamSpeed[_botLevel - 1];
                    DuelPose c = _course.ArenaCenter;
                    double radius = DuelMath.ArenaRadiusAt(now - RoundAt);
                    DuelSeat? prey = Nearest(b);
                    if (b.Distance > radius - 8.0) (task, to) = ("drive", new[] { c.X, c.Y, c.Z });
                    else if (prey != null && now < b.BackOffUntil)
                    {
                        // Rincorsa: verso il lato opposto al bersaglio, sempre dentro il cerchio.
                        double d = Math.Max(1.0, DuelMath.Distance(prey.X, prey.Y, b.X, b.Y)), r = Math.Min(28.0, radius * 0.6);
                        (task, to) = ("drive", new[] { c.X + (b.X - prey.X) / d * r, c.Y + (b.Y - prey.Y) / d * r, c.Z });
                    }
                    else if (prey != null) (task, against) = ("ram", prey.Src);
                }
            }
            (list ??= new List<DuelBotView>()).Add(new DuelBotView(b.Src, b.PedNetId, b.NetId, task, to, against, speed, stunned, b.Alive));
        }
        return list?.ToArray();
    }

    private DuelSeat? Nearest(DuelSeat s)
    {
        DuelSeat? near = null;
        double bestD = double.MaxValue;
        foreach (DuelSeat o in Seats)
        {
            if (ReferenceEquals(o, s) || !o.Alive) continue;
            double d = DuelMath.Distance(o.X, o.Y, s.X, s.Y);
            if (d < bestD) { bestD = d; near = o; }
        }
        return near;
    }

    public DuelMatchView ViewFor(DuelSeat s, long now)
    {
        DuelSeat? enemy = Other(s);
        if (Format == DuelNames.FormatArena)
            enemy = Nearest(s); // nell'arena l'avversario mostrato e' il piu' vicino ancora in gioco
        DuelRaceView? race = null;
        if (IsRing)
        {
            // L'avversario mostrato e' quello da prendere; per chi e' in testa, quello che insegue.
            List<DuelSeat> order = RaceOrder();
            int at = order.IndexOf(s);
            enemy = order.Count < 2 ? null : order[at == 0 ? 1 : at - 1];
            race = RaceView(s, at + 1, now);
        }
        double[]? target = null;
        double progress = 0.0;
        int steps = 0, alive = 0;
        string role = string.Empty;
        if (Format == DuelNames.FormatRound)
        {
            steps = _course.RoundPath.Length;
            if (s.NextCp < steps)
            {
                DuelPose cp = _course.RoundPath[s.NextCp];
                target = new[] { cp.X, cp.Y, cp.Z, DuelTuning.CheckpointRadius };
            }
        }
        else if (IsRing)
        {
            steps = Ring.Checkpoints.Length;
            DuelPose cp = Ring.Checkpoints[s.NextCp];
            if (s.Arrived == 0) target = new[] { cp.X, cp.Y, cp.Z, Ring.Radius };
        }
        else if (Format == DuelNames.FormatChase && Seats.Count == 2)
        {
            role = ReferenceEquals(s, Fugitive) ? "fugitive" : "chaser";
            progress = Math.Clamp(_catchMs / DuelTuning.CatchHoldMs, 0.0, 1.0);
        }
        else if (Format == DuelNames.FormatArena)
        {
            double r = Phase == DuelPhase.Running ? DuelMath.ArenaRadiusAt(now - RoundAt) : DuelTuning.ArenaRadius;
            target = new[] { _course.ArenaCenter.X, _course.ArenaCenter.Y, _course.ArenaCenter.Z, Math.Round(r, 1) };
        }
        foreach (DuelSeat o in Seats) if (o.Alive) alive++;
        return new DuelMatchView(
            Format, Phase.ToString().ToLowerInvariant(), Round, s.Score, enemy?.Score ?? 0, enemy?.Name ?? string.Empty, enemy?.Src ?? 0,
            (int)Math.Max(0, PhaseUntil - now), role, Math.Round(Math.Max(0.0, s.Health), 1), s.Alive, alive, Seats.Count,
            s.NextCp, steps, Math.Round(progress, 2), Math.Round(s.Distance, 0), target,
            new[] { s.Start.X, s.Start.Y, s.Start.Z, s.Start.Heading }, s.NetId, s.Result, BotViews(now), race);
    }
}
