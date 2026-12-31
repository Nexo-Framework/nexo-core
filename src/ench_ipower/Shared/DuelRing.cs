namespace Nexo;

/// <summary>Circuito della gara (data/rbring.txt): checkpoint, linea della pista, griglia e velocita' dei bot. Senza native.</summary>
public sealed class DuelRing
{
    /// <summary>Metri tra due punti della linea.</summary>
    public const double Spacing = 10.0;
    private const int MinLine = 20, MaxPoints = 1000;
    // Livello 1..3: tenuta in curva, frenata (m/s2) e velocita' massima (m/s) che il bot si concede.
    private static readonly double[] Side = { 6.0, 8.5, 11.0 }, Brake = { 4.0, 5.5, 7.0 }, Top = { 40.0, 50.0, 60.0 };

    public int Laps { get; private set; } = 2;
    public double Radius { get; private set; } = 18.0;
    /// <summary>L'ultimo e' il traguardo.</summary>
    public DuelPose[] Checkpoints { get; private set; } = Array.Empty<DuelPose>();
    /// <summary>Centro della pista dal traguardo in poi, nel verso della gara; Heading = direzione di marcia.</summary>
    public DuelPose[] Line { get; private set; } = Array.Empty<DuelPose>();
    private readonly double[][] _speeds = new double[3][];

    /// <summary>null = file mancante o non usabile: la gara non si propone.</summary>
    public static DuelRing? FromLines(IEnumerable<string[]> lines)
    {
        var ring = new DuelRing();
        var cps = new List<DuelPose>();
        var line = new List<DuelPose>();
        foreach (string[] l in lines)
        {
            if (l.Length < 2) continue;
            var v = new double[4];
            string[] p = l[1].Split(',');
            bool ok = p.Length <= 4;
            for (int i = 0; i < p.Length && ok; i++) ok = double.TryParse(p[i].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v[i]);
            if (!ok) continue;
            if (l[0] == "giri") ring.Laps = Math.Clamp((int)v[0], 1, 10);
            else if (l[0] == "raggio") ring.Radius = Math.Clamp(v[0], 6.0, 40.0);
            else if (l[0] == "checkpoint" && p.Length == 4 && cps.Count < MaxPoints) cps.Add(new DuelPose(v[0], v[1], v[2], v[3]));
            else if (l[0] == "linea" && p.Length == 3 && line.Count < MaxPoints) line.Add(new DuelPose(v[0], v[1], v[2], 0));
        }
        if (cps.Count < 3 || line.Count < MinLine) return null;
        int n = line.Count;
        for (int i = 0; i < n; i++) line[i] = line[i] with { Heading = Heading(line[(i + n - 1) % n], line[(i + 1) % n]) };
        ring.Checkpoints = cps.ToArray();
        ring.Line = line.ToArray();
        for (int level = 0; level < 3; level++) ring._speeds[level] = ring.Speeds(level);
        return ring;
    }

    public static double Heading(DuelPose a, DuelPose b) => (Math.Atan2(-(b.X - a.X), b.Y - a.Y) * 180.0 / Math.PI + 360.0) % 360.0;

    private int Wrap(int i) => (i % Line.Length + Line.Length) % Line.Length;
    public DuelPose At(int index) => Line[Wrap(index)];

    /// <summary>Griglia dietro il traguardo: due file sfalsate, 9 metri tra un'auto e quella dietro nella stessa fila.</summary>
    public DuelPose Grid(int slot)
    {
        double behind = 12.0 + slot * 4.5;
        int back = (int)(behind / Spacing) + 1;
        return DuelMath.Offset(At(-back), back * Spacing - behind, slot % 2 == 0 ? -3.0 : 3.0);
    }

    /// <summary>Punto della linea piu' vicino. from = quello di prima (-1 = non si sa): si guarda li' attorno, cosi' due tratti vicini non si confondono.</summary>
    public int Nearest(double x, double y, int from)
    {
        int best = Best(x, y, from < 0 ? 0 : from - 6, from < 0 ? Line.Length : 26, out double d);
        return from >= 0 && d > 60.0 ? Best(x, y, 0, Line.Length, out _) : best;
    }

    private int Best(double x, double y, int start, int count, out double distance)
    {
        int best = 0;
        distance = double.MaxValue;
        for (int k = 0; k < count; k++)
        {
            DuelPose p = At(start + k);
            double d = DuelMath.Distance(x, y, p.X, p.Y);
            if (d < distance) { distance = d; best = Wrap(start + k); }
        }
        return best;
    }

    /// <summary>Velocita' (m/s) che un bot di questo livello (1..3) puo' tenere nel punto: conosce gia' la curva che arriva.</summary>
    public double SpeedAt(int index, int level) => _speeds[Math.Clamp(level, 1, 3) - 1][Wrap(index)];

    private double[] Speeds(int level)
    {
        int n = Line.Length;
        var v = new double[n];
        for (int i = 0; i < n; i++)
        {
            double turn = Math.Abs((At(i + 2).Heading - At(i - 2).Heading + 540.0) % 360.0 - 180.0) * Math.PI / 180.0;
            v[i] = turn < 0.01 ? Top[level] : Math.Min(Top[level], Math.Sqrt(Side[level] * 4 * Spacing / turn));
        }
        // All'indietro due volte: prima di una curva lenta si comincia a frenare in tempo, anche a cavallo del traguardo.
        for (int i = 2 * n - 1; i >= 0; i--) v[i % n] = Math.Min(v[i % n], Math.Sqrt(v[(i + 1) % n] * v[(i + 1) % n] + 2 * Brake[level] * Spacing));
        return v;
    }
}
