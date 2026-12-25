using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>
    /// File di configurazione leggibili anche da chi non programma:
    /// [sezione], poi "chiave = valore". Una chiave si puo' ripetere (diventa un elenco). "#" a inizio riga = commento.
    /// </summary>
    internal sealed class Ini
    {
        public sealed class Section
        {
            public string Name;
            private readonly List<KeyValuePair<string, string>> _rows = new List<KeyValuePair<string, string>>();
            internal void Add(string k, string v) => _rows.Add(new KeyValuePair<string, string>(k, v));

            public List<string> All(string key) => _rows.Where(r => r.Key == key).Select(r => r.Value).ToList();
            public string Str(string key, string fallback = "") => _rows.Where(r => r.Key == key).Select(r => r.Value).DefaultIfEmpty(fallback).Last();
            public int Int(string key, int fallback) => int.TryParse(Str(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : fallback;
            public float Num(string key, float fallback) => float.TryParse(Str(key), NumberStyles.Float, CultureInfo.InvariantCulture, out float n) ? n : fallback;
            public bool Yes(string key) { string v = Str(key).ToLowerInvariant(); return v == "si" || v == "sì" || v == "yes" || v == "1" || v == "true"; }
        }

        public readonly List<Section> Sections = new List<Section>();
        public readonly List<string> Errors = new List<string>();

        public static Ini Parse(string text)
        {
            var ini = new Ini();
            Section now = null;
            int n = 0;
            foreach (string raw in (text ?? "").TrimStart('\uFEFF').Split('\n'))
            {
                n++;
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                if (line[0] == '[' && line[line.Length - 1] == ']')
                {
                    ini.Sections.Add(now = new Section { Name = SectionName(line.Substring(1, line.Length - 2).Trim().ToLowerInvariant()) });
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq < 1 || now == null) { ini.Errors.Add(L.T("riga {0} non capita: {1}", n, line)); continue; }
                now.Add(L.Key(line.Substring(0, eq).Trim().ToLowerInvariant()), line.Substring(eq + 1).Trim());
            }
            return ini;
        }

        /// <summary>[general] e [points: x] valgono [generale] e [punti: x]; l'id di un lavoro resta com'e' scritto.</summary>
        private static string SectionName(string s)
            => s == "general" ? "generale" : s.StartsWith("points:", StringComparison.Ordinal) ? "punti:" + s.Substring(7) : s;
    }
}
