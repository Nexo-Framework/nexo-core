using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Un contenitore: deposito, baule, cruscotto. Solo dati e regole; chi puo' aprirlo e da dove lo decide ench_core.</summary>
    internal sealed class Stash
    {
        public const int MaxSlots = 200, MaxGrams = 100000000;

        public string Id, Label;
        public int Limit;
        /// <summary>true = sparisce con l'auto, non si salva.</summary>
        public bool Temporary;
        public ItemStack[] Bag = new ItemStack[0];

        public bool Empty => Bag.All(i => i == null);

        /// <summary>Gli id finiscono nell'archivio e nei comandi: niente caratteri strani, lunghezza limitata.</summary>
        public static bool ValidId(string id) => !string.IsNullOrEmpty(id) && id.Length <= 100 && id.All(c => c >= ' ' && c < 127 && c != '|') && id.Trim() == id;

        /// <summary>Cambia nome e misure. Rimpicciolendo, i posti ancora occupati restano: non si perde mai niente.</summary>
        public Stash Shape(string label, int slots, int limit)
        {
            Label = string.IsNullOrEmpty(label) ? Id : label.Length > 60 ? label.Substring(0, 60) : label;
            Limit = Math.Max(1, Math.Min(MaxGrams, limit));
            int last = Array.FindLastIndex(Bag, i => i != null) + 1;
            Array.Resize(ref Bag, Math.Max(last, Math.Max(1, Math.Min(MaxSlots, slots))));
            return this;
        }

        // Formato: 1|posti|grammi|nome|oggetti
        public string Pack() => string.Format(CultureInfo.InvariantCulture, "1|{0}|{1}|{2}|{3}", Bag.Length, Limit, Items.Esc(Label), Items.Pack(Bag));

        public static Stash Unpack(string id, string text)
        {
            var p = (text ?? "").Split('|');
            if (p.Length != 5 || p[0] != "1" || !int.TryParse(p[1], out int slots) || !int.TryParse(p[2], out int limit)) return null;
            slots = Math.Max(1, Math.Min(MaxSlots, slots));
            return new Stash { Id = id, Label = Items.Unesc(p[3]), Limit = limit, Bag = Items.Unpack(p[4], slots) };
        }

        /// <summary>
        /// Sposta "count" pezzi da un posto a un altro, anche tra borsa e deposito. Tutto o niente: lavora su copie e le consegna solo se i conti tornano.
        /// to = -1: dove c'e' posto (in quel caso sposta quanti ne entrano). limit = 0 per la borsa di un giocatore.
        /// Restituisce null se e' andata bene, altrimenti il motivo da mostrare.
        /// </summary>
        public static string Move(ref ItemStack[] a, int limitA, int from, ref ItemStack[] b, int limitB, int to, int count)
        {
            bool same = ReferenceEquals(a, b);
            if (from < 0 || from >= a.Length || to < -1 || to >= b.Length || (same && (to == from || to == -1)) || a[from] == null) return L.T("Spostamento non valido");
            var x = Copy(a);
            var y = same ? x : Copy(b);
            var it = x[from];
            if (count <= 0 || count > it.Count) count = it.Count;
            bool toBox = !same && limitB > 0;
            if (toBox && it.Def.Keep) return L.T("Questo oggetto resta con te");
            if (to >= 0 && (limitB == 0 && !BagLayout.Allows(to, it.Def) || limitA == 0 && y[to] != null && !BagLayout.Allows(from, y[to].Def))) return L.T("Qui va solo il suo oggetto");

            if (to == -1)
            {
                // Quanti ne entrano: il peso e i posti calano insieme, quindi si cerca il numero piu' grande.
                int lo = 0, hi = count;
                while (lo < hi) { int mid = lo + (hi - lo + 1) / 2; if (Items.Fits(y, it.Def, mid, it.Meta, limitB)) lo = mid; else hi = mid - 1; }
                if (lo == 0) return Full(toBox);
                Items.Add(y, it.Def, lo, it.Meta, -1, limitB);
                if ((it.Count -= lo) == 0) x[from] = null;
            }
            else if (y[to] == null)
            {
                if (count == it.Count) { x[from] = null; y[to] = it; }
                else { it.Count -= count; y[to] = new ItemStack { Def = it.Def, Count = count, Meta = it.Meta }; }
            }
            else if (y[to].Def == it.Def && y[to].Meta == it.Meta && y[to].Count < it.Def.Max)
            {
                int n = Math.Min(count, it.Def.Max - y[to].Count);
                y[to].Count += n;
                if ((it.Count -= n) == 0) x[from] = null;
            }
            else
            {
                if (count != it.Count) return L.T("Quel posto è occupato");
                if (!same && limitA > 0 && y[to].Def.Keep) return L.T("Questo oggetto resta con te");
                x[from] = y[to];
                y[to] = it;
            }

            if (!same)
            {
                if (!Holds(a, x, limitA)) return limitA == 0 && Items.MaxWeight(x) < Items.MaxWeight(a) ? L.T("Senza lo zaino porteresti troppo peso") : Full(limitA > 0);
                if (!Holds(b, y, limitB)) return Full(toBox);
            }
            a = x;
            b = y;
            return null;
        }

        private static string Full(bool box) => box ? L.T("Qui non c'è posto, o pesa troppo") : L.T("Non hai posto, o porteresti troppo peso");

        /// <summary>Chi era già troppo carico puo' solo alleggerirsi.</summary>
        private static bool Holds(ItemStack[] before, ItemStack[] after, int limit)
        {
            int w = Items.Weight(after);
            if (w <= (limit > 0 ? limit : Items.MaxWeight(after))) return true;
            return w <= Items.Weight(before) && (limit > 0 || Items.MaxWeight(after) >= Items.MaxWeight(before));
        }

        private static ItemStack[] Copy(ItemStack[] l) => l.Select(i => i == null ? null : new ItemStack { Def = i.Def, Count = i.Count, Meta = i.Meta }).ToArray();
    }

    /// <summary>Quanto tiene il baule di ogni auto: ench_core/data/bauli.txt. Righe "modello o tipo | posti | kg | posti cruscotto | kg cruscotto".</summary>
    internal sealed class TrunkBook
    {
        public sealed class Size { public int Slots, Kg, GloveSlots, GloveKg; }
        private readonly Dictionary<string, Size> _all = new Dictionary<string, Size>(StringComparer.OrdinalIgnoreCase);
        public readonly List<string> Errors = new List<string>();

        public static TrunkBook Parse(string text)
        {
            var book = new TrunkBook();
            foreach (string raw in (text ?? "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var p = line.Split('|').Select(x => x.Trim()).ToArray();
                var n = new int[4];
                bool ok = p.Length == 5 && p[0].Length > 0;
                for (int i = 0; ok && i < 4; i++) ok = int.TryParse(p[i + 1], out n[i]) && n[i] >= 0 && n[i] <= 100000;
                if (!ok) { book.Errors.Add(line); continue; }
                book._all[p[0]] = new Size { Slots = Math.Min(Stash.MaxSlots, n[0]), Kg = n[1], GloveSlots = Math.Min(Stash.MaxSlots, n[2]), GloveKg = n[3] };
            }
            return book;
        }

        public IEnumerable<string> Names => _all.Keys;
        public Size Get(string name) => name != null && _all.TryGetValue(name, out var s) ? s : null;
    }
}
