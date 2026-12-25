using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Nexo
{
    /// <summary>
    /// Usura: percentuale nei dati del pezzo, {"durability":87.5}. E' il nome usato da ox_inventory; si legge anche "quality" di QBCore.
    /// Un pezzo senza dati e' nuovo.
    /// </summary>
    internal static class Wear
    {
        private static readonly Regex Field = new Regex("\"(durability|quality)\"\\s*:\\s*(\\d{1,3}(?:\\.\\d+)?)(?=\\s*[,}])", RegexOptions.CultureInvariant);

        /// <summary>0..100, null se il pezzo non ha usura (o il numero e' altro, per esempio una data di scadenza).</summary>
        public static double? Read(string meta)
        {
            if (string.IsNullOrEmpty(meta)) return null;
            var m = Field.Match(meta);
            return m.Success && double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v <= 100 ? v : (double?)null;
        }

        public static bool Broken(ItemStack s) => s.Def.Weapon != null && s.Def.Ammo == 0 && Read(s.Meta) is double d && d <= 0;

        /// <summary>Gli altri dati del pezzo (seriale, note...) restano. Nuovo e senza altri dati = null, come appena comprato.</summary>
        public static string Write(string meta, double value)
        {
            value = Math.Round(Math.Max(0, Math.Min(100, value)), 1);
            string number = value.ToString("0.#", CultureInfo.InvariantCulture);
            if (Read(meta) != null)
            {
                string t = Field.Replace(meta, m => "\"" + m.Groups[1].Value + "\":" + number, 1);
                return value >= 100 && t == "{\"durability\":100}" ? null : t;
            }
            if (value >= 100) return meta;
            string rest = (meta ?? "").Trim();
            if (rest.Length > 2 && rest[0] != '{') return meta; // dati che non sappiamo modificare
            return rest.Length > 2 ? "{\"durability\":" + number + "," + rest.Substring(1) : "{\"durability\":" + number + "}";
        }
    }
}
