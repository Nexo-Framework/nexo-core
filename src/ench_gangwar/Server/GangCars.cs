using System.Collections.Generic;
using System.Linq;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Le auto pronte alle basi: chi ne prende una se la porta via, e dopo mezzo minuto il posto si riempie di nuovo.</summary>
    internal sealed class GangCars
    {
        private sealed class Slot { public int Team, Veh; public Spot At; public string Model; public long Born, FreeAt; }
        private sealed class Taken { public int Team, Veh; public long Idle; }

        private const int SettleMs = 4000, BackMs = 30000, IdleMs = 120000, MaxTaken = 6;
        private const float LeftAt = 8f, ClearAt = 4.5f, Burnt = -3900f;
        /// <summary>Quattro porte: ci sta il giocatore con i suoi tre.</summary>
        private static readonly string[] Models = { "baller", "primo", "cavalcade" };
        /// <summary>Viola, verde, rosso.</summary>
        public static readonly int[] Paint = { 145, 53, 27 };

        private readonly List<Slot> _slots = new List<Slot>();
        private readonly List<Taken> _taken = new List<Taken>();
        private readonly int _bucket;

        public GangCars(int bucket) { _bucket = bucket; }

        public void Add(int team, Spot at) => _slots.Add(new Slot { Team = team, At = at, Model = Models[_slots.Count(s => s.Team == team) % Models.Length] });

        /// <param name="teams">squadre con almeno un giocatore: le altre basi restano senza auto</param>
        /// <param name="people">dove sono i giocatori</param>
        /// <param name="used">auto con dentro un giocatore</param>
        public void Second(HashSet<int> teams, List<GangPoint> people, HashSet<int> used)
        {
            long now = GetGameTimer();
            foreach (var s in _slots)
            {
                if (s.Veh != 0)
                {
                    if (now - s.Born < SettleMs) continue;
                    if (DoesEntityExist(s.Veh))
                    {
                        if (!teams.Contains(s.Team)) { Garage.Delete(s.Veh); s.Veh = 0; continue; }
                        if (Away(s.Veh, s.At) < LeftAt && GetVehicleEngineHealth(s.Veh) > Burnt) continue;
                        _taken.Add(new Taken { Team = s.Team, Veh = s.Veh, Idle = now });
                    }
                    s.Veh = 0;
                    s.FreeAt = now + BackMs;
                }
                if (now < s.FreeAt || !teams.Contains(s.Team)) continue;
                var at = new GangPoint(s.At.X, s.At.Y, s.At.Z);
                if (people.Any(p => p.Flat(at) < ClearAt) || _taken.Any(t => DoesEntityExist(t.Veh) && Away(t.Veh, s.At) < ClearAt + 2f)) continue; // mai addosso a qualcuno
                s.Veh = Garage.Leave(s.Model, s.At, _bucket, Paint[s.Team]);
                s.Born = now;
            }
            foreach (var t in _taken)
            {
                if (!DoesEntityExist(t.Veh)) { t.Veh = 0; continue; }
                if (used.Contains(t.Veh)) t.Idle = now;
                else if (now - t.Idle > IdleMs) Drop(t);
            }
            foreach (var team in _taken.Where(t => t.Veh != 0).GroupBy(t => t.Team))
                foreach (var t in team.Where(x => !used.Contains(x.Veh)).OrderBy(x => x.Idle).Take(team.Count() - MaxTaken)) Drop(t);
            _taken.RemoveAll(t => t.Veh == 0);
        }

        private static float Away(int veh, Spot at) => at.Distance2D(GetEntityCoords(veh));

        private static void Drop(Taken t) { Garage.Delete(t.Veh); t.Veh = 0; }

        public void Clear()
        {
            foreach (var s in _slots) { Garage.Delete(s.Veh); s.Veh = 0; s.FreeAt = 0; }
            foreach (var t in _taken) Drop(t);
            _taken.Clear();
        }
    }
}
