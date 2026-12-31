using System;
using System.Text;

namespace Nexo
{
    /// <summary>Una riga del menu di GTA, letta con NEXO_LINE (src/gta_menu/crea.py).</summary>
    internal sealed class GtaRow
    {
        public int Slot, Pref, Menu, Value, Max;
        /// <summary>head = titolo, list = scelta a giro, bar = cursore, press = voce da premere.</summary>
        public string Kind = "", Label = "", Text = "";
        /// <summary>Locked = riga grigia perche' la blocca GTA, non per una nostra regola.</summary>
        public bool Enabled, Changed, Locked;
    }

    internal static class GtaRows
    {
        public const int Chunk = 30, MenuOffset = 1000;

        /// <summary>tipo|valore|scelta|id|menu|quanti|primo|scritto|nome. null = riga vuota o da non mostrare.</summary>
        public static GtaRow Parse(int slot, string line)
        {
            string[] f = (line ?? "").Split(new[] { '|' }, 9);
            if (f.Length < 9 || !int.TryParse(f[0], out int type)) return null;
            string label = Clean(f[8]);
            if (label.Length == 0) return null;
            int select = Int(f[2], 0), count = Int(f[5], 0);
            var r = new GtaRow { Slot = slot, Label = label, Value = Int(f[1], 0), Pref = Int(f[3], -1), Menu = Int(f[4], -1), Enabled = select > 0, Changed = select == 2, Locked = select <= 0 };
            // 10+n e 20+n sono le stesse righe scritte piu' a destra; 5 e' una scelta con le icone dei comandi.
            if (type == 1 || type == 5 || type >= 10 && type < 20) { r.Kind = "list"; r.Max = count - 1; r.Text = Clean(f[7]); }
            else if (type == 2 || type >= 20 && type < 30) { r.Kind = "bar"; r.Max = Int(f[6], 1); }
            else if (type == 0 && r.Enabled) r.Kind = "press";
            else if (type == 0 || type == 6) r.Kind = "head";
            else return null;
            if (r.Kind == "list" || r.Kind == "bar")
            {
                if (r.Max < 1 || r.Pref < 0 || r.Pref >= MenuOffset) r.Enabled = false; // stessa regola della riga di GTA
                r.Max = Math.Max(0, r.Max);
                r.Value = Math.Max(0, Math.Min(r.Max, r.Value));
            }
            return r;
        }

        /// <summary>righe|pagina|livello</summary>
        public static bool Info(string line, out int rows, out int page)
        {
            string[] f = (line ?? "").Split('|');
            rows = f.Length == 3 ? Int(f[0], 0) : 0;
            page = f.Length == 3 ? Int(f[1], -1) : -1;
            return rows > 0;
        }

        /// <summary>Toglie ~colori~ e <segni> di GTA. A mano: nel client di FiveM Regex si ferma con "Error verifying RegexRunner:Scan".</summary>
        private static string Clean(string s)
        {
            if (s == "undefined" || s == "null") return "";
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char close = s[i] == '~' ? '~' : s[i] == '<' ? '>' : '\0';
                int end = close == '\0' ? -1 : s.IndexOf(close, i + 1);
                if (end > 0 && end - i <= 80) i = end;
                else sb.Append(s[i]);
            }
            return sb.ToString().Trim();
        }

        private static int Int(string s, int or) => int.TryParse(s, out int n) ? n : or;
    }
}
