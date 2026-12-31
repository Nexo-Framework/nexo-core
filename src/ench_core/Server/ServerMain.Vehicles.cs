using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Veicoli di proprietà (M2): catalogo concessionario, garage fisici, richiamo/parcheggio,
    /// sequestro per distruzione o abbandono, rivendita. Regole pure in Logic/Vehicles.cs.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string VehiclePrefix = "veh:", VehicleIndexPrefix = "vehicles:";
        private const float GarageNear = 15f;
        /// <summary>Quanto si può stare lontani dal concessionario (o da un'auto esposta) per comprare sul posto.</summary>
        private const float DealerNear = 40f;
        /// <summary>Per parcheggiare anche l'auto deve essere al garage, non solo il proprietario.</summary>
        private const float CarNear = 20f;

        private VehicleCatalog _catalog = new VehicleCatalog();
        private GarageBook _garages = new GarageBook();
        private Showroom _showroom = new Showroom();
        /// <summary>Targa -> veicolo di proprietà (tutti i personaggi).</summary>
        private readonly Dictionary<string, OwnedVehicle> _vehicles = new Dictionary<string, OwnedVehicle>();
        /// <summary>Targa -> entita' del veicolo attualmente fuori dal garage.</summary>
        private readonly Dictionary<string, int> _outCars = new Dictionary<string, int>();
        private readonly Dictionary<string, long> _outSpawned = new Dictionary<string, long>();
        private readonly Random _plateRng = new Random();

        private int MaxGarageSlots { get { return Math.Max(1, Math.Min(20, GetConvarInt("ench_garage_slots", 4))); } }
        private int ResalePercent { get { return Math.Max(0, Math.Min(100, GetConvarInt("ench_resale_percent", 60))); } }
        private int DefaultImpoundFee { get { return VehicleRules.ClampFee(GetConvarInt("ench_impound_fee", 50)); } }

        private void AddVehiclesRpc()
        {
            _rpc["garage:list"] = (s, text, n) => GarageList(s);
            _rpc["dealer:list"] = (s, text, n) => DealerList(s);
            _rpc["garage:summon"] = (s, text, n) => { SummonVehicle(s, text); return GarageList(s); };
            _rpc["garage:park"] = (s, text, n) => { ParkVehicle(s, text); return GarageList(s); };
            _rpc["garage:sell"] = (s, text, n) => { SellVehicle(s, text); return GarageList(s); };
            _rpc["garage:release"] = (s, text, n) => { ReleaseVehicle(s, text); return GarageList(s); };
            _rpc["dealer:buy"] = (s, text, n) => { BuyVehicle(s, text); return DealerList(s); };
            _rpc["dealer:buyHere"] = (s, text, n) => { BuyVehicleHere(s, text); return DealerList(s); };
        }

        private void AddVehiclesApi()
        {
            Export("GetVehicles", new Func<object, object>(cid => string.IsNullOrEmpty(cid as string) ? new List<object>() :
                _vehicles.Values.Where(v => v.Owner == (cid as string)).OrderBy(v => v.Plate, StringComparer.Ordinal).Select(v => (object)VehicleInfo(v)).ToList()));
            Export("GetVehicle", new Func<object, object>(plate =>
            {
                string p = (plate as string ?? "").Trim().ToUpperInvariant();
                return p.Length > 0 && _vehicles.TryGetValue(p, out var v) ? VehicleInfo(v) : null;
            }));
            Export("GetGarages", new Func<object>(() => _garages.Garages.Select(g => (object)new Dictionary<string, object>
            {
                { "id", g.Id }, { "label", g.Label }, { "slots", g.Slots }, { "used", GarageUsed(g.Id) },
                { "x", g.At.X }, { "y", g.At.Y }, { "z", g.At.Z }, { "h", g.At.H },
            }).ToList()));
        }

        private void LoadVehicles()
        {
            _catalog = VehicleCatalog.Parse(LoadResourceFile(GetCurrentResourceName(), "data/veicoli.txt"));
            foreach (string e in _catalog.Errors) Log(L.T("veicoli.txt: {0}", e));
            _garages = GarageBook.Parse(LoadResourceFile(GetCurrentResourceName(), "data/garage.txt"));
            foreach (string e in _garages.Errors) Log(L.T("garage.txt: {0}", e));
            _showroom = Showroom.Parse(LoadResourceFile(GetCurrentResourceName(), "data/concessionario.txt"), _garages, _catalog);
            foreach (string e in _showroom.Errors) Log(L.T("concessionario.txt: {0}", e));
            PublishGarages();

            _vehicles.Clear();
            _outCars.Clear();
            _outSpawned.Clear();
            var owners = new HashSet<string>();
            int h = StartFindKvp(VehiclePrefix);
            if (h != -1)
            {
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(h)))
                {
                    var v = OwnedVehicle.Parse(GetResourceKvpString(k));
                    if (v == null || VehiclePrefix + v.Plate != k) { Log(L.T("veicolo non valido in {0}, ignorato", k)); continue; }
                    bool changed = false;
                    if (v.IsOut) { v.State = OwnedVehicle.Parked; changed = true; } // dopo un riavvio non ci sono veicoli in strada
                    if (_garages.Garage(v.Garage) == null)
                    {
                        var g = FreeGarageFor(v.Owner);
                        v.Garage = g != null ? g.Id : "";
                        changed = true;
                    }
                    if (v.IsImpounded && v.Fee <= 0) { v.Fee = DefaultImpoundFee; changed = true; }
                    // Se le tariffe sono scese, chi ha gia' l'auto al deposito paga al massimo la piu' alta di oggi.
                    int top = _garages.Impounds.Count > 0 ? _garages.Impounds.Max(i => VehicleRules.ClampFee(i.Fee)) : DefaultImpoundFee;
                    if (v.IsImpounded && v.Fee > top) { v.Fee = top; changed = true; }
                    if (!v.IsImpounded) { v.Reason = ""; v.Fee = 0; }
                    if (changed) SetResourceKvp(VehiclePrefix + v.Plate, v.Pack());
                    _vehicles[v.Plate] = v;
                    owners.Add(v.Owner);
                }
                EndFindKvp(h);
            }
            foreach (string owner in owners) SaveOwnerIndex(owner);
        }

        private void CleanupOutVehicles()
        {
            foreach (int ent in _outCars.Values) Garage.Delete(ent);
            _outCars.Clear();
            _outSpawned.Clear();
        }

        // ------------------------------------------------------------------ archivio e regole
        private static string CleanGarage(string s) => (s ?? "").Replace("|", " ").Replace(";", " ");

        private void PublishGarages()
        {
            var rows = new List<string>();
            foreach (var g in _garages.Garages) rows.Add("garage|" + g.Id + "|" + CleanGarage(g.Label) + "|" + g.At + "|" + g.Slots);
            foreach (var g in _garages.Impounds) rows.Add("sequestro|" + g.Id + "|" + CleanGarage(g.Label) + "|" + g.At + "|" + g.Fee);
            foreach (var g in _garages.Dealers) rows.Add("concessionario|" + g.Id + "|" + CleanGarage(g.Label) + "|" + g.At + "|0");
            GlobalState.Set(Ev.GlobalGarages, string.Join(";", rows), true);
            GlobalState.Set(Ev.GlobalShowroom, string.Join(";", _showroom.Stands.Select(s =>
            {
                var def = _catalog.Get(s.Model);
                return def.Model + "|" + CleanGarage(def.Brand + " " + def.Name) + "  $" + def.Price + "|" + s.At + "|" + def.Color1 + "|" + def.Color2;
            })), true);
        }

        private int OwnedCount(string cid) => _vehicles.Values.Count(v => v.Owner == cid);
        private int GarageUsed(string garageId) => _vehicles.Values.Count(v => v.Garage == garageId);

        private void SaveVehicle(OwnedVehicle v) => SetResourceKvp(VehiclePrefix + v.Plate, v.Pack());

        private void SaveOwnerIndex(string cid)
        {
            string key = VehicleIndexPrefix + cid;
            var plates = _vehicles.Values.Where(v => v.Owner == cid).Select(v => v.Plate).ToArray();
            if (plates.Length == 0) DeleteResourceKvp(key);
            else SetResourceKvp(key, VehicleRules.IndexPack(plates));
        }

        private void RemoveVehicle(OwnedVehicle v)
        {
            _vehicles.Remove(v.Plate);
            _outCars.Remove(v.Plate);
            _outSpawned.Remove(v.Plate);
            DeleteResourceKvp(VehiclePrefix + v.Plate);
            SaveOwnerIndex(v.Owner);
        }

        private static Place PlayerPlace(int id)
        {
            var v = Srv.Position(id);
            return new Place { X = v.X, Y = v.Y, Z = v.Z };
        }

        private static float Distance(Place a, Place b) => a.Distance(b);

        private GarageSpot NearestGarage(Session s, string onlyId, float max)
        {
            var me = PlayerPlace(s.Id);
            GarageSpot best = null;
            float bestD = max;
            foreach (var g in _garages.Garages)
            {
                if (onlyId != null && g.Id != onlyId) continue;
                float d = Distance(g.At, me);
                if (d <= bestD) { bestD = d; best = g; }
            }
            return best;
        }

        private GarageSpot FreeGarageFor(Session s) => PickFreeGarage(s != null ? PlayerPlace(s.Id) : (Place?)null);

        private GarageSpot FreeGarageFor(string cid) => PickFreeGarage(null);

        /// <summary>Garage con posto libero: il più vicino al giocatore, oppure il primo se non c'è una posizione (caricamento).</summary>
        private GarageSpot PickFreeGarage(Place? me)
        {
            var free = _garages.Garages.Where(g => GarageUsed(g.Id) < g.Slots).ToList();
            return me.HasValue ? free.OrderBy(g => Distance(g.At, me.Value)).FirstOrDefault() : free.FirstOrDefault();
        }

        private int ImpoundFeeAt(Place at)
        {
            if (_garages.Impounds.Count == 0) return DefaultImpoundFee;
            var best = _garages.Impounds.OrderBy(i => Distance(i.At, at)).First();
            return VehicleRules.ClampFee(best.Fee);
        }

        private Place VehiclePlace(OwnedVehicle v, Session s)
        {
            if (_outCars.TryGetValue(v.Plate, out int ent) && DoesEntityExist(ent))
            {
                var p = GetEntityCoords(ent);
                return new Place { X = p.X, Y = p.Y, Z = p.Z };
            }
            if (s != null) return PlayerPlace(s.Id);
            var g = _garages.Garage(v.Garage);
            return g != null ? g.At : new Place();
        }

        private string VehicleName(OwnedVehicle v)
        {
            var def = _catalog.Get(v.Model);
            return def != null ? def.Name : v.Model;
        }

        private string VehicleLabel(OwnedVehicle v) => VehicleName(v) + " (" + v.Plate + ")";

        private IDictionary<string, object> VehicleInfo(OwnedVehicle v)
        {
            var def = _catalog.Get(v.Model);
            return new Dictionary<string, object>
            {
                { "plate", v.Plate }, { "model", v.Model }, { "name", def != null ? def.Name : v.Model }, { "brand", def != null ? def.Brand : "" },
                { "category", def != null ? def.Category : "altro" }, { "type", def != null ? def.Type : "automobile" }, { "owner", v.Owner }, { "state", v.State }, { "garage", v.Garage },
                { "color1", v.Color1 }, { "color2", v.Color2 }, { "bought", v.Bought }, { "reason", v.Reason }, { "price", v.Price },
                { "fee", v.Fee }, { "resale", VehicleRules.ResalePrice(v.Price, ResalePercent) },
            };
        }

        // ------------------------------------------------------------------ elenchi e RPC
        private bool CanUseVehicles(Session s, out string why)
        {
            why = null;
            if (!Ev.IsRp(s.Mode)) why = L.T("Le auto di proprietà ci sono solo nel Full RP e nel Semi RP");
            else if (!s.Alive) why = L.T("Non puoi farlo adesso");
            return why == null;
        }

        private void NeedVehicles(Session s)
        {
            if (!CanUseVehicles(s, out string why)) throw new UserError(why);
        }

        private string GarageList(Session s)
        {
            bool open = CanUseVehicles(s, out string why);
            var near = open ? NearestGarage(s, null, GarageNear) : null;
            var cars = _vehicles.Values.Where(v => v.Owner == s.Cid)
                .OrderBy(v => v.IsParked ? 0 : v.IsOut ? 1 : 2).ThenBy(v => v.Plate, StringComparer.Ordinal)
                .Select(v =>
                {
                    var def = _catalog.Get(v.Model);
                    var g = _garages.Garage(v.Garage);
                    return Json.Obj("plate", v.Plate, "model", v.Model, "name", def != null ? def.Name : v.Model, "brand", def != null ? def.Brand : "",
                        "category", def != null ? def.Category : "altro", "state", v.State, "garage", v.Garage, "garageLabel", g != null ? g.Label : v.Garage,
                        "color1", v.Color1, "color2", v.Color2, "price", v.Price, "bought", v.Bought, "fee", v.Fee, "reason", v.Reason,
                        "resale", VehicleRules.ResalePrice(v.Price, ResalePercent));
                }).ToList();
            return Json.Obj("open", open, "why", why, "money", s.Cash + s.Bank, "nearGarage", near != null ? near.Id : null,
                "used", OwnedCount(s.Cid), "max", MaxGarageSlots,
                "garages", Json.Arr(_garages.Garages.Select(g => Json.Obj("id", g.Id, "label", g.Label, "parked", GarageUsed(g.Id), "slots", g.Slots, "near", near != null && near.Id == g.Id))),
                "impounds", Json.Arr(_garages.Impounds.Select(i => Json.Obj("id", i.Id, "label", i.Label, "fee", i.Fee))),
                "cars", Json.Arr(cars));
        }

        private string DealerList(Session s)
        {
            bool open = CanUseVehicles(s, out string why);
            var items = _catalog.Models.Values.Where(m => m.Price > 0).OrderBy(m => m.Price).ThenBy(m => m.Model, StringComparer.Ordinal)
                .Select(m => Json.Obj("model", m.Model, "name", m.Name, "brand", m.Brand, "category", m.Category, "type", m.Type,
                    "price", m.Price, "color1", m.Color1, "color2", m.Color2)).ToList();
            return Json.Obj("open", open, "why", why, "money", s.Cash + s.Bank, "used", OwnedCount(s.Cid), "max", MaxGarageSlots,
                "full", _garages.Garages.Count == 0 || _garages.Garages.All(g => GarageUsed(g.Id) >= g.Slots), "items", Json.Arr(items));
        }

        private OwnedVehicle VehicleOf(Session s, string plateText)
        {
            string plate = (plateText ?? "").Trim().ToUpperInvariant();
            if (plate.Length == 0 || !_vehicles.TryGetValue(plate, out var v) || v.Owner != s.Cid) throw new UserError(L.T("Veicolo non trovato"));
            return v;
        }

        // ------------------------------------------------------------------ azioni
        /// <summary>Compra stando dal concessionario: stessi controlli, ma l'auto si ritira subito davanti all'ingresso, se si può.</summary>
        private void BuyVehicleHere(Session s, string modelText)
        {
            NeedVehicles(s);
            var me = PlayerPlace(s.Id);
            var dealer = _garages.Dealers.FirstOrDefault(d => Distance(d.At, me) <= DealerNear || _showroom.Stands.Any(x => x.Dealer == d.Id && Distance(x.At, me) <= DealerNear));
            if (dealer == null) throw new UserError(L.T("Vai dal concessionario per comprare sul posto"));
            var v = BuyVehicle(s, modelText);
            if (!_showroom.Delivery.TryGetValue(dealer.Id, out var at)) return;
            // Un'auto sola fuori per personaggio, e il posto di consegna dev'essere libero: altrimenti resta in garage, come dal telefono.
            if (_vehicles.Values.Any(o => o.Owner == s.Cid && o.IsOut) || _outCars.Values.Any(e => DoesEntityExist(e) && CarAt(e).Distance(at) < 4f)) return;
            GiveOut(s, v, at, dealer.Id);
        }

        private static Place CarAt(int ent)
        {
            var p = GetEntityCoords(ent);
            return new Place { X = p.X, Y = p.Y, Z = p.Z };
        }

        private OwnedVehicle BuyVehicle(Session s, string modelText)
        {
            NeedVehicles(s);
            string model = (modelText ?? "").Trim().ToLowerInvariant();
            var def = _catalog.Get(model);
            if (def == null || def.Price <= 0) throw new UserError(L.T("Veicolo non in vendita"));
            if (OwnedCount(s.Cid) >= MaxGarageSlots) throw new UserError(L.T("Hai già {0} veicoli: vendine uno", MaxGarageSlots));
            var g = FreeGarageFor(s);
            if (g == null) throw new UserError(L.T("Tutti i garage sono pieni"));
            if (def.Price > s.Cash + s.Bank) throw new UserError(L.T("Non hai abbastanza soldi: costa ${0}", def.Price));
            string plate = VehicleRules.NewPlate(p => _vehicles.ContainsKey(p) || GetResourceKvpString(VehiclePrefix + p) != null, _plateRng);
            Charge(s, def.Price, L.T("Acquisto auto"), def.Name);
            var v = new OwnedVehicle
            {
                Plate = plate, Model = def.Model, Owner = s.Cid, State = OwnedVehicle.Parked, Garage = g.Id,
                Color1 = def.Color1, Color2 = def.Color2, Bought = LedgerBook.UnixNow(), Price = def.Price,
            };
            _vehicles[plate] = v;
            SaveVehicle(v);
            SaveOwnerIndex(v.Owner);
            AddAction(s.Cid, "veicolo:comprato", L.T("{0} {1} (${2}) in {3}", def.Model, plate, def.Price, g.Id));
            TriggerEvent("nexo:vehicleBought", s.Id, plate, def.Model, def.Price);
            Ui.Notify(Players[s.Id], "money", L.T("Comprata {0} (${1}): la trovi al {2}", def.Name, def.Price, g.Label));
            return v;
        }

        private void SellVehicle(Session s, string plateText)
        {
            NeedVehicles(s);
            var v = VehicleOf(s, plateText);
            if (!v.IsParked) throw new UserError(v.IsOut ? L.T("Parcheggia l'auto prima di venderla") : L.T("Ritira l'auto dal sequestro prima di venderla"));
            long refund = VehicleRules.ResalePrice(v.Price, ResalePercent);
            if (s.Bank + refund > MaxMoney) throw new UserError(L.T("Non puoi incassare altri soldi in banca"));
            RemoveVehicle(v);
            if (refund > 0) Money(s, Accounts.Bank, refund, L.T("Vendita auto"));
            AddAction(s.Cid, "veicolo:venduto", v.Model + " " + v.Plate + " ($" + refund + ")");
            TriggerEvent("nexo:vehicleSold", s.Id, v.Plate, v.Model, refund);
            Ui.Notify(Players[s.Id], "money", L.T("Venduta {0}: +${1}", VehicleLabel(v), refund));
        }

        private void SummonVehicle(Session s, string plateText)
        {
            NeedVehicles(s);
            var v = VehicleOf(s, plateText);
            if (v.IsOut) throw new UserError(L.T("Questa auto è già fuori"));
            if (v.IsImpounded) throw new UserError(L.T("È sequestrata: prima la ritiri (${0})", v.Fee));
            if (_vehicles.Values.Any(o => o.Owner == s.Cid && o.IsOut)) throw new UserError(L.T("Hai già un veicolo fuori: parcheggialo prima"));
            var g = _garages.Garage(v.Garage);
            var me = PlayerPlace(s.Id);
            if (g == null || Distance(g.At, me) > GarageNear) throw new UserError(L.T("Vai al {0} per ritirare l'auto", (g != null ? g.Label : "garage")));
            if (!GiveOut(s, v, g.At, g.Id)) throw new UserError(L.T("Impossibile creare il veicolo adesso"));
        }

        /// <summary>Crea l'auto di proprietà in un punto e ci fa salire il padrone. false = non creata, resta in garage.</summary>
        private bool GiveOut(Session s, OwnedVehicle v, Place at, string from)
        {
            var def = _catalog.Get(v.Model);
            string type = def != null ? def.Type : "automobile";
            int veh = Garage.GiveOwned(Players[s.Id], v.Model, type, new Spot(at.X, at.Y, at.Z, at.H), v.Plate, v.Color1, v.Color2,
                e => _outCars.TryGetValue(v.Plate, out int cur) && cur == e);
            if (veh == 0) return false;
            v.State = OwnedVehicle.Out;
            v.Reason = "";
            v.Fee = 0;
            _outCars[v.Plate] = veh;
            _outSpawned[v.Plate] = GetGameTimer();
            SaveVehicle(v);
            SaveOwnerIndex(v.Owner);
            AddAction(s.Cid, "veicolo:ritirato", L.T("{0} {1} da {2}", v.Model, v.Plate, from));
            TriggerEvent("nexo:vehicleSummoned", s.Id, v.Plate, v.Model);
            Ui.Notify(Players[s.Id], "ok", L.T("Auto ritirata: {0}", VehicleLabel(v)));
            return true;
        }

        private void ParkVehicle(Session s, string plateText)
        {
            NeedVehicles(s);
            string plate = (plateText ?? "").Trim().ToUpperInvariant();
            OwnedVehicle v;
            if (plate.Length > 0)
            {
                v = VehicleOf(s, plate);
                if (!v.IsOut) throw new UserError(L.T("Questo veicolo non è fuori"));
            }
            else
            {
                v = _vehicles.Values.FirstOrDefault(x => x.Owner == s.Cid && x.IsOut);
                if (v == null) throw new UserError(L.T("Non hai veicoli fuori"));
            }
            var g = NearestGarage(s, null, GarageNear);
            if (g == null) throw new UserError(L.T("Vai a un garage per parcheggiare"));
            if (_outCars.TryGetValue(v.Plate, out int ent))
            {
                if (!DoesEntityExist(ent)) throw new UserError(L.T("L'auto non si trova: potrebbe essere stata distrutta"));
                if (Distance(VehiclePlace(v, null), g.At) > CarNear) throw new UserError(L.T("Porta l'auto al garage per parcheggiarla"));
                Garage.Delete(ent);
                _outCars.Remove(v.Plate);
            }
            _outSpawned.Remove(v.Plate);
            v.State = OwnedVehicle.Parked;
            v.Garage = g.Id;
            v.Reason = "";
            v.Fee = 0;
            SaveVehicle(v);
            SaveOwnerIndex(v.Owner);
            AddAction(s.Cid, "veicolo:parcheggiato", v.Model + " " + v.Plate + " in " + g.Id);
            TriggerEvent("nexo:vehicleParked", s.Id, v.Plate, v.Model);
            Ui.Notify(Players[s.Id], "ok", L.T("Auto parcheggiata: {0}", VehicleLabel(v)));
        }

        private void ReleaseVehicle(Session s, string plateText)
        {
            NeedVehicles(s);
            var v = VehicleOf(s, plateText);
            if (v.IsParked) throw new UserError(L.T("Questa auto non è sequestrata"));
            if (v.IsOut) throw new UserError(L.T("Prima parcheggia l'auto"));
            int fee = VehicleRules.ClampFee(v.Fee > 0 ? v.Fee : DefaultImpoundFee);
            if (fee > s.Cash + s.Bank) throw new UserError(L.T("Servono ${0} per il ritiro", fee));
            if (fee > 0) Charge(s, fee, L.T("Ritiro dal sequestro"), v.Plate);
            v.State = OwnedVehicle.Parked;
            v.Reason = "";
            v.Fee = 0;
            if (_garages.Garage(v.Garage) == null)
            {
                var g = FreeGarageFor(s);
                if (g != null) v.Garage = g.Id;
            }
            SaveVehicle(v);
            SaveOwnerIndex(v.Owner);
            AddAction(s.Cid, "veicolo:riscattato", v.Model + " " + v.Plate + " ($" + fee + ")");
            TriggerEvent("nexo:vehicleReleased", s.Id, v.Plate, v.Model, fee);
            Ui.Notify(Players[s.Id], "money", L.T("Ritiro dal sequestro: -${0}  {1} è in garage", fee, VehicleLabel(v)));
        }

        // ------------------------------------------------------------------ sequestro e abbandono
        private void Impound(OwnedVehicle v, Session owner, string reason)
        {
            int fee = ImpoundFeeAt(VehiclePlace(v, owner));
            if (_outCars.TryGetValue(v.Plate, out int ent)) { Garage.Delete(ent); _outCars.Remove(v.Plate); }
            _outSpawned.Remove(v.Plate);
            v.State = OwnedVehicle.Impounded;
            v.Reason = reason;
            v.Fee = fee;
            SaveVehicle(v);
            int id = owner != null && Srv.Online(owner.Id) ? owner.Id : 0;
            AddAction(owner != null ? owner.Cid : v.Owner, "veicolo:sequestrato", v.Model + " " + v.Plate + " (" + L.T(reason) + ", $" + fee + ")");
            if (id > 0)
            {
                PushNotice(owner.Cid, "warn", L.T("Auto sequestrata ({0}): ${1} per ritirarla", reason == "distrutta" ? L.T("distrutta") : L.T("abbandonata"), fee));
                TriggerEvent("nexo:vehicleImpounded", id, v.Plate, v.Model, reason, fee);
            }
        }

        private void AutoPark(OwnedVehicle v, Session owner, bool deleteEntity)
        {
            if (deleteEntity && _outCars.TryGetValue(v.Plate, out int ent)) Garage.Delete(ent);
            _outCars.Remove(v.Plate);
            _outSpawned.Remove(v.Plate);
            v.State = OwnedVehicle.Parked;
            v.Reason = "";
            v.Fee = 0;
            if (_garages.Garage(v.Garage) == null)
            {
                var g = FreeGarageFor(v.Owner);
                if (g != null) v.Garage = g.Id;
            }
            SaveVehicle(v);
            int id = owner != null && Srv.Online(owner.Id) ? owner.Id : 0;
            AddAction(owner != null ? owner.Cid : v.Owner, "veicolo:parcheggiato", L.T("{0} {1} (ritorno automatico)", v.Model, v.Plate));
            if (id > 0)
            {
                Ui.Notify(Players[id], "info", L.T("Auto riportata in garage: {0}", VehicleLabel(v)));
                TriggerEvent("nexo:vehicleParked", id, v.Plate, v.Model);
            }
        }

        /// <summary>Chi si disconnette ritrova l'auto in garage senza pagare (puo' essere caduta la linea); chi lascia l'RP restando collegato se la vede sequestrare (regola configurabile).</summary>
        private void HandleVehicleLeave(Session s)
        {
            foreach (var v in _vehicles.Values.Where(x => x.Owner == s.Cid && x.IsOut).ToArray())
            {
                if (!s.Leaving && GetConvarInt("ench_impound_abandoned", 1) != 0) Impound(v, s, "abbandonata");
                else AutoPark(v, s, true);
            }
        }

        private void WatchVehicles()
        {
            if (_outCars.Count == 0) return;
            long now = GetGameTimer();
            foreach (string plate in _outCars.Keys.ToArray())
            {
                if (!_outCars.TryGetValue(plate, out int ent)) continue;
                if (!_vehicles.TryGetValue(plate, out var v) || !v.IsOut) { _outCars.Remove(plate); _outSpawned.Remove(plate); continue; }
                var owner = _sessions.Values.FirstOrDefault(o => o.Slot >= 0 && o.Cid == v.Owner);
                if (owner == null) { AutoPark(v, null, true); continue; }
                if (!Ev.IsRp(owner.Mode)) { Impound(v, owner, "abbandonata"); continue; }
                if (_outSpawned.TryGetValue(plate, out long born) && now - born < 5000) continue;
                if (!DoesEntityExist(ent))
                {
                    if (GetConvarInt("ench_impound_destroyed", 1) != 0) Impound(v, owner, "distrutta");
                    else AutoPark(v, owner, false);
                }
            }
        }
    }
}
