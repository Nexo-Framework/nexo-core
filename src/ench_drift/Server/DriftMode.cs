using System;
using System.Collections.Generic;
using System.Linq;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Drift libero: auto data dal server, il client misura la derapata, il server limita punti e premi.</summary>
    public sealed partial class DriftMode : ModeBase
    {
        // La prima e' quella di partenza. Si cambia con /auto <nome>. "n2" (vale anche il vecchio "m2") e' la Nexo N2 della risorsa nexo_auto_m2: se e' spenta si parte con la Massacro da gara.
        private const string M2 = "n2", M2Model = "vbmwg87", M2Resource = "nexo_auto_m2";
        private static string[] Cars => GetResourceState(M2Resource) == "started" ? new[] { M2 }.Concat(GameCars).ToArray() : GameCars;
        private static readonly string[] GameCars = { "massacro2", "dominator2", "gauntlet2", "buffalo3", "futo", "sultan", "elegy2", "dominator", "banshee", "feltzer2", "ruiner", "penumbra", "fusilade", "sabregt" };
        private const int MaxPointsPerSecond = 900;
        private readonly List<Spot> _spawns = new List<Spot>();
        private readonly Dictionary<int, long> _last = new Dictionary<int, long>();
        private readonly Dictionary<int, string> _car = new Dictionary<int, string>();

        public DriftMode() : base("drift", "Drift", L.T("Guida libera all'aeroporto. Derapa a lungo per moltiplicare i punti."), 300, 24, false)
        {
            foreach (var p in ReadData("data/partenze.txt"))
                if (p[0] == "spawn" && p.Length >= 2 && Spot.TryParse(p[1], out var s)) _spawns.Add(s);
                else if (p[0] == "checkpoint" && p.Length >= 2 && SpawnPoint.TryParse(p[1], out var c)) _track.Add(c);
            if (_spawns.Count == 0) throw new InvalidOperationException(L.T("nessuna partenza valida in data/partenze.txt"));

            OnServer.Net(EventHandlers, "ench_drift:server:chain", (p, id, a) => OnChain(id, a.Int(0)));
            OnServer.Net(EventHandlers, "ench_drift:server:reset", (p, id, a) => OnReset(id));
            OnServer.Local(EventHandlers, Ev.LDriftCar, a =>
            {
                int id = a.Int(0);
                if (!Members.TryGetValue(id, out var m) || !m.Alive)
                {
                    if (Srv.Online(id)) Ui.Notify(Players[id], "warn", L.T("Entra in Drift per cambiare auto"));
                    return;
                }
                string car = a.Str(1) ?? "";
                OnCar(id, car.Length > 0 ? new List<object> { car } : new List<object>(), "");
            });
            AddRace();
            Cmd.Add("auto|car", new Action<int, List<object>, string>(OnCar), false);
        }

        internal override void OnEnter(Member m)
        {
            _last[m.Id] = GetGameTimer();
            _car[m.Id] = Cars[0];
            Spawn(m, FarSpot(_spawns, m), 0);
            Ui.Announce(P(m), "Drift", L.T("Derapa a lungo per moltiplicare i punti"), 3000, "enter");
            Ui.Notify(P(m), "info", L.T("Chat (T): /auto <nome>. Disponibili: {0}", string.Join(", ", Cars)));
            Ui.Notify(P(m), "info", L.T("BACKSPACE rimette l'auto alla partenza"));
            if (_track.Count >= Race.MinPoints) Ui.Notify(P(m), "info", L.T("SHIFT = NOS. Chat (T): /gara per correre a checkpoint"));
        }

        internal override void OnSpawned(Member m)
        {
            string car = Cars.Contains(_car[m.Id]) ? _car[m.Id] : Cars[0];
            GiveVehicle(m, car == M2 ? M2Model : car, m.LastSpot);
            Push();
        }

        internal override void OnKilled(Member victim, Member killer, int weapon)
            => SpawnLater(victim, () => RaceSpot(victim) ?? FarSpot(_spawns, victim), 1500, 0);

        internal override void OnLeave(Member m)
        {
            _last.Remove(m.Id);
            _car.Remove(m.Id);
            LeaveRace(m);
            Push();
        }

        private void OnReset(int id)
        {
            if (!Members.TryGetValue(id, out var m) || !m.Alive) return;
            if (Racing(m) && _phase == Phase.Grid) return;
            Spawn(m, RaceSpot(m) ?? FarSpot(_spawns, m), 0); // Alive torna vero solo a comparsa finita: niente raffiche
        }

        private void OnCar(int source, List<object> args, string raw)
        {
            if (!Members.TryGetValue(source, out var m) || !m.Alive) return;
            if (Racing(m)) { Ui.Notify(P(m), "warn", L.T("In gara non si cambia auto")); return; }
            string name = args.Count > 0 ? args[0].ToString().ToLowerInvariant() : _car[source];
            if (name == M2Model || name == "m2") name = M2;
            if (!Cars.Contains(name)) { Ui.Notify(P(m), "error", L.T("Auto disponibili: {0}", string.Join(", ", Cars))); return; }
            _car[source] = name;
            Spawn(m, FarSpot(_spawns, m), 0);
        }

        private void OnChain(int id, int points)
        {
            if (!Members.TryGetValue(id, out var m) || points <= 0) return;
            long now = GetGameTimer();
            long elapsed = now - _last[id];
            if (elapsed < 1500 || GetVehiclePedIsIn(GetPlayerPed(id.ToString()), false) == 0) return;
            _last[id] = now;
            points = (int)Math.Min(points, Math.Min(elapsed, 120000) * MaxPointsPerSecond / 1000);
            if (points > m.Score) { m.Score = points; Push(); }
            Pay(m, Math.Min(points / 1000, 10), "Drift " + points);
            Xp(m, Math.Min(points / 100, 60), "Drift", false, points);
        }

        private void Push() => PushAll(MatchJson("Drift", L.T("Miglior derapata"), -1,
            Members.Values.OrderByDescending(m => m.Score).Take(8), m => m.Score.ToString()));
    }
}
