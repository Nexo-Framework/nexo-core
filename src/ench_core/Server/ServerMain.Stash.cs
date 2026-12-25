using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Depositi, bauli e cruscotti. Regole degli spostamenti in Logic/Stash.cs; qui permessi, distanza e salvataggio.
    /// Codici usati da noi: cid:PERSONAGGIO, job:LAVORO, veh:TARGA, glove:TARGA. Gli altri script scelgono i loro.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string StashPrefix = "stash:";
        private const float DepositDistance = 4f, StashRange = 5f, TrunkRange = 9f; // il baule si misura dal centro dell'auto: i furgoni sono lunghi
        private const int EntityVehicle = 2, MissionPopulation = 7;

        private readonly Dictionary<string, Stash> _stashes = new Dictionary<string, Stash>();
        /// <summary>Auto -> targa fissata alla prima apertura ("#numero" se il baule non si salva): cambiare targa dopo non fa entrare nel baule di un altro.</summary>
        private readonly Dictionary<int, string> _plates = new Dictionary<int, string>();
        /// <summary>Auto di noleggio e di lavoro, con l'ora in cui sono state create.</summary>
        private readonly Dictionary<int, long> _tempCars = new Dictionary<int, long>();
        private TrunkBook _trunks;
        private Dictionary<int, TrunkBook.Size> _trunkByModel;

        private void AddStashes()
        {
            _trunks = TrunkBook.Parse(LoadResourceFile(GetCurrentResourceName(), "data/bauli.txt"));
            foreach (string e in _trunks.Errors) Log(L.T("bauli.txt, riga non valida: {0}", e));
            _trunkByModel = new Dictionary<int, TrunkBook.Size>();
            foreach (string n in _trunks.Names) _trunkByModel[GetHashKey(n)] = _trunks.Get(n);

            // testo = da|posto|a|posto|quantita'|oggetto     da, a: b = borsa, s = contenitore; posto di arrivo -1 = dove c'e' spazio; quantita' 0 = tutto
            _rpc["inv:put"] = (s, text, n) =>
            {
                NeedOurBag();
                var p = text.Split('|');
                if (p.Length != 6 || (p[0] != "b" && p[0] != "s") || (p[2] != "b" && p[2] != "s") || !int.TryParse(p[1], out int from) || !int.TryParse(p[3], out int to) || !int.TryParse(p[4], out int count))
                    throw new UserError(L.T("Spostamento non valido"));
                bool fromBox = p[0] == "s", toBox = p[2] == "s";
                var box = s.Open;
                if (fromBox || toBox)
                {
                    if (box == null || !StillThere(s)) { CloseStash(s); throw new UserError(L.T("Sei troppo lontano")); }
                }
                var a = fromBox ? box.Bag : s.Bag;
                // In un deposito condiviso un altro puo' aver spostato le cose un attimo prima: si muove solo l'oggetto che il giocatore ha visto.
                if (from < 0 || from >= a.Length || a[from] == null || a[from].Def.Name != p[5]) { Show(s); throw new UserError(L.T("L'oggetto non è più lì")); }
                var b = toBox ? box.Bag : s.Bag;
                string moved = a[from].Def.Name, swapped = to >= 0 && to < b.Length && b[to] != null ? b[to].Def.Name : null;
                int before = Items.Count(s.Bag, moved), before2 = Items.Count(s.Bag, swapped);
                string error = Stash.Move(ref a, fromBox ? box.Limit : 0, from, ref b, toBox ? box.Limit : 0, to, count);
                if (error != null) throw new UserError(error);

                if (fromBox) box.Bag = a; else s.Bag = a;
                if (toBox) box.Bag = b; else s.Bag = b;
                if (fromBox || toBox)
                {
                    // Prima si salva chi ha perso l'oggetto: se il server cade proprio qui, al peggio manca un oggetto, non si duplica.
                    if (fromBox) SaveStash(box);
                    if (fromBox != toBox) Save(s, false);
                    if (toBox && !fromBox) SaveStash(box);
                    foreach (var o in Viewers(box)) if (o != s) Show(o);
                }
                if (fromBox != toBox)
                {
                    int d = Items.Count(s.Bag, moved) - before, d2 = swapped == null || swapped == moved ? 0 : Items.Count(s.Bag, swapped) - before2;
                    if (d != 0) TriggerEvent("nexo:stashMoved", s.Id, box.Id, moved, -d);
                    if (d2 != 0) TriggerEvent("nexo:stashMoved", s.Id, box.Id, swapped, -d2);
                }
                if (!(fromBox && toBox)) BagChanged(s);
                return Bag(s);
            };

            OnServer.Net(EventHandlers, Ev.StashClose, (p, id, a) => { if (_sessions.TryGetValue(id, out var s)) CloseStash(s); });
            OnServer.Net(EventHandlers, Ev.Trunk, (p, id, a) => Ask(id, s => { if (a.Int(0) == 0) OpenGlove(s); else OpenTrunk(s, a.Int(0)); }));
            OnServer.Net(EventHandlers, Ev.Deposit, (p, id, a) => Ask(id, OpenDeposit));
            OnServer.Local(EventHandlers, Ev.LStash, a => With(a, s =>
            {
                try { OpenStash(s, a.Str(1), a.Str(2), a.Int(3), a.Int(4)); }
                catch (UserError e) { Ui.Notify(Players[s.Id], "warn", e.Message); }
            }));
            OnServer.Local(EventHandlers, Ev.LTempCar, a => _tempCars[a.Int(0)] = GetGameTimer());
        }

        private void AddStashApi()
        {
            Export("RegisterStash", new Func<object, object, object, object, bool>((stash, label, slots, grams) => Shape(stash as string, label, slots, grams) != null));
            Export("OpenStash", new Func<object, object, object, object, object, bool>((id, stash, label, slots, grams) =>
            {
                var s = Find(id);
                if (s == null || ForeignBag) return false;
                var box = Shape(stash as string, label, slots, grams);
                if (box == null) return false;
                try { OpenStash(s, box.Id, box.Label, box.Bag.Length, box.Limit); return true; }
                catch (UserError e) { Ui.Notify(Players[s.Id], "warn", e.Message); return false; }
            }));
            Export("GetStash", new Func<object, object>(stash => !Stash.ValidId(stash as string) ? null : Find(stash as string)?.Bag.Select((b, i) => b == null ? null : (object)new Dictionary<string, object>
            { { "slot", i + 1 }, { "name", b.Def.Name }, { "label", b.Def.Label ?? b.Def.Name }, { "count", b.Count }, { "weight", b.Def.Grams }, { "meta", b.Meta } }).Where(x => x != null).ToList()));
            Export("AddToStash", new Func<object, object, object, object, bool>((stash, item, count, meta) =>
            {
                var box = Shape(stash as string, null, null, null);
                return box != null && Items.Add(box.Bag, Items.Get(item as string), Count(count), Meta(meta), -1, box.Limit) && StashChanged(box);
            }));
            Export("RemoveFromStash", new Func<object, object, object, object, bool>((stash, item, count, meta) =>
            {
                var box = Shape(stash as string, null, null, null);
                return box != null && Items.Remove(box.Bag, item as string, Count(count), Meta(meta)) && StashChanged(box);
            }));
            Export("ClearStash", new Func<object, bool>(stash =>
            {
                var box = Shape(stash as string, null, null, null);
                if (box == null) return false;
                box.Bag = new ItemStack[box.Bag.Length];
                return StashChanged(box);
            }));
        }

        // ================================================================== archivio
        /// <summary>null se non esiste ancora.</summary>
        private Stash Find(string id)
        {
            if (_stashes.TryGetValue(id, out var box)) return box;
            box = Stash.Unpack(id, GetResourceKvpString(StashPrefix + id));
            if (box != null) _stashes[id] = box;
            return box;
        }

        /// <summary>Contenitore con quelle misure, creato se manca. Senza misure restano quelle che ha (50 posti e 100 kg se e' nuovo).</summary>
        private Stash Shape(string id, object label, object slots, object grams)
        {
            if (!Stash.ValidId(id)) return null;
            var box = Find(id) ?? (_stashes[id] = new Stash { Id = id }.Shape(null, 50, 100000));
            long n = Conv.Long(slots), g = Conv.Long(grams);
            return box.Shape(label as string ?? box.Label, n > 0 ? (int)Math.Min(Stash.MaxSlots, n) : box.Bag.Length, g > 0 ? (int)Math.Min(Stash.MaxGrams, g) : box.Limit);
        }

        private static void SaveStash(Stash box)
        {
            if (box.Temporary) return;
            // Vuoto = non occupa posto nell'archivio: chi lo apre ne ridice le misure.
            if (box.Empty) DeleteResourceKvp(StashPrefix + box.Id);
            else SetResourceKvpNoSync(StashPrefix + box.Id, box.Pack());
        }

        private bool StashChanged(Stash box)
        {
            SaveStash(box);
            foreach (var o in Viewers(box)) Show(o);
            return true;
        }

        // ================================================================== aprire e chiudere
        private Session[] Viewers(Stash box) => _sessions.Values.Where(o => o.Open == box).ToArray();

        private void Show(Session s) => Ui.Push(Players[s.Id], Json.Obj("action", "bag", "bag", new Json.Raw(Bag(s))));

        /// <summary>Richiesta di un client: poche al secondo, e un "no" diventa una notifica.</summary>
        private void Ask(int id, Action<Session> run)
        {
            if (!_sessions.TryGetValue(id, out var s) || s.Slot < 0 || ForeignBag) return;
            long now = GetGameTimer();
            if (now - s.LastOpen < 300) return;
            s.LastOpen = now;
            try { run(s); }
            catch (UserError e) { Ui.Notify(Players[id], "warn", e.Message); }
        }

        private void OpenStash(Session s, string id, string label, int slots, int grams, int car = 0, bool glove = false, bool temporary = false)
        {
            NeedOurBag();
            if (s.Jailed) throw new UserError(L.T("Sei in cella"));
            if (!string.IsNullOrEmpty(s.CraftId)) throw new UserError(L.T("Stai preparando: aspetta che finisca"));
            if (!s.InCity || !s.Alive) throw new UserError(L.T("Non puoi aprirlo adesso"));
            var box = Shape(id, label, slots, grams);
            if (box == null) throw new UserError(L.T("Deposito non valido"));
            CloseStash(s);
            box.Temporary = temporary;
            s.Open = box;
            s.OpenCar = car;
            s.OpenGlove = glove;
            s.OpenAt = Srv.Position(s.Id);
            var p = Players[s.Id];
            if (car != 0 && !glove) p.TriggerEvent(Ev.CTrunk, NetworkGetNetworkIdFromEntity(car), true);
            p.TriggerEvent("ench_nui:client:open", "inventory");
            Show(s); // se l'inventario era gia' aperto si aggiorna, altrimenti chiede lui la situazione appena si apre
        }

        private void CloseStash(Session s)
        {
            if (s.Open == null) return;
            int car = s.OpenCar;
            bool trunk = car != 0 && !s.OpenGlove;
            s.Open = null;
            s.OpenCar = 0;
            if (!Srv.Online(s.Id)) return;
            Show(s);
            if (trunk && DoesEntityExist(car)) Players[s.Id].TriggerEvent(Ev.CTrunk, NetworkGetNetworkIdFromEntity(car), false);
        }

        private bool StillThere(Session s)
        {
            if (!s.InCity || !s.Alive || ForeignBag) return false;
            if (s.OpenCar == 0) return Vector3.Distance(Srv.Position(s.Id), s.OpenAt) <= StashRange;
            if (!DoesEntityExist(s.OpenCar)) return false;
            return s.OpenGlove ? CarOf(s.Id) == s.OpenCar : TrunkInReach(s.Id, s.OpenCar);
        }

        private static int CarOf(int id) => GetVehiclePedIsIn(GetPlayerPed(id.ToString()), false);

        private static bool TrunkInReach(int id, int car) => CarOf(id) == 0 && GetVehicleDoorLockStatus(car) < 2
            && GetEntityRoutingBucket(car) == GetPlayerRoutingBucket(id.ToString()) && Vector3.Distance(Srv.Position(id), GetEntityCoords(car)) <= TrunkRange;

        /// <summary>Ogni secondo: chiude a chi si e' allontanato e dimentica le auto sparite.</summary>
        private void WatchStashes()
        {
            foreach (var s in _sessions.Values) if (s.Open != null && !StillThere(s)) CloseStash(s);
            foreach (int car in _plates.Keys.Where(c => !DoesEntityExist(c)).ToArray())
            {
                string plate = _plates[car];
                _plates.Remove(car);
                _tempCars.Remove(car);
                if (plate[0] == '#') { _stashes.Remove("veh:" + plate); _stashes.Remove("glove:" + plate); }
            }
            // Un'auto appena creata puo' metterci un attimo a comparire.
            long now = GetGameTimer();
            foreach (int car in _tempCars.Where(c => now - c.Value > 15000 && !DoesEntityExist(c.Key)).Select(c => c.Key).ToArray()) _tempCars.Remove(car);
        }

        // ================================================================== depositi e auto
        private void OpenDeposit(Session s)
        {
            string places = GetStateBagValue("global", Ev.GlobalDeposits) as object as string ?? "";
            var me = Srv.Position(s.Id);
            if (!Ev.IsRp(s.Mode) || !places.Split(';').Any(t => Spot.TryParse(t, out var spot) && spot.Distance2D(me) <= DepositDistance && Math.Abs(spot.Z - me.Z) < 4f))
                throw new UserError(L.T("Vai a un deposito: li trovi sulla mappa"));
            OpenStash(s, "cid:" + s.Cid, L.T("Deposito personale"), GetConvarInt("ench_deposit_slots", 40), GetConvarInt("ench_deposit_kg", 100) * 1000);
        }

        private void OpenTrunk(Session s, int netId)
        {
            int car = NetworkGetEntityFromNetworkId(netId);
            if (car == 0 || !DoesEntityExist(car) || GetEntityType(car) != EntityVehicle) return;
            if (CarOf(s.Id) == 0 && GetVehicleDoorLockStatus(car) >= 2) throw new UserError(L.T("L'auto è chiusa a chiave"));
            if (!TrunkInReach(s.Id, car)) throw new UserError(L.T("Avvicinati al baule"));
            var size = SizeOf(car);
            if (size == null || size.Slots == 0) throw new UserError(L.T("Questo veicolo non ha un baule"));
            string plate = PlateOf(car);
            OpenStash(s, "veh:" + plate, L.T("Baule"), size.Slots, size.Kg * 1000, car, false, plate[0] == '#');
        }

        /// <summary>TAB in auto: borsa e cruscotto. Se il cruscotto non c'e' si apre solo la borsa.</summary>
        private void OpenGlove(Session s)
        {
            int car = CarOf(s.Id);
            var size = car == 0 || !s.InCity || !s.Alive ? null : SizeOf(car);
            if (size == null || size.GloveSlots == 0) { Players[s.Id].TriggerEvent("ench_nui:client:open", "inventory"); return; }
            string plate = PlateOf(car);
            OpenStash(s, "glove:" + plate, L.T("Cruscotto"), size.GloveSlots, size.GloveKg * 1000, car, true, plate[0] == '#');
        }

        /// <summary>Prima il modello, poi il tipo di veicolo (automobile, bike, boat...).</summary>
        private TrunkBook.Size SizeOf(int car) => _trunkByModel.TryGetValue(GetEntityModel(car), out var s) ? s : _trunks.Get(GetVehicleType(car));

        private string PlateOf(int car)
        {
            if (_plates.TryGetValue(car, out string plate)) return plate;
            plate = new string((GetVehicleNumberPlateText(car) ?? "").ToUpperInvariant().Where(c => c >= ' ' && c < 127 && c != '|' && c != '#').ToArray()).Trim();
            // Si salvano solo le auto create da uno script (garage, concessionario): non il traffico, i noleggi e i mezzi di lavoro.
            if (plate == "" || _tempCars.ContainsKey(car) || GetEntityPopulationType(car) != MissionPopulation) plate = "#" + car;
            else if (_plates.Any(o => o.Value == plate && DoesEntityExist(o.Key))) throw new UserError(L.T("In giro c'è un'altra auto con questa targa"));
            return _plates[car] = plate;
        }
    }
}
