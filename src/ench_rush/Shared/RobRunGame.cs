namespace Nexo;

/// <summary>Un giocatore, riconosciuto dalla license. Dirty esiste solo qui: diventa denaro vero solo passando dalla cassaforte.</summary>
public sealed class Runner
{
    public int Dirty;
    public RobberySpot? Spot;
    public long EndsAt;
    public long Vault = -1;
    /// <summary>Spostamento di denaro in corso con il database: niente altri fino alla risposta.</summary>
    public bool Busy;
    public double X, Y, Z;
    public bool HasPosition;
    internal readonly List<(long At, long Amount)> Paid = new();
}

public sealed record Bag(string Id, double X, double Y, double Z, int Amount, long Until);

public enum RunnerNews { None, RobberyDone, RobberyFailed, BagDropped }

/// <summary>Regole di Rush District senza native, provabili fuori dal gioco. Tempi in secondi unix; le posizioni sono quelle viste dal server.</summary>
public sealed class RobRunGame
{
    public const int FailedCooldown = 30;
    public const int BagSeconds = 300;
    public const int MaxBags = 40;
    public const int MaxDirty = 1000000;
    /// <summary>Quanto ci si puo' allontanare durante la rapina, oltre il raggio.</summary>
    public const double Leash = 8.0;
    private const long HourSec = 3600;

    private readonly Dictionary<string, long> _readyAt = new(StringComparer.Ordinal);
    private readonly HashSet<string> _running = new(StringComparer.Ordinal);
    private readonly Func<int, int, int> _roll;
    private long _bagNumber;

    public RobRunConfig Config { get; }
    public List<Bag> Bags { get; } = new();
    public long HourMax { get; set; } = 3000;

    /// <summary>roll(min, max): estremi compresi.</summary>
    public RobRunGame(RobRunConfig config, Func<int, int, int> roll)
    {
        Config = config;
        _roll = roll;
    }

    public static double Distance(double x1, double y1, double z1, double x2, double y2, double z2)
        => Math.Sqrt((x1 - x2) * (x1 - x2) + (y1 - y2) * (y1 - y2) + (z1 - z2) * (z1 - z2));

    public bool SpotReady(string id, long now) => !_running.Contains(id) && (!_readyAt.TryGetValue(id, out long at) || now >= at);

    /// <summary>null = rapina partita; altrimenti il motivo da dire al giocatore.</summary>
    public string? Start(Runner r, string id, long now)
    {
        RobberySpot? spot = Config.Robberies.Find(s => s.Id == id);
        if (spot == null || !r.HasPosition) return L.T("Colpo non disponibile");
        if (r.Spot != null) return L.T("Stai già facendo una rapina");
        if (Distance(r.X, r.Y, r.Z, spot.X, spot.Y, spot.Z) > spot.Radius + RobRunNames.Slack) return L.T("Sei troppo lontano");
        if (_running.Contains(id)) return L.T("Qualcun altro sta già rapinando questo posto");
        if (_readyAt.TryGetValue(id, out long at) && now < at) return L.T("Cassa vuota: riprova tra {0} secondi", at - now);
        r.Spot = spot;
        r.EndsAt = now + spot.Seconds;
        _running.Add(id);
        return null;
    }

    /// <summary>Un giocatore presente in modalita', due volte al secondo. gained = bottino preso o lasciato a terra.</summary>
    public RunnerNews Step(Runner r, bool alive, double x, double y, double z, long now, out int gained)
    {
        gained = 0;
        r.X = x; r.Y = y; r.Z = z;
        r.HasPosition = alive;
        if (!alive)
        {
            bool failed = StopRobbery(r, now, FailedCooldown);
            gained = Drop(r, now);
            return gained > 0 ? RunnerNews.BagDropped : failed ? RunnerNews.RobberyFailed : RunnerNews.None;
        }
        if (r.Spot is not { } spot) return RunnerNews.None;
        if (Distance(x, y, z, spot.X, spot.Y, spot.Z) > spot.Radius + Leash)
        {
            StopRobbery(r, now, FailedCooldown);
            return RunnerNews.RobberyFailed;
        }
        if (now < r.EndsAt) return RunnerNews.None;
        StopRobbery(r, now, spot.Cooldown);
        gained = _roll(spot.Min, spot.Max);
        r.Dirty = Math.Min(MaxDirty, r.Dirty + gained);
        return RunnerNews.RobberyDone;
    }

    /// <summary>Uscito dalla modalita' o dal server: il bottino resta dov'era, cosi' scollegarsi non lo salva.</summary>
    public int Leave(Runner r, long now)
    {
        StopRobbery(r, now, FailedCooldown);
        r.HasPosition = false;
        return Drop(r, now);
    }

    private bool StopRobbery(Runner r, long now, int cooldown)
    {
        if (r.Spot is not { } spot) return false;
        r.Spot = null;
        _running.Remove(spot.Id);
        _readyAt[spot.Id] = now + cooldown;
        return true;
    }

    private int Drop(Runner r, long now)
    {
        if (r.Dirty <= 0) return 0;
        int amount = r.Dirty;
        r.Dirty = 0;
        if (Bags.Count >= MaxBags) Bags.RemoveAt(0);
        Bags.Add(new Bag("b" + Text(++_bagNumber), r.X, r.Y, r.Z, amount, now + BagSeconds));
        return amount;
    }

    /// <summary>Importo raccolto, 0 se la borsa non c'e' piu' o e' lontana.</summary>
    public int TakeBag(Runner r, string id, long now)
    {
        int index = Bags.FindIndex(b => b.Id == id && now < b.Until);
        if (index < 0 || !r.HasPosition) return 0;
        Bag bag = Bags[index];
        if (Distance(r.X, r.Y, r.Z, bag.X, bag.Y, bag.Z) > RobRunNames.BagDistance + RobRunNames.Slack) return 0;
        Bags.RemoveAt(index);
        r.Dirty = Math.Min(MaxDirty, r.Dirty + bag.Amount);
        return bag.Amount;
    }

    public bool ExpireBags(long now) => Bags.RemoveAll(b => now >= b.Until) > 0;

    public bool AtRefuge(Runner r) => r.HasPosition && Config.Refuges.Exists(f => Distance(r.X, r.Y, r.Z, f.X, f.Y, f.Z) <= f.Radius + RobRunNames.Slack);

    public long HourLeft(Runner r, long now)
    {
        r.Paid.RemoveAll(p => now - p.At >= HourSec);
        long sum = 0;
        foreach (var p in r.Paid) sum += p.Amount;
        return Math.Max(0, HourMax - sum);
    }

    public RunnerView View(Runner r, long now) => new()
    {
        Dirty = r.Dirty,
        Vault = r.Vault,
        HourLeft = HourLeft(r, now),
        Spot = r.Spot?.Name ?? "",
        Seconds = r.Spot == null ? 0 : (int)Math.Max(1, r.EndsAt - now),
        Stars = r.Spot?.Stars ?? 0,
    };

    public WorldView World(long now)
    {
        var view = new WorldView { Refuges = Config.Refuges };
        foreach (RobberySpot s in Config.Robberies)
            view.Spots.Add(new SpotView { Id = s.Id, Name = s.Name, X = s.X, Y = s.Y, Z = s.Z, Radius = s.Radius, Ready = SpotReady(s.Id, now) });
        foreach (Bag b in Bags) view.Bags.Add(new BagView { Id = b.Id, X = b.X, Y = b.Y, Z = b.Z, Amount = b.Amount });
        return view;
    }

    private static string Text(long value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
