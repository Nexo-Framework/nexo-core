using System;
using System.Globalization;

namespace Nexo
{
    /// <summary>Posto di un tachimetro sullo schermo: centro in millesimi (0..1000) e grandezza in percento. Testo: "x|y|grandezza"; vuoto = posto di fabbrica.</summary>
    internal static class DialPlace
    {
        public const int MinSize = 50, MaxSize = 200;

        /// <summary>Riporta nei limiti; un testo storto diventa vuoto.</summary>
        public static string Clean(string text)
        {
            var p = (text ?? "").Split('|');
            var v = new int[3];
            if (p.Length != 3) return "";
            for (int i = 0; i < 3; i++) if (!int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i])) return "";
            return string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}", Clamp(v[0], 0, 1000), Clamp(v[1], 0, 1000), Clamp(v[2], MinSize, MaxSize));
        }

        /// <summary>Per la pagina: [x,y,grandezza] oppure null.</summary>
        public static Json.Raw ToJson(string text)
        {
            string c = Clean(text);
            return new Json.Raw(c == "" ? "null" : "[" + c.Replace('|', ',') + "]");
        }

        /// <summary>Posto scelto da F7 per un pezzo, dal testo "pezzo:x,y,grandezza,rotazione,nascosto;..." (web/src/store/hudLayout.ts): cinque numeri nei limiti, null se manca o e' storto.</summary>
        public static int[] Piece(string text, string name)
        {
            foreach (string part in (text ?? "").Split(';'))
            {
                if (!part.StartsWith(name + ":", StringComparison.Ordinal)) continue;
                var p = part.Substring(name.Length + 1).Split(',');
                var v = new int[5];
                if (p.Length != 5) return null;
                for (int i = 0; i < 5; i++) if (!int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i])) return null;
                return new[] { Clamp(v[0], -1000, 1000), Clamp(v[1], -1000, 1000), Clamp(v[2], 40, 250), Clamp(v[3], -180, 180), Clamp(v[4], 0, 2) };
            }
            return null;
        }

        private static int Clamp(int v, int min, int max) => Math.Max(min, Math.Min(max, v));
    }
}
