using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Gare su strada: quattro piste, Osservatorio, Ponte, Calafia e RB Ring, e le moto di ench_mirage/data/mirage.txt. Pista e moto si scelgono all'ingresso e prima di ogni gara.</summary>
    public sealed class MotoSprint : MotoMode
    {
        public MotoSprint() : base("moto", "Moto Sprint", L.T("Quattro gare: le colline di Vinewood (Osservatorio), il ponte di Cassidy Creek (Ponte), il Calafia Bridge (Calafia) o il circuito RB Ring. Scegli moto e pista all'ingresso."), 1510,
            new[] { new TrackSpec("moto", "data/strada.txt"), new TrackSpec("moto_ponte", "data/ponte.txt"), new TrackSpec("moto_calafia", "data/calafia.txt"), new TrackSpec("moto_rbring", "data/rbring.txt", "rbring") },
            GearSetup.All(LoadResourceFile("ench_mirage", "data/mirage.txt"))) { }
    }

    /// <summary>Gare di cross sulla pista di Redwood Lights. Pista e regole in data/cross.txt.</summary>
    public sealed class MotoCross : MotoMode
    {
        public MotoCross() : base("motocross", "Moto Cross", L.T("Gare di cross sulla pista di Redwood Lights, tra salti e terra."), 1520,
            new[] { new TrackSpec("motocross", "data/cross.txt") }) { }
    }

    /// <summary>
    /// Gare di moto a ciclo continuo: scelta della pista (se ce n'e' piu' di una), attesa, griglia, corsa, risultati e di nuovo scelta.
    /// Chi entra durante una corsa gira libero e parte alla prossima. Da soli si corre contro il record della pista.
    /// Passaggi, tempi e ordine li calcola il server dalle posizioni (Logic/Race.cs).
    /// </summary>
    public abstract class MotoMode : ModeBase
    {
        protected sealed class TrackSpec
        {
            /// <summary>Map: risorsa con la mappa della pista; se non e' installata la pista non si propone.</summary>
            public readonly string Key, File, Map;
            public TrackSpec(string key, string file, string map = null) { Key = key; File = file; Map = map; }
        }

        private sealed class Track
        {
            public string Key, Name, Desc, Model;
            public int Laps = 3, Version = 1;
            public float Radius = 12f;
            public readonly List<Spot> Grid = new List<Spot>();
            public readonly List<SpawnPoint> Points = new List<SpawnPoint>();
            public long Record;
            public string RecordName = "";
            public BestLaps Best;
            /// <summary>Coda delle chiavi salvate: con un percorso rifatto i tempi vecchi non valgono piu'.</summary>
            public string Save => Version > 1 ? Key + ":" + Version : Key;
        }

        private const string GoalEvent = "ench_moto:client:goal", PickEvent = "ench_moto:server:pick", BikeEvent = "ench_moto:server:bike", PickMenu = "motopick";
        private const int OpenSeconds = 20, GridSeconds = 8, FinishSeconds = 45, MaxSeconds = 900, ResultSeconds = 8, ResetMs = 3000, SwapMs = 1000, MaxRiders = 10;
        private enum Phase { Idle, Choose, Open, Grid, Run, Results }

        private readonly string _id, _title;
        private readonly List<Track> _tracks = new List<Track>();
        private readonly bool _multi;
        private Track _track;
        private readonly Dictionary<int, long> _reset = new Dictionary<int, long>();
        /// <summary>Moto tra cui scegliere (vuoto = quella della pista) e quella presa da ogni pilota. Il modello lo sa solo il server.</summary>
        private readonly List<GearSetup> _bikes;
        private readonly Dictionary<int, GearSetup> _bike = new Dictionary<int, GearSetup>();
        private readonly Dictionary<int, long> _swap = new Dictionary<int, long>();
        private Race _race;
        private Phase _phase;
        private int _wait, _starters, _hold;

        private protected MotoMode(string id, string title, string desc, int bucket, TrackSpec[] specs, List<GearSetup> bikes = null) : base(id, title, desc, bucket, MaxRiders, false)
        {
            _id = id;
            _title = title;
            foreach (var spec in specs) if (spec.Map == null || GetResourceState(spec.Map) != "missing") _tracks.Add(LoadTrack(spec));
            _multi = _tracks.Count > 1;
            _bikes = bikes ?? new List<GearSetup>();
            _track = _tracks[0];
            // Lo stesso evento arriva a tutte e due le gare: risponde quella che ha il pilota.
            OnServer.Net(EventHandlers, "ench_moto:server:reset", (p, h, a) => OnReset(h));
            OnServer.Net(EventHandlers, PickEvent, (p, h, a) => OnPick(h, a.Str(0)));
            OnServer.Net(EventHandlers, BikeEvent, (p, h, a) => OnBike(h, a.Str(0)));
            Tick += RaceTick;
        }

        private Track LoadTrack(TrackSpec spec)
        {
            var t = new Track { Key = spec.Key, Name = _title };
            foreach (var p in ReadData(spec.File))
            {
                if (p.Length < 2) continue;
                if (p[0] == "moto") t.Model = p[1];
                else if (p[0] == "nome") t.Name = p[1];
                else if (p[0] == "desc") t.Desc = p[1];
                else if (p[0] == "giri" && int.TryParse(p[1], out int laps)) t.Laps = Math.Max(1, Math.Min(Race.MaxLaps, laps));
                else if (p[0] == "versione" && int.TryParse(p[1], out int version)) t.Version = version;
                else if (p[0] == "raggio" && int.TryParse(p[1], out int radius)) t.Radius = Math.Max(4, Math.Min(40, radius));
                else if (p[0] == "spawn" && Spot.TryParse(p[1], out var s)) t.Grid.Add(s);
                else if (p[0] == "checkpoint" && SpawnPoint.TryParse(p[1], out var c)) t.Points.Add(c);
            }
            if (string.IsNullOrEmpty(t.Model) || t.Grid.Count == 0 || t.Points.Count < Race.MinPoints)
                throw new InvalidOperationException(L.T("{0}: servono moto, griglia e checkpoint", spec.File));
            LoadRecord(t);
            return t;
        }

        // ------------------------------------------------------------------ ingresso, uscita, cadute
        internal override void OnEnter(Member m)
        {
            if (_bikes.Count > 0) _bike[m.Id] = _bikes.FirstOrDefault(b => b.Id == GetResourceKvpString(BikeKey(m))) ?? _bikes.FirstOrDefault(b => b.Model == _track.Model) ?? _bikes[0];
            Spawn(m, FreeSpot(), 0);
            Ui.Notify(P(m), "info", L.T("BACKSPACE rimette la moto in pista. Dal pad: tieni premuto il tasto della visuale"));
            if (_multi && (_phase == Phase.Idle || _phase == Phase.Choose))
            {
                if (_phase == Phase.Idle) BeginChoose();
                Ui.Announce(P(m), _title, L.T("Scegli moto e pista"), 3500, "enter");
                PushPick();
                OfferPick(m);
                Push();
                return;
            }
            Ui.Announce(P(m), _title, L.T("Pista: {0}", L.T(_track.Name)) + (_track.Record > 0
                ? " · " + L.T("Record della pista: {0} di {1}", Race.Time(_track.Record), _track.RecordName)
                : " · " + L.T("Nessun record: fallo tu")), 3500, "enter");
            if (!_multi)
            {
                if (_phase == Phase.Idle) Open();
                else if (_phase != Phase.Open) Ui.Notify(P(m), "info", L.T("C'è una gara in corso: prova la pista, parti alla prossima"));
            }
            else if (_phase != Phase.Open) Ui.Notify(P(m), "info", L.T("C'è una gara in corso: prova la pista, parti alla prossima"));
            else if (_wait > 4) Ui.Notify(P(m), "info", L.T("Si parte tra {0} secondi", _wait));
            Push();
            PushPick();
        }

        internal override void OnSpawned(Member m)
        {
            DeleteVehicle(m);
            // Moto di serie, quella scelta dal pilota. "bike" e' obbligatorio: con "automobile" una moto non viene creata bene.
            m.Vehicle = Garage.GiveOwned(P(m), _bike.TryGetValue(m.Id, out var mine) ? mine.Model : _track.Model, "bike", m.LastSpot, "", Color(m), Color(m), veh => m.Vehicle == veh);
            if (m.Vehicle != 0) TriggerEvent(Ev.LTempCar, Token.Get(), m.Vehicle);
            var r = _phase == Phase.Grid || _phase == Phase.Run ? _race.Find(m.Id) : null;
            if (r != null && !r.Finished) SendGoal(m, r, _phase == Phase.Grid);
            Push();
        }

        internal override void OnKilled(Member victim, Member killer, int weapon) => SpawnLater(victim, () => Back(victim), 1500, 0);

        internal override void OnLeave(Member m)
        {
            _reset.Remove(m.Id);
            _bike.Remove(m.Id);
            _swap.Remove(m.Id);
            _race?.Racers.RemoveAll(r => r.Id == m.Id);
            if (Srv.Online(m.Id)) Clear(m);
            if (Members.Count == 0) { _race = null; _phase = Phase.Idle; }
            else Push();
        }

        private void OnReset(int id)
        {
            if (!Members.TryGetValue(id, out var m) || !m.Alive || _phase == Phase.Grid) return;
            long now = GetGameTimer();
            if (_reset.TryGetValue(id, out long last) && now - last < ResetMs) return;
            _reset[id] = now;
            Spawn(m, Back(m), 0);
        }

        /// <summary>Scelta della pista dalla NUI (menu del giocatore): vale solo prima della griglia.</summary>
        private void OnPick(int id, string key)
        {
            if (!_multi || !Members.TryGetValue(id, out var m)) return;
            var t = _tracks.FirstOrDefault(x => x.Key == key);
            if (t == null) return;
            if (_phase != Phase.Choose && _phase != Phase.Open)
            {
                Ui.Notify(P(m), "warn", L.T("La gara è già partita: la prossima pista si sceglie dopo l'arrivo"));
                ClosePicker(m);
                return;
            }
            if (_phase == Phase.Open && _track == t) { ClosePicker(m); return; }
            _track = t;
            _phase = Phase.Open;
            _wait = OpenSeconds;
            ClosePicker(m); // agli altri resta aperto: possono ancora scegliere la moto, si chiude in griglia
            NotifyAll("ok", L.T("Pista scelta: {0}", L.T(_track.Name)));
            PushPick();
            Push();
        }

        private static string BikeKey(Member m) => "moto_scelta:" + GetPlayerIdentifierByType(m.Id.ToString(), "license");

        /// <summary>Scelta della moto dalla NUI: ognuno la sua, prima della partenza o dopo l'arrivo. Arriva solo il nome, il modello lo mette il server.</summary>
        private void OnBike(int id, string key)
        {
            if (!Members.TryGetValue(id, out var m)) return;
            var b = _bikes.FirstOrDefault(x => x.Id == key);
            if (b == null || _bike.TryGetValue(id, out var old) && old == b) return;
            var r = _phase == Phase.Grid || _phase == Phase.Run ? _race.Find(id) : null;
            if (r != null && !r.Finished)
            {
                Ui.Notify(P(m), "warn", L.T("Sei in gara: la moto si cambia prima della partenza o dopo l'arrivo"));
                ClosePicker(m);
                return;
            }
            long now = GetGameTimer();
            if (_swap.TryGetValue(id, out long last) && now - last < SwapMs) return;
            _swap[id] = now;
            _bike[id] = b;
            SetResourceKvp(BikeKey(m), b.Id);
            Ui.Notify(P(m), "ok", L.T("Moto scelta: {0}", b.Name));
            if (m.Alive) Spawn(m, Back(m), 0); // senza sella in quel momento: la prende alla prossima comparsa
            PushPick();
            Push();
        }

        private static int Color(Member m) => new[] { 27, 38, 55, 64, 88, 111, 135, 145, 0, 49 }[m.Id % 10];

        /// <summary>In gara l'ultimo checkpoint preso, altrimenti un posto in griglia.</summary>
        private Spot Back(Member m)
        {
            var r = _phase == Phase.Run ? _race.Find(m.Id) : null;
            if (r == null || r.Finished) return FreeSpot();
            var back = _race.Back(r);
            return back == null ? _track.Grid[Math.Max(0, _race.Racers.IndexOf(r)) % _track.Grid.Count] : new Spot(back.X, back.Y, back.Z, back.H);
        }

        private Spot FreeSpot() => _track.Grid.FirstOrDefault(s => Members.Values.All(o => !o.Alive || s.Distance2D(Srv.Position(o.Id)) > 2.5f)) ?? _track.Grid[0];

        // ------------------------------------------------------------------ ciclo della gara
        private void Open()
        {
            _race = null;
            _phase = Phase.Open;
            _wait = OpenSeconds;
            Push();
        }

        /// <summary>Moto Sprint con piu' piste: si aspetta che qualcuno scelga la pista per la prossima gara.</summary>
        private void BeginChoose()
        {
            _race = null;
            _phase = Phase.Choose;
            PushPick();
        }

        private void ResumeIdle()
        {
            if (_multi)
            {
                BeginChoose();
                foreach (var m in Members.Values) OpenPicker(m);
            }
            else Open();
        }

        protected override void OnSecond()
        {
            if (_phase == Phase.Idle) return;
            if (Members.Count == 0) { _race = null; _phase = Phase.Idle; return; }
            if (_phase == Phase.Choose) return;
            _wait--;
            if (_phase == Phase.Open)
            {
                if (_wait <= 0) Grid();
            }
            else if (_phase == Phase.Grid)
            {
                if (_race.Racers.Count == 0) { ResumeIdle(); return; }
                // La pista scelta puo' essere lontana: il conto finale aspetta chi la sta ancora caricando, ma non all'infinito.
                if (_wait == 3 && _hold > 0 && _race.Racers.Any(r => Members.TryGetValue(r.Id, out var o) && !o.Alive)) { _hold--; _wait = 4; }
                if (_wait >= 1 && _wait <= 3) Each((m, r) => Ui.Announce(P(m), _wait.ToString(), L.T("Tieniti pronto"), 900));
                if (_wait <= 0) Go();
            }
            else if (_phase == Phase.Run)
            {
                if (_race.Racers.Count == 0) { ResumeIdle(); return; }
                if (_race.Over || _wait <= 0) Results();
            }
            else if (_wait <= 0)
            {
                foreach (var m in Members.Values) Clear(m);
                ResumeIdle();
            }
            Push();
        }

        private void Grid()
        {
            _phase = Phase.Grid;
            _wait = GridSeconds;
            _hold = 10;
            foreach (var m in Members.Values) ClosePicker(m);
            _race = new Race(_track.Points, _track.Laps, _track.Radius);
            foreach (var m in Members.Values.OrderBy(x => Rng.Next()).Take(_track.Grid.Count)) _race.Racers.Add(new Racer { Id = m.Id, Name = m.Name });
            _starters = _race.Racers.Count;
            int place = 0;
            Each((m, r) => { Spawn(m, _track.Grid[place++], 0); SendGoal(m, r, true); });
        }

        private void Go()
        {
            _phase = Phase.Run;
            _wait = MaxSeconds;
            _race.Go(GetGameTimer());
            Each((m, r) =>
            {
                SendGoal(m, r, false);
                Ui.Announce(P(m), L.T("Via!"), _race.Laps == 1 ? L.T("1 giro") : L.T("{0} giri", _race.Laps), 1200, "enter");
            });
        }

        private async Task RaceTick()
        {
            await Delay(100);
            if (_phase != Phase.Run) return;
            On.Try("gara di moto", () =>
            {
                long now = GetGameTimer();
                bool changed = false;
                Each((m, r) =>
                {
                    // Vale solo in sella alla propria moto.
                    if (!m.Alive || r.Finished || m.Vehicle == 0 || GetVehiclePedIsIn(GetPlayerPed(m.Id.ToString()), false) != m.Vehicle) return;
                    Vector3 p = Srv.Position(m.Id);
                    long best = r.BestLap;
                    RacePass pass = _race.Move(r, p.X, p.Y, now);
                    if (pass == RacePass.None) return;
                    changed = true;
                    if (pass != RacePass.Checkpoint) LapDone(m, r, best);
                    if (pass == RacePass.Finish) Arrived(m, r);
                    else SendGoal(m, r, false);
                });
                if (changed) Push();
            });
        }

        private void LapDone(Member m, Racer r, long before)
        {
            bool better = r.BestLap != before;
            if (_track.Best.Add(GetPlayerIdentifierByType(m.Id.ToString(), "license"), m.Name, r.LastLap)) SaveBest(_track);
            Ui.Notify(P(m), better ? "ok" : "info", L.T("Giro in {0}", Race.Time(r.LastLap)) + (better && before > 0 ? L.T(", il tuo migliore") : ""));
            if (_track.Record > 0 && r.LastLap >= _track.Record) return;
            _track.Record = r.LastLap;
            _track.RecordName = m.Name;
            SaveRecord(_track);
            NotifyAll("ok", L.T("Nuovo record della pista: {0} di {1}", Race.Time(_track.Record), _track.RecordName));
        }

        private void Arrived(Member m, Racer r)
        {
            P(m).TriggerEvent(GoalEvent, 0);
            bool win = r.Place == 1 && _starters > 1;
            Ui.Announce(P(m), win ? L.T("Hai vinto") : _starters > 1 ? L.T("Arrivato {0}°", r.Place) : L.T("Gara finita"), Race.Time(r.Total), 5000, win ? "win" : "info");
            if (win) Pay(m, 60, L.T("Gara vinta"));
            Xp(m, win ? 300 : 100, L.T("Gara"), win);
            if (r.Place != 1 || _race.Over) return;
            _wait = Math.Min(_wait, FinishSeconds);
            Each((o, x) => { if (!x.Finished) Ui.Notify(P(o), "info", L.T("{0} ha vinto. Hai {1} secondi per arrivare", m.Name, FinishSeconds)); });
        }

        private void Results()
        {
            var done = _race.Order().Where(r => r.Finished).Take(3).Select(r => r.Place + "° " + r.Name + " " + Race.Time(r.Total)).ToList();
            if (_starters > 1 && done.Count > 0) NotifyAll("info", L.T("Gara finita: {0}", string.Join(", ", done)));
            foreach (var m in Members.Values) P(m).TriggerEvent(GoalEvent, 0);
            _phase = Phase.Results;
            _wait = ResultSeconds;
        }

        // ------------------------------------------------------------------ record della pista: "millisecondi|nome"
        private void LoadRecord(Track t)
        {
            var p = (GetResourceKvpString("record:" + t.Save) ?? "").Split(new[] { '|' }, 2);
            if (p.Length == 2 && long.TryParse(p[0], out long ms) && ms > 0) { t.Record = ms; t.RecordName = p[1]; }
            t.Best = new BestLaps(GetResourceKvpString("giri:" + t.Save));
            if (t.Best.Count == 0 && t.Record > 0) t.Best.Add("", t.RecordName, t.Record); // tempi fatti prima della classifica
            PublishBest(t);
        }

        // Classifica del cartellone nella Cyber Bar (nexo_cyber/moto_schermi.lua): la leggono tutti, la scrive solo il server.
        private void PublishBest(Track t) => GlobalState.Set("nexo_tempi_" + t.Key, t.Best.Public(5), true);
        private void SaveBest(Track t) { SetResourceKvp("giri:" + t.Save, t.Best.Save()); PublishBest(t); }
        private void SaveRecord(Track t) => SetResourceKvp("record:" + t.Save, t.Record + "|" + t.RecordName);

        // ------------------------------------------------------------------ messaggi e menu della pista
        private void OpenPicker(Member m) => P(m).TriggerEvent("ench_nui:client:open", PickMenu);
        private void ClosePicker(Member m) => P(m).TriggerEvent("ench_nui:client:closeMenu", PickMenu);

        /// <summary>Apre il menu della pista poco dopo l'ingresso: il menu F5 che ha chiesto il cambio modalita' si chiude prima.</summary>
        private async void OfferPick(Member m)
        {
            await Delay(700);
            if (!Members.TryGetValue(m.Id, out var now) || now != m || !_multi || _phase != Phase.Choose) return;
            PushPick();
            OpenPicker(m);
        }

        private void PushPick()
        {
            if (!_multi) return;
            var rows = _tracks.Select(t => Json.Obj("id", t.Key, "name", t.Name, "desc", t.Desc, "laps", t.Laps,
                "recordMs", t.Record, "recordName", t.RecordName));
            Json.Raw tracks = Json.Arr(rows), bikes = Json.Arr(_bikes.Select(b => Json.Obj("id", b.Id, "name", b.Name, "desc", b.Desc,
                "horses", b.Horses, "weight", b.Weight, "top", (int)b.Top, "rpm", (int)b.MaxRpm)));
            foreach (var m in Members.Values)
                Ui.Push(P(m), Json.Obj("action", "motoPick", "motoPick", new Json.Raw(Json.Obj("tracks", tracks, "current", _phase == Phase.Choose ? "" : _track.Key,
                    "bikes", bikes, "bike", _bike.TryGetValue(m.Id, out var mine) ? mine.Id : ""))));
        }

        private void Each(Action<Member, Racer> run)
        {
            if (_race == null) return;
            foreach (var r in _race.Racers.ToArray()) if (Members.TryGetValue(r.Id, out var m)) run(m, r);
        }

        /// <summary>1 = checkpoint, 2 = traguardo; hold = moto ferma in griglia. In coda: da dove si arriva e se il punto dopo e' il traguardo.</summary>
        private void SendGoal(Member m, Racer r, bool hold)
        {
            var a = _track.Points[r.Next];
            var b = _track.Points[(r.Next + 1) % _track.Points.Count];
            bool last = r.Next == _track.Points.Count - 1 && r.Lap >= _race.Laps;
            bool start = r.Next == 0 && r.Lap == 1, lastAfter = r.Next == _track.Points.Count - 2 && r.Lap >= _race.Laps;
            var from = _track.Points[(r.Next + _track.Points.Count - 1) % _track.Points.Count];
            P(m).TriggerEvent(GoalEvent, last ? 2 : 1, hold, a.X, a.Y, a.Z, b.X, b.Y, b.Z, _race.Radius,
                start ? _track.Grid[0].X : from.X, start ? _track.Grid[0].Y : from.Y, lastAfter);
        }

        private void Clear(Member m)
        {
            P(m).TriggerEvent(GoalEvent, 0);
            Ui.Push(P(m), Json.Obj("action", "race", "race", null));
        }

        /// <summary>Riquadro della gara: durante l'attesa mostra chi partira', in corsa la classifica.</summary>
        private void Push()
        {
            long now = GetGameTimer();
            bool open = _race == null;
            var order = open ? Members.Values.Select(m => new Racer { Id = m.Id, Name = m.Name }).ToList() : _race.Order();
            var rows = Json.Arr(order.Select(r => Json.Obj("id", r.Id, "name", r.Name,
                "value", r.Finished ? Race.Time(r.Total) : _phase == Phase.Run ? L.T("giro {0}", r.Lap) : _bike.TryGetValue(r.Id, out var b) ? b.Name : "")));
            foreach (var m in Members.Values)
            {
                var r = order.FirstOrDefault(x => x.Id == m.Id);
                if (r == null) continue; // entrato a gara iniziata
                Ui.Push(P(m), Json.Obj("action", "race", "race", new Json.Raw(Json.Obj(
                    "phase", open ? (_multi && _phase == Phase.Choose ? "choose" : "open") : _phase == Phase.Grid ? "grid" : _phase == Phase.Results || r.Finished ? "done" : "run",
                    "wait", _wait, "position", order.IndexOf(r) + 1, "racers", order.Count, "lap", r.Lap, "laps", _track.Laps,
                    "checkpoint", r.Next, "checkpoints", _track.Points.Count, "track", _track.Name,
                    "lapMs", _phase != Phase.Run ? 0 : r.Finished ? r.LastLap : now - r.LapStart, "bestMs", r.BestLap > 0 ? r.BestLap : _track.Record, "rows", rows))));
            }
        }
    }
}
