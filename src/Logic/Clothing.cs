using System;
using System.Collections.Generic;
using System.Globalization;

namespace Nexo
{
    /// <summary>Un tipo di capo del negozio di abbigliamento: dove sta in Look, se e' un accessorio e se si puo' togliere.</summary>
    internal sealed class ClothingSlot
    {
        public string Id;
        public string Label { get => L.T(_label); set => _label = value; }
        private string _label;
        public int Index;
        public bool Prop, None;
    }

    /// <summary>Un capo cambiato rispetto a quello indossato (per l'acquisto del completo).</summary>
    internal sealed class ClothingChange
    {
        public ClothingSlot Slot;
        public int Model, Variant, Price;
    }

    /// <summary>
    /// Negozio di abbigliamento (M5.1): i tipi sono i vestiti e gli accessori di Look (stesso ordine di CLOTHES
    /// in web/src/lib/look.ts), i prezzi stanno in data/abbigliamento.txt (tipo|prezzo_semi|prezzo_full).
    /// I modelli e le varianti sono quelli del personaggio (Look), quindi non serve un catalogo di numeri.
    /// </summary>
    internal sealed class ClothingBook
    {
        public static readonly ClothingSlot[] Slots =
        {
            new ClothingSlot { Id = "maglia", Label = "Maglia o giacca", Index = Look.Cloth + 10 },
            new ClothingSlot { Id = "sotto", Label = "Sotto la giacca", Index = Look.Cloth + 8 },
            new ClothingSlot { Id = "braccia", Label = "Braccia", Index = Look.Cloth },
            new ClothingSlot { Id = "pantaloni", Label = "Pantaloni", Index = Look.Cloth + 2 },
            new ClothingSlot { Id = "scarpe", Label = "Scarpe", Index = Look.Cloth + 4 },
            new ClothingSlot { Id = "collane", Label = "Collane e sciarpe", Index = Look.Cloth + 6 },
            new ClothingSlot { Id = "cappello", Label = "Cappello", Index = Look.Prop, Prop = true, None = true },
            new ClothingSlot { Id = "occhiali", Label = "Occhiali", Index = Look.Prop + 2, Prop = true, None = true },
            new ClothingSlot { Id = "orecchini", Label = "Orecchini", Index = Look.PropAt(2), Prop = true, None = true },
            new ClothingSlot { Id = "orologio", Label = "Orologio", Index = Look.PropAt(3), Prop = true, None = true },
            new ClothingSlot { Id = "bracciale", Label = "Bracciale", Index = Look.PropAt(4), Prop = true, None = true },
        };

        /// <summary>Prezzi di partenza (Semi RP, Full RP) se il file non c'e' o non ha la riga. 0 = non venduto.</summary>
        private static readonly Dictionary<string, int[]> Defaults = new Dictionary<string, int[]>
        {
            { "maglia", new[] { 20, 25 } },
            { "sotto", new[] { 10, 12 } },
            { "braccia", new[] { 8, 10 } },
            { "pantaloni", new[] { 25, 30 } },
            { "scarpe", new[] { 35, 45 } },
            { "collane", new[] { 15, 20 } },
            { "cappello", new[] { 12, 15 } },
            { "occhiali", new[] { 12, 15 } },
            { "orecchini", new[] { 15, 20 } },
            { "orologio", new[] { 40, 50 } },
            { "bracciale", new[] { 20, 25 } },
        };

        private readonly Dictionary<string, int[]> _prices = new Dictionary<string, int[]>();
        private readonly HashSet<string> _seen = new HashSet<string>();
        public readonly List<string> Errors = new List<string>();

        public ClothingBook()
        {
            foreach (var kv in Defaults) _prices[kv.Key] = new[] { kv.Value[0], kv.Value[1] };
        }

        public static ClothingBook Default() => new ClothingBook();

        public static ClothingSlot Find(string id)
        {
            foreach (var s in Slots) if (s.Id == id) return s;
            return null;
        }

        public int PriceIn(string mode, string id)
        {
            if (!Ev.IsRp(mode) || string.IsNullOrEmpty(id) || !_prices.TryGetValue(id, out var p)) return 0;
            return mode == Ev.RpFull ? p[1] : p[0];
        }

        /// <summary>Legge tipo|prezzo_semi|prezzo_full. Un tipo senza riga tiene il prezzo predefinito; 0 = non venduto in quella modalita'.</summary>
        public static ClothingBook Parse(string text)
        {
            var book = new ClothingBook();
            foreach (string raw in (text ?? "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var p = line.Split('|');
                if (p.Length != 3) { book.Errors.Add(L.T("riga non valida: {0}", line)); continue; }
                string id = L.Word(p[0].Trim().ToLowerInvariant());
                if (Find(id) == null) { book.Errors.Add(L.T("tipo sconosciuto: {0}", p[0].Trim())); continue; }
                if (!Price(p[1], out int semi) || !Price(p[2], out int full)) { book.Errors.Add(L.T("prezzo non valido: {0}", line)); continue; }
                if (!book._seen.Add(id)) { book.Errors.Add(L.T("tipo ripetuto: {0}", id)); continue; }
                book._prices[id] = new[] { semi, full };
            }
            return book;
        }

        private static bool Price(string raw, out int value)
        {
            value = 0;
            return int.TryParse((raw ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value >= 0 && value <= 1000000;
        }
    }

    /// <summary>Regole del negozio di abbigliamento: pezzo singolo ("tipo|modello|variante") e completo (differenze con l'anteprima).</summary>
    internal static class ClothingRules
    {
        public static bool TryParsePiece(string text, out string id, out int model, out int variant)
        {
            id = ""; model = 0; variant = 0;
            var p = (text ?? "").Split('|');
            if (p.Length != 3) return false;
            id = p[0].Trim().ToLowerInvariant();
            return id.Length > 0 && ClothingBook.Find(id) != null
                && int.TryParse(p[1].Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out model)
                && int.TryParse(p[2].Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out variant);
        }

        /// <summary>Modello e variante validi per il tipo (togliere un accessorio = modello -1 e variante 0).</summary>
        public static bool Valid(ClothingSlot slot, int model, int variant)
        {
            if (slot == null || variant < 0 || variant > 63) return false;
            if (model < 0) return slot.None && variant == 0;
            return model <= 2000 && Look.Valid(slot.Index, model) && Look.Valid(slot.Index + 1, variant);
        }

        public static void Apply(int[] look, ClothingSlot slot, int model, int variant)
        {
            look[slot.Index] = model;
            look[slot.Index + 1] = model < 0 ? 0 : variant;
        }

        /// <summary>
        /// Confronta il look indossato con l'anteprima: elenca i capi cambiati e il totale da pagare.
        /// false se un capo cambiato non e' valido o non e' in vendita in questa modalita'.
        /// </summary>
        public static bool Diff(int[] current, int[] preview, ClothingBook book, string mode, out List<ClothingChange> changes, out long total)
        {
            changes = new List<ClothingChange>();
            total = 0;
            if (current == null || preview == null || book == null) return false;
            foreach (var slot in ClothingBook.Slots)
            {
                int model = preview[slot.Index], variant = model < 0 ? 0 : preview[slot.Index + 1];
                int curModel = current[slot.Index], curVariant = curModel < 0 ? 0 : current[slot.Index + 1];
                if (model == curModel && variant == curVariant) continue;
                if (!Valid(slot, model, variant)) return false;
                int price = book.PriceIn(mode, slot.Id);
                if (price <= 0) return false;
                changes.Add(new ClothingChange { Slot = slot, Model = model, Variant = variant, Price = price });
                total += price;
            }
            return true;
        }
    }
}
