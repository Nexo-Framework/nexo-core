using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Abitazioni (M6): catalogo in data/case.txt, contratto per personaggio in KVP house:&lt;cid&gt; (affitto con
    /// scadenza o acquisto), ingresso in un'istanza dedicata (bucket 20000 + indice della casa), armadio
    /// (deposito casa:&lt;cid&gt;, mai cancellato alla fine dell'affitto) e uscita. Regole pure in Logic/Houses.cs.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string HousePrefix = "house:", HouseStashPrefix = "casa:";
        private const int HouseBucketBase = 20000;
        private const float HouseDoorDistance = 4.5f;

        private HouseBook _houseBook = new HouseBook();
        private readonly Dictionary<string, HouseContract> _houseByCid = new Dictionary<string, HouseContract>();
        private readonly Dictionary<string, string> _houseTenant = new Dictionary<string, string>();

        private int HouseRentDays { get { return HouseRules.ClampDays(GetConvarInt("ench_house_rent_days", HouseRules.DefaultRentDays)); } }
        private int HouseSlots { get { return Math.Max(1, Math.Min(Stash.MaxSlots, GetConvarInt("ench_house_slots", 30))); } }
        private int HouseKg { get { return Math.Max(1, Math.Min(10000, GetConvarInt("ench_house_kg", 80))) * 1000; } }

        private void AddHousesRpc()
        {
            _rpc["casa:info"] = (s, text, n) => HouseInfo(s);
            _rpc["casa:affitta"] = (s, text, n) => { RentHouse(s, text); return HouseInfo(s); };
            _rpc["casa:compra"] = (s, text, n) => { BuyHouse(s, text); return HouseInfo(s); };
            _rpc["casa:entra"] = (s, text, n) => { EnterHouse(s); return HouseInfo(s); };
            _rpc["casa:esci"] = (s, text, n) => { ExitHouse(s); return HouseInfo(s); };
            _rpc["casa:armadio"] = (s, text, n) => { OpenHouseStash(s); return "{}"; };
        }

        private void AddHousesApi()
        {
            Export("GetHouse", new Func<object, object>(cid =>
            {
                string c = cid as string ?? "";
                long now = LedgerBook.UnixNow();
                return _houseByCid.TryGetValue(c, out var k) && HouseRules.Active(k, now) ? HouseInfoMap(k, _houseBook.Get(k.HouseId), now) : null;
            }));
            Export("GetHouses", new Func<object>(() => _houseBook.Houses.Select(h => (object)new Dictionary<string, object>
            {
                { "id", h.Id }, { "label", h.Label }, { "rent", h.Rent }, { "buy", h.Buy }, { "days", _houseBook.DaysOf(h, HouseRentDays) },
                { "doorX", h.Door.X }, { "doorY", h.Door.Y }, { "doorZ", h.Door.Z },
            }).ToList()));
        }

        private static IDictionary<string, object> HouseInfoMap(HouseContract c, HouseDef def, long now) => new Dictionary<string, object>
        {
            { "house", c.HouseId }, { "label", def != null ? def.Label : c.HouseId }, { "state", c.State }, { "since", c.Since }, { "until", c.Until },
            { "left", HouseRules.Left(c, now) }, { "rent", def != null ? def.Rent : 0 }, { "buy", def != null ? def.Buy : 0 },
            { "days", def != null && def.Days > 0 ? def.Days : HouseRules.DefaultRentDays },
        };

        private void LoadHouses()
        {
            _houseBook = HouseBook.Parse(LoadResourceFile(GetCurrentResourceName(), "data/case.txt"));
            foreach (string e in _houseBook.Errors) Log(L.T("case.txt: {0}", e));
            foreach (var h in _houseBook.Houses) PrepareBucket(HouseBucketBase + h.Index);
            PublishHouses();
            _houseByCid.Clear();
            _houseTenant.Clear();
            long now = LedgerBook.UnixNow();
            int handle = StartFindKvp(HousePrefix);
            if (handle != -1)
            {
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(handle)))
                {
                    var c = HouseContract.Parse(GetResourceKvpString(k));
                    if (c == null || HousePrefix + c.Cid != k || _houseBook.Get(c.HouseId) == null) { Log(L.T("contratto casa non valido in {0}, ignorato", k)); continue; }
                    if (HouseRules.Expired(c, now)) { DeleteResourceKvp(k); continue; }
                    if (_houseByCid.ContainsKey(c.Cid) || _houseTenant.ContainsKey(c.HouseId)) { Log(L.T("casa contesa in {0}, ignorato", k)); continue; }
                    _houseByCid[c.Cid] = c;
                    _houseTenant[c.HouseId] = c.Cid;
                }
                EndFindKvp(handle);
            }
        }

        private void PublishHouses()
        {
            var inv = CultureInfo.InvariantCulture;
            var rows = _houseBook.Houses.Select(h => h.Id + "|" + h.Label.Replace("|", " ").Replace(";", " ") + "|"
                + string.Format(inv, "{0:0.0},{1:0.0},{2:0.0}", h.Door.X, h.Door.Y, h.Door.Z));
            GlobalState.Set(Ev.GlobalHouses, string.Join(";", rows), true);
        }

        private void SaveHouseContract(HouseContract c)
        {
            _houseByCid[c.Cid] = c;
            _houseTenant[c.HouseId] = c.Cid;
            SetResourceKvp(HousePrefix + c.Cid, c.Pack());
        }

        private string HouseLabel(string id)
        {
            var h = _houseBook.Get(id);
            return h != null ? h.Label : id;
        }

        /// <summary>Toglie il contratto (scadenza o fine affitto): l'armadio NON si tocca.</summary>
        private void RemoveContract(HouseContract c, string why)
        {
            if (c == null) return;
            _houseByCid.Remove(c.Cid);
            if (_houseTenant.TryGetValue(c.HouseId, out string t) && t == c.Cid) _houseTenant.Remove(c.HouseId);
            DeleteResourceKvp(HousePrefix + c.Cid);
            string label = HouseLabel(c.HouseId);
            var online = OnlineByCid(c.Cid);
            if (online != null)
            {
                if (online.HouseInside == c.HouseId) LeaveHouse(online, true);
                PushNotice(online.Cid, "warn", L.T("L'affitto di {0} è scaduto: l'armadio resta al suo posto", label));
            }
            AddAction(c.Cid, "casa:fine", c.HouseId + " (" + L.T(why) + ")");
        }

        private HouseContract ContractOf(string cid)
        {
            if (string.IsNullOrEmpty(cid) || !_houseByCid.TryGetValue(cid, out var c)) return null;
            if (HouseRules.Expired(c, LedgerBook.UnixNow())) { RemoveContract(c, "scaduto"); return null; }
            return c;
        }

        private void SweepExpiredRents()
        {
            long now = LedgerBook.UnixNow();
            foreach (var c in _houseByCid.Values.Where(x => HouseRules.Expired(x, now)).ToArray()) RemoveContract(c, "scaduto");
        }

        private bool CanHouse(Session s, out string why)
        {
            why = null;
            if (!Ev.IsRp(s.Mode)) why = L.T("Le case ci sono solo nell'RP");
            else if (!s.Alive) why = L.T("Non puoi farlo adesso");
            else if (s.Jailed) why = L.T("Sei in cella");
            return why == null;
        }

        private string HouseInfo(Session s)
        {
            bool open = CanHouse(s, out string why);
            var c = ContractOf(s.Cid);
            long now = LedgerBook.UnixNow();
            var me = PlayerPlace(s.Id);
            string inside = s.HouseInside ?? "";
            var list = _houseBook.Houses.Select(h => Json.Obj("id", h.Id, "label", h.Label, "rent", h.Rent, "buy", h.Buy,
                "days", _houseBook.DaysOf(h, HouseRentDays), "mine", c != null && c.HouseId == h.Id,
                "occupied", _houseTenant.TryGetValue(h.Id, out string t) && t != s.Cid,
                "near", open && inside == "" && me.Distance(h.Door) <= HouseDoorDistance && Math.Abs(h.Door.Z - me.Z) < 4f,
                "inside", inside == h.Id));
            string mineJson = "null";
            if (c != null)
            {
                var h = _houseBook.Get(c.HouseId);
                mineJson = Json.Obj("id", c.HouseId, "label", h != null ? h.Label : c.HouseId, "state", c.State, "since", c.Since, "until", c.Until,
                    "left", HouseRules.Left(c, now), "rent", h != null ? h.Rent : 0, "buy", h != null ? h.Buy : 0, "days", _houseBook.DaysOf(h, HouseRentDays),
                    "inside", inside == c.HouseId);
            }
            return Json.Obj("open", open, "why", why, "money", s.Cash + s.Bank, "inside", inside, "mine", new Json.Raw(mineJson), "houses", Json.Arr(list));
        }

        private void RentHouse(Session s, string text)
        {
            if (!CanHouse(s, out string why)) throw new UserError(why);
            var def = _houseBook.Get((text ?? "").Trim().ToLowerInvariant());
            if (def == null) throw new UserError(L.T("Casa non trovata"));
            if (def.Rent <= 0) throw new UserError(L.T("Questa casa non si affitta"));
            var c = ContractOf(s.Cid);
            if (c != null && c.HouseId != def.Id) throw new UserError(L.T("Hai già un'altra casa: aspetta la scadenza dell'affitto"));
            if (c != null && c.IsOwned) throw new UserError(L.T("Questa casa è già tua"));
            if (_houseTenant.TryGetValue(def.Id, out string tenant) && tenant != s.Cid) throw new UserError(L.T("Questa casa è già occupata"));
            int days = _houseBook.DaysOf(def, HouseRentDays);
            long now = LedgerBook.UnixNow();
            bool renew = c != null && c.HouseId == def.Id;
            if (def.Rent > s.Cash + s.Bank) throw new UserError(L.T("Non hai abbastanza soldi: l'affitto costa ${0}", def.Rent));
            long until = HouseRules.RentUntil(renew, renew ? c.Until : 0, now, days);
            Charge(s, def.Rent, renew ? L.T("Rinnovo affitto") : L.T("Affitto casa"), def.Label);
            SaveHouseContract(new HouseContract { Cid = s.Cid, HouseId = def.Id, State = HouseContract.Rented, Since = renew ? c.Since : now, Until = until });
            Ui.Notify(Players[s.Id], "ok", L.T("{0}: {1} per {2}{3} (${4})", (renew ? L.T("Affitto rinnovato") : L.T("Casa affittata")), def.Label, days, (days == 1 ? L.T(" giorno") : L.T(" giorni")), def.Rent));
            AddAction(s.Cid, renew ? "casa:rinnovo" : "casa:affitto", L.T("{0} ${1} fino al {2}", def.Label, def.Rent, LedgerBook.FormatTime(until)));
        }

        private void BuyHouse(Session s, string text)
        {
            if (!CanHouse(s, out string why)) throw new UserError(why);
            var def = _houseBook.Get((text ?? "").Trim().ToLowerInvariant());
            if (def == null) throw new UserError(L.T("Casa non trovata"));
            if (def.Buy <= 0) throw new UserError(L.T("Questa casa non è in vendita"));
            var c = ContractOf(s.Cid);
            if (c != null && c.HouseId == def.Id && c.IsOwned) throw new UserError(L.T("Questa casa è già tua"));
            if (c != null && c.HouseId != def.Id) throw new UserError(L.T("Hai già un'altra casa"));
            if (_houseTenant.TryGetValue(def.Id, out string tenant) && tenant != s.Cid) throw new UserError(L.T("Questa casa è già occupata"));
            if (def.Buy > s.Cash + s.Bank) throw new UserError(L.T("Non hai abbastanza soldi: la casa costa ${0}", def.Buy));
            Charge(s, def.Buy, L.T("Acquisto casa"), def.Label);
            long now = LedgerBook.UnixNow();
            SaveHouseContract(new HouseContract { Cid = s.Cid, HouseId = def.Id, State = HouseContract.Owned, Since = c != null ? c.Since : now, Until = 0 });
            Ui.Notify(Players[s.Id], "ok", L.T("Casa acquistata: {0} (${1})", def.Label, def.Buy));
            AddAction(s.Cid, "casa:acquisto", def.Label + " $" + def.Buy);
        }

        private void EnterHouse(Session s)
        {
            if (!CanHouse(s, out string why)) throw new UserError(why);
            var c = ContractOf(s.Cid);
            if (c == null) throw new UserError(L.T("Non hai una casa: affittala o comprala dall'app Casa"));
            if (!string.IsNullOrEmpty(s.HouseInside)) throw new UserError(L.T("Sei già in casa"));
            var def = _houseBook.Get(c.HouseId);
            if (def == null) throw new UserError(L.T("Casa non trovata"));
            var me = PlayerPlace(s.Id);
            if (me.Distance(def.Door) > HouseDoorDistance || Math.Abs(def.Door.Z - me.Z) >= 4f) throw new UserError(L.T("Vai alla porta della tua casa: {0}", def.Label));
            CloseStash(s);
            SetPlayerRoutingBucket(Players[s.Id].Handle, HouseBucketBase + def.Index);
            // Prima la comparsa (Spawn esce dalla casa se ce n'è già una aperta), poi si segna che si è dentro.
            Spawn(s, new Spot(def.Inside.X, def.Inside.Y, def.Inside.Z, def.Inside.H), 2000);
            s.HouseInside = def.Id;
            Ui.Notify(Players[s.Id], "info", L.T("Benvenuto a casa: {0} — dal telefono (Casa) apri l'armadio o esci", def.Label));
        }

        private void ExitHouse(Session s)
        {
            if (string.IsNullOrEmpty(s.HouseInside)) throw new UserError(L.T("Non sei in casa"));
            LeaveHouse(s, true);
        }

        /// <summary>Esce dalla casa: chiude l'armadio, rimette il bucket della modalità e, se chiesto, riporta alla porta.</summary>
        private void LeaveHouse(Session s, bool teleportToDoor)
        {
            if (string.IsNullOrEmpty(s.HouseInside)) return;
            string id = s.HouseInside;
            s.HouseInside = "";
            CloseStash(s);
            var def = _houseBook.Get(id);
            int bucket = s.Mode == Ev.RpFull ? FullRpBucket : s.Mode == Ev.RpSemi ? SemiRpBucket : LobbyBucket;
            SetPlayerRoutingBucket(Players[s.Id].Handle, bucket);
            if (teleportToDoor && def != null && Srv.Online(s.Id))
            {
                Spawn(s, new Spot(def.Door.X, def.Door.Y, def.Door.Z, def.Door.H), 1500);
                Ui.Notify(Players[s.Id], "info", L.T("Sei uscito di casa"));
            }
        }

        private void OpenHouseStash(Session s)
        {
            if (!CanHouse(s, out string why)) throw new UserError(why);
            if (string.IsNullOrEmpty(s.HouseInside)) throw new UserError(L.T("L'armadio si apre in casa"));
            var def = _houseBook.Get(s.HouseInside);
            OpenStash(s, HouseStashPrefix + s.Cid, L.T("Armadio{0}", (def != null ? " - " + def.Label : "")), HouseSlots, HouseKg);
        }
    }
}
