namespace Nexo;

/// <summary>
/// Luoghi delle sfide. Predefiniti: pista di Sandy Shores (duello e inseguimento) e piazzale dell'aeroporto (arena).
/// Si cambiano in data/percorsi.txt.
/// </summary>
public sealed class DuelCourse
{
    private const int MaxCheckpoints = 24;

    public DuelPose RoundStart { get; private set; } = new(1735.0, 3270.5, 41.1, 105.0);
    public DuelPose[] RoundPath { get; private set; } =
    {
        new(1409.0, 3183.0, 40.5, 105.0), // meta' pista
        new(1110.0, 3103.0, 40.4, 105.0), // giro di boa in fondo
        new(1409.0, 3183.0, 40.5, 285.0),
        new(1735.0, 3270.5, 41.1, 285.0), // arrivo dove si e' partiti
    };
    public DuelPose ChaseStart { get; private set; } = new(1735.0, 3270.5, 41.1, 105.0);
    public DuelPose ArenaCenter { get; private set; } = new(-1336.0, -3044.0, 13.94, 330.0);

    /// <summary>Righe "tipo|x,y,z,direzione": partenza e almeno due tappa = percorso del duello; inseguimento; arena.</summary>
    public static DuelCourse FromLines(IEnumerable<string[]> lines)
    {
        var course = new DuelCourse();
        DuelPose? start = null;
        var path = new List<DuelPose>();
        foreach (string[] l in lines)
        {
            if (l.Length < 2 || !Spot(l[1], out DuelPose at)) continue;
            if (l[0] == "partenza") start = at;
            else if (l[0] == "tappa" && path.Count < MaxCheckpoints) path.Add(at);
            else if (l[0] == "inseguimento") course.ChaseStart = at;
            else if (l[0] == "arena") course.ArenaCenter = at;
        }
        if (start == null || path.Count < 2) return course;
        course.RoundStart = start.Value;
        course.RoundPath = path.ToArray();
        return course;
    }

    private static bool Spot(string text, out DuelPose at)
    {
        at = default;
        string[] p = text.Split(',');
        var v = new double[4];
        if (p.Length != 4) return false;
        for (int i = 0; i < 4; i++)
            if (!double.TryParse(p[i].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v[i])) return false;
        at = new DuelPose(v[0], v[1], v[2], v[3]);
        return true;
    }
}

/// <summary>Geometria pura, senza native.</summary>
public static class DuelMath
{
    /// <summary>Sposta una posizione di "ahead" metri in avanti e "right" metri a destra.</summary>
    public static DuelPose Offset(DuelPose p, double ahead, double right)
    {
        double r = p.Heading * Math.PI / 180.0;
        double fx = -Math.Sin(r), fy = Math.Cos(r);
        return p with { X = p.X + fx * ahead + fy * right, Y = p.Y + fy * ahead - fx * right };
    }

    public static double Distance(double x1, double y1, double x2, double y2)
        => Math.Sqrt((x1 - x2) * (x1 - x2) + (y1 - y2) * (y1 - y2));

    /// <summary>Partenza dell'arena: in cerchio, tutti rivolti al centro.</summary>
    public static DuelPose ArenaStart(DuelPose center, int index, int count)
    {
        double a = 2.0 * Math.PI * index / Math.Max(1, count);
        double dx = Math.Cos(a), dy = Math.Sin(a);
        double heading = Math.Atan2(dx, -dy) * 180.0 / Math.PI; // avanti = (-dx, -dy)
        return new DuelPose(center.X + dx * DuelTuning.ArenaStartRing, center.Y + dy * DuelTuning.ArenaStartRing, center.Z, (heading + 360.0) % 360.0);
    }

    public static double ArenaRadiusAt(long elapsedMs)
    {
        double t = Math.Clamp((elapsedMs - DuelTuning.ArenaShrinkAfterMs) / (double)DuelTuning.ArenaShrinkMs, 0.0, 1.0);
        return DuelTuning.ArenaRadius + (DuelTuning.ArenaMinRadius - DuelTuning.ArenaRadius) * t;
    }

    /// <summary>Le due auto si toccano? Rettangoli orientati (assi separatori) con un piccolo margine.</summary>
    public static bool CarsTouch(double ax, double ay, double ah, double bx, double by, double bh)
    {
        double hl = DuelTuning.CarHalfLength + DuelTuning.ContactMargin / 2, hw = DuelTuning.CarHalfWidth + DuelTuning.ContactMargin / 2;
        double ra = ah * Math.PI / 180.0, rb = bh * Math.PI / 180.0;
        double afx = -Math.Sin(ra), afy = Math.Cos(ra), bfx = -Math.Sin(rb), bfy = Math.Cos(rb);
        double dx = bx - ax, dy = by - ay;
        return Overlap(afx, afy, dx, dy, afx, afy, bfx, bfy, hl, hw) && Overlap(afy, -afx, dx, dy, afx, afy, bfx, bfy, hl, hw)
            && Overlap(bfx, bfy, dx, dy, afx, afy, bfx, bfy, hl, hw) && Overlap(bfy, -bfx, dx, dy, afx, afy, bfx, bfy, hl, hw);
    }

    private static bool Overlap(double x, double y, double dx, double dy, double afx, double afy, double bfx, double bfy, double hl, double hw)
    {
        double reachA = hl * Math.Abs(x * afx + y * afy) + hw * Math.Abs(x * afy - y * afx);
        double reachB = hl * Math.Abs(x * bfx + y * bfy) + hw * Math.Abs(x * bfy - y * bfx);
        return Math.Abs(dx * x + dy * y) <= reachA + reachB;
    }

    public static double ImpactDamage(double speedMs)
        => speedMs <= DuelTuning.MinImpactMs ? 0.0 : Math.Min(DuelTuning.MaxImpactDamage, (speedMs - DuelTuning.MinImpactMs) * DuelTuning.DamagePerMs + 4.0);
}
