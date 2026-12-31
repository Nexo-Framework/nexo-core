using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Porta d'ingresso per gli script degli altri: exports e avvisi. Elenco completo e formati in FRAMEWORK.md.
    /// Le compatibilita' con ESX, QBCore e Qbox (risorsa ench_bridge) usano solo quello che c'e' qui: nessuna scorciatoia.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const int MaxExtra = 60000;

        /// <summary>true se la borsa la gestisce un'altra risorsa (Quasar, ox...): lo decide e lo scrive ench_bridge all'avvio.</summary>
        private static bool ForeignBag { get { string v = GetConvar("ench_inventory_active", "nexo"); return v != "nexo" && v != ""; } }

        private void AddApi()
        {
            // --- giocatori
            Export("GetPlayer", new Func<object, object>(id => Info(Find(id))));
            Export("GetPlayers", new Func<object>(() => _sessions.Values.Where(s => s.Slot >= 0).Select(s => (object)s.Id).ToList()));
            Export("GetCharacter", new Func<object, object>(cid => Info(ByCid(cid as string), cid as string)));
            Export("SetExtra", new Func<object, object, bool>((id, json) =>
            {
                var s = Find(id);
                if (s == null || !(json is string t) || t.Length > MaxExtra) return false;
                if (s.Extra != t) { s.Extra = t; s.Dirty = true; }
                return true;
            }));
            Export("SetName", new Func<object, object, object, bool>((id, first, last) =>
            {
                var s = Find(id);
                if (s == null) return false;
                try { s.CharName = PersonName(first as string, "nome") + " " + PersonName(last as string, "cognome"); s.FirstLen = PersonName(first as string, "nome").Length; }
                catch (UserError) { return false; }
                s.Dirty = true;
                PublishBags(s);
                return true;
            }));
            Export("SetNeeds", new Func<object, object, object, bool>((id, food, water) =>
            {
                var s = Find(id);
                if (s == null) return false;
                if (food != null) s.Food = (int)Math.Max(0, Math.Min(100, Conv.Long(food)));
                if (water != null) s.Water = (int)Math.Max(0, Math.Min(100, Conv.Long(water)));
                s.Dirty = true;
                PublishNeeds(s);
                return true;
            }));
            Export("Save", new Func<object, bool>(id => { var s = Find(id); if (s == null) return false; Save(s, false); return true; }));

            // --- soldi e lavoro
            Export("AddMoney", new Func<object, object, object, object, bool>((id, account, amount, why) => Money(Find(id), account as string, Conv.Long(amount), why as string)));
            Export("RemoveMoney", new Func<object, object, object, object, bool>((id, account, amount, why) => Money(Find(id), account as string, -Conv.Long(amount), why as string)));
            Export("SetMoney", new Func<object, object, object, object, bool>((id, account, amount, why) =>
            {
                string acc = account as string;
                if (!Accounts.Valid(acc)) return false;
                long want = Conv.Long(amount);
                if (want < 0 || want > MaxMoney) return false;
                if (Accounts.IsSociety(acc))
                {
                    long nowSociety = SocietyBalance(Accounts.JobOf(acc));
                    return want == nowSociety || Money(null, acc, want - nowSociety, why as string);
                }
                var s = Find(id);
                if (s == null) return false;
                long now = acc == Accounts.Cash ? s.Cash : s.Bank;
                return want == now || Money(s, acc, want - now, why as string);
            }));
            Export("SetJob", new Func<object, object, object, bool>((id, job, grade) => { var s = Find(id); return s != null && SetJob(s, job as string, (int)Conv.Long(grade), 0); }));
            Export("SetDuty", new Func<object, object, bool>((id, on) =>
            {
                var s = Find(id);
                // Nei lavori di casa il turno lo apre e lo chiude ench_jobs, con sede e furgone.
                if (s == null || s.Job == "" || HomeJob(s.Job)) return false;
                Players[s.Id].State.Set(Ev.BagDuty, on is bool b && b, true);
                return true;
            }));

            // --- oggetti
            Export("RegisterItem", new Func<object, object, object, object, object, object, object, bool>((name, label, grams, max, usable, about, image) =>
            {
                string n = name as string;
                if (!Items.ValidName(n)) return false;
                return Items.Register(new ItemDef
                {
                    Name = n, Label = label as string ?? n, Grams = (int)Math.Max(0, Math.Min(1000000, Conv.Long(grams))), Max = (int)Math.Max(1, Math.Min(100000, Conv.Long(max) == 0 ? 100000 : Conv.Long(max))),
                    Usable = usable is bool u && u, Description = about as string ?? "", Image = image as string,
                    Weapon = n.StartsWith("weapon_", StringComparison.OrdinalIgnoreCase) ? n.ToUpperInvariant() : null,
                }) != null;
            }));
            Export("SetUsable", new Func<object, bool>(name =>
            {
                var d = Items.Get(name as string);
                if (d == null) return false;
                return d.Hook = d.Usable = true;
            }));
            Export("GetItemList", new Func<object>(() => Items.Known.Select(d => (object)new Dictionary<string, object>
            { { "name", d.Name }, { "label", d.Label ?? d.Name }, { "weight", d.Grams }, { "max", d.Max }, { "usable", d.Usable }, { "description", d.Description ?? "" }, { "image", d.Image ?? d.Name + ".png" } }).ToList()));
            Export("GetItems", new Func<object, object>(id => Find(id)?.Bag.Select((b, i) => b == null ? null : (object)new Dictionary<string, object>
            { { "slot", i + 1 }, { "name", b.Def.Name }, { "label", b.Def.Label ?? b.Def.Name }, { "count", b.Count }, { "weight", b.Def.Grams }, { "meta", b.Meta } }).Where(x => x != null).ToList()));
            Export("GetItemCount", new Func<object, object, object, int>((id, item, meta) =>
            {
                if (ForeignBag) return (int)Conv.Long(Bridge("CountItem", id, item));
                var s = Find(id);
                return s == null ? 0 : Items.Count(s.Bag, item as string, Meta(meta));
            }));
            Export("GetWeight", new Func<object, object>(id => { var s = Find(id); return s == null ? null : new List<object> { Items.Weight(s.Bag), Items.MaxWeight(s.Bag) }; }));
            Export("CanCarry", new Func<object, object, object, bool>((id, item, count) =>
            {
                if (ForeignBag) return Bridge("CanCarryItem", id, item, count) is bool b && b;
                var s = Find(id);
                return s != null && Items.Fits(s.Bag, Items.Get(item as string), Count(count));
            }));
            // Il posto si conta da 1, come fanno gli altri inventari; senza posto va bene qualsiasi.
            Export("AddItem", new Func<object, object, object, object, object, bool>((id, item, count, meta, slot) => AddItem(Find(id), item as string, Count(count), Meta(meta), (int)Conv.Long(slot) - 1)));
            Export("RemoveItem", new Func<object, object, object, object, object, bool>((id, item, count, meta, slot) =>
            {
                var s = Find(id);
                if (s == null) return false;
                if (ForeignBag) return Bridge("RemoveItem", s.Id, item, Count(count)) is bool b && b;
                if (!Items.Remove(s.Bag, item as string, Count(count), Meta(meta), (int)Conv.Long(slot) - 1)) return false;
                BagChanged(s);
                return true;
            }));
            Export("SetItemMeta", new Func<object, object, object, bool>((id, slot, meta) =>
            {
                var s = Find(id);
                long i = Conv.Long(slot) - 1;
                if (s == null || i < 0 || i >= Items.Slots || s.Bag[i] == null) return false;
                s.Bag[i].Meta = Meta(meta);
                BagChanged(s);
                return true;
            }));
            Export("ClearItems", new Func<object, object, bool>((id, keep) =>
            {
                var s = Find(id);
                if (s == null) return false;
                var stay = (keep as string ?? "").Split(',');
                for (int i = 0; i < s.Bag.Length; i++) if (s.Bag[i] != null && !stay.Contains(s.Bag[i].Def.Name)) s.Bag[i] = null;
                BagChanged(s);
                return true;
            }));

            AddStashApi();
            AddFrameworkApi();
            AddVehiclesApi();
            AddEconomyApi();
            AddModerationApi();
            AddAccessApi();
            AddJusticeApi();
            AddHousesApi();

            // --- personaggi non collegati (stipendi, multe, acquisti a distanza)
            Export("AddMoneyOffline", new Func<object, object, object, bool>((cid, account, amount) =>
            {
                string acc = account as string;
                long delta = Conv.Long(amount);
                if (!Accounts.Valid(acc) || delta == 0 || Math.Abs(delta) > MaxMoney) return false;
                if (Accounts.IsSociety(acc))
                {
                    var any = ByCid(cid as string);
                    return any != null && !(any is Session) && Money(null, acc, delta, L.T("Modifica offline"));
                }
                return Offline(cid, c =>
                {
                    long after = (acc == Accounts.Cash ? c.Cash : c.Bank) + delta;
                    if (after < 0 || after > MaxMoney) return false;
                    if (acc == Accounts.Cash) c.Cash = after; else c.Bank = after;
                    RecordMoney(c.Cid, acc, delta, after, L.T("Modifica offline"));
                    return true;
                });
            }));
            Export("SetJobOffline", new Func<object, object, object, bool>((cid, job, grade) => Offline(cid, c =>
            {
                string j = job as string ?? "";
                if ((j != "" && !JobBook.ValidId(j)) || Conv.Long(grade) < 0 || Conv.Long(grade) > 50) return false;
                c.Job = j; c.Grade = j == "" ? 0 : (int)Conv.Long(grade); c.JobDone = 0;
                return true;
            })));
            Export("SetExtraOffline", new Func<object, object, bool>((cid, json) => Offline(cid, c =>
            {
                if (!(json is string t) || t.Length > MaxExtra) return false;
                c.Extra = t;
                return true;
            })));
        }

        private static int Count(object v) { long n = v == null ? 1 : Conv.Long(v); return n < 1 || n > 1000000 ? 0 : (int)n; }
        private static string Meta(object v) => v is string t && t.Length > 0 && t.Length <= 8000 && t != "[]" && t != "{}" ? t : null;
        private static bool HomeJob(string job) => ((GetStateBagValue("global", Ev.GlobalJobs) as object as string) ?? "").Split(';').Any(j => j.StartsWith(job + "|", StringComparison.Ordinal));

        private Session Find(object id) => _sessions.TryGetValue((int)Math.Max(0, Math.Min(65535, Conv.Long(id))), out var s) && s.Slot >= 0 ? s : null;

        /// <summary>Personaggio per codice: quello in gioco se c'e', altrimenti quello salvato.</summary>
        private CharData ByCid(string cid)
        {
            if (string.IsNullOrEmpty(cid)) return null;
            var on = _sessions.Values.FirstOrDefault(s => s.Slot >= 0 && s.Cid == cid);
            return on ?? (_cids.TryGetValue(cid, out string key) ? Unpack(GetResourceKvpString(key), key) : null);
        }

        private bool Offline(object cid, Func<CharData, bool> change)
        {
            var c = ByCid(cid as string);
            if (c == null || c is Session || !change(c)) return false; // chi e' in gioco si modifica con gli altri exports
            SetResourceKvp(_cids[c.Cid], Pack(c));
            return true;
        }

        private static IDictionary<string, object> Info(CharData c, string cid = null)
        {
            if (c == null) return null;
            var look = Look.Parse(c.Look);
            var d = new Dictionary<string, object>
            {
                { "cid", c.Cid }, { "name", c.CharName }, { "first", c.CharName.Substring(0, Math.Min(c.FirstLen, c.CharName.Length)) }, { "last", c.CharName.Substring(Math.Min(c.FirstLen, c.CharName.Length)).Trim() },
                { "female", look != null && look[0] == 1 }, { "cash", c.Cash }, { "bank", c.Bank }, { "xp", c.Xp }, { "level", Level.Of(c.Xp) }, { "job", c.Job }, { "grade", c.Grade },
                { "food", c.Food }, { "water", c.Water }, { "extra", c.Extra }, { "online", c is Session },
            };
            if (c is Session s)
            {
                d["id"] = s.Id; d["license"] = s.Key; d["character"] = s.Slot; d["mode"] = s.Mode; d["alive"] = s.Alive; d["city"] = s.InCity;
                d["duty"] = GetStateBagValue("player:" + s.Id, Ev.BagDuty) as object is bool b && b;
                d["jailed"] = s.Jailed;
            }
            return d;
        }

        private bool AddItem(Session s, string item, int count, string meta = null, int slot = -1)
        {
            if (s == null || count < 1) return false;
            if (ForeignBag) return Bridge("AddItem", s.Id, item, count, meta) is bool b && b;
            if (!Items.Add(s.Bag, Items.Get(item), count, meta, slot)) return false;
            BagChanged(s);
            return true;
        }

        /// <summary>Dopo ogni cambio della borsa: avvisa gli altri script di che cosa e' cambiato (nome, quantita' di adesso, differenza).</summary>
        private void BagChanged(Session s)
        {
            s.Dirty = true;
            if (RulesOf(s).PocketGrams > 0) BagLayout.Relieve(s.Bag, RulesOf(s).PocketGrams);
            if (s.Held.Count > 0) Disarm(s);
            var now = s.Bag.Where(b => b != null).GroupBy(b => b.Def.Name).ToDictionary(g => g.Key, g => g.Sum(b => b.Count));
            var before = s.Counts;
            s.Counts = now;
            foreach (string name in now.Keys.Union(before.Keys).ToArray())
            {
                int a = before.TryGetValue(name, out int x) ? x : 0, b = now.TryGetValue(name, out int y) ? y : 0;
                if (a != b) TriggerEvent("nexo:itemChanged", s.Id, name, b, b - a);
            }
            TriggerEvent("nexo:bagChanged", s.Id);
        }

        /// <summary>Chiama una funzione di ench_bridge; null se la risorsa non c'e'.</summary>
        private static object Bridge(string name, params object[] args)
        {
            CallbackDelegate run = null;
            TriggerEvent("__cfx_export_ench_bridge_" + name, new Action<CallbackDelegate>(f => run = f));
            try { return run == null ? null : run.Invoke(args); }
            catch (Exception e) { Log("ench_bridge " + name + ": " + e.Message); return null; }
        }

        /// <summary>
        /// exports.ench_core:Nome(...) da qualsiasi risorsa del server, anche in Lua o JavaScript.
        /// Scritto a mano invece di usare Exports.Add: cosi' una richiesta che arriva da un client (src non vuoto) viene scartata.
        /// </summary>
        private void Export(string name, Delegate run)
            => EventHandlers["__cfx_export_" + GetCurrentResourceName() + "_" + name] += new RawExport(new Gate { Run = run }.Open);

        private delegate void RawExport(Player src, object[] args);

        private sealed class Gate
        {
            public Delegate Run;
            // Accetta qualsiasi argomento: un tipo sbagliato farebbe cancellare il gestore per sempre (vedi On.cs).
            public void Open([FromSource] Player src, params object[] args) => On.Try("export", () => { if (src is null && args.Length > 0 && args[0] is CallbackDelegate give) give(Run); });
        }
    }
}
