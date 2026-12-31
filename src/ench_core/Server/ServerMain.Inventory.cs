using System;
using System.Collections.Generic;
using System.Linq;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Inventario del personaggio. Il client chiede, il server controlla, cambia e rimanda la situazione vera.</summary>
    public sealed partial class ServerMain
    {
        private void AddInventoryRpc()
        {
            _rpc["inv:get"] = (s, text, n) => { NeedOurBag(); return Bag(s); };
            _rpc["inv:move"] = (s, text, n) =>
            {
                NeedOurBag();
                // n = posto di partenza * 100 + posto di arrivo
                int from = (int)(n / 100), to = (int)(n % 100);
                if (n < 0 || from >= Items.Slots || to >= Items.Slots || from == to || s.Bag[from] == null) throw new UserError(L.T("Spostamento non valido"));
                string error = BagRules.Put(ref s.Bag, null, null, RulesOf(s).PocketGrams, false, from, false, to, 0);
                if (error != null) throw new UserError(error);
                BagChanged(s);
                return Bag(s);
            };
            _rpc["inv:use"] = (s, text, n) =>
            {
                NeedOurBag();
                var it = At(s, n);
                if (!it.Def.Usable) throw new UserError(L.T("Questo oggetto non si usa"));
                if (it.Def.Name == "phone") { Players[s.Id].TriggerEvent("ench_nui:client:open", "phone"); return Bag(s); }
                // Nelle modalità PvP l'equipaggiamento e' uguale per tutti: niente aiuti dalla borsa.
                if (!Ev.IsLife(s.Mode)) throw new UserError(L.T("Gli oggetti non si usano durante le partite"));
                if (!s.Alive) throw new UserError(L.T("Non puoi usarlo adesso"));
                if (it.Def.Hook)
                {
                    // L'effetto (e l'eventuale consumo) lo decide lo script che ha registrato l'oggetto. Conosce i giocatori solo nell'RP.
                    if (!s.InCity) throw new UserError(L.T("Si usa solo nell'RP"));
                    TriggerEvent("nexo:useItem", s.Id, it.Def.Name, (int)n + 1, it.Meta ?? "");
                    return Bag(s);
                }
                if (it.Def.Weapon != null)
                {
                    if (!Ev.IsRp(s.Mode)) throw new UserError(L.T("Le armi si usano solo nell'RP"));
                    if (it.Def.Ammo > 0 && s.Bag.All(b => b == null || b.Def.Weapon != it.Def.Weapon || b.Def.Ammo > 0 || Wear.Broken(b))) throw new UserError(L.T("Ti serve una pistola che funzioni"));
                    if (Wear.Broken(it)) throw new UserError(L.T("È rotta: ti serve un kit di riparazione"));
                    s.Held.Add(it.Def.Weapon);
                    if (it.Def.Ammo > 0) Worn(s, it.Def.Weapon, d => d.WearLoad);
                    Players[s.Id].TriggerEvent(Ev.CWeapon, it.Def.Weapon, it.Def.Ammo);
                    if (it.Def.Ammo == 0) return Bag(s); // l'arma si impugna, non si consuma
                }
                if (it.Def.Food > 0 || it.Def.Water > 0)
                {
                    if ((it.Def.Food == 0 || s.Food >= 100) && (it.Def.Water == 0 || s.Water >= 100)) throw new UserError(it.Def.Food > it.Def.Water ? L.T("Sei già sazio") : L.T("Non hai sete"));
                    s.Food = Math.Min(100, s.Food + it.Def.Food);
                    s.Water = Math.Min(100, s.Water + it.Def.Water);
                    PublishNeeds(s);
                }
                if (it.Def.Heal > 0)
                {
                    if (GetEntityHealth(GetPlayerPed(s.Id.ToString())) >= 200) throw new UserError(L.T("Hai già la salute al massimo"));
                    Players[s.Id].TriggerEvent(Ev.CHeal, it.Def.Heal);
                }
                if (it.Def.Repairs) Ui.Notify(Players[s.Id], "ok", L.T("Riparato: {0}", Repair(s)));
                if (it.Def.Food > 0 || it.Def.Water > 0 || it.Def.Heal > 0) Players[s.Id].TriggerEvent(Ev.CConsumed, it.Def.Name);
                if (--it.Count == 0) s.Bag[n] = null;
                BagChanged(s);
                return Bag(s);
            };
            _rpc["inv:drop"] = (s, text, n) =>
            {
                NeedOurBag();
                var it = At(s, n);
                if (it.Def.Keep) throw new UserError(L.T("Questo oggetto non si può gettare"));
                bool ground = CanGround(s);
                if (ground) RoomOnGround();
                var gone = TakeOut(s, (int)n, int.TryParse(text, out int some) ? some : 0);
                if (ground) { PutOnGround(s, gone); Save(s, false); }
                BagChanged(s);
                return Bag(s);
            };
        }

        private static void NeedOurBag() { if (ForeignBag) throw new UserError(L.T("L'inventario si apre nell'RP, con il suo tasto")); }

        private static ItemStack At(Session s, long n)
        {
            if (n < 0 || n >= Items.Slots || s.Bag[n] == null) throw new UserError(L.T("Qui non c'è niente"));
            return s.Bag[n];
        }

        /// <summary>Borsa del giocatore e, se ne ha uno aperto, il contenitore accanto.</summary>
        private string Bag(Session s) => Json.Obj("slots", Slots(s.Bag), "grams", Items.Weight(s.Bag), "maxGrams", Items.MaxWeight(s.Bag),
            "give", !s.InCity || !s.Alive || s.Jailed ? null : s.Mode == Ev.RpFull ? "hand" : "many", "ground", CanGround(s), "hand", s.Hand == null ? null : Slots(new[] { s.Hand }), "pocketGrams", RulesOf(s).PocketGrams,
            "box", s.Open == null ? null : BoxJson(s.Open, KnownIn(s, s.Open)));

        /// <summary>known = posti gia' guardati (vedi BagRules): gli altri partono senza dire che cosa sono. null = tutto visibile.</summary>
        private static Json.Raw Slots(ItemStack[] bag, HashSet<string> known = null) => Json.Arr(bag.Select((i, at) =>
        {
            if (i == null) return "null";
            if (BagRules.Hidden(bag, known, at)) return Json.Obj("name", "?", "count", 1, "hidden", BagRules.MsOf(i));
            var f = new List<object> { "name", i.Def.Name, "count", i.Count };
            double? wear = Wear.Read(i.Meta) ?? (i.Def.WearHit > 0 || i.Def.WearLoad > 0 ? 100 : (double?)null);
            if (wear != null) f.AddRange(new object[] { "wear", wear.Value });
            if (!Items.All.Contains(i.Def)) f.AddRange(new object[] { "label", i.Def.Label, "grams", i.Def.Grams, "usable", i.Def.Usable, "about", i.Def.Description, "image", i.Def.Image, "weapon", i.Def.Weapon != null });
            return Json.Obj(f.ToArray());
        }));

        private bool GiveItem(int id, string name, int count, Action<string> reply)
        {
            var def = Items.Get(name);
            if (def == null) { reply(L.T("Oggetti: {0}", Items.Names)); return false; }
            if (!_sessions.TryGetValue(id, out var s) || s.Slot < 0) { reply(L.T("Giocatore non in gioco")); return false; }
            if (!AddItem(s, def.Name, count)) { reply(L.T("{0}: non c'è posto, o pesa troppo", s.Name)); return false; }
            Ui.Push(Players[id], Json.Obj("action", "gotItem", "name", def.Name, "count", count, "label", def.Label));
            reply(s.Name + ": " + def.Name + " x" + count);
            return true;
        }

        private void CmdGive(int source, List<object> args, string raw)
        {
            int count = 1;
            if (args.Count < 2 || !int.TryParse(args[0].ToString(), out int id) || (args.Count > 2 && !int.TryParse(args[2].ToString(), out count)))
            { Fail(L.T("Uso: dai <id> <oggetto> [quantità]. Oggetti: {0}", Items.Names)); return; }
            string detail = "#" + id + " " + args[1] + " x" + count;
            if (source > 0) Audit.Log(source, "comando:dai", detail); else Audit.Log("console", "comando:dai", detail);
            bool given = GiveItem(id, args[1].ToString(), count, m =>
            {
                Log(m);
                if (source > 0) Ui.Notify(Players[source], "info", m);
            });
            if (!given) _failed = true;
        }
    }
}
