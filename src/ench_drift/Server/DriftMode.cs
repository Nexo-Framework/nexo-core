using System;
using System.Collections.Generic;
using System.Linq;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Drift libero: auto data dal server, il client misura la derapata, il server limita punti e premi.</summary>
    public sealed class DriftMode : ModeBase
    {
        // La prima e' quella di partenza. Si cambia con /auto <nome>.
        private static readonly string[] Cars = { "futo", "sultan", "elegy2", "dominator", "banshee", "feltzer2", "ruiner", "penumbra", "fusilade", "sabregt" };
        private const int MaxPointsPerSecond = 900;
        private readonly List<Spot> _spawns = new List<Spot>();
        private readonly Dictionary<int, long> _last = new Dictionary<int, long>();
        private readonly Dictionary<int, string> _car = new Dictionary<int, string>();

        public DriftMode() : base("drift", "Drift", L.T("Guida libera all'aeroporto. Derapa a lungo per moltiplicare i punti."), 300, 24, false)
        {
            foreach (var p in ReadData("data/partenze.txt"))
                if (p[0] == "spawn" && p.Length >= 2 && Spot.TryParse(p[1], out var s)) _spawns.Add(s);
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
        }

        internal override void OnSpawned(Member m)
        {
            GiveVehicle(m, _car[m.Id], m.LastSpot);
            Push();
        }

        internal override void OnKilled(Member victim, Member killer, int weapon)
            => SpawnLater(victim, () => FarSpot(_spawns, victim), 1500, 0);

        internal override void OnLeave(Member m)
        {
            _last.Remove(m.Id);
            _car.Remove(m.Id);
            Push();
        }

        private void OnReset(int id)
        {
            if (!Members.TryGetValue(id, out var m) || !m.Alive) return;
            Spawn(m, FarSpot(_spawns, m), 0); // Alive torna vero solo a comparsa finita: niente raffiche
        }

        private void OnCar(int source, List<object> args, string raw)
        {
            if (!Members.TryGetValue(source, out var m) || !m.Alive) return;
            string name = args.Count > 0 ? args[0].ToString().ToLowerInvariant() : _car[source];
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
