using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo;

/// <summary>Una regola della modalita' Zombie che si cambia da F1: valore di fabbrica e limiti.</summary>
internal sealed class ZombieRule
{
    public readonly string Key;
    public readonly int Base, Min, Max;
    public ZombieRule(string key, int basis, int min, int max) { Key = key; Base = basis; Min = min; Max = max; }
}

/// <summary>Una categoria di personaggi: chi ne fa parte e da quale risorsa arriva.</summary>
internal sealed class ZombieKind
{
    public readonly string Id, Resource;
    public readonly string[] Models;
    public ZombieKind(string id, string resource, params string[] models) { Id = id; Resource = resource; Models = models; }
}

/// <summary>Un personaggio che deve ancora comparire. Health 0 = piena; altrimenti e' stato recuperato e tiene i danni presi.</summary>
internal sealed class ZombieOrder { public string Kind; public int Health; }

/// <summary>Impostazioni e categorie degli zombie. Regole pure: il server le salva, i client le leggono da GlobalState.</summary>
internal sealed class ZombieBook
{
    public const string Common = "comuni", Beast = "armadillo", Strong = "fafnir", Giant = "tauron", Boss = "boss";

    public static readonly ZombieKind[] Kinds =
    {
        new ZombieKind(Common, "ath_rhizome", "ath_germeur", "ath_germeuses", "ath_muet", "ath_ronceuses", "ath_ronceux"),
        new ZombieKind(Beast, "sera_armadillo", "sera_armadillo"),
        new ZombieKind(Strong, "sera_fafnir", "sera_fafnir"),
        new ZombieKind(Giant, "sera_tauron", "sera_tauron"),
        new ZombieKind(Boss, "tarantula", "tarantula"),
    };

    public static ZombieKind Kind(string id) => Kinds.First(k => k.Id == id);

    /// <summary>quota = quanti nella mischia, vita e vel = percento, danno = punti per colpo (per chi ha braccia: in piu' al pugno del gioco).</summary>
    public static readonly ZombieRule[] Rules =
    {
        new ZombieRule("numero", 100, 50, 200),
        new ZombieRule("armadilli_prima", 3, 0, 20),
        new ZombieRule("armadilli_ogni", 5, 0, 20),
        new ZombieRule("atterra", 1, 0, 1),
        new ZombieRule("radar", 1, 0, 1),
        new ZombieRule("recupero", 20, 10, 60),
        new ZombieRule("comuni.quota", 45, 0, 100), new ZombieRule("comuni.vita", 100, 25, 500), new ZombieRule("comuni.danno", 0, 0, 60), new ZombieRule("comuni.vel", 100, 50, 200),
        new ZombieRule("armadillo.da", 2, 2, 20), new ZombieRule("armadillo.quota", 25, 0, 100), new ZombieRule("armadillo.vita", 70, 25, 500), new ZombieRule("armadillo.danno", 7, 0, 60), new ZombieRule("armadillo.vel", 130, 50, 200),
        new ZombieRule("fafnir.da", 2, 2, 20), new ZombieRule("fafnir.quota", 20, 0, 100), new ZombieRule("fafnir.vita", 180, 25, 500), new ZombieRule("fafnir.danno", 6, 0, 60), new ZombieRule("fafnir.vel", 110, 50, 200),
        new ZombieRule("tauron.da", 4, 2, 20), new ZombieRule("tauron.quota", 10, 0, 100), new ZombieRule("tauron.vita", 320, 25, 500), new ZombieRule("tauron.danno", 14, 0, 60), new ZombieRule("tauron.vel", 90, 50, 200),
        new ZombieRule("boss.acceso", 1, 0, 1), new ZombieRule("boss.vita", 100, 25, 500), new ZombieRule("boss.danno", 14, 0, 60), new ZombieRule("boss.vel", 170, 50, 250),
    };

    private readonly Dictionary<string, int> _values = Rules.ToDictionary(r => r.Key, r => r.Base, StringComparer.Ordinal);

    public int this[string key] => _values[key];

    /// <summary>False se la regola non esiste o il valore e' fuori dai limiti: allora non cambia niente.</summary>
    public bool Set(string key, string text)
    {
        ZombieRule rule = Rules.FirstOrDefault(r => r.Key == key);
        if (rule == null || !int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int v) || v < rule.Min || v > rule.Max) return false;
        _values[key] = v;
        return true;
    }

    public void Reset() { foreach (ZombieRule r in Rules) _values[r.Key] = r.Base; }

    public string Pack() => string.Join(";", Rules.Select(r => r.Key + ":" + _values[r.Key].ToString(CultureInfo.InvariantCulture)));

    /// <summary>Testo salvato o ricevuto: le righe storte restano di fabbrica.</summary>
    public static ZombieBook Parse(string text)
    {
        var book = new ZombieBook();
        foreach (string one in (text ?? "").Split(';'))
        {
            int at = one.IndexOf(':');
            if (at > 0) book.Set(one.Substring(0, at), one.Substring(at + 1));
        }
        return book;
    }

    public bool BeastWave(int wave)
    {
        int first = this["armadilli_prima"], every = this["armadilli_ogni"];
        return first > 1 && wave >= first && (wave == first || every > 0 && (wave - first) % every == 0);
    }

    /// <summary>Vita del ped: sotto 100 il gioco lo da' per morto, quindi la percentuale vale solo sopra.</summary>
    public int Health(string kind, int wave)
        => 100 + Math.Max(10, ((kind == Boss ? Waves.BossHealth(wave) : Waves.Health(wave)) - 100) * this[kind + ".vita"] / 100);

    /// <summary>
    /// I personaggi dell'ondata, gia' mescolati. La prima e' tutta di zombie comuni; poi ogni categoria ha la sua parte e almeno un posto.
    /// </summary>
    /// <param name="ready">categorie la cui risorsa e' accesa</param>
    public List<ZombieOrder> Fill(int wave, int players, Func<string, bool> ready, Random rng)
    {
        int total = Math.Max(1, Waves.Count(wave, players));
        if (wave > 1) total = Math.Min(180, Math.Max(1, total * this["numero"] / 100));
        var list = new List<string>();
        if (wave > 1 && BeastWave(wave) && ready(Beast)) list.AddRange(Enumerable.Repeat(Beast, total));
        else if (wave > 1)
        {
            string[] kinds = new[] { Beast, Strong, Giant }.Where(k => this[k + ".quota"] > 0 && wave >= this[k + ".da"] && ready(k)).ToArray();
            int all = this["comuni.quota"] + kinds.Sum(k => this[k + ".quota"]);
            foreach (string k in kinds) list.AddRange(Enumerable.Repeat(k, Math.Max(1, (int)Math.Round((double)total * this[k + ".quota"] / all))));
            if (this["comuni.quota"] == 0 && kinds.Length > 0) while (list.Count < total) list.Add(kinds[list.Count % kinds.Length]);
        }
        while (list.Count < total) list.Add(Common);
        for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
        return list.Take(total).Select(k => new ZombieOrder { Kind = k }).ToList();
    }
}

/// <summary>
/// Capisce quando uno zombie vivo si e' perso: fermo lontano dai giocatori, non si avvicina da un minuto, oppure finito sotto la mappa.
/// Prima bastava che fosse a meno di 60 metri per non essere mai recuperato, e l'ondata restava aperta.
/// </summary>
internal sealed class LostWatch
{
    public const float Near = 12f, Reach = 4f, Step = 2.5f, Deep = 45f;
    private const int FarMs = 60000, DeepMs = 3000;
    private float _x, _y, _z, _best;
    private long _moved, _near, _level;
    private bool _set;

    /// <param name="distance">metri dal giocatore vivo piu' vicino, -1 = nessuno vivo</param>
    /// <param name="drop">di quanto sta sotto o sopra quel giocatore</param>
    public bool Check(float x, float y, float z, float distance, float drop, int stillMs, long now)
    {
        float dx = x - _x, dy = y - _y, dz = z - _z;
        bool first = !_set;
        if (first || dx * dx + dy * dy + dz * dz > Step * Step) { _x = x; _y = y; _z = z; _moved = now; }
        if (first || distance < Near || distance < _best - 3f) { _near = now; _best = distance < 0 ? float.MaxValue : distance; }
        if (first || distance < 0 || Math.Abs(drop) < Deep) _level = now;
        if (distance < 0 || distance < Reach) _moved = now;
        _set = true;
        return now - _moved > stillMs || now - _near > FarMs || now - _level > DeepMs;
    }
}
