namespace Nexo;

public static class AimExercises
{
    public const string Grid = "grid";
    public const string Flick = "flick";
    public const string Track = "track";
    public static readonly string[] All = { Grid, Flick, Track };
    public const int Levels = 3;

    public static bool IsValid(string? exercise, int level) => Array.IndexOf(All, exercise) >= 0 && level is >= 1 and <= Levels;

    /// <summary>"start:grid:2" -> (grid, 2). Qualunque altro testo viene rifiutato.</summary>
    public static bool TryParseStart(string? action, out string exercise, out int level)
    {
        exercise = string.Empty;
        level = 0;
        string[] parts = (action ?? string.Empty).Split(':');
        if (parts.Length != 3 || parts[0] != "start" || !int.TryParse(parts[2], out level) || !IsValid(parts[1], level)) return false;
        exercise = parts[1];
        return true;
    }
}

/// <summary>Raggio della visuale nelle coordinate della postazione: X destra, Y alto (0 = centro bersagli), Z avanti. D e' la direzione.</summary>
public readonly record struct AimRay(double X, double Y, double Z, double Dx, double Dy, double Dz);

public sealed class AimTarget
{
    public double X, Y, Radius;
    public long BornAt;
    public int Cell = -1;
}

/// <summary>
/// Regole e punteggio di un esercizio da 60 secondi, senza native: si prova anche fuori dal gioco.
/// Griglia: tre bersagli sempre presenti. Riflessi: uno alla volta, sparisce se non lo colpisci. Inseguimento: tieni la mira sul bersaglio.
/// </summary>
public sealed class AimSession
{
    public const int DurationMs = 60000;
    /// <summary>Distanza dei bersagli dal giocatore, in metri.</summary>
    public const double Distance = 14.0;
    public const double HalfWidth = 4.6;
    public const double HalfHeight = 1.85;
    public const int HitPoints = 100;
    public const int MissPenalty = 25;

    private const int GridColumns = 5;
    private const int GridRows = 3;
    private const int GridTargets = 3;
    private const double GridStepX = 1.8;
    private const double GridStepY = 1.25;
    private const double FlickMinJump = 2.5;
    private const double TrackAccel = 14.0;

    private readonly Random _random;
    private readonly long _startedAt;
    private readonly double _radius;
    private long _lastUpdate;
    private long _nextFlickAt;
    private long _lastHitAt;
    private double _hitMsTotal;
    private double _onTargetMs;
    private double _elapsedMs;
    private int _points;
    private double _flickX, _flickY;
    private double _vx, _vy, _goalX, _goalY;

    public AimSession(string exercise, int level, long now, int seed)
    {
        if (!AimExercises.IsValid(exercise, level)) throw new ArgumentException("esercizio non valido");
        Exercise = exercise;
        Level = level;
        _random = new Random(seed);
        _startedAt = _lastUpdate = _lastHitAt = now;
        _radius = exercise switch
        {
            AimExercises.Grid => Pick(0.55, 0.40, 0.28),
            AimExercises.Flick => Pick(0.50, 0.36, 0.26),
            _ => Pick(0.60, 0.45, 0.32),
        };
        if (exercise == AimExercises.Grid)
            for (int i = 0; i < GridTargets; i++) Targets.Add(NewGridTarget(-1, now));
        else if (exercise == AimExercises.Flick) _nextFlickAt = now + 500;
        else
        {
            Targets.Add(new AimTarget { Radius = _radius, BornAt = now });
            NewGoal();
        }
    }

    public string Exercise { get; }
    public int Level { get; }
    public List<AimTarget> Targets { get; } = new();
    public int Hits { get; private set; }
    public int Shots { get; private set; }
    /// <summary>Riflessi: bersagli spariti senza essere colpiti.</summary>
    public int Lost { get; private set; }
    public bool OnTarget { get; private set; }
    public bool UsesShots => Exercise != AimExercises.Track;
    public int LifeMs => (int)Pick(1600, 1200, 900);

    public int Score => UsesShots ? _points : (int)(_onTargetMs / 10.0);
    public int Accuracy => UsesShots
        ? (Shots == 0 ? 0 : (int)Math.Round(100.0 * Hits / Shots))
        : (_elapsedMs <= 0 ? 0 : (int)Math.Round(100.0 * _onTargetMs / _elapsedMs));
    /// <summary>Griglia: tempo medio tra un centro e l'altro. Riflessi: tempo medio di reazione.</summary>
    public int AverageMs => Hits == 0 ? 0 : (int)Math.Round(_hitMsTotal / Hits);

    public int RemainingMs(long now) => (int)Math.Clamp(_startedAt + DurationMs - now, 0, DurationMs);
    public bool Finished(long now) => now >= _startedAt + DurationMs;

    /// <summary>Un passo di gioco: chiamare ogni frame con la visuale corrente.</summary>
    public void Update(long now, AimRay ray)
    {
        // Dopo un blocco del gioco il tempo perso non conta ne' a favore ne' contro.
        double dt = Math.Clamp((now - _lastUpdate) / 1000.0, 0.0, 0.1);
        _lastUpdate = now;
        if (Exercise == AimExercises.Track)
        {
            MoveTarget(dt);
            OnTarget = Distance2Ok(ray, Targets[0]);
            _elapsedMs += dt * 1000.0;
            if (OnTarget) _onTargetMs += dt * 1000.0;
            return;
        }
        if (Exercise != AimExercises.Flick) return;
        if (Targets.Count > 0 && now - Targets[0].BornAt >= LifeMs)
        {
            Lost++;
            Targets.Clear();
            ScheduleFlick(now);
        }
        if (Targets.Count == 0 && now >= _nextFlickAt) Targets.Add(NewFlickTarget(now));
    }

    /// <summary>
    /// Un colpo sparato. "before" e' la visuale del frame precedente, quella che il giocatore vedeva premendo il grilletto:
    /// il rinculo sposta gia' la visuale nel frame in cui il colpo viene rilevato.
    /// </summary>
    public bool Shoot(long now, AimRay before, AimRay current)
    {
        if (!UsesShots) return false;
        Shots++;
        int hit = Nearest(before);
        if (hit < 0) hit = Nearest(current);
        if (hit < 0)
        {
            _points = Math.Max(0, _points - MissPenalty);
            return false;
        }
        AimTarget target = Targets[hit];
        Hits++;
        if (Exercise == AimExercises.Grid)
        {
            _points += HitPoints;
            _hitMsTotal += now - _lastHitAt;
            _lastHitAt = now;
            // Prima si sceglie la cella nuova, cosi' il bersaglio non riappare dove era.
            Targets[hit] = NewGridTarget(target.Cell, now);
            return true;
        }
        double reaction = Math.Clamp(now - target.BornAt, 0, LifeMs);
        _hitMsTotal += reaction;
        _points += HitPoints + (int)Math.Round(HitPoints * (1.0 - reaction / LifeMs));
        Targets.Clear();
        ScheduleFlick(now);
        return true;
    }

    private double Pick(double easy, double normal, double hard) => Level switch { 1 => easy, 2 => normal, _ => hard };
    private double Range(double min, double max) => min + _random.NextDouble() * (max - min);

    private int Nearest(AimRay ray)
    {
        int best = -1;
        double bestGap = double.MaxValue;
        for (int i = 0; i < Targets.Count; i++)
        {
            double gap = Gap2(ray, Targets[i]);
            if (gap > Targets[i].Radius * Targets[i].Radius || gap >= bestGap) continue;
            best = i;
            bestGap = gap;
        }
        return best;
    }

    private static bool Distance2Ok(AimRay ray, AimTarget t) => Gap2(ray, t) <= t.Radius * t.Radius;

    /// <summary>Distanza al quadrato tra il centro del bersaglio e il raggio; infinita se il bersaglio e' alle spalle.</summary>
    private static double Gap2(AimRay r, AimTarget t)
    {
        double lx = t.X - r.X, ly = t.Y - r.Y, lz = Distance - r.Z;
        double len2 = r.Dx * r.Dx + r.Dy * r.Dy + r.Dz * r.Dz;
        if (len2 <= 0) return double.MaxValue;
        double along = (lx * r.Dx + ly * r.Dy + lz * r.Dz) / len2;
        if (along <= 0) return double.MaxValue;
        double x = lx - r.Dx * along, y = ly - r.Dy * along, z = lz - r.Dz * along;
        return x * x + y * y + z * z;
    }

    private AimTarget NewGridTarget(int previousCell, long now)
    {
        var free = new List<int>();
        for (int cell = 0; cell < GridColumns * GridRows; cell++)
        {
            bool used = cell == previousCell;
            foreach (AimTarget t in Targets) used |= t.Cell == cell;
            if (!used) free.Add(cell);
        }
        int chosen = free[_random.Next(free.Count)];
        return new AimTarget
        {
            Cell = chosen,
            X = (chosen % GridColumns - (GridColumns - 1) / 2.0) * GridStepX,
            Y = (chosen / GridColumns - (GridRows - 1) / 2.0) * GridStepY,
            Radius = _radius,
            BornAt = now,
        };
    }

    private void ScheduleFlick(long now) => _nextFlickAt = now + _random.Next(250, 800);

    private AimTarget NewFlickTarget(long now)
    {
        double x, y;
        do
        {
            x = Range(-HalfWidth + _radius, HalfWidth - _radius);
            y = Range(-HalfHeight + _radius, HalfHeight - _radius);
        }
        while (Math.Sqrt((x - _flickX) * (x - _flickX) + (y - _flickY) * (y - _flickY)) < FlickMinJump);
        _flickX = x;
        _flickY = y;
        return new AimTarget { X = x, Y = y, Radius = _radius, BornAt = now };
    }

    private void NewGoal()
    {
        _goalX = Range(-HalfWidth + _radius, HalfWidth - _radius);
        _goalY = Range(-HalfHeight + _radius, HalfHeight - _radius);
    }

    private void MoveTarget(double dt)
    {
        AimTarget t = Targets[0];
        double gx = _goalX - t.X, gy = _goalY - t.Y;
        double far = Math.Sqrt(gx * gx + gy * gy);
        if (far < 0.6)
        {
            NewGoal();
            gx = _goalX - t.X;
            gy = _goalY - t.Y;
            far = Math.Max(0.001, Math.Sqrt(gx * gx + gy * gy));
        }
        double speed = Pick(2.4, 3.6, 5.0);
        double ax = gx / far * speed - _vx, ay = gy / far * speed - _vy;
        double change = Math.Sqrt(ax * ax + ay * ay);
        double limit = TrackAccel * dt;
        double k = change > limit ? limit / change : 1.0;
        _vx += ax * k;
        _vy += ay * k;
        t.X = Math.Clamp(t.X + _vx * dt, -HalfWidth + _radius, HalfWidth - _radius);
        t.Y = Math.Clamp(t.Y + _vy * dt, -HalfHeight + _radius, HalfHeight - _radius);
    }
}
