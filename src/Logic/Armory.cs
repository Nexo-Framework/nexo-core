using System;
using System.Collections.Generic;
using System.Globalization;

namespace Nexo
{
    internal sealed class ArmoryEntry
    {
        public ItemDef Item;
        public int Semi, Full;
    }

    /// <summary>
    /// Armeria (M5.2): catalogo di armi, munizioni e kit di riparazione con prezzi da data/armeria.txt
    /// (oggetto|prezzo_semi|prezzo_full), piu' la regola del porto d'armi (convar ench_gun_license).
    /// </summary>
    internal sealed class ArmoryBook
    {
        public readonly List<ArmoryEntry> Entries = new List<ArmoryEntry>();
        private readonly Dictionary<string, ArmoryEntry> _byName = new Dictionary<string, ArmoryEntry>();
        public readonly List<string> Errors = new List<string>();

        /// <summary>Cosa vende l'armeria: armi (bianche e da fuoco, comprese le relative munizioni) e kit di riparazione.</summary>
        public static bool Sellable(ItemDef d) => d != null && (d.Weapon != null || d.Repairs);

        /// <summary>true se l'oggetto e' un'arma da porto d'armi (non munizioni, non kit di riparazione).</summary>
        public static bool IsWeapon(ItemDef d) => d != null && d.Weapon != null && d.Ammo == 0;

        /// <summary>Catalogo predefinito: tutti gli oggetti vendibili con i prezzi di Items.cs.</summary>
        public static ArmoryBook Default()
        {
            var book = new ArmoryBook();
            foreach (var d in Items.All) if (Sellable(d)) book.Add(d, d.SemiPrice, d.FullPrice);
            return book;
        }

        private void Add(ItemDef item, int semi, int full)
        {
            var e = new ArmoryEntry { Item = item, Semi = semi, Full = full };
            Entries.Add(e);
            _byName[item.Name] = e;
        }

        public ArmoryEntry Get(string name)
        {
            name = (name ?? "").Trim().ToLowerInvariant();
            return name.Length > 0 && _byName.TryGetValue(name, out var e) ? e : null;
        }

        public int PriceIn(string mode, string name)
        {
            var e = Get(name);
            if (e == null || !Ev.IsRp(mode)) return 0;
            return mode == Ev.RpFull ? e.Full : e.Semi;
        }

        /// <summary>Senza testo (file assente) valgono i prezzi predefiniti; con il file valgono solo le righe scritte.</summary>
        public static ArmoryBook Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return Default();
            var book = new ArmoryBook();
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var p = line.Split('|');
                if (p.Length != 3) { book.Errors.Add(L.T("riga non valida: {0}", line)); continue; }
                string name = p[0].Trim().ToLowerInvariant();
                var def = Items.Get(name);
                if (def == null || !Sellable(def)) { book.Errors.Add(L.T("oggetto non vendibile in armeria: {0}", p[0].Trim())); continue; }
                if (!Price(p[1], out int semi) || !Price(p[2], out int full)) { book.Errors.Add(L.T("prezzo non valido: {0}", line)); continue; }
                if (book._byName.ContainsKey(def.Name)) { book.Errors.Add(L.T("oggetto ripetuto: {0}", def.Name)); continue; }
                book.Add(def, semi, full);
            }
            return book;
        }

        private static bool Price(string raw, out int value)
        {
            value = 0;
            return int.TryParse((raw ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value >= 0 && value <= 1000000;
        }

        /// <summary>Porto d'armi: "no" (default) = tutti; "polizia" (o "police"/"1"/"si") = serve un lavoro con poteri di polizia.</summary>
        public static bool LicenseOn(string value)
        {
            string v = (value ?? "").Trim().ToLowerInvariant();
            return v == "polizia" || v == "police" || v == "1" || v == "si" || v == "sì";
        }
    }
}
