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

            // Inventario RP completo (dal vecchio server, adattato a NEXO).
            // Cibo
            new ItemDef { Name = "snack", Label = "Patatine", Grams = 150, Max = 5, Food = 12, Heal = 10, Usable = true, Price = 8, SemiPrice = 8, FullPrice = 8 },
            // Bevande
            new ItemDef { Name = "coffee", Label = "Caffè", Grams = 300, Max = 5, Water = 20, Heal = 10, Usable = true, Price = 15, SemiPrice = 15, FullPrice = 15 },
            new ItemDef { Name = "soda", Label = "Bibita", Grams = 350, Max = 5, Water = 20, Heal = 10, Usable = true, Price = 12, SemiPrice = 12, FullPrice = 12 },
            new ItemDef { Name = "energy_drink", Label = "Energy Drink", Grams = 350, Max = 5, Water = 10, Usable = true, Price = 25, SemiPrice = 25, FullPrice = 25 },
            // Medicina
            new ItemDef { Name = "painkiller", Label = "Antidolorifico", Grams = 50, Max = 5, Heal = 20, Usable = true, Price = 60, SemiPrice = 60, FullPrice = 60 },
            // Elettronica e strumenti
            new ItemDef { Name = "radio", Label = "Radio Ricetrasmittente", Grams = 300, Max = 1, Price = 450, SemiPrice = 450, FullPrice = 450 },
            new ItemDef { Name = "flashlight", Label = "Torcia", Grams = 250, Max = 1, Price = 120, SemiPrice = 120, FullPrice = 120 },
            new ItemDef { Name = "lockpick", Label = "Grimaldello", Grams = 50, Max = 5, Price = 150, SemiPrice = 150, FullPrice = 150 },
            new ItemDef { Name = "screwdriver", Label = "Cacciavite", Grams = 200, Max = 1, Price = 90, SemiPrice = 90, FullPrice = 90 },
            new ItemDef { Name = "duct_tape", Label = "Nastro Adesivo", Grams = 150, Max = 3, Price = 35, SemiPrice = 35, FullPrice = 35 },
            new ItemDef { Name = "rope", Label = "Corda", Grams = 500, Max = 1, Price = 60, SemiPrice = 60, FullPrice = 60 },
            // Valori (non in vendita al negozio: si trovano o si scambiano in RP)
            new ItemDef { Name = "money_case", Label = "Valigetta Contanti", Grams = 2000, Max = 1 },
            new ItemDef { Name = "gold_bar", Label = "Lingotto d'Oro", Grams = 1000, Max = 1 },
            new ItemDef { Name = "diamond", Label = "Diamante", Grams = 100, Max = 1 },
            // Documenti e oggetti personali
            new ItemDef { Name = "id_card", Label = "Carta d'Identità", Grams = 20, Max = 1, Keep = true, Price = 30, SemiPrice = 30, FullPrice = 30 },
            new ItemDef { Name = "documents", Label = "Documenti", Grams = 50, Max = 1, Keep = true, Price = 40, SemiPrice = 40, FullPrice = 40 },
            new ItemDef { Name = "handcuffs", Label = "Manette", Grams = 300, Max = 1, Price = 180, SemiPrice = 180, FullPrice = 180 },
            new ItemDef { Name = "wallet", Label = "Portafoglio", Grams = 100, Max = 1, Keep = true, Price = 80, SemiPrice = 80, FullPrice = 80 },
            // Pasticceria (ingredienti, impasti e biscotti)
            new ItemDef { Name = "flour", Label = "Farina", Grams = 100, Max = 10, Price = 2, SemiPrice = 2, FullPrice = 2 },
            new ItemDef { Name = "sugar", Label = "Zucchero", Grams = 100, Max = 10, Price = 2, SemiPrice = 2, FullPrice = 2 },
            new ItemDef { Name = "butter", Label = "Burro", Grams = 100, Max = 10, Price = 3, SemiPrice = 3, FullPrice = 3 },
            new ItemDef { Name = "eggs", Label = "Uova", Grams = 60, Max = 10, Price = 2, SemiPrice = 2, FullPrice = 2 },
            new ItemDef { Name = "choc_chips", Label = "Gocce di Cioccolato", Grams = 50, Max = 10, Price = 4, SemiPrice = 4, FullPrice = 4 },
            new ItemDef { Name = "dough_classic", Label = "Impasto Classico", Grams = 400, Max = 3, Price = 10, SemiPrice = 10, FullPrice = 10 },
            new ItemDef { Name = "dough_choco", Label = "Impasto al Cioccolato", Grams = 450, Max = 3, Price = 14, SemiPrice = 14, FullPrice = 14 },
            new ItemDef { Name = "dough_butter", Label = "Impasto al Burro", Grams = 400, Max = 3, Price = 12, SemiPrice = 12, FullPrice = 12 },
            new ItemDef { Name = "cookie_classic", Label = "Biscotto Classico", Grams = 30, Max = 12, Food = 8, Heal = 5, Usable = true, Price = 6, SemiPrice = 6, FullPrice = 6 },
            new ItemDef { Name = "cookie_choco", Label = "Biscotto al Cioccolato", Grams = 30, Max = 12, Food = 10, Heal = 5, Usable = true, Price = 8, SemiPrice = 8, FullPrice = 8 },
            new ItemDef { Name = "cookie_butter", Label = "Biscotto al Burro", Grams = 30, Max = 12, Food = 9, Heal = 5, Usable = true, Price = 7, SemiPrice = 7, FullPrice = 7 },
            new ItemDef { Name = "cookie_burnt", Label = "Biscotto Bruciato", Grams = 30, Max = 12, Food = 2, Usable = true, Price = 1, SemiPrice = 1, FullPrice = 1 },

            // Cyber Bar NEXO 6: bibite della casa (si vendono al bancone, non nei negozi generali)
            new ItemDef { Name = "nexo_lager", Label = "NEXO Lager", Grams = 500, Max = 10, Water = 32, Usable = true },
            new ItemDef { Name = "nexo_classic", Label = "NEXO Classic", Grams = 500, Max = 10, Water = 30, Usable = true },
            new ItemDef { Name = "nexo_ipa", Label = "NEXO IPA", Grams = 500, Max = 10, Water = 28, Usable = true },
            new ItemDef { Name = "nexo_sunrise", Label = "NEXO Sunrise", Grams = 300, Max = 10, Water = 24, Usable = true },
            new ItemDef { Name = "nexo_power", Label = "NEXO Power", Grams = 350, Max = 10, Water = 20, Food = 5, Usable = true },
            new ItemDef { Name = "nexo_ice", Label = "NEXO Ice", Grams = 350, Max = 10, Water = 28, Usable = true },
            new ItemDef { Name = "nexo_milk", Label = "NEXO Milk", Grams = 350, Max = 10, Water = 22, Food = 8, Usable = true },
            new ItemDef { Name = "nexo_energy", Label = "NEXO Energy", Grams = 300, Max = 10, Water = 15, Usable = true },
            new ItemDef { Name = "nexo_juice", Label = "NEXO Juice", Grams = 350, Max = 10, Water = 26, Usable = true },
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
            bool own = limit == 0 && bag.Length == Slots; // i posti dell'equipaggiamento prendono solo il loro oggetto
            if (slot >= 0 && slot < bag.Length && bag[slot] == null && count <= def.Max && (!own || BagLayout.Allows(slot, def))) { bag[slot] = new ItemStack { Def = def, Count = count, Meta = meta }; return true; }
            foreach (var s in bag.Where(s => s != null && s.Def == def && s.Meta == meta))
            {
                int n = Math.Min(count, Math.Max(0, def.Max - s.Count));
                s.Count += n;
                count -= n;
            }
            for (int i = 0; i < bag.Length && count > 0; i++)
            {
                if (bag[i] != null || own && !BagLayout.Allows(i, def)) continue;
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
            bool own = limit == 0 && bag.Length == Slots;
            return bag.Select((s, i) => s == null ? own && !BagLayout.Allows(i, def) ? 0L : (long)def.Max : s.Def == def && s.Meta == meta ? Math.Max(0, def.Max - s.Count) : 0L).Sum() >= count;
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
