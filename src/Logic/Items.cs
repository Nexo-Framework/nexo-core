using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    internal sealed class ItemDef
    {
        public string Name;
        /// <summary>Nome da mostrare. Per quelli di casa la NUI usa i suoi testi e le sue icone, per gli altri questi.</summary>
        public string Label { get => L.T(_label); set => _label = value; }
        private string _label;
        public string Description, Image;
        /// <summary>Lo "usa" lo gestisce un altro script (evento nexo:useItem).</summary>
        public bool Hook;
        public int Grams, Max = 20, Heal, Food, Water, ExtraGrams;
        public bool Usable, Keep;
        /// <summary>Prezzo nella lobby e nel Drift, nel Semi RP, nel Full RP. 0 = non in vendita.</summary>
        public int Price, SemiPrice, FullPrice;
        /// <summary>Arma da impugnare o da ricaricare (solo RP); Ammo = colpi aggiunti.</summary>
        public string Weapon;
        public int Ammo;
        /// <summary>Usura in percentuale: per ogni colpo a segno (armi bianche), per ogni caricatore (armi da fuoco).</summary>
        public double WearHit, WearLoad;
        /// <summary>Riporta a nuovo l'arma piu' consumata.</summary>
        public bool Repairs;

        public int PriceIn(string mode) => mode == Ev.RpFull ? FullPrice : mode == Ev.RpSemi ? SemiPrice : Price;
    }

    internal sealed class ItemStack
    {
        public ItemDef Def;
        public int Count;
        /// <summary>Dati propri di questo pezzo (seriale, durata...) in JSON; null = nessuno. Pezzi con dati diversi non si uniscono.</summary>
        public string Meta;
    }

    /// <summary>
    /// Regole degli oggetti: le decide solo il server. Nomi, icone e descrizioni stanno in web/src/lib/items.ts.
    /// </summary>
    internal static class Items
    {
        public const int Slots = 40, BaseGrams = 30000;

        /// <summary>Oggetti di casa: hanno regole ed effetti scritti qui. Gli altri si aggiungono con Register.</summary>
        public static readonly ItemDef[] All =
        {
            new ItemDef { Name = "water", Label = "Acqua", Grams = 500, Water = 35, Usable = true, Price = 1, SemiPrice = 1, FullPrice = 1 },
            new ItemDef { Name = "bread", Label = "Panino", Grams = 300, Food = 35, Usable = true, Price = 2, SemiPrice = 2, FullPrice = 2 },
            new ItemDef { Name = "apple", Label = "Mela", Grams = 200, Food = 12, Water = 8, Usable = true, Price = 1, SemiPrice = 1, FullPrice = 1 },
            new ItemDef { Name = "medkit", Label = "Kit medico", Grams = 1200, Heal = 100, Max = 5, Usable = true, Price = 40, SemiPrice = 40, FullPrice = 60 },
            new ItemDef { Name = "bandage", Label = "Benda", Grams = 100, Heal = 25, Max = 10, Usable = true, Price = 5, SemiPrice = 5, FullPrice = 8 },
            new ItemDef { Name = "phone", Label = "Smartphone", Grams = 200, Max = 1, Usable = true, Keep = true },
            new ItemDef { Name = "backpack", Label = "Zaino tattico", Grams = 2000, Max = 1, ExtraGrams = 15000, Price = 60, SemiPrice = 60, FullPrice = 80 },
            // Armi: solo RP. Nel Semi si comprano facilmente, nel Full sono care e si perdono morendo.
            new ItemDef { Name = "knife", Label = "Coltello", Grams = 300, Max = 1, Usable = true, Weapon = "WEAPON_KNIFE", WearHit = 1, SemiPrice = 30, FullPrice = 80 },
            new ItemDef { Name = "bat", Label = "Mazza", Grams = 1000, Max = 1, Usable = true, Weapon = "WEAPON_BAT", WearHit = 0.5, SemiPrice = 20, FullPrice = 50 },
            new ItemDef { Name = "pistol", Label = "Pistola", Grams = 1100, Max = 1, Usable = true, Weapon = "WEAPON_PISTOL", WearLoad = 2, SemiPrice = 400, FullPrice = 1500 },
            new ItemDef { Name = "ammo", Label = "Munizioni", Grams = 400, Max = 10, Usable = true, Weapon = "WEAPON_PISTOL", Ammo = 24, SemiPrice = 15, FullPrice = 30 },
            new ItemDef { Name = "smg", Label = "Mitraglietta", Grams = 2400, Max = 1, Usable = true, Weapon = "WEAPON_SMG", WearLoad = 2, SemiPrice = 1800, FullPrice = 6000 },
            new ItemDef { Name = "ammo_smg", Label = "Munizioni mitraglietta", Grams = 500, Max = 10, Usable = true, Weapon = "WEAPON_SMG", Ammo = 30, SemiPrice = 20, FullPrice = 45 },
            new ItemDef { Name = "shotgun", Label = "Fucile a pompa", Grams = 3000, Max = 1, Usable = true, Weapon = "WEAPON_PUMP_SHOTGUN", WearLoad = 2.5, SemiPrice = 1200, FullPrice = 4000 },
            new ItemDef { Name = "ammo_shotgun", Label = "Cartucce da caccia", Grams = 500, Max = 10, Usable = true, Weapon = "WEAPON_PUMP_SHOTGUN", Ammo = 8, SemiPrice = 18, FullPrice = 40 },
            new ItemDef { Name = "repairkit", Label = "Kit di riparazione", Grams = 800, Max = 5, Usable = true, Repairs = true, SemiPrice = 30, FullPrice = 80 },
            // Criminalità (M8): non si comprano, si raccolgono e si lavorano (data/attivita.txt).
            new ItemDef { Name = "canapa", Label = "Canapa", Grams = 50, Max = 40 },
            new ItemDef { Name = "bustina", Label = "Bustina pronta", Grams = 20, Max = 20 },
        };
        private static readonly Dictionary<string, ItemDef> ByName = All.ToDictionary(d => d.Name);

        /// <summary>null se non esiste. "weapon_xxx" esiste sempre: gli script di altri lo danno per scontato.</summary>
        public static ItemDef Get(string name)
        {
            if (name == null) return null;
            if (ByName.TryGetValue(name, out var d)) return d;
            string low = name.ToLowerInvariant();
            if (low != name && ByName.TryGetValue(low, out d)) return d;
            return low.StartsWith("weapon_", StringComparison.Ordinal) && ValidName(low)
                ? Register(new ItemDef { Name = low, Label = low.Substring(7).Replace('_', ' '), Grams = 1000, Max = 1, Usable = true, Weapon = low.ToUpperInvariant() }) : null;
        }

        public static bool ValidName(string n) => !string.IsNullOrEmpty(n) && n.Length <= 50 && n.All(c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-');

        /// <summary>Aggiunge o aggiorna un oggetto. Quelli di casa tengono peso ed effetti: cambia solo cio' che non hanno.</summary>
        public static ItemDef Register(ItemDef d)
        {
            if (!ValidName(d.Name)) return null;
            if (!ByName.TryGetValue(d.Name, out var old)) return ByName[d.Name] = d;
            if (All.Contains(old)) return old;
            // Lo stesso oggetto resta nelle borse aperte: si aggiorna, non si sostituisce.
            old.Label = d.Label; old.Description = d.Description; old.Image = d.Image; old.Grams = d.Grams; old.Max = d.Max;
            old.Usable = d.Usable || old.Hook; old.Weapon = d.Weapon ?? old.Weapon;
            return old;
        }

        public static IEnumerable<ItemDef> Known => ByName.Values;
        public static string Names => string.Join(", ", ByName.Keys);

        public static ItemStack[] Starter()
        {
            var bag = new ItemStack[Slots];
            Add(bag, Get("phone"), 1);
            Add(bag, Get("water"), 3);
            Add(bag, Get("bread"), 3);
            Add(bag, Get("medkit"), 1);
            return bag;
        }

        public static int Weight(ItemStack[] bag) => (int)Math.Min(int.MaxValue, bag.Sum(s => s == null ? 0L : (long)s.Def.Grams * s.Count));

        /// <summary>Uno zaino basta: due non raddoppiano lo spazio.</summary>
        public static int MaxWeight(ItemStack[] bag) => BaseGrams + bag.Max(s => s == null ? 0 : s.Def.ExtraGrams);

        /// <summary>Aggiunge tutto o niente. false se non c'è posto o pesa troppo.</summary>
        /// <param name="limit">grammi al massimo per un deposito; 0 = e' la borsa di un giocatore (conta lo zaino)</param>
        public static bool Add(ItemStack[] bag, ItemDef def, int count, string meta = null, int slot = -1, int limit = 0)
        {
            if (!Fits(bag, def, count, meta, limit)) return false;
            if (slot >= 0 && slot < bag.Length && bag[slot] == null && count <= def.Max) { bag[slot] = new ItemStack { Def = def, Count = count, Meta = meta }; return true; }
            foreach (var s in bag.Where(s => s != null && s.Def == def && s.Meta == meta))
            {
                int n = Math.Min(count, Math.Max(0, def.Max - s.Count));
                s.Count += n;
                count -= n;
            }
            for (int i = 0; i < bag.Length && count > 0; i++)
            {
                if (bag[i] != null) continue;
                int n = Math.Min(count, def.Max);
                bag[i] = new ItemStack { Def = def, Count = n, Meta = meta };
                count -= n;
            }
            return true;
        }

        public static bool Fits(ItemStack[] bag, ItemDef def, int count, string meta = null, int limit = 0)
        {
            if (def == null || count <= 0 || count > (long)bag.Length * def.Max) return false;
            int max = limit > 0 ? limit : Math.Max(MaxWeight(bag), BaseGrams + def.ExtraGrams);
            if (Weight(bag) + (long)def.Grams * count > max) return false;
            return bag.Sum(s => s == null ? (long)def.Max : s.Def == def && s.Meta == meta ? Math.Max(0, def.Max - s.Count) : 0L) >= count;
        }

        public static int Count(ItemStack[] bag, string name, string meta = null)
        {
            var def = Get(name);
            return def == null ? 0 : bag.Where(s => s != null && s.Def == def && (meta == null || s.Meta == meta)).Sum(s => s.Count);
        }

        /// <summary>Toglie tutto o niente, anche da piu' posti.</summary>
        public static bool Remove(ItemStack[] bag, string name, int count, string meta = null, int slot = -1)
        {
            var def = Get(name);
            if (def == null || count < 1) return false;
            bool one = slot >= 0 && slot < bag.Length;
            if (one ? bag[slot] == null || bag[slot].Def != def || bag[slot].Count < count : Count(bag, name, meta) < count) return false;
            for (int i = one ? slot : 0; i < bag.Length && count > 0; i++)
            {
                if (bag[i] == null || bag[i].Def != def || (!one && meta != null && bag[i].Meta != meta)) continue;
                int n = Math.Min(count, bag[i].Count);
                count -= n;
                if ((bag[i].Count -= n) == 0) bag[i] = null;
            }
            return true;
        }

        /// <summary>Per mettere un testo qualsiasi dentro il formato di salvataggio, che usa | ; . come separatori.</summary>
        public static string Esc(string t) => (t ?? "").Replace("%", "%25").Replace("|", "%7C").Replace(";", "%3B").Replace(".", "%2E").Replace("\r", "%0D").Replace("\n", "%0A");
        public static string Unesc(string t) => (t ?? "").Replace("%0A", "\n").Replace("%0D", "\r").Replace("%2E", ".").Replace("%3B", ";").Replace("%7C", "|").Replace("%25", "%");

        // Formato: posto.nome.quantità[.dati];...
        public static string Pack(ItemStack[] bag) => string.Join(";", bag
            .Select((s, i) => s == null ? null : string.Format(CultureInfo.InvariantCulture, "{0}.{1}.{2}", i, s.Def.Name, s.Count) + (s.Meta == null ? "" : "." + Esc(s.Meta)))
            .Where(x => x != null));

        public static ItemStack[] Unpack(string text, int slots = Slots)
        {
            var bag = new ItemStack[slots];
            foreach (string part in (text ?? "").Split(';'))
            {
                var p = part.Split('.');
                if (p.Length < 3 || p.Length > 4 || !int.TryParse(p[0], out int slot) || !int.TryParse(p[2], out int count)) continue;
                if (slot < 0 || slot >= slots || count < 1) continue;
                // Oggetto di uno script non (ancora) avviato: si conserva com'e', senza peso, invece di perderlo.
                var def = Get(p[1]) ?? Register(new ItemDef { Name = p[1], Label = p[1], Max = 100000 });
                if (def != null) bag[slot] = new ItemStack { Def = def, Count = All.Contains(def) ? Math.Min(count, def.Max) : count, Meta = p.Length == 4 ? Unesc(p[3]) : null };
            }
            return bag;
        }
    }
}
