using System.Text.Json;

namespace Nexo;

/// <summary>Eventi e formati dei duelli in macchina di IPower.</summary>
public static class DuelNames
{
    public const string FormatRound = "round";  // 1 contro 1, prima al traguardo, vince chi arriva a 2
    public const string FormatChase = "chase";  // 1 contro 1, fuga e inseguimento a ruoli invertiti
    public const string FormatArena = "arena";  // 2-8 giocatori, vince l'ultima auto intera
    public const string FormatRing = "ring";    // 2-8 giocatori, gara a giri sulla RB Ring

    /// <summary>Client -> server: (string action) "join:round|chase|arena|ring", "bot:round|chase|arena|ring:1|2|3" (livello), "leave", "car", "sync".</summary>
    public const string ServerAction = "ench_ipower:server:duelAction";
    /// <summary>Server -> client: (string json) <see cref="DuelView"/>.</summary>
    public const string ClientView = "ench_ipower:client:duelView";
    /// <summary>Evento LOCALE del client: azione scelta nel menu F6 (stesse stringhe di ServerAction).</summary>
    public const string LocalAction = "ench_nui:client:mod:ipower";

    public static bool IsFormat(string? f) => f is FormatRound or FormatChase or FormatArena or FormatRing;
    /// <summary>Formati da 2 a 8: si aspetta un po' che arrivino altri, poi si parte.</summary>
    public static bool IsGroup(string f) => f is FormatArena or FormatRing;
}

public static class DuelTuning
{
    public const int BucketBase = 90000; // 90001..90200, usati solo da qui
    public const int MaxMatches = 200;
    public const int TickMs = 50;
    public const int ViewEveryMs = 250;

    public const int SetupTimeoutMs = 20000;
    public const int CountdownMs = 3500;
    public const int RoundEndMs = 3500; // sotto i 4 s del respawn di riserva di ench_core
    public const int MatchEndMs = 5000;
    public const int OutOfCarMs = 4000;

    // Duello a round
    public const int RoundWins = 2;
    public const int RoundLimitMs = 120000;
    public const double CheckpointRadius = 16.0;
    public const double MaxPlausibleSpeedMs = 110.0; // ~400 km/h: checkpoint piu' veloci di cosi' non contano

    // Inseguimento
    public const int ChaseLimitMs = 90000;
    public const double ChaseGap = 45.0;
    public const double CatchDistance = 12.0;
    public const int CatchHoldMs = 3000;
    public const double EscapeDistance = 260.0;
    public const int EscapeHoldMs = 5000;
    public const int ChaseMaxLegs = 4; // due coppie di manche, poi pareggio

    // Arena di demolizione
    public const int ArenaMin = 2;
    public const int ArenaMax = 8;
    public const int ArenaWaitMs = 20000;
    public const int ArenaLimitMs = 180000;
    public const double ArenaRadius = 70.0;
    public const double ArenaMinRadius = 22.0;
    public const int ArenaShrinkAfterMs = 40000;
    public const int ArenaShrinkMs = 70000;
    public const double ArenaStartRing = 38.0;
    public const double ArenaOutsideDamagePerSec = 9.0;
    public const double CarHalfLength = 2.45;
    public const double CarHalfWidth = 1.05;
    public const double ContactMargin = 0.30;
    public const double MinImpactMs = 4.0;
    public const double DamagePerMs = 1.5;
    public const double MaxImpactDamage = 45.0;
    public const int ImpactCooldownMs = 700;
    public const int ImpactMemoryMs = 400;

    // Gara a RB Ring
    public const int RingSetupMs = 40000;     // la pista e' lontana: serve tempo per caricarla
    public const int RingCountdownMs = 6000;
    public const int RingLimitMs = 900000;
    public const int RingLastMs = 90000;      // dopo il primo arrivato gli altri hanno ancora questo tempo
    public const int RingBots = 3;
    public const int BotStuckMs = 6000;

    // Energia ed EMP dentro una sfida
    public const double StartEnergy = 30.0;
    public const double EnergyGain = 2.5;
    public const int EmpCooldownMs = 6000;

    /// <summary>Nexo N2 della risorsa nexo_auto_m2, 6 marce; con la risorsa spenta si usa l'auto di GTA.</summary>
    public const string M2Car = "vbmwg87", M2Resource = "nexo_auto_m2";
    public const string DuelCar = "jester2";
    public const string ArenaCar = "dominator2";
    public const int FreeCarCooldownMs = 8000;

    // Bot (livello 1..3: facile, normale, difficile)
    public const string BotPed = "a_m_y_business_01";
    public const int BotStunMs = 3000;
    public const int BotBackOffMs = 2500; // demolizione: dopo un urto prende la rincorsa
    public static readonly double[] BotRaceSpeed = { 30.0, 42.0, 55.0 };
    public static readonly double[] BotChaseSpeed = { 34.0, 46.0, 58.0 };
    public static readonly double[] BotRamSpeed = { 16.0, 22.0, 28.0 };
    public static readonly string[] BotNames = { "Bot Volt", "Bot Nitro", "Bot Ferro" };
}

/// <summary>Posizione e direzione (gradi GTA: 0 = nord, avanti = (-sin, cos)).</summary>
public readonly record struct DuelPose(double X, double Y, double Z, double Heading);

/// <summary>Situazione delle code: Joined = formato in cui sono in coda, vuoto se nessuno.</summary>
public sealed record DuelQueueView(string Joined, int Round, int Chase, int Arena, int Ring, int StartsInMs, int RingInMs);

/// <summary>Stato della sfida visto da un giocatore. Target = [x, y, z, raggio] del prossimo traguardo o dell'arena.</summary>
public sealed record DuelMatchView(
    string Format, string Phase, int Round, int MyScore, int EnemyScore, string Enemy, int EnemySrc, int TimeMs,
    string Role, double Health, bool Alive, int AliveCount, int Total, int Step, int Steps, double Progress, double Distance,
    double[]? Target, double[] Start, int NetId, string Result, DuelBotView[]? Bots, DuelRaceView? Race);

/// <summary>
/// Solo nella gara a RB Ring. From e After = [x, y] dei checkpoint prima e dopo quello da prendere (After con la quota); Back = [x, y, z, direzione] dove rimettere l'auto.
/// Place = posizione, Done = arrivato.
/// </summary>
public sealed record DuelRaceView(int Place, int Lap, int Laps, int TimeMs, int BestMs, bool Done, bool Finish, bool FinishAfter, double[]? From, double[]? After, double[] Back);

/// <summary>
/// Ordine per un bot. Guida il client del giocatore (l'IA di GTA gira li'), il server decide cosa deve fare e legge posizione ed esito.
/// Task: "stop", "drive" (verso To), "ram" | "flee" | "chase" (rispetto a Against = src del bersaglio, negativo se e' un bot).
/// </summary>
public sealed record DuelBotView(int Src, int Ped, int Car, string Task, double[]? To, int Against, double Speed, bool Stunned, bool Alive);

/// <summary>Match = null: nessuna sfida. Return = [x, y, z, heading] dove riportare il giocatore a fine sfida.</summary>
public sealed record DuelView(DuelQueueView? Queue, DuelMatchView? Match, double[]? Return, int ReturnNetId);

public static class DuelJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    public static string Serialize(DuelView view) => JsonSerializer.Serialize(view, Options);

    public static DuelView? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<DuelView>(json, Options); }
        catch (JsonException) { return null; }
    }
}
