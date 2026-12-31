namespace Nexo;

/// <summary>Nomi e misure del calcio, uguali per server e client.</summary>
internal static class SportNames
{
    public const string Mode = "sport";
    /// <summary>server -> client: json di SportView, a ogni cambio di fase o punteggio</summary>
    public const string CState = "ench_sport:client:state";
    /// <summary>server -> client: x, y, z, ferma (il pallone torna lì)</summary>
    public const string CBall = "ench_sport:client:ball";
    /// <summary>server -> client: x, y, z, direzione (schieramento)</summary>
    public const string CPlace = "ench_sport:client:place";
    /// <summary>server -> client: ms a terra dopo un contrasto</summary>
    public const string CTackled = "ench_sport:client:tackled";
    /// <summary>server -> client: chi ha segnato (id), per l'esultanza</summary>
    public const string CScored = "ench_sport:client:scored";
    /// <summary>client -> server: tipo di tocco (dribble|pass|shot|tackle|save)</summary>
    public const string STouch = "ench_sport:server:touch";
    /// <summary>client -> server: scivolata senza palla vicina</summary>
    public const string STackle = "ench_sport:server:tackle";
    /// <summary>client -> server: il client e' pronto e vuole lo stato</summary>
    public const string SHello = "ench_sport:server:hello";

    public const string BallModel = "p_ld_soc_ball_01";
    public const int Red = 0, Blue = 1;
    public const double ControlRange = 2.3, TouchRange = 5.0, TackleRange = 2.4;
}

/// <summary>Le fasi della partita, in ordine.</summary>
internal static class SportPhase
{
    public const string Training = "training", Kickoff = "kickoff", Play = "play", SetPiece = "setpiece", Goal = "goal", End = "end";
}

/// <summary>Quello che il client deve sapere. Team = la squadra che riceve lo stato; Turn = chi puo' toccare (-1 tutti).</summary>
public sealed class SportView
{
    public string Phase { get; set; } = SportPhase.Training;
    public int Net { get; set; }
    public int Team { get; set; }
    public int Turn { get; set; } = -1;
    public int Size { get; set; } = 1;
    public int Red { get; set; }
    public int Blue { get; set; }
    /// <summary>secondi rimasti alla fine, -1 = senza tempo</summary>
    public int Seconds { get; set; } = -1;
    /// <summary>secondi al fischio, 0 = si gioca</summary>
    public int Wait { get; set; }
    public string Note { get; set; } = "";
    /// <summary>giocatori in maglia blu (id); gli altri in modalita' sono rossi</summary>
    public int[] Blues { get; set; } = new int[0];
    public int[] Reds { get; set; } = new int[0];
    public int Shots { get; set; }
    public int Points { get; set; }
    public int Record { get; set; }
}
