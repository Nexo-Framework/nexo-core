using System;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Negozi (M5): negozio generale e noleggio, abbigliamento (capo o completo, con anteprima) e armeria di RP.
    /// Prezzi in data/abbigliamento.txt e data/armeria.txt (regole pure in Clothing.cs/Armory.cs; il negozio generale in Items.cs).
    /// </summary>
    public sealed partial class ServerMain
    {
        private const float ShopDistance = 8f;

        private ClothingBook _clothing = ClothingBook.Default();
        private ArmoryBook _armory = ArmoryBook.Default();

        private void LoadShops()
        {
            _clothing = ClothingBook.Parse(LoadResourceFile(GetCurrentResourceName(), "data/abbigliamento.txt"));
            foreach (string e in _clothing.Errors) Log(L.T("abbigliamento.txt: {0}", e));
            _armory = ArmoryBook.Parse(LoadResourceFile(GetCurrentResourceName(), "data/armeria.txt"));
            foreach (string e in _armory.Errors) Log(L.T("armeria.txt: {0}", e));
        }

        private string GunLicense { get { return GetConvar("ench_gun_license", "no"); } }

        private void AddShopRpc()
        {
            _rpc["shop:list"] = (s, text, n) => Json.Obj("open", CanShop(s, out string why), "why", why, "money", s.Cash + s.Bank,
                "items", Json.Arr(Items.All.Where(d => d.PriceIn(s.Mode) > 0 && !(Ev.IsRp(s.Mode) && ArmoryBook.Sellable(d))).Select(d => Json.Obj("name", d.Name, "price", d.PriceIn(s.Mode)))));
            _rpc["shop:buy"] = (s, text, n) =>
            {
                if (!CanShop(s, out string why)) throw new UserError(why);
                var def = Items.Get(text);
                if (def == null || def.PriceIn(s.Mode) <= 0 || n < 1 || n > 20) throw new UserError(L.T("Articolo non disponibile"));
                if (Ev.IsRp(s.Mode) && ArmoryBook.Sellable(def)) throw new UserError(L.T("Le armi, le munizioni e i kit di riparazione si comprano in armeria"));
                long total = (long)def.PriceIn(s.Mode) * n;
                if (total > s.Cash + s.Bank) throw new UserError(L.T("Non hai abbastanza soldi"));
                if (!AddItem(s, def.Name, (int)n)) throw new UserError(L.T("Non c'è posto nell'inventario, o pesa troppo"));
                Charge(s, total, L.T("Acquisto"), def.Name);
                AddAction(s.Cid, "acquisto", def.Name + " x" + n + " ($" + total + ")");
                Save(s, false);
                return Json.Obj("money", s.Cash + s.Bank);
            };
            _rpc["rp:rent"] = (s, text, n) =>
            {
                if (!Ev.IsRp(s.Mode) || !s.Alive) throw new UserError(L.T("Il noleggio c'è solo nell'RP"));
                if (GetVehiclePedIsIn(GetPlayerPed(s.Id.ToString()), false) != 0) throw new UserError(L.T("Sei già in auto"));
                int price = s.Mode == Ev.RpFull ? 40 : 20;
                if (price > s.Cash + s.Bank) throw new UserError(L.T("Il noleggio costa ${0}", price));
                Charge(s, price, L.T("Noleggio"));
                AddAction(s.Cid, "noleggio", s.Mode + " ($" + price + ")");
                TriggerEvent(Ev.LRented, Token.Get(), s.Id, s.Mode);
                Ui.Notify(Players[s.Id], "money", L.T("Noleggio: -${0}", price));
                return "{}";
            };
            _rpc["cloth:list"] = (s, text, n) => ClothList(s);
            _rpc["cloth:buy"] = (s, text, n) => { BuyCloth(s, text); return ClothList(s); };
            _rpc["cloth:buyAll"] = (s, text, n) => { BuyOutfit(s, text); return ClothList(s); };
            _rpc["armory:list"] = (s, text, n) => ArmoryList(s);
            _rpc["armory:buy"] = (s, text, n) => { BuyArmory(s, text, n); return ArmoryList(s); };
        }

        /// <summary>Prima i contanti, poi la banca. Segna le due quote nel registro movimenti.</summary>
        private void Charge(Session s, long amount, string why, string other = null)
        {
            long cash = Math.Min(s.Cash, amount), bank = amount - cash;
            s.Cash -= cash;
            s.Bank -= bank;
            s.Dirty = true;
            s.Reason = why;
            if (cash != 0) RecordMoney(s.Cid, Accounts.Cash, -cash, s.Cash, why, other);
            if (bank != 0) RecordMoney(s.Cid, Accounts.Bank, -bank, s.Bank, why, other);
            PublishBags(s);
        }

        private bool CanShop(Session s, out string why)
        {
            why = null;
            if (!Ev.IsLife(s.Mode)) why = L.T("Il negozio è chiuso durante le partite");
            else if (ForeignBag && !s.InCity) why = L.T("Il negozio apre nell'RP: l'inventario esiste solo lì");
            else if (!s.Alive) why = L.T("Non puoi comprare adesso");
            else if (Ev.IsRp(s.Mode) && !NearShop(s.Id)) why = L.T("Vai in un negozio: li trovi sulla mappa");
            return why == null;
        }

        private static bool NearPoint(int id, string globalKey)
        {
            string list = GetStateBagValue("global", globalKey) as object as string ?? "";
            var me = Srv.Position(id);
            return list.Split(';').Any(t => Spot.TryParse(t, out var spot) && spot.Distance2D(me) <= ShopDistance && Math.Abs(spot.Z - me.Z) < 5f);
        }

        private static bool NearShop(int id) => NearPoint(id, Ev.GlobalShops);

        // ================================================================== abbigliamento (M5.1)
        private bool CanCloth(Session s, out string why)
        {
            why = null;
            if (!Ev.IsRp(s.Mode)) why = L.T("Il negozio di abbigliamento apre solo nell'RP");
            else if (!s.Alive) why = L.T("Non puoi comprare adesso");
            else if (s.Jailed) why = L.T("Sei in cella");
            else if (!NearPoint(s.Id, Ev.GlobalCloth)) why = L.T("Vai in un negozio di abbigliamento: li trovi sulla mappa");
            return why == null;
        }

        private string ClothList(Session s)
        {
            bool open = CanCloth(s, out string why);
            return Json.Obj("open", open, "why", why, "money", s.Cash + s.Bank, "look", s.Look ?? "",
                "slots", Json.Arr(ClothingBook.Slots.Select(c => Json.Obj("id", c.Id, "label", c.Label, "index", c.Index, "prop", c.Prop, "none", c.None, "price", _clothing.PriceIn(s.Mode, c.Id)))));
        }

        private void BuyCloth(Session s, string text)
        {
            if (!CanCloth(s, out string why)) throw new UserError(why);
            if (!ClothingRules.TryParsePiece(text, out string id, out int model, out int variant)) throw new UserError(L.T("Capo non valido"));
            var slot = ClothingBook.Find(id);
            if (slot == null) throw new UserError(L.T("Capo non valido"));
            int price = _clothing.PriceIn(s.Mode, id);
            if (price <= 0) throw new UserError(L.T("Questo capo non è in vendita qui"));
            if (!ClothingRules.Valid(slot, model, variant)) throw new UserError(L.T("Modello o variante non validi"));
            var look = Look.Parse(s.Look);
            if (look == null) throw new UserError(L.T("Aspetto non valido"));
            if (look[slot.Index] == model && (model < 0 || look[slot.Index + 1] == variant)) throw new UserError(L.T("Stai già indossando questo capo"));
            if (price > s.Cash + s.Bank) throw new UserError(L.T("Non hai abbastanza soldi"));
            ClothingRules.Apply(look, slot, model, variant);
            Charge(s, price, L.T("Abbigliamento"), slot.Label);
            s.Look = Look.Pack(look);
            Save(s, true);
            Players[s.Id].TriggerEvent(Ev.CLook, s.Look);
            Ui.Notify(Players[s.Id], "ok", L.T("Comprato: {0} (-${1})", slot.Label, price));
            AddAction(s.Cid, "abbigliamento", slot.Label + " $" + price);
        }

        private void BuyOutfit(Session s, string text)
        {
            if (!CanCloth(s, out string why)) throw new UserError(why);
            var preview = Look.Parse(text);
            var look = Look.Parse(s.Look);
            if (preview == null || look == null) throw new UserError(L.T("Aspetto non valido"));
            if (!ClothingRules.Diff(look, preview, _clothing, s.Mode, out var changes, out long total)) throw new UserError(L.T("C'è un capo non valido o non in vendita qui"));
            if (changes.Count == 0) throw new UserError(L.T("Non hai cambiato niente"));
            if (total > s.Cash + s.Bank) throw new UserError(L.T("Non hai abbastanza soldi"));
            foreach (var c in changes) ClothingRules.Apply(look, c.Slot, c.Model, c.Variant);
            Charge(s, total, L.T("Abbigliamento"), L.T("completo"));
            s.Look = Look.Pack(look);
            Save(s, true);
            Players[s.Id].TriggerEvent(Ev.CLook, s.Look);
            Ui.Notify(Players[s.Id], "ok", L.T("Comprato il completo: {0}{1} (-${2})", changes.Count, (changes.Count == 1 ? L.T(" capo") : L.T(" capi")), total));
            AddAction(s.Cid, "abbigliamento:completo", L.T("{0} capi ${1}", changes.Count, total));
        }

        // ================================================================== armeria (M5.2)
        private bool CanArmory(Session s, out string why)
        {
            why = null;
            if (!Ev.IsRp(s.Mode)) why = L.T("L'armeria apre solo nell'RP");
            else if (!s.Alive) why = L.T("Non puoi comprare adesso");
            else if (s.Jailed) why = L.T("Sei in cella");
            else if (!NearPoint(s.Id, Ev.GlobalArmories)) why = L.T("Vai in un'armeria: le trovi sulla mappa");
            return why == null;
        }

        private bool Licensed(Session s) => !ArmoryBook.LicenseOn(GunLicense) || Perms.HasPolice(s.Id);

        private string ArmoryList(Session s)
        {
            bool open = CanArmory(s, out string why);
            return Json.Obj("open", open, "why", why, "money", s.Cash + s.Bank, "licenseOn", ArmoryBook.LicenseOn(GunLicense), "licensed", Licensed(s),
                "items", Json.Arr(_armory.Entries.Where(e => _armory.PriceIn(s.Mode, e.Item.Name) > 0)
                    .Select(e => Json.Obj("name", e.Item.Name, "price", _armory.PriceIn(s.Mode, e.Item.Name), "weapon", ArmoryBook.IsWeapon(e.Item)))));
        }

        private void BuyArmory(Session s, string text, long n)
        {
            if (!CanArmory(s, out string why)) throw new UserError(why);
            var entry = _armory.Get(text);
            int price = entry == null ? 0 : _armory.PriceIn(s.Mode, entry.Item.Name);
            if (entry == null || price <= 0 || n < 1 || n > 20) throw new UserError(L.T("Articolo non disponibile"));
            if (ArmoryBook.IsWeapon(entry.Item) && !Licensed(s)) throw new UserError(L.T("Ti serve il porto d'armi (lavoro polizia)"));
            long total = (long)price * n;
            if (total > s.Cash + s.Bank) throw new UserError(L.T("Non hai abbastanza soldi"));
            if (!AddItem(s, entry.Item.Name, (int)n)) throw new UserError(L.T("Non c'è posto nell'inventario, o pesa troppo"));
            Charge(s, total, L.T("Armeria"), entry.Item.Name);
            AddAction(s.Cid, "armeria", entry.Item.Name + " x" + n + " ($" + total + ")");
            Save(s, false);
        }
    }
}
