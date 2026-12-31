using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Gare a checkpoint nel Drift: /gara la apre o ci entra, /gara 5 sceglie i giri, /gara esci si ritira.
    /// Passaggi, tempi e ordine d'arrivo li calcola il server dalle posizioni (regole in Logic/Race.cs).
    /// </summary>
    public sealed partial class DriftMode
    {
        private const string RaceEvent = "ench_drift:client:race";
        private const int OpenSeconds = 20, GridSeconds = 9, FinishSeconds = 45, MaxSeconds = 900, DefaultLaps = 3;
        private const float RaceRadius = 14f;
        private enum Phase { None, Open, Grid, Run }

        private readonly List<SpawnPoint> _track = new List<SpawnPoint>();
        private Race _race;
        private Phase _phase;
        private int _wait, _starters;

        private void AddRace()
        {
            OnServer.Local(EventHandlers, Ev.LDriftRace, a => RaceCommand(a.Int(0), a.Str(1)));
            Cmd.Add("gara|race", new Action<int, List<object>, string>((id, args, raw) => RaceCommand(id, args.Count > 0 ? args[0].ToString() : "")), false);
            Tick += RaceTick;
        }

        private void RaceCommand(int id, string text)
        {
            text = (text ?? "").Trim().ToLowerInvariant();
            bool stop = text == "stop" || text == "ferma";
            if (stop && (id == 0 || Perms.Has(id, AdminPerms.Commands)))
            {
                if (_phase != Phase.None) { NotifyAll("warn", L.T("Gara annullata")); EndRace(); }
                return;
            }
            if (!Members.TryGetValue(id, out var m))
            {
                if (id > 0 && Srv.Online(id)) Ui.Notify(Players[id], "warn", L.T("Entra in Drift per fare una gara"));
                return;
            }
            if (stop) { Ui.Notify(P(m), "error", L.T("Non hai i permessi")); return; }
            bool inside = _race?.Find(id) != null;
            if (text == "esci" || text == "leave")
            {
                if (!inside) { Ui.Notify(P(m), "warn", L.T("Non sei in gara")); return; }
                LeaveRace(m);
                Ui.Notify(P(m), "info", L.T("Ti sei ritirato"));
                return;
            }
            if (inside) { Ui.Notify(P(m), "info", L.T("Sei già in gara. Per ritirarti: /gara esci")); return; }
            if (_phase == Phase.Grid || _phase == Phase.Run) { Ui.Notify(P(m), "warn", L.T("C'è già una gara in corso: aspetta che finisca")); return; }
            if (_track.Count < Race.MinPoints) { Ui.Notify(P(m), "error", L.T("Mancano i checkpoint: aggiungili da F10 > Server > Drift")); return; }
            if (_phase == Phase.None)
            {
                int laps = DefaultLaps;
                if (text.Length > 0 && (!int.TryParse(text, out laps) || laps < 1 || laps > Race.MaxLaps))
                {
                    Ui.Notify(P(m), "error", L.T("Scrivi /gara oppure /gara e il numero di giri, da 1 a {0}", Race.MaxLaps));
                    return;
                }
                _race = new Race(_track, laps, RaceRadius);
                _phase = Phase.Open;
                _wait = OpenSeconds;
                NotifyAll("info", L.T("{0} apre una gara di {1} giri: scrivi /gara in chat (T) per entrare, si parte tra {2} secondi", m.Name, laps, OpenSeconds));
            }
            if (_race.Racers.Count >= _spawns.Count) { Ui.Notify(P(m), "warn", L.T("La griglia è piena")); return; }
            _race.Racers.Add(new Racer { Id = m.Id, Name = m.Name });
            Ui.Notify(P(m), "ok", L.T("Sei in gara"));
            PushRace();
        }

        /// <summary>Una volta al secondo: attesa, conto alla rovescia, fine.</summary>
        protected override void OnSecond()
        {
            if (_phase == Phase.None) return;
            if (_race.Racers.Count == 0) { EndRace(); return; }
            _wait--;
            if (_phase == Phase.Open)
            {
                if (_wait <= 0) Grid();
            }
            else if (_phase == Phase.Grid)
            {
                if (_wait >= 1 && _wait <= 3) EachRacer((m, r) => Ui.Announce(P(m), _wait.ToString(), L.T("Tieniti pronto"), 900));
                if (_wait <= 0) Go();
            }
            else if (_race.Over || _wait <= 0) { Results(); EndRace(); return; }
            PushRace();
        }

        private void Grid()
        {
            _phase = Phase.Grid;
            _wait = GridSeconds;
            _starters = _race.Racers.Count;
            int place = 0;
            EachRacer((m, r) =>
            {
                Spawn(m, _spawns[place++], 0);
                SendGoal(m, r, true);
            });
        }

        private void Go()
        {
            _phase = Phase.Run;
            _wait = MaxSeconds;
            _race.Go(GetGameTimer());
            EachRacer((m, r) =>
            {
                SendGoal(m, r, false);
                Ui.Announce(P(m), L.T("Via!"), L.T("{0} giri", _race.Laps), 1200, "enter");
            });
        }

        private async Task RaceTick()
        {
            await Delay(100);
            if (_phase != Phase.Run) return;
            On.Try("gara", () =>
            {
                long now = GetGameTimer();
                bool changed = false;
                EachRacer((m, r) =>
                {
                    if (!m.Alive || GetVehiclePedIsIn(GetPlayerPed(m.Id.ToString()), false) == 0) return; // a piedi non vale
                    Vector3 p = Srv.Position(m.Id);
                    long best = r.BestLap;
                    RacePass pass = _race.Move(r, p.X, p.Y, now);
                    if (pass == RacePass.None) return;
                    changed = true;
                    if (pass != RacePass.Checkpoint) Ui.Notify(P(m), r.BestLap != best ? "ok" : "info", L.T("Giro in {0}", Race.Time(r.LastLap)) + (r.BestLap != best && best > 0 ? L.T(", il tuo migliore") : ""));
                    if (pass == RacePass.Finish) Arrived(m, r);
                    else SendGoal(m, r, false);
                });
                if (changed) PushRace();
            });
        }

        private void Arrived(Member m, Racer r)
        {
            P(m).TriggerEvent(RaceEvent, 0);
            bool win = r.Place == 1 && _starters > 1;
            Ui.Announce(P(m), win ? L.T("Hai vinto") : L.T("Arrivato {0}°", r.Place), Race.Time(r.Total), 5000, win ? "win" : "info");
            if (win) Pay(m, 60, L.T("Gara vinta"));
            Xp(m, win ? 300 : 100, L.T("Gara"), win);
            if (r.Place == 1 && !_race.Over)
            {
                _wait = Math.Min(_wait, FinishSeconds);
                EachRacer((o, x) => { if (!x.Finished) Ui.Notify(P(o), "info", L.T("{0} ha vinto. Hai {1} secondi per arrivare", m.Name, FinishSeconds)); });
            }
        }

        private void Results()
        {
            var done = _race.Order().Where(r => r.Finished).Take(3).Select(r => r.Place + "° " + r.Name + " " + Race.Time(r.Total)).ToList();
            if (_starters > 1 && done.Count > 0) NotifyAll("info", L.T("Gara finita: {0}", string.Join(", ", done)));
        }

        private void EndRace()
        {
            var race = _race;
            _race = null;
            _phase = Phase.None;
            if (race == null) return;
            foreach (var r in race.Racers) if (Members.TryGetValue(r.Id, out var m)) ClearRace(m);
        }

        private void LeaveRace(Member m)
        {
            _race?.Racers.RemoveAll(r => r.Id == m.Id);
            if (Srv.Online(m.Id)) ClearRace(m);
            PushRace();
        }

        private void ClearRace(Member m)
        {
            P(m).TriggerEvent(RaceEvent, 0);
            Ui.Push(P(m), Json.Obj("action", "race", "race", null));
        }

        /// <summary>true = era in gara e la posizione l'ha scelta la gara (ultimo checkpoint preso, o la griglia).</summary>
        private Spot RaceSpot(Member m)
        {
            var r = _phase == Phase.Run ? _race.Find(m.Id) : null;
            if (r == null || r.Finished) return null;
            var back = _race.Back(r);
            return back == null ? _spawns[Math.Max(0, _race.Racers.IndexOf(r)) % _spawns.Count] : new Spot(back.X, back.Y, back.Z, back.H);
        }

        private bool Racing(Member m) => _phase >= Phase.Grid && _race.Find(m.Id)?.Finished == false;

        private void EachRacer(Action<Member, Racer> run)
        {
            if (_race == null) return;
            foreach (var r in _race.Racers.ToArray()) if (Members.TryGetValue(r.Id, out var m)) run(m, r);
        }

        /// <summary>Checkpoint da prendere e quello dopo; hold = auto ferma in griglia.</summary>
        private void SendGoal(Member m, Racer r, bool hold)
        {
            var a = _track[r.Next];
            bool last = r.Next == _track.Count - 1 && r.Lap >= _race.Laps;
            var b = _track[(r.Next + 1) % _track.Count];
            P(m).TriggerEvent(RaceEvent, last ? 2 : 1, hold, a.X, a.Y, a.Z, b.X, b.Y, b.Z, _race.Radius);
        }

        private void PushRace()
        {
            if (_race == null) return;
            long now = GetGameTimer();
            var order = _race.Order();
            var rows = Json.Arr(order.Select(r => Json.Obj("id", r.Id, "name", r.Name,
                "value", r.Finished ? Race.Time(r.Total) : _phase == Phase.Run ? L.T("giro {0}", r.Lap) : "")));
            EachRacer((m, r) => Ui.Push(P(m), Json.Obj("action", "race", "race", new Json.Raw(Json.Obj(
                "phase", _phase == Phase.Open ? "open" : _phase == Phase.Grid ? "grid" : r.Finished ? "done" : "run",
                "wait", _wait, "position", order.IndexOf(r) + 1, "racers", order.Count, "lap", r.Lap, "laps", _race.Laps,
                "checkpoint", r.Next, "checkpoints", _track.Count,
                "lapMs", _phase != Phase.Run ? 0 : r.Finished ? r.LastLap : now - r.LapStart, "bestMs", r.BestLap, "rows", rows)))));
        }
    }
}
