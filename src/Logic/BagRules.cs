using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>
    /// Regole dell'inventario che si accendono modalita' per modalita' (ench_core/data/borsa.txt) o dal laboratorio della lobby:
    /// scoperta graduale di quello che c'e' in un contenitore e peso massimo delle sole Tasche.
    /// </summary>
    internal sealed class BagRules
    {
        public bool Discover;
        /// <summary>Grammi che reggono le Tasche; 0 = conta solo il peso totale.</summary>
        public int PocketGrams;

        public static readonly BagRules None = new BagRules();
        /// <summary>Quanto ci vuole a guardare un oggetto, come in ENCH 2; i valori preziosi chiedono di piu'.</summary>
        public const int LookMs = 400, RareMs = 1200;
        private static readonly HashSet<string> Rare = new HashSet<string> { "money_case", "gold_bar", "diamond" };

        /// <summary>Righe "modalita' | scoperta si/no | kg delle tasche".</summary>
        public static Dictionary<string, BagRules> Parse(string text, List<string> errors)
        {
            var all = new Dictionary<string, BagRules>();
            foreach (string raw in (text ?? "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var p = line.Split('|').Select(x => x.Trim()).ToArray();
                if (p.Length != 3 || p[0].Length == 0 || p[1] != "si" && p[1] != "no" || !double.TryParse(p[2].Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double kg) || kg > 1000) { errors.Add(line); continue; }
                all[p[0]] = new BagRules { Discover = p[1] == "si", PocketGrams = (int)Math.Round(kg * 1000) };
            }
            return all;
        }

        // ------------------------------------------------------------------ scoperta: "known" sono i posti gia' guardati, come "posto:oggetto"; null = regola spenta
        private static string Key(int slot, ItemStack it) => slot + ":" + it.Def.Name;

        public static bool Hidden(ItemStack[] box, HashSet<string> known, int slot) => known != null && slot >= 0 && slot < box.Length && box[slot] != null && !known.Contains(Key(slot, box[slot]));

        public static int MsOf(ItemStack it) => Rare.Contains(it.Def.Name) ? RareMs : LookMs;

        public static void Look(ItemStack[] box, HashSet<string> known, int slot) { if (box[slot] != null) known.Add(Key(slot, box[slot])); }

        /// <summary>Dopo una mossa del giocatore: quello che ha messo o spostato lui lo conosce gia'. I posti svuotati si dimenticano.</summary>
        private static void Learn(ItemStack[] before, ItemStack[] after, HashSet<string> known)
        {
            if (known == null || ReferenceEquals(before, after)) return;
            for (int i = 0; i < after.Length; i++)
            {
                string old = i < before.Length ? before[i]?.Def.Name : null;
                if (old == after[i]?.Def.Name) continue;
                if (old != null) known.Remove(Key(i, before[i]));
                if (after[i] != null) known.Add(Key(i, after[i]));
            }
        }

        /// <summary>Ordina il contenitore; con oggetti ancora da guardare non si puo'. Restituisce il motivo del no, o null.</summary>
        public static string Sort(Stash box, HashSet<string> known)
        {
            if (known != null && Enumerable.Range(0, box.Bag.Length).Any(i => Hidden(box.Bag, known, i))) return L.T("Prima guarda che cosa c'è dentro");
            BagLayout.Sort(box.Bag, 0, box.Bag.Length);
            if (known == null) return null;
            known.Clear();
            for (int i = 0; i < box.Bag.Length; i++) Look(box.Bag, known, i);
            return null;
        }

        // ------------------------------------------------------------------ mosse
        /// <summary>Stash.Move con in piu' le regole della modalita'. box puo' mancare se si resta nella borsa. Tutto o niente: null = fatto, altrimenti il motivo.</summary>
        public static string Put(ref ItemStack[] bag, Stash box, HashSet<string> known, int pocketGrams, bool fromBox, int from, bool toBox, int to, int count)
        {
            var oldBox = box?.Bag;
            if (fromBox && Hidden(oldBox, known, from) || toBox && Hidden(oldBox, known, to)) return L.T("Prima guarda che cos'è");
            var a = fromBox ? oldBox : bag;
            var b = toBox ? oldBox : bag;
            string error = Stash.Move(ref a, fromBox ? box.Limit : 0, from, ref b, toBox ? box.Limit : 0, to, count);
            if (error != null) return error;
            var mine = !fromBox ? a : !toBox ? b : bag;
            if (pocketGrams > 0 && !ReferenceEquals(mine, bag))
            {
                if (to < 0) BagLayout.Relieve(mine, pocketGrams);
                int now = BagLayout.PocketWeight(mine);
                if (now > pocketGrams && now > BagLayout.PocketWeight(bag)) return L.T("Le Tasche reggono al massimo {0} kg", (pocketGrams / 1000.0).ToString("0.##", L.Culture));
            }
            bag = mine;
            if (!fromBox && !toBox) return null;
            box.Bag = fromBox ? a : b;
            Learn(oldBox, box.Bag, known);
            return null;
        }
    }
}
