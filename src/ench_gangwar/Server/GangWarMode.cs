using System;
using System.Collections.Generic;
using System.Linq;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Tre bande, ognuna con la sua zona difesa dai suoi NPC. Le zone prese agli altri danno punti; si conquistano eliminando chi
    /// le difende e restandoci senza nemici. Ogni giocatore ha i suoi uomini (GangCrew) e alla base ci sono tre auto (GangCars).
    /// </summary>
    public sealed class GangWarMode : ModeBase
    {
        private const int CaptureSeconds = 20, PointsToWin = 300, CapturePay = 25, ZonePayCooldown = 600;
        private const int RespawnMs = 5500, PickMs = 3000;
        private const string PickMenu = "gangpick";

        private sealed class Zone
        {
            public string Name; public Spot Center; public float Radius;
            /// <summary>Squadra di casa, -1 = di nessuno.</summary>
            public int Home = -1;
            public int Owner = -1, Taker = -1, Progress, PayWait;
            /// <summary>NPC che la difendono, null se la zona non ne ha.</summary>
            public GangSquad Gang;
            public bool Contest, Told;
        }
        private sealed class Team { public string Name; public Spot Base; public int Points; }

        private readonly List<Zone> _zones = new List<Zone>();
        private readonly List<Team> _teams = new List<Team>();
        private int _pause;
        private string _lastZones = "", _lastOrders = "";
        private int _sameOrders;
        private string _lastPick = "";
        private readonly GangCrew _crew;
        private readonly GangCars _cars;
        private readonly HashSet<int> _down = new HashSet<int>();
        private readonly Dictionary<int, long> _pickAt = new Dictionary<int, long>();
        private readonly RpcHost _rpc;
        private sealed class Order { public string Model; public long Until; }
        private readonly Dictionary<int, Order> _orders = new Dictionary<int, Order>();
        private readonly Dictionary<int, long> _carAt = new Dictionary<int, long>();
        private readonly Dictionary<int, string> _effects = new Dictionary<int, string>();

        public GangWarMode() : base("gangwar", "Gang War", L.T("Viola, Verdi o Rossi: scegli la banda, parti con i tuoi uomini e prendi le zone degli altri."), 500, 32, true)
        {
            _crew = new GangCrew(Bucket, OnCrewDown);
            _cars = new GangCars(Bucket);
            var rows = ReadData("data/zone.txt");
            foreach (var p in rows)
                if (p[0] == "base" && p.Length >= 3 && Spot.TryParse(p[2], out var b)) _teams.Add(new Team { Name = L.T(p[1]), Base = b });
            foreach (var p in rows)
            {
                if (L.Word(p[0]) == "auto" && p.Length >= 3 && Spot.TryParse(p[2], out var car) && TeamOf(p[1]) >= 0) _cars.Add(TeamOf(p[1]), car);
                else if (L.Word(p[0]) == "zona" && p.Length >= 4 && Spot.TryParse(p[2], out var c) && int.TryParse(p[3], out int r))
                {
                    var z = new Zone { Name = L.T(p[1]), Center = c, Radius = r, Home = p.Length >= 6 ? TeamOf(p[5]) : -1 };
                    z.Owner = z.Home;
                    if (z.Home >= 0 && int.TryParse(p[4], out int count) && count > 0) z.Gang = new GangSquad(z.Home, count, c, r, Bucket, Credit, (ped, by) => OnGangDown(z, ped, by));
                    _zones.Add(z);
                }
            }
            if (_teams.Count < 2 || _teams.Count > GangBook.Count || _zones.Count == 0) throw new InvalidOperationException(L.T("data/zone.txt: servono 2 o 3 basi e almeno 1 zona"));
            _rpc = new RpcHost(EventHandlers, (name, args) => TriggerEvent(name, args), id => Players[id]);
            _rpc.Add("gangwar:car", 500, (id, model, n) => OrderCar(id, model));
            OnServer.Net(EventHandlers, "ench_gangwar:server:carSpot", (p, id, a) => DeliverCar(id, a));
            OnServer.Net(EventHandlers, "ench_gangwar:server:pick", (p, id, a) => OnPick(id, a.Int(0)));
            OnServer.Net(EventHandlers, "ench_gangwar:server:effect", (p, id, a) =>
            {
                if (Members.ContainsKey(id) && GangWarRules.EffectOk(a.Str(0) ?? "")) _effects[id] = a.Str(0);
            });
            // Ognuno parla solo di se' e dei suoi uomini: "questi mi vedono" (guardia, o guardia:uomo) e "ho sparato". Distanze ricontrollate qui.
            OnServer.Net(EventHandlers, "ench_gangwar:server:seen", (p, id, a) =>
            {
                string nets = a.Str(0) ?? "";
                if (nets.Length > 500 || !Sense(id, out GangPoint at)) return;
                foreach (string one in nets.Split(','))
                {
                    string[] pair = one.Split(':');
                    int man = 0;
                    if (pair.Length > 2 || !int.TryParse(pair[0], out int net) || pair.Length == 2 && !int.TryParse(pair[1], out man)) continue;
                    GangPoint who = at;
                    if (man != 0 && !_crew.Find(id, man, out who)) continue;
                    foreach (var z in _zones) if (z.Gang != null && z.Home != Members[id].Tag) z.Gang.Seen(net, man == 0 ? id : -man, who);
                }
            });
            OnServer.Net(EventHandlers, "ench_gangwar:server:shot", (p, id, a) =>
            {
                if (Sense(id, out GangPoint at)) foreach (var z in _zones) if (z.Home != Members[id].Tag) z.Gang?.Shot(id, at, a.Bool(0));
            });
            On.Event(EventHandlers, "onResourceStop", a =>
            {
                if (a.Str(0) != GetCurrentResourceName() || GetResourceState(a.Str(0)) == "started") return;
                foreach (var z in _zones) z.Gang?.Clear();
                _crew.Clear();
                _cars.Clear();
            });
        }

        private int TeamOf(string name) => _teams.FindIndex(t => t.Name == L.T(name));
        private static GangPoint Point(CitizenFX.Core.Vector3 p) => new GangPoint(p.X, p.Y, p.Z);

        /// <summary>A chi conta un'uccisione: il giocatore, la sua auto o uno dei suoi uomini. 0 = nessuno.</summary>
        private int Credit(int source)
        {
            if (source == 0) return 0;
            foreach (int id in Members.Keys)
            {
                int ped = GetPlayerPed(id.ToString());
                if (ped != 0 && (ped == source || GetVehiclePedIsIn(ped, false) == source)) return id;
            }
            return _crew.LeaderOf(source);
        }

        // ------------------------------------------------------------------ NPC: chi difende e chi segue
        private void OnGangDown(Zone z, int ped, int by) => OnNpcDown(ped, z.Home, by);
        private void OnCrewDown(int ped, int gang) => OnNpcDown(ped, gang, Credit(GetPedSourceOfDeath(ped)));

        private void OnNpcDown(int ped, int gang, int by)
        {
            Members.TryGetValue(by, out var m);
            string effect = m != null && _effects.TryGetValue(by, out string e) ? e : m != null ? GangWarRules.Effects[0] : GangWarRules.NoEffect;
            int net = NetworkGetNetworkIdFromEntity(ped);
            foreach (var o in Members.Values) P(o).TriggerEvent("ench_gangwar:client:npcDown", net, effect, gang);
            if (m != null && m.Tag != gang && _pause == 0) AddPoints(m.Tag, 1);
        }

        private bool Sense(int id, out GangPoint at)
        {
            at = default(GangPoint);
            if (!Members.TryGetValue(id, out var m) || !m.Alive) return false;
            var p = Srv.Position(id);
            at = new GangPoint(p.X, p.Y, p.Z);
            return true;
        }

        private void SendOrders()
        {
            string text = string.Join(";", _zones.Where(z => z.Gang != null).SelectMany(z => z.Gang.Orders()).Concat(_crew.Orders()));
            if (text == _lastOrders && ++_sameOrders % 5 != 0) return; // ripetuti ogni 5 secondi per chi e' appena entrato
            _lastOrders = text;
            foreach (var m in Members.Values) P(m).TriggerEvent("ench_gangwar:client:npc", text);
        }

        /// <summary>Riquadro della conquista: la zona piu' vicina a chi guarda. La propria si vede solo se qualcuno la attacca.</summary>
        private string ZonePanel(Member m)
        {
            var me = Srv.Position(m.Id);
            var z = _zones.OrderBy(o => o.Home == m.Tag && o.Owner == m.Tag && !o.Contest && o.Progress == 0).ThenBy(o => o.Center.Distance2D(me)).First();
            bool home = z.Home == m.Tag;
            string state = !home && z.Gang != null && z.Gang.Left > 0 ? "gang" : z.Contest ? "contest" : z.Progress > 0 ? (z.Taker == m.Tag ? "take" : "steal") : z.Owner >= 0 && z.Owner != z.Home ? "held" : home ? "home" : "free";
            return Json.Obj("kind", "gangwar", "gang", z.Home < 0 ? "" : L.T(GangBook.Names[z.Home]), "zone", z.Name, "state", state, "owner", z.Owner, "taker", z.Progress > 0 ? z.Taker : -1,
                "progress", z.Progress * 100 / CaptureSeconds, "left", CaptureSeconds - z.Progress, "inside", z.Center.Distance2D(me) <= z.Radius,
                "meters", (int)z.Center.Distance2D(me), "total", z.Gang == null ? 0 : z.Gang.Total, "killed", z.Gang == null ? 0 : z.Gang.Total - z.Gang.Left,
                "mine", z.Gang == null ? 0 : z.Gang.KillsOf(m.Id));
        }

        // ------------------------------------------------------------------ auto dal telefono (F3)
        private string OrderCar(int id, string model)
        {
            if (!Members.TryGetValue(id, out var m)) throw new RpcHost.UserError(L.T("Funziona solo nella Gang War"));
            if (!GangWarRules.CarOk(model)) throw new RpcHost.UserError(L.T("Auto non valida"));
            if (!m.Alive) throw new RpcHost.UserError(L.T("Non puoi farlo a terra"));
            if (GetVehiclePedIsIn(GetPlayerPed(id.ToString()), false) != 0) throw new RpcHost.UserError(L.T("Scendi dall'auto prima di chiamarne un'altra"));
            long now = GetGameTimer(), wait = _carAt.TryGetValue(id, out long last) ? last + GangWarRules.CarWaitMs - now : 0;
            if (wait > 0) throw new RpcHost.UserError(L.T("Aspetta {0} secondi per un'altra auto", (wait + 999) / 1000));
            _orders[id] = new Order { Model = model, Until = now + GangWarRules.SpotWaitMs };
            P(m).TriggerEvent("ench_gangwar:client:carSpot"); // la strada piu' vicina la sa solo il gioco del giocatore
            return "{}";
        }

        private void DeliverCar(int id, Args a)
        {
            if (!_orders.TryGetValue(id, out var o)) return;
            _orders.Remove(id);
            if (!Members.TryGetValue(id, out var m) || !m.Alive || GetGameTimer() > o.Until) return;
            var me = Srv.Position(id);
            if (!GangWarRules.SpotOk(a.Float(0), a.Float(1), a.Float(2), a.Float(3), me.X, me.Y, me.Z))
            {
                Ui.Notify(P(m), "warn", L.T("Qui vicino non c'è una strada: spostati e riprova"));
                return;
            }
            GiveVehicle(m, o.Model, new Spot(a.Float(0), a.Float(1), a.Float(2), a.Float(3)));
            if (m.Vehicle == 0) { Ui.Notify(P(m), "error", L.T("Auto non riuscita, riprova")); return; }
            SetVehicleColours(m.Vehicle, GangCars.Paint[m.Tag], GangCars.Paint[m.Tag]);
            _carAt[id] = GetGameTimer();
        }

        // ------------------------------------------------------------------ scelta della banda
        // Tag = squadra (0 viola, 1 verde, 2 rosso)
        internal override void OnEnter(Member m)
        {
            // Si parte subito nella banda con meno gente; il menu si apre da solo e la scelta e' libera.
            m.Tag = Enumerable.Range(0, _teams.Count).OrderBy(t => Members.Values.Count(o => o != m && o.Tag == t)).First();
            Welcome(m);
            Spawn(m, _teams[m.Tag].Base, 4000);
            OfferPick(m);
        }

        private void Welcome(Member m) => Ui.Announce(P(m), L.T("Squadra {0}", _teams[m.Tag].Name), L.T("Prendi un'auto e vai a conquistare. I tuoi uomini vengono con te"), 5000, "enter");

        /// <summary>Poco dopo l'ingresso: il menu F5 che ha chiesto il cambio modalita' si chiude prima.</summary>
        private async void OfferPick(Member m)
        {
            await Delay(700);
            if (!Members.TryGetValue(m.Id, out var now) || now != m) return;
            _lastPick = "";
            PushPick();
            P(m).TriggerEvent("ench_nui:client:open", PickMenu);
        }

        private void OnPick(int id, int team)
        {
            if (!Members.TryGetValue(id, out var m) || team < 0 || team >= _teams.Count) return;
            long now = GetGameTimer();
            if (team != m.Tag && _pickAt.TryGetValue(id, out long last) && now - last < PickMs) return;
            P(m).TriggerEvent("ench_nui:client:closeMenu", PickMenu);
            if (team == m.Tag) return;
            _pickAt[id] = now;
            m.Tag = team;
            _orders.Remove(id);
            _crew.Dismiss(id);
            DeleteVehicle(m);
            Welcome(m);
            if (!_down.Contains(id)) Spawn(m, _teams[team].Base, 4000); // chi e' a terra ricompare gia' nella base nuova
            PushPick();
        }

        private void PushPick()
        {
            var rows = _teams.Select((t, i) => Json.Obj("id", i, "name", t.Name, "npc", L.T(GangBook.Names[i]), "points", t.Points, "players", Members.Values.Count(m => m.Tag == i),
                "zone", _zones.Where(z => z.Home == i).Select(z => z.Name).FirstOrDefault() ?? "", "zones", _zones.Count(z => z.Owner == i))).ToList();
            string teams = Json.Arr(rows).Text, key = teams + string.Join(",", Members.Values.Select(m => m.Id + ":" + m.Tag));
            if (key == _lastPick) return;
            _lastPick = key;
            foreach (var m in Members.Values) Ui.Push(P(m), Json.Obj("action", "gangPick", "gangPick", new Json.Raw(Json.Obj("mine", m.Tag, "teams", new Json.Raw(teams)))));
        }

        internal override void OnSpawned(Member m)
        {
            P(m).TriggerEvent(Ev.CTeam, m.Tag); // dopo la comparsa, che riaccende il fuoco amico
            Loadout(m, GunBook.Kit, 100);
            _down.Remove(m.Id);
            var home = _teams[m.Tag].Base;
            _crew.Call(m.Id, m.Tag, new GangPoint(home.X, home.Y, home.Z), GangCrew.Size(Members.Count));
            _carAt.Remove(m.Id); // appena si ricompare l'auto dal telefono e' subito disponibile
            _lastZones = "";
            Push();
        }

        internal override void OnKilled(Member victim, Member killer, int weapon)
        {
            SpawnLater(victim, () => _teams[victim.Tag].Base, RespawnMs, 4000);
            _orders.Remove(victim.Id);
            _down.Add(victim.Id);
            // Lo sanno tutti: ognuno disegna l'effetto scelto da chi ha ucciso; chi e' a terra ha anche la cam di morte.
            string effect = killer != null && _effects.TryGetValue(killer.Id, out string e) ? e : killer != null ? GangWarRules.Effects[0] : GangWarRules.NoEffect;
            int meters = killer == null ? 0 : (int)Math.Round(CitizenFX.Core.Vector3.Distance(Srv.Position(killer.Id), Srv.Position(victim.Id)));
            string how = Weapons.Label(weapon), name = killer == null ? "" : killer.Name;
            int npc = 0, team = killer == null ? -1 : killer.Tag;
            Member boss = null; // l'ha ucciso uno degli uomini di questo giocatore: conta a lui
            if (killer == null)
            {
                int source = GetPedSourceOfDeath(GetPlayerPed(victim.Id.ToString()));
                npc = _zones.Where(z => z.Gang != null).Select(z => z.Gang.NetOf(source)).FirstOrDefault(n => n != 0);
                team = npc == 0 ? -1 : _zones.First(z => z.Gang != null && z.Gang.NetOf(source) != 0).Home;
                if (npc == 0 && Members.TryGetValue(_crew.LeaderOf(source), out boss)) { npc = _crew.NetOf(source); team = boss.Tag; }
                if (npc != 0)
                {
                    name = boss == null ? L.T(GangBook.Names[team]) : L.T("{0} (uomo di {1})", L.T(GangBook.Names[team]), boss.Name);
                    meters = (int)Math.Round(CitizenFX.Core.Vector3.Distance(GetEntityCoords(source), Srv.Position(victim.Id)));
                }
            }
            foreach (var m in Members.Values)
                P(m).TriggerEvent("ench_gangwar:client:killed", victim.Id, killer == null ? 0 : killer.Id, name, team, how, meters, effect, RespawnMs, npc, victim.Tag);
            if (killer == null) killer = boss;
            if (killer == null || killer.Tag == victim.Tag || _pause > 0) return;
            killer.Score++;
            AddPoints(killer.Tag, 2);
        }

        internal override void OnLeave(Member m)
        {
            _orders.Remove(m.Id);
            _carAt.Remove(m.Id);
            _effects.Remove(m.Id);
            _pickAt.Remove(m.Id);
            _down.Remove(m.Id);
            _crew.Dismiss(m.Id);
            foreach (var z in _zones) z.Gang?.Forget(m.Id);
            if (Members.Count == 0) { Reset(); _crew.Clear(); _cars.Clear(); } // nessuno in partita: niente NPC e auto in giro
            Push();
        }

        private int _ticks;
        protected override void OnSecond()
        {
            if (_ticks++ % 5 == 0) _rpc.Announce();
            if (Members.Count == 0) return;
            if (_pause > 0) { if (--_pause == 0) Restart(); return; }

            var alive = Members.Values.Where(m => m.Alive).Select(m => new { M = m, Pos = Srv.Position(m.Id) }).ToList();
            var people = alive.Select(a => Point(a.Pos)).ToList();
            _crew.Second(id => Point(Srv.Position(id)), id => Members.TryGetValue(id, out var m) && m.Alive && AtHome(m));
            _cars.Second(new HashSet<int>(Members.Values.Select(m => m.Tag)), people, new HashSet<int>(Members.Keys.Select(id => GetVehiclePedIsIn(GetPlayerPed(id.ToString()), false)).Where(v => v != 0)));
            var foes = alive.Select(a => new GangFoe { Id = a.M.Id, Leader = a.M.Id, Gang = a.M.Tag, At = Point(a.Pos) }).Concat(_crew.Foes()).ToList();
            foreach (var z in _zones)
            {
                if (z.Gang != null) StepGang(z, foes.Where(f => f.Gang != z.Home).ToList(), people);
                if (z.PayWait > 0) z.PayWait--;
                var inside = alive.Where(a => z.Center.Distance2D(a.Pos) <= z.Radius && Math.Abs(a.Pos.Z - z.Center.Z) < 30f).Select(a => a.M).ToList();
                var tags = inside.Select(m => m.Tag).Distinct().ToList();
                z.Contest = tags.Count > 1;
                int alone = tags.Count == 1 ? tags[0] : -1;
                if (z.Gang != null && z.Gang.Left > 0) { z.Progress = 0; continue; } // prima si eliminano tutti
                if (alone < 0 || alone == z.Owner)
                {
                    if (tags.Count == 0 || alone == z.Owner) z.Progress = 0; // contesa: il progresso resta fermo
                }
                else
                {
                    if (z.Taker != alone) { z.Taker = alone; z.Progress = 0; }
                    if (++z.Progress >= CaptureSeconds) Capture(z, alone, inside);
                }
                if (z.Owner >= 0 && z.Owner != z.Home && _pause == 0) AddPoints(z.Owner, 1, false);
            }
            PushZones();
            SendOrders();
            if (_pause == 0) Push();
        }

        private bool AtHome(Member m) => _teams[m.Tag].Base.Distance2D(Srv.Position(m.Id)) < 60f;

        private void StepGang(Zone z, List<GangFoe> foes, List<GangPoint> people)
        {
            if (z.Gang.Second(foes, people))
            {
                if (z.Owner != z.Home) NotifyAll("warn", L.T("{0}: i {1} si sono ripresi la zona", z.Name, L.T(GangBook.Names[z.Home])));
                z.Owner = z.Home;
                z.Taker = -1;
                z.Progress = 0;
                z.Told = false;
            }
            if (!z.Gang.Beaten) { if (z.Gang.Left > 0) z.Told = false; return; }
            if (z.Told) return;
            z.Told = true;
            NotifyAll("ok", L.T("{0}: {1} eliminati. Resta {2} secondi nella zona per conquistarla", z.Name, L.T(GangBook.Names[z.Home]), CaptureSeconds));
        }

        private void Capture(Zone z, int team, List<Member> inside)
        {
            z.Owner = team;
            z.Progress = 0;
            if (team == z.Home) z.Gang?.Retaken(); else z.Gang?.Conquered();
            NotifyAll("info", L.T("{0} conquistano {1}", _teams[team].Name, z.Name));
            // Paga solo se c'e' almeno un avversario in partita, una volta ogni 10 minuti per zona.
            if (z.PayWait > 0 || Members.Values.All(m => m.Tag == team)) return;
            z.PayWait = ZonePayCooldown;
            foreach (var m in inside) { Pay(m, CapturePay, L.T("Zona conquistata")); Xp(m, 150, L.T("Zona conquistata")); }
        }

        private int _halfTicks;
        private void AddPoints(int team, int n, bool now = true)
        {
            // Le zone danno 1 punto ogni 3 secondi circa.
            if (!now && ++_halfTicks % 3 != 0) return;
            _teams[team].Points += n;
            if (_teams[team].Points < PointsToWin || _pause > 0) return;
            _pause = 10;
            AnnounceAll(L.T("Vincono i {0}", _teams[team].Name), string.Join(" - ", _teams.Select(t => t.Name + " " + t.Points)), 8000, m => m.Tag == team ? "win" : "lose");
            if (Members.Values.Any(m => m.Tag != team)) foreach (var m in Members.Values.Where(m => m.Tag == team)) { Pay(m, 40, L.T("Vittoria di squadra")); Xp(m, 400, L.T("Vittoria di squadra"), true); }
        }

        private void Reset()
        {
            foreach (var t in _teams) t.Points = 0;
            foreach (var z in _zones) { z.Owner = z.Home; z.Taker = -1; z.Progress = 0; z.Contest = z.Told = false; z.Gang?.Refill(); }
        }

        private void Restart()
        {
            Reset();
            foreach (var m in Members.Values.ToArray()) { m.Score = 0; Spawn(m, _teams[m.Tag].Base, 4000); }
        }

        private void Push()
        {
            PushPick();
            string sub = string.Join("  -  ", _teams.Select(t => t.Name + " " + t.Points));
            var top = Members.Values.OrderByDescending(m => m.Score).Take(6).ToList();
            foreach (var me in Members.Values) Ui.Push(P(me), MatchJson("Gang War", sub, -1, top, m => _teams[m.Tag].Name + " " + m.Score, ZonePanel(me)));
        }

        private void PushZones()
        {
            // "x,y,z,raggio,proprietario,avanzamento,nome;..." letto da GangWarClient
            string s = string.Join(";", _zones.Select(z => string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0},{1},{2},{3},{4},{5},{6}", z.Center.X, z.Center.Y, z.Center.Z, z.Radius, z.Owner, z.Progress * 100 / CaptureSeconds, z.Name)));
            if (s == _lastZones) return;
            _lastZones = s;
            foreach (var m in Members.Values) P(m).TriggerEvent("ench_gangwar:client:zones", s);
        }
    }
}
