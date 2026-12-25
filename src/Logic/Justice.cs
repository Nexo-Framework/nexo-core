using System;
using System.Globalization;

namespace Nexo
{
    /// <summary>
    /// Regole pure di polizia, carcere e multe (M4): durata della pena, scarcerazione anticipata,
    /// limiti delle multe, validazione di armi di servizio e posizione della cella.
    /// </summary>
    /// <summary>
    /// Pena ancora da scontare di un personaggio, salvata in KVP jail:&lt;cid&gt;.
    /// Formato: 1|secondi rimasti|totale|grado di chi ha arrestato|codice di chi ha arrestato|motivo|x,y,z,h del ritorno
    /// </summary>
    internal sealed class JailRecord
    {
        public int Left, Total, ByGrade;
        public string ByCid = "", Reason = "", Return = "";

        public string Pack() => string.Join("|", "1", Left.ToString(CultureInfo.InvariantCulture), Total.ToString(CultureInfo.InvariantCulture),
            ByGrade.ToString(CultureInfo.InvariantCulture), Items.Esc(ByCid), Items.Esc(Reason), Return);

        /// <summary>null se manca, e' scaduta o il testo non e' valido.</summary>
        public static JailRecord Parse(string text)
        {
            var p = (text ?? "").Split('|');
            if (p.Length != 7 || p[0] != "1" || !Num(p[1], out int left) || !Num(p[2], out int total) || !Num(p[3], out int grade)) return null;
            if (left < 1 || left > JusticeRules.MaxSeconds || total < left || total > JusticeRules.MaxSeconds || grade < 0) return null;
            return new JailRecord { Left = left, Total = total, ByGrade = grade, ByCid = Items.Unesc(p[4]), Reason = Items.Unesc(p[5]), Return = p[6] };
        }

        private static bool Num(string t, out int n) => int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
    }

    internal static class JusticeRules
    {
        public const int MinSeconds = 10, MaxSeconds = 3600;
        public const long MaxFine = 1000000;

        /// <summary>Secondi di cella: 0 o non validi = valore predefinito; altrimenti 10..3600.</summary>
        public static int ClampSeconds(int seconds, int fallback)
        {
            if (seconds <= 0) seconds = fallback;
            return Math.Max(MinSeconds, Math.Min(MaxSeconds, seconds));
        }

        /// <summary>Scarcerazione anticipata: serve un grado di polizia strettamente superiore a chi ha arrestato.</summary>
        public static bool CanEarlyRelease(int officerGrade, int arrestedByGrade) => officerGrade >= 0 && arrestedByGrade >= 0 && officerGrade > arrestedByGrade;

        public static bool ValidFine(long amount, int max) => amount >= 1 && amount <= Math.Max(1, Math.Min((int)MaxFine, max));

        /// <summary>Testo leggibile dei secondi rimasti (es. "4 min 05 s", "45 s").</summary>
        public static string Remaining(int seconds)
        {
            if (seconds <= 0) return "0 s";
            int m = seconds / 60, s = seconds % 60;
            return m > 0 ? L.T("{0} min {1} s", m.ToString(CultureInfo.InvariantCulture), s.ToString("00", CultureInfo.InvariantCulture)) : s.ToString(CultureInfo.InvariantCulture) + " s";
        }

        /// <summary>Formato armi di servizio: "WEAPON_PISTOLA:48,WEAPON_NIGHTSTICK:1" (nome arma:colpi, colpi >= 0).</summary>
        public static bool ValidWeapons(string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            if (text.Length > 300) return false;
            foreach (string raw in text.Split(','))
            {
                var p = raw.Trim().Split(':');
                if (p.Length != 2 || p[0].Length < 3 || p[0].Length > 40) return false;
                foreach (char c in p[0])
                    if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')) return false;
                if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ammo) || ammo < 0 || ammo > 9999) return false;
            }
            return true;
        }

        public static string CleanWeapons(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var parts = text.Split(',');
            for (int i = 0; i < parts.Length; i++) parts[i] = parts[i].Trim();
            return string.Join(",", parts);
        }
    }
}
