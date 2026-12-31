using System.Text.Json;

namespace Nexo;

public static class RadioNames
{
    public const string Resource = "ench_radio";
    public const string StationsFile = "data/stazioni.json";
    /// <summary>State Bag del veicolo, scritta solo dal server: id della stazione, "" = spenta a mano, assente = mai accesa.</summary>
    public const string StateStation = "radio";
    public const string ServerTune = "ench_radio:server:tune";
    public const string PrefsKvp = "ench_radio_prefs";
    public const string Command = "radio";
    public const string KeyCommand = "ench_radio";
    /// <summary>Il client manda al massimo un cambio ogni ClientTuneMs; il server ne accetta uno ogni ServerTuneMs.</summary>
    public const int ClientTuneMs = 350;
    public const int ServerTuneMs = 200;
}

public sealed class Station
{
    public string Id { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public string Genere { get; set; } = string.Empty;
    public string Colore { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

public sealed class StationFile
{
    public List<Station> Stazioni { get; set; } = new();

    /// <summary>Solo voci complete, in https (la pagina del gioco blocca http) e senza doppioni.</summary>
    public static List<Station> Parse(string? json)
    {
        var result = new List<Station>();
        StationFile? file = RadioJson.Read<StationFile>(json);
        if (file?.Stazioni == null) return result;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Station s in file.Stazioni)
        {
            if (s == null || string.IsNullOrWhiteSpace(s.Id) || s.Id.Length > 32 || string.IsNullOrWhiteSpace(s.Nome)) continue;
            if (s.Url == null || !s.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) continue;
            if (seen.Add(s.Id)) result.Add(s);
        }
        return result;
    }
}

public sealed class RadioPrefs
{
    public int Volume { get; set; } = 55;
    public bool Resume { get; set; } = true;
    public bool Outside { get; set; } = true;
    public bool Duck { get; set; } = true;
    public bool Hiss { get; set; } = true;
    public string Last { get; set; } = string.Empty;
}

public static class RadioJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);

    /// <summary>null se il testo manca o non e' valido.</summary>
    public static T? Read<T>(string? json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<T>(json, Options); }
        catch (JsonException) { return null; }
    }
}
