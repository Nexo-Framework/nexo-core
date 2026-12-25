using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Un punto di attività (M8): raccolta (oggetto, quantità, cooldown, tetto orario), stazione o mercato nero.</summary>
    internal sealed class ActivitySpot
    {
        public string Id, Kind, Name, StationType = "", Item = "";
        public Place At;
        public int Qty, Cooldown, Cap;
    }

    internal sealed class RecipeInput
    {
        public string Item = "";
        public int Count;
    }

    internal sealed class CraftRecipe
    {
        public string Id = "", Station = "", Name = "";
        public List<RecipeInput> Inputs = new List<RecipeInput>();
        public string OutputItem = "";
        public int OutputCount, Seconds, Cost;
    }

    /// <summary>
    /// Attività (M8): punti, ricette e prezzi da data/attivita.txt. Righe:
    ///   raccolta|id|nome|oggetto|quantita|cooldown_secondi|tetto_ora|x,y,z,dir
    ///   stazione|id|tipo|nome|x,y,z,dir
    ///   ricetta|id|stazione|nome|ingredienti(oggetto:quantita, ...)|risultato(oggetto:quantita)|secondi|costo
    ///   mercato|id|nome|x,y,z,dir
    ///   prezzo|oggetto|prezzo
    /// </summary>
    internal sealed class ActivityBook
    {
        public readonly List<ActivitySpot> Spots = new List<ActivitySpot>();
        public readonly List<CraftRecipe> Recipes = new List<CraftRecipe>();
        public readonly Dictionary<string, int> Prices = new Dictionary<string, int>();
        public readonly List<string> Errors = new List<string>();

        public static bool ValidId(string id)
            => !string.IsNullOrEmpty(id) && id.Length <= 24 && id.All(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_');

        private static bool Token(string s, int max)
            => !string.IsNullOrEmpty(s) && s.Length <= max && s.All(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_');

        public ActivitySpot Spot(string id) => id != null ? Spots.FirstOrDefault(s => s.Id == id) : null;
        public CraftRecipe Recipe(string id) => id != null ? Recipes.FirstOrDefault(r => r.Id == id) : null;
        public IEnumerable<CraftRecipe> RecipesAt(string station) => Recipes.Where(r => r.Station == station);
        public int PriceOf(string item) => item != null && Prices.TryGetValue(item, out int p) ? p : 0;

        public static ActivityBook Parse(string text)
        {
            var book = new ActivityBook();
            var ids = new HashSet<string>();
            int lineNo = 0;
            foreach (string raw in (text ?? "").Split('\n'))
            {
                lineNo++;
                string line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                var p = line.Split('|').Select(x => x.Trim()).ToArray();
                string kind = L.Word(p[0].ToLowerInvariant());
                string where = L.T("riga {0}: ", lineNo);
                if (kind == "raccolta")
                {
                    if (p.Length != 8) { book.Errors.Add(L.T("{0}servono raccolta|id|nome|oggetto|quantita|cooldown|tetto_ora|x,y,z,dir", where)); continue; }
                    if (!ValidId(p[1]) || !ids.Add(p[1])) { book.Errors.Add(L.T("{0}id non valido o ripetuto: {1}", where, p[1])); continue; }
                    string name = CleanName(p[2]);
                    if (name.Length < 1) { book.Errors.Add(L.T("{0}nome non valido", where)); continue; }
                    string item = p[3].ToLowerInvariant();
                    var def = Items.Get(item);
                    if (def == null) { book.Errors.Add(L.T("{0}oggetto sconosciuto: {1}", where, p[3])); continue; }
                    if (!int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int qty) || qty < 1 || qty > 20) { book.Errors.Add(L.T("{0}quantita tra 1 e 20", where)); continue; }
                    if (!int.TryParse(p[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int cooldown) || cooldown < 5 || cooldown > 3600) { book.Errors.Add(L.T("{0}cooldown tra 5 e 3600 secondi", where)); continue; }
                    if (!int.TryParse(p[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int cap) || cap < qty || cap > 1000) { book.Errors.Add(L.T("{0}tetto orario tra la quantita e 1000", where)); continue; }
                    if (!Place.TryParse(p[7], out var at)) { book.Errors.Add(L.T("{0}posizione non valida: {1}", where, p[7])); continue; }
                    book.Spots.Add(new ActivitySpot { Id = p[1], Kind = "raccolta", Name = name, Item = def.Name, Qty = qty, Cooldown = cooldown, Cap = cap, At = at });
                }
                else if (kind == "stazione")
                {
                    if (p.Length != 5) { book.Errors.Add(L.T("{0}servono stazione|id|tipo|nome|x,y,z,dir", where)); continue; }
                    if (!ValidId(p[1]) || !ids.Add(p[1])) { book.Errors.Add(L.T("{0}id non valido o ripetuto: {1}", where, p[1])); continue; }
                    if (!Token(p[2], 24)) { book.Errors.Add(L.T("{0}tipo di stazione non valido: {1}", where, p[2])); continue; }
                    string name = CleanName(p[3]);
                    if (name.Length < 1) { book.Errors.Add(L.T("{0}nome non valido", where)); continue; }
                    if (!Place.TryParse(p[4], out var at)) { book.Errors.Add(L.T("{0}posizione non valida: {1}", where, p[4])); continue; }
                    book.Spots.Add(new ActivitySpot { Id = p[1], Kind = "stazione", Name = name, StationType = p[2], At = at });
                }
                else if (kind == "mercato")
                {
                    if (p.Length != 4) { book.Errors.Add(L.T("{0}servono mercato|id|nome|x,y,z,dir", where)); continue; }
                    if (!ValidId(p[1]) || !ids.Add(p[1])) { book.Errors.Add(L.T("{0}id non valido o ripetuto: {1}", where, p[1])); continue; }
                    string name = CleanName(p[2]);
                    if (name.Length < 1) { book.Errors.Add(L.T("{0}nome non valido", where)); continue; }
                    if (!Place.TryParse(p[3], out var at)) { book.Errors.Add(L.T("{0}posizione non valida: {1}", where, p[3])); continue; }
                    book.Spots.Add(new ActivitySpot { Id = p[1], Kind = "mercato", Name = name, At = at });
                }
                else if (kind == "ricetta")
                {
                    if (p.Length != 8) { book.Errors.Add(L.T("{0}servono ricetta|id|stazione|nome|ingredienti|risultato|secondi|costo", where)); continue; }
                    if (!ValidId(p[1]) || !ids.Add(p[1])) { book.Errors.Add(L.T("{0}id non valido o ripetuto: {1}", where, p[1])); continue; }
                    if (!Token(p[2], 24)) { book.Errors.Add(L.T("{0}stazione non valida: {1}", where, p[2])); continue; }
                    string name = CleanName(p[3]);
                    if (name.Length < 1) { book.Errors.Add(L.T("{0}nome non valido", where)); continue; }
                    var recipe = new CraftRecipe { Id = p[1], Station = p[2], Name = name };
                    bool ok = true;
                    foreach (string part in p[4].Split(','))
                    {
                        var kv = part.Trim().Split(':');
                        if (kv.Length != 2) { ok = false; break; }
                        var def = Items.Get(kv[0].Trim().ToLowerInvariant());
                        if (def == null || !int.TryParse(kv[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int need) || need < 1 || need > 100 || recipe.Inputs.Count >= 4) { ok = false; break; }
                        if (recipe.Inputs.Any(x => x.Item == def.Name)) { ok = false; break; }
                        recipe.Inputs.Add(new RecipeInput { Item = def.Name, Count = need });
                    }
                    if (!ok || recipe.Inputs.Count == 0) { book.Errors.Add(L.T("{0}ingredienti non validi: {1}", where, p[4])); continue; }
                    var outP = p[5].Split(':');
                    var outDef = outP.Length == 2 ? Items.Get(outP[0].Trim().ToLowerInvariant()) : null;
                    if (outDef == null || !int.TryParse(outP[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int outQty) || outQty < 1 || outQty > 100)
                    { book.Errors.Add(L.T("{0}risultato non valido: {1}", where, p[5])); continue; }
                    if (!int.TryParse(p[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int seconds) || seconds < 1 || seconds > 300) { book.Errors.Add(L.T("{0}secondi tra 1 e 300", where)); continue; }
                    if (!int.TryParse(p[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out int cost) || cost < 0 || cost > 1000000) { book.Errors.Add(L.T("{0}costo non valido: {1}", where, p[7])); continue; }
                    recipe.OutputItem = outDef.Name; recipe.OutputCount = outQty; recipe.Seconds = seconds; recipe.Cost = cost;
                    book.Recipes.Add(recipe);
                }
                else if (kind == "prezzo")
                {
                    if (p.Length != 3) { book.Errors.Add(L.T("{0}servono prezzo|oggetto|prezzo", where)); continue; }
                    string item = p[1].ToLowerInvariant();
                    var def = Items.Get(item);
                    if (def == null) { book.Errors.Add(L.T("{0}oggetto sconosciuto: {1}", where, p[1])); continue; }
                    if (book.Prices.ContainsKey(def.Name)) { book.Errors.Add(L.T("{0}prezzo ripetuto per {1}", where, def.Name)); continue; }
                    if (!int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int price) || price < 1 || price > 1000000) { book.Errors.Add(L.T("{0}prezzo non valido: {1}", where, p[2])); continue; }
                    book.Prices[def.Name] = price;
                }
                else book.Errors.Add(L.T("{0}tipo di riga sconosciuto: {1}", where, p[0]));
            }
            var stations = new HashSet<string>(book.Spots.Where(s => s.Kind == "stazione").Select(s => s.StationType));
            foreach (var r in book.Recipes.Where(r => !stations.Contains(r.Station)).ToArray())
            {
                book.Errors.Add(L.T("ricetta {0}: stazione senza punti: {1}", r.Id, r.Station));
                book.Recipes.Remove(r);
            }
            return book;
        }

        private static string CleanName(string s)
        {
            string name = (s ?? "").Replace("|", " ").Replace(";", " ");
            return L.T(name.Length > 40 ? name.Substring(0, 40) : name);
        }
    }

    /// <summary>Regole pure della preparazione: ingredienti mancanti e posto per il risultato.</summary>
    internal static class CraftRules
    {
        /// <summary>Testo per il giocatore sul primo ingrediente che manca, oppure null se ci sono tutti.</summary>
        public static string Missing(ItemStack[] bag, CraftRecipe recipe)
        {
            if (bag == null || recipe == null) return L.T("Ricetta non valida");
            foreach (var need in recipe.Inputs)
            {
                int have = Items.Count(bag, need.Item);
                if (have < need.Count)
                {
                    var def = Items.Get(need.Item);
                    return L.T("Ti serve: {0} x{1} (ne hai {2})", (def != null ? def.Label ?? need.Item : need.Item), need.Count, have);
                }
            }
            return null;
        }

        /// <summary>true se, tolti gli ingredienti, il risultato entra nella borsa (posti e peso).</summary>
        public static bool OutputFits(ItemStack[] bag, CraftRecipe recipe)
        {
            if (bag == null || recipe == null) return false;
            var copy = new ItemStack[bag.Length];
            for (int i = 0; i < bag.Length; i++)
                if (bag[i] != null) copy[i] = new ItemStack { Def = bag[i].Def, Count = bag[i].Count, Meta = bag[i].Meta };
            foreach (var need in recipe.Inputs) if (!Items.Remove(copy, need.Item, need.Count)) return false;
            var output = Items.Get(recipe.OutputItem);
            return output != null && Items.Add(copy, output, recipe.OutputCount);
        }
    }

    internal sealed class HarvestEntry
    {
        public long Time;
        public int Qty;
    }

    /// <summary>Regole pure della raccolta (M8): cooldown per personaggio e tetto orario (finestra di un'ora).</summary>
    internal static class HarvestRules
    {
        public const long HourMs = 3600000;

        /// <summary>Toglie dal registro le raccolte più vecchie di un'ora.</summary>
        public static void Prune(List<HarvestEntry> log, long now)
        {
            if (log != null) log.RemoveAll(e => now - e.Time >= HourMs);
        }

        /// <summary>Quanti pezzi si possono ancora raccogliere nell'ora (0..cap).</summary>
        public static int Remaining(List<HarvestEntry> log, long now, int cap)
        {
            int used = 0;
            if (log != null) foreach (var e in log) if (now - e.Time < HourMs) used += e.Qty;
            return Math.Max(0, cap - used);
        }

        /// <summary>Secondi che mancano alla prossima raccolta (0 = si può raccogliere).</summary>
        public static int CooldownLeft(List<HarvestEntry> log, long now, int cooldownSec)
        {
            if (log == null || log.Count == 0) return 0;
            long last = long.MinValue;
            foreach (var e in log) if (e.Time > last) last = e.Time;
            if (last == long.MinValue) return 0;
            long left = (long)cooldownSec * 1000 - (now - last);
            return left <= 0 ? 0 : (int)((left + 999) / 1000);
        }

        /// <summary>Raccolta consentita: fuori cooldown e senza superare il tetto orario.</summary>
        public static bool Allowed(List<HarvestEntry> log, long now, int cooldownSec, int capPerHour, int qty, out int waitSec, out string why)
        {
            why = null;
            waitSec = CooldownLeft(log, now, cooldownSec);
            if (waitSec > 0) { why = L.T("Aspetta ancora {0}{1} prima di raccogliere", waitSec, (waitSec == 1 ? L.T(" secondo") : L.T(" secondi"))); return false; }
            int left = Remaining(log, now, capPerHour);
            if (left < qty)
            {
                why = left <= 0 ? L.T("Hai raggiunto il tetto orario di raccolta: torna più tardi") : L.T("Nel tetto orario restano {0} pezzi: non basta per un'altra raccolta", left);
                return false;
            }
            return true;
        }
    }
}
