namespace Nexo;

/// <summary>Dov'e' uscito il pallone.</summary>
internal enum Exit { None, Goal, End, Side }

/// <summary>Un punto del campo: S lungo la porta (+ = porta blu), T di lato, Z altezza da terra.</summary>
internal struct Mark
{
    public double S, T, Z;
    public Mark(double s, double t, double z = 0) { S = s; T = t; Z = z; }
}

/// <summary>
/// Il campo del Broker Park e le sue misure (dal calcio di ENCH 2). Stesse formule per server e client, senza chiamate a FiveM.
/// I rossi difendono S negativo, i blu S positivo.
/// </summary>
internal sealed class Pitch
{
    public const double CenterX = 771.02, CenterY = -233.89, GroundZ = 66.11, GoalDepth = 2.4;
    public const double DX = 0.8970, DY = -0.4420, VX = 0.4420, VY = 0.8970;
    public const float HeadingRed = 243.72f, HeadingBlue = 63.72f;
    private const double BallRadius = 0.11;

    /// <summary>1 contro 1, fino a 3 contro 3, fino a 5 contro 5.</summary>
    private static readonly Pitch Small = new(1, 11, 6, 2.2, 2.0, 120), Medium = new(3, 22, 12, 3.0, 2.2, 180), Full = new(5, 33.85, 19.5, 3.7, 2.44, 240);

    public readonly int Size, Seconds;
    public readonly double HalfL, HalfW, GoalHalf, GoalHeight;

    private Pitch(int size, double halfL, double halfW, double goalHalf, double goalHeight, int seconds)
    {
        Size = size; HalfL = halfL; HalfW = halfW; GoalHalf = goalHalf; GoalHeight = goalHeight; Seconds = seconds;
    }

    /// <summary>Il campo giusto per la squadra piu' numerosa.</summary>
    public static Pitch For(int perTeam) => perTeam <= 1 ? Small : perTeam <= 3 ? Medium : Full;
    public static Pitch Training => Full;

    public static void World(double s, double t, out float x, out float y) { x = (float)(CenterX + s * DX + t * VX); y = (float)(CenterY + s * DY + t * VY); }
    public static Mark Local(double x, double y, double z)
    {
        double rx = x - CenterX, ry = y - CenterY;
        return new Mark(rx * DX + ry * DY, rx * VX + ry * VY, z - GroundZ);
    }

    /// <summary>
    /// Segue il pallone tra due letture: conta la linea attraversata per prima, cosi' un tiro forte non salta la porta.
    /// at = punto esatto dell'uscita.
    /// </summary>
    public Exit Crossed(Mark from, Mark to, out Mark at)
    {
        at = to;
        double l = HalfL + BallRadius, w = HalfW + BallRadius;
        double end = Cut(from.S, to.S, l), side = Cut(from.T, to.T, w);
        if (end > 1 && side > 1) return Exit.None;
        double k = Math.Min(end, side);
        at = new Mark(from.S + (to.S - from.S) * k, from.T + (to.T - from.T) * k, from.Z + (to.Z - from.Z) * k);
        if (side < end) return Exit.Side;
        return Math.Abs(at.T) < GoalHalf && at.Z < GoalHeight ? Exit.Goal : Exit.End;
    }

    /// <summary>A che punto del tratto si supera il limite: 0..1, 2 = non lo supera. Gia' fuori = 0.</summary>
    private static double Cut(double from, double to, double limit)
    {
        if (Math.Abs(to) <= limit) return 2;
        if (Math.Abs(from) >= limit && from * to > 0) return 0;
        double edge = to > 0 ? limit : -limit;
        return (edge - from) / (to - from);
    }

    /// <summary>Dove si riprende dopo un'uscita. touched = ultima squadra al tocco; team = chi riprende.</summary>
    public Mark Restart(Exit exit, Mark at, int touched, out int team, out bool corner)
    {
        corner = false;
        if (exit == Exit.Side)
        {
            team = touched == SportNames.Red ? SportNames.Blue : SportNames.Red;
            double limit = HalfL - 0.5;
            return new Mark(Math.Min(limit, Math.Max(-limit, at.S)), (at.T > 0 ? 1 : -1) * (HalfW - 0.4));
        }
        int sign = at.S > 0 ? 1 : -1, defending = sign > 0 ? SportNames.Blue : SportNames.Red;
        corner = touched == defending;
        team = corner ? 1 - defending : defending;
        return corner ? new Mark(sign * (HalfL - 0.6), (at.T > 0 ? 1 : -1) * (HalfW - 0.6)) : new Mark(sign * (HalfL - Math.Min(5.5, HalfL * 0.2)), 0);
    }

    /// <summary>L'area del portiere: 8 metri davanti alla porta, un po' piu' larga della porta.</summary>
    public bool InBox(Mark m, int team)
    {
        double depth = (team == SportNames.Red ? 1 : -1) * m.S + HalfL;
        return depth >= -1.5 && depth <= Math.Min(8, HalfL * 0.5) && Math.Abs(m.T) <= GoalHalf + 2.5;
    }

    private static readonly double[][] Formation = { new[] { -0.45, 0.0 }, new[] { -0.2, -0.38 }, new[] { -0.2, 0.38 }, new[] { -0.7, -0.2 }, new[] { -0.7, 0.2 } };

    /// <summary>Posto dell'ennesimo giocatore al calcio d'inizio.</summary>
    public Mark Line(int team, int index)
    {
        double[] f = Formation[index % Formation.Length];
        return new Mark((team == SportNames.Red ? 1 : -1) * f[0] * HalfL, f[1] * HalfW);
    }

    /// <summary>Allenamento: quanto vale un gol. Angoli e sotto la traversa valgono di piu'.</summary>
    public int GoalPoints(Mark at)
    {
        double side = Math.Abs(at.T) / GoalHalf, high = at.Z / GoalHeight;
        if (side > 0.72) return high > 0.65 ? 150 : 100;
        return high > 0.72 ? 200 : 50;
    }
}
