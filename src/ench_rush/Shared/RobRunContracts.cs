using System.Text.Json;

namespace Nexo;

/// <summary>Nomi di Rush District.</summary>
public static class RobRunNames
{
    public const string Mode = "rush";
    /// <summary>Client -> server: (azione, id). hello | rob | vault | bag. Mai cifre: decide il server.</summary>
    public const string ActEvent = "ench_rush:server:act";
    /// <summary>Server -> client: WorldView e RunnerView in JSON.</summary>
    public const string WorldEvent = "ench_rush:client:world";
    public const string RunnerEvent = "ench_rush:client:runner";
    /// <summary>Tolleranza del server sulle distanze: la posizione che vede e' un po' in ritardo.</summary>
    public const double Slack = 2.0;
    public const double BagDistance = 2.0;
}

public sealed class RobberySpot
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    public double Radius { get; set; } = 2.5;
    public int Seconds { get; set; } = 10;
    public int Min { get; set; }
    public int Max { get; set; }
    public int Cooldown { get; set; } = 180;
    public int Stars { get; set; }
}

public sealed class Refuge
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    public double Radius { get; set; } = 4;
}

public sealed class CarSlot
{
    public string Model { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    public double Heading { get; set; }
}

public sealed class RobRunConfig
{
    public List<RobberySpot> Robberies { get; set; } = new();
    public List<Refuge> Refuges { get; set; } = new();
    public List<CarSlot> Cars { get; set; } = new();

    /// <summary>Toglie le voci sbagliate e tiene le cifre entro limiti sensati. Restituisce i problemi trovati.</summary>
    public List<string> Clean()
    {
        var problems = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        Robberies.RemoveAll(s =>
        {
            bool bad = s == null || string.IsNullOrWhiteSpace(s.Id) || !seen.Add(s.Id) || s.Max <= 0 || s.Min > s.Max;
            if (bad) problems.Add(L.T("rapina scartata: {0}", s?.Id ?? "?"));
            return bad;
        });
        foreach (RobberySpot s in Robberies)
        {
            s.Radius = Math.Clamp(s.Radius, 1, 15);
            s.Seconds = Math.Clamp(s.Seconds, 3, 300);
            s.Max = Math.Clamp(s.Max, 1, 100000);
            s.Min = Math.Clamp(s.Min, 0, s.Max);
            s.Cooldown = Math.Clamp(s.Cooldown, 10, 7200);
            s.Stars = Math.Clamp(s.Stars, 0, 5);
        }
        seen.Clear();
        Refuges.RemoveAll(r =>
        {
            bool bad = r == null || string.IsNullOrWhiteSpace(r.Id) || !seen.Add(r.Id);
            if (bad) problems.Add(L.T("rifugio scartato: {0}", r?.Id ?? "?"));
            return bad;
        });
        foreach (Refuge r in Refuges) r.Radius = Math.Clamp(r.Radius, 1, 25);
        Cars.RemoveAll(c => c == null || string.IsNullOrWhiteSpace(c.Model));
        return problems;
    }
}

public sealed class SpotView
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    public double Radius { get; set; }
    public bool Ready { get; set; }
}

public sealed class BagView
{
    public string Id { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    public int Amount { get; set; }
}

public sealed class WorldView
{
    public List<SpotView> Spots { get; set; } = new();
    public List<Refuge> Refuges { get; set; } = new();
    public List<BagView> Bags { get; set; } = new();
}

/// <summary>Vault -1 = cassaforte non ancora letta. Seconds 0 = nessuna rapina in corso.</summary>
public sealed class RunnerView
{
    public int Dirty { get; set; }
    public long Vault { get; set; } = -1;
    public long HourLeft { get; set; }
    public string Spot { get; set; } = "";
    public int Seconds { get; set; }
    public int Stars { get; set; }
}

public static class RobRunJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);

    public static T? Read<T>(string? json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<T>(json, Options); }
        catch (JsonException) { return null; }
    }
}
