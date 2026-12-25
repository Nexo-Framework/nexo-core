using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Criminalità e attività (M8): punti di raccolta con cooldown e tetto orario, stazioni di preparazione con
    /// ricette (ingredienti, tempo, costo) e mercato nero che compra a prezzi di configurazione.
    /// Dati in data/attivita.txt; regole pure in Logic/Crime.cs. Furti e rapine restano fuori (M8.4).
    /// </summary>
    public sealed partial class ServerMain
    {
        private const float CrimeReach = 4.5f;

        private ActivityBook _activity = new ActivityBook();
        private readonly Dictionary<string, List<HarvestEntry>> _harvest = new Dictionary<string, List<HarvestEntry>>();

        private void AddCrimeRpc()
        {
            _rpc["crim:list"] = (s, text, n) => CrimList(s);
            _rpc["crim:raccogli"] = (s, text, n) => { Raccogli(s, text); return CrimList(s); };
            _rpc["crim:prepara"] = (s, text, n) => { Prepara(s, text); return CrimList(s); };
            _rpc["crim:vendi"] = (s, text, n) => { Vendi(s, text, n); return CrimList(s); };
        }

        private void LoadCrime()
        {
            _activity = ActivityBook.Parse(LoadResourceFile(GetCurrentResourceName(), "data/attivita.txt"));
            foreach (string e in _activity.Errors) Log(L.T("attivita.txt: {0}", e));
            _harvest.Clear();
            PublishActivities();
        }

        private void PublishActivities()
        {
            var inv = CultureInfo.InvariantCulture;
            var rows = _activity.Spots.Select(sp => sp.Id + "|" + sp.Kind + "|" + sp.Name.Replace("|", " ").Replace(";", " ")
                + "|" + string.Format(inv, "{0:0.0},{1:0.0},{2:0.0}", sp.At.X, sp.At.Y, sp.At.Z));
            GlobalState.Set(Ev.GlobalActivity, string.Join(";", rows), true);
        }

        private static string ItemLabel(string name)
        {
            var d = Items.Get(name);
            return d != null ? (d.Label ?? d.Name) : name;
        }

        private bool CanCrime(Session s, out string why)
        {
            why = null;
            if (!Ev.IsRp(s.Mode)) why = L.T("Le attività ci sono solo nell'RP");
            else if (!s.Alive) why = L.T("Non puoi farlo adesso");
            else if (s.Jailed) why = L.T("Sei in cella");
            return why == null;
        }

        private bool NearActivity(Session s, ActivitySpot spot, Place me)
            => spot != null && me.Distance(spot.At) <= CrimeReach && Math.Abs(spot.At.Z - me.Z) < 4f;

        /// <summary>Punto di attività più vicino entro il raggio (di un tipo preciso, se chiesto).</summary>
        private ActivitySpot NearActivity(Session s, string onlyKind = null)
        {
            var me = PlayerPlace(s.Id);
            ActivitySpot best = null;
            float bestD = CrimeReach;
            foreach (var spot in _activity.Spots)
            {
                if (onlyKind != null && spot.Kind != onlyKind) continue;
                if (!NearActivity(s, spot, me)) continue;
                float d = me.Distance(spot.At);
                if (d <= bestD) { best = spot; bestD = d; }
            }
            return best;
        }

        private List<HarvestEntry> HarvestLog(string cid)
        {
            if (!_harvest.TryGetValue(cid, out var log)) _harvest[cid] = log = new List<HarvestEntry>();
            return log;
        }

        private string CrimList(Session s)
        {
            bool open = CanCrime(s, out string why);
            long now = GetGameTimer();
            var spot = open ? NearActivity(s) : null;
            string spotJson = "null", harvestJson = "null", craftingJson = "null";
            var recipes = new List<string>();
            var sell = new List<string>();
            if (!string.IsNullOrEmpty(s.CraftId))
            {
                var cr = _activity.Recipe(s.CraftId);
                long leftMs = Math.Max(0, s.CraftUntil - now);
                craftingJson = Json.Obj("id", s.CraftId, "name", cr != null ? cr.Name : s.CraftId, "left", (int)Math.Ceiling(leftMs / 1000.0));
            }
            if (spot != null)
            {
                spotJson = Json.Obj("id", spot.Id, "kind", spot.Kind, "name", spot.Name);
                if (spot.Kind == "raccolta")
                {
                    var log = HarvestLog(s.Cid);
                    HarvestRules.Prune(log, now);
                    harvestJson = Json.Obj("item", spot.Item, "label", ItemLabel(spot.Item), "quantity", spot.Qty,
                        "cooldownLeft", HarvestRules.CooldownLeft(log, now, spot.Cooldown), "capLeft", HarvestRules.Remaining(log, now, spot.Cap),
                        "have", Items.Count(s.Bag, spot.Item));
                }
                else if (spot.Kind == "stazione")
                {
                    foreach (var r in _activity.RecipesAt(spot.StationType))
                    {
                        var inputs = r.Inputs.Select(i => Json.Obj("item", i.Item, "label", ItemLabel(i.Item), "need", i.Count, "have", Items.Count(s.Bag, i.Item))).ToList();
                        string rwhy = CraftRules.Missing(s.Bag, r);
                        if (rwhy == null && r.Cost > s.Cash + s.Bank) rwhy = L.T("Non hai abbastanza soldi: costa ${0}", r.Cost);
                        if (rwhy == null && !CraftRules.OutputFits(s.Bag, r)) rwhy = L.T("Non c'è posto nella borsa per il risultato");
                        if (rwhy == null && !string.IsNullOrEmpty(s.CraftId)) rwhy = L.T("Stai già preparando qualcosa");
                        recipes.Add(Json.Obj("id", r.Id, "name", r.Name, "seconds", r.Seconds, "cost", r.Cost, "inputs", Json.Arr(inputs),
                            "output", new Json.Raw(Json.Obj("item", r.OutputItem, "label", ItemLabel(r.OutputItem), "qty", r.OutputCount)),
                            "can", rwhy == null, "why", rwhy));
                    }
                }
                else if (spot.Kind == "mercato")
                {
                    foreach (var kv in _activity.Prices.OrderBy(x => x.Key))
                    {
                        int have = Items.Count(s.Bag, kv.Key);
                        sell.Add(Json.Obj("item", kv.Key, "label", ItemLabel(kv.Key), "price", kv.Value, "have", have, "can", have > 0));
                    }
                }
            }
            return Json.Obj("open", open, "why", why, "money", s.Cash + s.Bank, "spot", new Json.Raw(spotJson), "crafting", new Json.Raw(craftingJson),
                "harvest", new Json.Raw(harvestJson), "recipes", Json.Arr(recipes), "sell", Json.Arr(sell));
        }

        private void Raccogli(Session s, string text)
        {
            if (!CanCrime(s, out string why)) throw new UserError(why);
            if (!string.IsNullOrEmpty(s.CraftId)) throw new UserError(L.T("Stai preparando: aspetta che finisca"));
            string id = (text ?? "").Trim().ToLowerInvariant();
            var spot = id.Length == 0 ? NearActivity(s, "raccolta") : _activity.Spot(id);
            if (spot == null || spot.Kind != "raccolta") throw new UserError(L.T("Punto di raccolta non valido"));
            if (!NearActivity(s, spot, PlayerPlace(s.Id))) throw new UserError(L.T("Vai al punto di raccolta: {0}", spot.Name));
            var def = Items.Get(spot.Item);
            if (def == null) throw new UserError(L.T("Oggetto non disponibile"));
            long now = GetGameTimer();
            var log = HarvestLog(s.Cid);
            HarvestRules.Prune(log, now);
            if (!HarvestRules.Allowed(log, now, spot.Cooldown, spot.Cap, spot.Qty, out _, out string rateWhy)) throw new UserError(rateWhy);
            if (!Items.Fits(s.Bag, def, spot.Qty)) throw new UserError(L.T("Non c'è posto nella borsa, o pesa troppo"));
            if (!AddItem(s, def.Name, spot.Qty)) throw new UserError(L.T("Non c'è posto nella borsa, o pesa troppo"));
            log.Add(new HarvestEntry { Time = now, Qty = spot.Qty });
            Ui.Notify(Players[s.Id], "ok", L.T("Raccolto: {0} x{1}", ItemLabel(def.Name), spot.Qty));
            AddAction(s.Cid, "raccolta", spot.Id + " " + def.Name + " x" + spot.Qty);
        }

        private void Prepara(Session s, string text)
        {
            if (!CanCrime(s, out string why)) throw new UserError(why);
            if (!string.IsNullOrEmpty(s.CraftId)) throw new UserError(L.T("Stai già preparando qualcosa"));
            var recipe = _activity.Recipe((text ?? "").Trim().ToLowerInvariant());
            if (recipe == null) throw new UserError(L.T("Ricetta non trovata"));
            var spot = NearActivity(s, "stazione");
            if (spot == null || spot.StationType != recipe.Station) throw new UserError(L.T("Questa ricetta si prepara alla stazione giusta"));
            string miss = CraftRules.Missing(s.Bag, recipe);
            if (miss != null) throw new UserError(miss);
            if (recipe.Cost > s.Cash + s.Bank) throw new UserError(L.T("Non hai abbastanza soldi: costa ${0}", recipe.Cost));
            if (!CraftRules.OutputFits(s.Bag, recipe)) throw new UserError(L.T("Non c'è posto nella borsa per il risultato"));
            foreach (var need in recipe.Inputs) Items.Remove(s.Bag, need.Item, need.Count);
            BagChanged(s);
            if (recipe.Cost > 0) Charge(s, recipe.Cost, L.T("Preparazione"), recipe.Name);
            s.CraftId = recipe.Id;
            s.CraftUntil = GetGameTimer() + (long)recipe.Seconds * 1000L;
            s.CraftWarned = false;
            Ui.Notify(Players[s.Id], "info", L.T("Preparazione avviata: {0} ({1} s)", recipe.Name, recipe.Seconds));
            AddAction(s.Cid, "preparazione:avvio", L.T("{0} (costo ${1})", recipe.Name, recipe.Cost));
        }

        /// <summary>Ogni secondo: chi ha finito la preparazione riceve il risultato (se c'è posto, altrimenti riprova).</summary>
        private void TickCrafts()
        {
            long now = GetGameTimer();
            foreach (var s in _sessions.Values.ToArray())
            {
                if (string.IsNullOrEmpty(s.CraftId) || now < s.CraftUntil) continue;
                var recipe = _activity.Recipe(s.CraftId);
                if (recipe == null) { s.CraftId = ""; continue; }
                if (!AddItem(s, recipe.OutputItem, recipe.OutputCount))
                {
                    if (!s.CraftWarned)
                    {
                        s.CraftWarned = true;
                        if (Srv.Online(s.Id)) Ui.Notify(Players[s.Id], "warn", L.T("Non c'è posto per il risultato: libera spazio nella borsa"));
                    }
                    continue;
                }
                s.CraftId = "";
                if (Srv.Online(s.Id))
                {
                    Ui.Notify(Players[s.Id], "ok", L.T("Pronto: {0} — {1} x{2}", recipe.Name, ItemLabel(recipe.OutputItem), recipe.OutputCount));
                    AddAction(s.Cid, "preparazione:pronta", recipe.Name + " -> " + recipe.OutputItem + " x" + recipe.OutputCount);
                }
            }
        }

        /// <summary>Annulla una preparazione in corso (morte, cambio modalità, uscita): restituisce ingredienti e costo.</summary>
        private void AbortCraft(Session s)
        {
            if (string.IsNullOrEmpty(s.CraftId)) return;
            string id = s.CraftId;
            s.CraftId = "";
            s.CraftWarned = false;
            var recipe = _activity.Recipe(id);
            if (recipe == null) return;
            foreach (var need in recipe.Inputs) Items.Add(s.Bag, Items.Get(need.Item), need.Count);
            BagChanged(s);
            if (recipe.Cost > 0)
            {
                s.Cash += recipe.Cost;
                s.Dirty = true;
                RecordMoney(s.Cid, Accounts.Cash, recipe.Cost, s.Cash, L.T("Rimborso preparazione"), recipe.Name);
            }
            if (Srv.Online(s.Id))
            {
                PublishBags(s);
                Ui.Notify(Players[s.Id], "warn", L.T("Preparazione annullata: ingredienti{0} restituiti", (recipe.Cost > 0 ? L.T(" e costo") : "")));
            }
        }

        private void Vendi(Session s, string text, long n)
        {
            if (!CanCrime(s, out string why)) throw new UserError(why);
            if (!string.IsNullOrEmpty(s.CraftId)) throw new UserError(L.T("Stai preparando: aspetta che finisca"));
            var spot = NearActivity(s, "mercato");
            if (spot == null) throw new UserError(L.T("Vai al mercato nero: lo trovi sulla mappa"));
            string item = (text ?? "").Trim().ToLowerInvariant();
            var def = Items.Get(item);
            int price = _activity.PriceOf(item);
            if (def == null || price <= 0) throw new UserError(L.T("Il mercato nero non compra questo oggetto"));
            if (n < 1 || n > 20) throw new UserError(L.T("Quantità non valida (1..20)"));
            int have = Items.Count(s.Bag, def.Name);
            if (have < n || !Items.Remove(s.Bag, def.Name, (int)n)) throw new UserError(L.T("Non hai abbastanza {0}", ItemLabel(def.Name)));
            BagChanged(s);
            long total = (long)price * n;
            AddCash(s, total, L.T("Mercato nero"));
            AddAction(s.Cid, "mercato:nero", def.Name + " x" + n + " ($" + total + ")");
            Ui.Notify(Players[s.Id], "money", L.T("+${0}  Mercato nero", total));
        }
    }
}
