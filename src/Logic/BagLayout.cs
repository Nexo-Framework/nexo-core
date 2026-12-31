using System;
using System.Collections.Generic;
using System.Linq;

namespace Nexo
{
    /// <summary>
    /// Come si divide la borsa del giocatore: posti 0-5 tasche (tasti da 1 a 6), 6-35 zaino, 36-39 equipaggiamento.
    /// L'archivio resta una lista di 40 posti: borse salvate, negozi, lavori e script di altri continuano a funzionare.
    /// </summary>
    internal static class BagLayout
    {
        public const int Pockets = 6, GearFrom = 36;
        /// <summary>Che cosa va in ogni posto dell'equipaggiamento: telefono, radio, documenti, portafoglio. Gli stessi in web/src/modules/inventory/rules.ts.</summary>
        private static readonly string[][] Gear = { new[] { "phone" }, new[] { "radio" }, new[] { "id_card", "documents" }, new[] { "wallet" } };

        /// <summary>Vale solo per la borsa di un giocatore: depositi e bauli accettano tutto ovunque.</summary>
        public static bool Allows(int slot, ItemDef def) => slot < GearFrom || slot >= GearFrom + Gear.Length || def == null || Gear[slot - GearFrom].Contains(def.Name);

        /// <summary>Oggetti messi li' prima che esistesse l'equipaggiamento: vanno nel primo posto libero. Se non ce n'e', restano dove sono.</summary>
        public static void Tidy(ItemStack[] bag)
        {
            for (int i = GearFrom; i < bag.Length; i++)
            {
                if (bag[i] == null || Allows(i, bag[i].Def)) continue;
                int free = FreeSlot(bag, bag[i].Def);
                if (free < 0) continue;
                bag[free] = bag[i];
                bag[i] = null;
            }
        }

        /// <summary>Prima lo zaino, poi le tasche; -1 = tutto pieno.</summary>
        private static int FreeSlot(ItemStack[] bag, ItemDef def)
        {
            for (int i = Pockets; i < bag.Length; i++) if (bag[i] == null && Allows(i, def)) return i;
            for (int i = 0; i < Pockets && i < bag.Length; i++) if (bag[i] == null) return i;
            return -1;
        }

        /// <summary>Unisce i pezzi uguali e li mette in fila per tipo, tra i posti from (compreso) e to (escluso).</summary>
        public static void Sort(ItemStack[] bag, int from, int to)
        {
            var list = new List<ItemStack>();
            for (int i = from; i < to; i++)
            {
                var it = bag[i];
                bag[i] = null;
                if (it == null) continue;
                foreach (var o in list.Where(o => o.Def == it.Def && o.Meta == it.Meta && o.Count < o.Def.Max))
                {
                    int n = Math.Min(it.Count, o.Def.Max - o.Count);
                    o.Count += n;
                    if ((it.Count -= n) == 0) break;
                }
                if (it.Count > 0) list.Add(it);
            }
            int at = from;
            foreach (var it in list.OrderBy(o => Rank(o.Def)).ThenBy(o => o.Def.Name, StringComparer.Ordinal).ThenByDescending(o => o.Count)) bag[at++] = it;
        }

        public static int PocketWeight(ItemStack[] bag) => bag.Take(Pockets).Sum(s => s == null ? 0 : s.Def.Grams * s.Count);

        /// <summary>Tasche troppo piene: gli ultimi oggetti passano nello zaino finche' il peso rientra o finche' c'e' un posto libero.</summary>
        public static void Relieve(ItemStack[] bag, int max)
        {
            for (int i = Pockets - 1; i >= 0 && PocketWeight(bag) > max; i--)
            {
                if (bag[i] == null) continue;
                int free = FreeSlot(bag, bag[i].Def);
                if (free < Pockets) return;
                bag[free] = bag[i];
                bag[i] = null;
            }
        }

        private static int Rank(ItemDef d) { int i = Array.IndexOf(Items.All, d); return i < 0 ? int.MaxValue : i; }

        /// <summary>Rimette in borsa quello che era in mano, senza guardare il peso: era gia' addosso. Restituisce quanti pezzi non hanno trovato posto.</summary>
        public static int PutBack(ItemStack[] bag, ItemStack it)
        {
            int left = it.Count;
            foreach (var s in bag.Where(s => s != null && s.Def == it.Def && s.Meta == it.Meta))
            {
                int n = Math.Min(left, Math.Max(0, s.Def.Max - s.Count));
                s.Count += n;
                left -= n;
            }
            if (left == 0) return 0;
            int free = FreeSlot(bag, it.Def);
            if (free < 0) return left;
            bag[free] = new ItemStack { Def = it.Def, Count = left, Meta = it.Meta };
            return 0;
        }

        public static ItemStack[] Copy(ItemStack[] l) => l.Select(i => i == null ? null : new ItemStack { Def = i.Def, Count = i.Count, Meta = i.Meta }).ToArray();

        internal sealed class Part { public int Slot, Count; public string Name; }

        /// <summary>"posto:quantita':oggetto,posto:quantita':oggetto"; null se il testo non va bene.</summary>
        public static List<Part> Parse(string text)
        {
            var list = new List<Part>();
            foreach (string t in (text ?? "").Split(','))
            {
                var p = t.Split(':');
                if (p.Length != 3 || !int.TryParse(p[0], out int slot) || !int.TryParse(p[1], out int count) || slot < 0 || slot >= Items.Slots || count < 1 || list.Count >= Items.Slots || list.Any(o => o.Slot == slot)) return null;
                list.Add(new Part { Slot = slot, Count = count, Name = p[2] });
            }
            return list;
        }

        /// <summary>Passa piu' oggetti da una borsa all'altra: tutti o nessuno. Restituisce null se e' andata bene, altrimenti il motivo.</summary>
        public static string Transfer(ref ItemStack[] from, ref ItemStack[] to, List<Part> parts)
        {
            if (parts == null || parts.Count == 0) return L.T("Scegli almeno un oggetto");
            var x = Copy(from);
            var y = Copy(to);
            foreach (var p in parts)
            {
                var it = x[p.Slot];
                if (it == null || it.Def.Name != p.Name || it.Count < p.Count) return L.T("L'oggetto non è più lì");
                if (it.Def.Keep) return L.T("Questo oggetto resta con te");
                if ((it.Count -= p.Count) == 0) x[p.Slot] = null;
            }
            // Gli zaini per primi: fanno posto al resto.
            var old = from;
            foreach (var p in parts.OrderByDescending(p => old[p.Slot].Def.ExtraGrams))
                if (!Items.Add(y, old[p.Slot].Def, p.Count, old[p.Slot].Meta)) return L.T("L'altra persona non ha posto, o porterebbe troppo peso");
            if (Items.Weight(x) > Items.MaxWeight(x) && Items.MaxWeight(x) < Items.MaxWeight(from)) return L.T("Senza lo zaino porteresti troppo peso");
            from = x;
            to = y;
            return null;
        }
    }
}
