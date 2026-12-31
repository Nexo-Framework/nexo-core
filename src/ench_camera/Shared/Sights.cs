using System.Globalization;

namespace Nexo;

/// <summary>Posizione dell'occhio in mira: Back lungo la canna dall'impugnatura, Side di lato, Up sopra la canna; Fov in gradi.</summary>
internal readonly record struct Sight(float Back, float Side, float Up, float Fov)
{
    public Sight Limited() => new(Math.Clamp(Back, -0.8f, 0.3f), Math.Clamp(Side, -0.2f, 0.2f), Math.Clamp(Up, -0.1f, 0.3f), Math.Clamp(Fov, 20f, 75f));

    public string ToLine()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        return string.Join(" ", new string[] { Back.ToString("0.000", c), Side.ToString("0.000", c), Up.ToString("0.000", c), Fov.ToString("0", c) });
    }

    public static bool TryParse(string text, out Sight sight)
    {
        sight = default;
        string[] p = text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (p.Length != 4) return false;
        float[] v = new float[4];
        for (int i = 0; i < 4; i++)
            if (!float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v[i]) || !float.IsFinite(v[i])) return false;
        sight = new Sight(v[0], v[1], v[2], v[3]).Limited();
        return true;
    }
}

internal static class SightTable
{
    public static readonly Sight Default = new(-0.25f, 0f, 0.05f, 50f);

    /// <summary>Righe "nome dietro lato sopra fov". Quelle sbagliate si saltano.</summary>
    public static Dictionary<string, Sight> Parse(string? text)
    {
        var table = new Dictionary<string, Sight>(StringComparer.OrdinalIgnoreCase);
        foreach (string raw in (text ?? string.Empty).Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            int cut = line.IndexOfAny(new[] { ' ', '\t' });
            if (cut > 0 && Sight.TryParse(line.Substring(cut), out Sight sight)) table[line.Substring(0, cut)] = sight;
        }
        return table;
    }

    /// <summary>Gruppo dell'arma. "" = non si mira dietro il mirino (mani, corpo a corpo, lanciarazzi, oggetti da lancio).</summary>
    public static string Group(uint hash) => hash switch
    {
        416676503u or 690389602u => "pistol",
        3337201093u => "smg",
        970310034u => "rifle",
        1159398588u => "mg",
        860033945u => "shotgun",
        3082541095u => "sniper",
        _ => string.Empty,
    };
}
