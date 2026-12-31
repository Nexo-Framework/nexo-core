using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Un nemico per chi difende: un giocatore (Id = il suo) oppure uno dei suoi uomini (Id = meno l'id di rete).</summary>
    internal struct GangFoe { public int Id, Leader, Gang; public GangPoint At; }

    /// <summary>
    /// Gli uomini che seguono ogni giocatore. Il server li crea alla base, li conta e li toglie; seguire, salire in auto e
    /// sparare lo fa il gioco di chi comanda (GangNpcs.Crew.cs).
    /// </summary>
    internal sealed class GangCrew
    {
        private sealed class Man
        {
            public int Index, Ped, Net;
            public bool Fallen;
            public long Born, Body, BackAt;
            public GangPoint At;
        }
        private sealed class Team { public int Gang; public readonly List<Man> Men = new List<Man>(); }

        private const int SettleMs = 4000, BodyMs = 6000, BackMs = 60000;
        private readonly Dictionary<int, Team> _teams = new Dictionary<int, Team>();
        private readonly int _bucket;
        private readonly Action<int, int> _down; // ped, banda

        public GangCrew(int bucket, Action<int, int> down) { _bucket = bucket; _down = down; }

        /// <summary>Tanti giocatori, meno uomini a testa: gli NPC in rete restano pochi.</summary>
        public static int Size(int players) => players <= 8 ? GangBook.Crew : players <= 12 ? 2 : 1;

        /// <summary>Alla base: squadra al completo intorno al giocatore.</summary>
        public void Call(int leader, int gang, GangPoint at, int size)
        {
            Dismiss(leader);
            var team = _teams[leader] = new Team { Gang = gang };
            for (int i = 0; i < size; i++)
            {
                var man = new Man { Index = GangBook.Guards + i };
                team.Men.Add(man);
                Create(man, gang, at);
            }
        }

        public void Dismiss(int leader)
        {
            if (!_teams.TryGetValue(leader, out var team)) return;
            _teams.Remove(leader);
            foreach (var man in team.Men) Remove(man);
        }

        public void Clear() { foreach (int id in _teams.Keys.ToArray()) Dismiss(id); }

        /// <param name="home">il giocatore e' vivo e nella sua zona: li' i caduti vengono sostituiti</param>
        public void Second(Func<int, GangPoint> where, Func<int, bool> home)
        {
            long now = GetGameTimer();
            foreach (var pair in _teams.ToArray())
                foreach (var man in pair.Value.Men)
                {
                    if (man.Fallen)
                    {
                        if (man.Ped != 0 && now > man.Body) Remove(man);
                        if (man.Ped == 0 && now > man.BackAt && home(pair.Key)) Create(man, pair.Value.Gang, where(pair.Key));
                        continue;
                    }
                    if (now - man.Born < SettleMs) continue; // appena creato: posizione e vita non sono ancora arrivate
                    if (man.Ped == 0 || !DoesEntityExist(man.Ped))
                    {
                        man.Ped = man.Net = 0; // sparito senza morire (auto lontana, uscita dal gioco): torna alla base
                        man.Fallen = true;
                        man.BackAt = now;
                        continue;
                    }
                    Vector3 p = GetEntityCoords(man.Ped);
                    man.At = new GangPoint(p.X, p.Y, p.Z);
                    if (GetEntityHealth(man.Ped) >= 100) continue;
                    man.Fallen = true;
                    man.Body = now + BodyMs;
                    man.BackAt = now + BackMs;
                    _down(man.Ped, pair.Value.Gang);
                }
        }

        private void Create(Man man, int gang, GangPoint at)
        {
            var post = GangBook.Post(gang, man.Index);
            double angle = post.Angle * Math.PI / 180.0;
            man.At = new GangPoint(at.X + (float)Math.Cos(angle) * 2.5f, at.Y + (float)Math.Sin(angle) * 2.5f, at.Z);
            man.Fallen = false;
            man.Born = GetGameTimer();
            man.Ped = CreatePed(4, unchecked((uint)GetHashKey(post.Model)), man.At.X, man.At.Y, man.At.Z, 0f, true, true);
            if (man.Ped == 0) return;
            SetEntityRoutingBucket(man.Ped, _bucket);
            man.Net = NetworkGetNetworkIdFromEntity(man.Ped);
        }

        private static void Remove(Man man)
        {
            int ped = man.Ped;
            man.Ped = man.Net = 0;
            if (ped != 0 && DoesEntityExist(ped)) DeleteEntity(ped);
        }

        private IEnumerable<KeyValuePair<int, Man>> Alive => _teams.SelectMany(t => t.Value.Men.Where(m => m.Ped != 0 && !m.Fallen).Select(m => new KeyValuePair<int, Man>(t.Key, m)));

        public IEnumerable<GangFoe> Foes() => Alive.Select(a => new GangFoe { Id = -a.Value.Net, Leader = a.Key, Gang = _teams[a.Key].Gang, At = a.Value.At });

        /// <summary>Quello di questo giocatore con questo id di rete. false = non e' suo.</summary>
        public bool Find(int leader, int net, out GangPoint at)
        {
            var man = _teams.TryGetValue(leader, out var team) ? team.Men.FirstOrDefault(m => m.Net == net && net != 0 && !m.Fallen) : null;
            at = man == null ? default(GangPoint) : man.At;
            return man != null;
        }

        /// <summary>Il giocatore a cui appartiene questo ped, 0 se non e' di nessuno.</summary>
        public int LeaderOf(int ped) => ped == 0 ? 0 : _teams.Where(t => t.Value.Men.Any(m => m.Ped == ped)).Select(t => t.Key).FirstOrDefault();
        public int NetOf(int ped) => ped == 0 ? 0 : _teams.Values.SelectMany(t => t.Men).Where(m => m.Ped == ped).Select(m => m.Net).FirstOrDefault();

        public IEnumerable<GangOrder> Orders() => Alive.Select(a => new GangOrder { Net = a.Value.Net, Gang = _teams[a.Key].Gang, Index = a.Value.Index, Do = GangDo.Follow, Target = a.Key, Say = "" });
    }
}
