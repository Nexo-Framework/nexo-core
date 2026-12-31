using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Gli NPC che difendono la zona di una banda. Il server li crea, decide cosa fanno (GangMind) e li conta; arma, posto a terra e compiti li esegue
    /// il gioco del giocatore che li controlla (GangNpcs.cs). Chi muore resta morto finche' la zona non torna alla banda.
    /// </summary>
    internal sealed class GangSquad
    {
        private sealed class Bot
        {
            public int Index, Ped, Net, Target, LastHealth;
            public bool Killed, Down;
            public GangPoint Post, At;
            public GangMind Mind = new GangMind();
            public long Born, BodyUntil;
            public bool Alive => Ped != 0 && !Killed;
        }

        private const float WakeAt = 170f, SleepAt = 260f, TouchAt = 8f, AlarmAt = 70f, HearAt = 90f, Chase = 150f, ClearAt = 90f, MaxShot = 300f, TrackAt = 70f, NearAt = 25f;
        private const int SettleMs = 4000, BodyMs = 6000, FarMs = 15000, ForgetMs = 90000, HomeMs = 30000, StuckMs = 90000, ShotMs = 5000;
        /// <summary>Dopo la conquista la banda torna a riprendersi la zona.</summary>
        public const int AwayMs = 180000;

        private readonly Bot[] _bots;
        private readonly GangPoint _center;
        private readonly float _radius;
        private readonly int _bucket;
        private readonly Action<int, int> _down; // ped, chi l'ha ucciso (0 = nessuno)
        private readonly Func<int, int> _credit; // ped o auto che ha ucciso -> giocatore a cui conta
        private readonly Dictionary<int, long> _shots = new Dictionary<int, long>();
        private readonly Dictionary<int, int> _kills = new Dictionary<int, int>();
        private List<GangFoe> _foes = new List<GangFoe>();
        private long _far, _calm, _returnAt, _quiet;

        public GangSquad(int gang, int count, Spot center, float radius, int bucket, Func<int, int> credit, Action<int, int> down)
        {
            Gang = gang;
            _credit = credit;
            _bots = Enumerable.Range(0, Math.Min(count, GangBook.Guards)).Select(i => new Bot { Index = i }).ToArray();
            _center = new GangPoint(center.X, center.Y, center.Z);
            _radius = radius;
            _bucket = bucket;
            _down = down;
        }

        public int Gang { get; }
        private GangPost PostOf(Bot b) => GangBook.Post(Gang, b.Index);
        public int Total => _bots.Length;
        public int Killed => _bots.Count(b => b.Killed);
        public int Left => _returnAt != 0 ? 0 : Total - Killed;
        public int KillsOf(int id) => _kills.TryGetValue(id, out int n) ? n : 0;
        /// <summary>Tutti a terra ma la zona non e' ancora stata presa.</summary>
        public bool Beaten => _returnAt == 0 && Killed == Total;

        /// <summary>Zona conquistata: per tre minuti non torna nessuno.</summary>
        public void Conquered() => _returnAt = GetGameTimer() + AwayMs;

        /// <summary>Zona ripresa dai suoi giocatori: la banda torna appena non ci sono nemici vicino.</summary>
        public void Retaken() => _returnAt = GetGameTimer() + HomeMs;

        /// <summary>Di nuovo tutti vivi; compaiono quando qualcuno si avvicina.</summary>
        public void Refill()
        {
            Clear();
            foreach (var b in _bots) { b.Killed = b.Down = false; b.BodyUntil = 0; }
            _kills.Clear();
            _returnAt = _far = _calm = 0;
        }

        /// <summary>Toglie gli NPC dal mondo.</summary>
        public void Clear() { foreach (var b in _bots) Remove(b); }

        public void Forget(int id) { _shots.Remove(id); _kills.Remove(id); }

        // ------------------------------------------------------------------ ogni secondo
        /// <param name="foes">giocatori delle altre bande e i loro uomini</param>
        /// <param name="people">tutti i giocatori vivi, amici compresi</param>
        /// <returns>true = la banda e' appena tornata a riprendersi la zona</returns>
        public bool Second(List<GangFoe> foes, List<GangPoint> people)
        {
            long now = GetGameTimer();
            _foes = foes;
            float nearest = people.Count == 0 ? float.MaxValue : people.Min(p => p.Flat(_center)), enemy = foes.Count == 0 ? float.MaxValue : foes.Min(f => f.At.Flat(_center));
            foreach (var b in _bots) if (b.Killed && b.Ped != 0 && now > b.BodyUntil) Remove(b);
            if (_returnAt != 0)
            {
                if (now < _returnAt || enemy < ClearAt) return false; // mai davanti agli occhi di un nemico
                Refill();
                return true;
            }

            // Nessun nemico nei dintorni da un minuto e mezzo: i caduti vengono sostituiti.
            if (enemy <= SleepAt) _calm = 0;
            else if (_calm == 0) _calm = now;
            else if (now - _calm > ForgetMs && Killed > 0)
            {
                foreach (var b in _bots) if (b.Killed) { Remove(b); b.Killed = b.Down = false; }
                _kills.Clear();
            }

            if (nearest <= SleepAt) _far = 0;
            else
            {
                if (_far == 0) _far = now;
                if (now - _far > FarMs) foreach (var b in _bots) if (b.Alive) Remove(b); // i caduti restano contati per chi torna subito
                return false;
            }

            foreach (var b in _bots) if (b.Alive) Read(b, now);
            if (nearest <= WakeAt) foreach (var b in _bots) if (!b.Killed && b.Ped == 0) Create(b, now);
            foreach (var b in _bots) if (b.Alive) Think(b, now);
            Unstick(enemy, now);
            return false;
        }

        private void Read(Bot b, long now)
        {
            if (!DoesEntityExist(b.Ped))
            {
                if (now - b.Born > SettleMs) b.Ped = b.Net = 0; // sparito senza morire: ricompare
                return;
            }
            Vector3 p = GetEntityCoords(b.Ped);
            b.At = new GangPoint(p.X, p.Y, p.Z);
            if (now - b.Born < SettleMs) return; // appena creato: la vita non e' ancora arrivata
            int health = GetEntityHealth(b.Ped), lost = b.LastHealth - health;
            b.LastHealth = health;
            if (health < 100) { Fall(b, now); return; }
            if (lost <= 0) return;
            _quiet = now;
            GangPoint at;
            int by = Shooter(b, now, out at);
            bool fought = b.Mind.Fighting;
            if (by != 0) b.Mind.Attack(by, at, b.At, CanFlank(b), now);
            if (!fought && b.Mind.Fighting) Alarm(b, now);
            b.Mind.LoseMorale(lost * 70f / (PostOf(b).Health - 100), b.At, _center, _radius + Chase, now);
        }

        private void Fall(Bot b, long now)
        {
            b.Killed = true;
            b.BodyUntil = now + BodyMs;
            _quiet = now;
            GangPoint at;
            int guess = Shooter(b, now, out at), by = _credit(GetPedSourceOfDeath(b.Ped));
            if (by == 0 && guess != 0 && _shots.TryGetValue(guess, out long when) && now - when < ShotMs) by = guess;
            if (by != 0 && _foes.Any(f => f.Leader == by)) _kills[by] = KillsOf(by) + 1;
            foreach (var o in _bots)
            {
                if (!o.Alive || o.At.To(b.At) > AlarmAt) continue;
                if (!o.Mind.Alerted) o.Mind.Attack(guess, guess != 0 ? at : b.At, o.At, CanFlank(o), now);
                else o.Mind.Speak("caduto");
                o.Mind.LoseMorale(20f, o.At, _center, _radius + Chase, now);
            }
            _down(b.Ped, by);
        }

        /// <summary>L'avversario piu' vicino, prima chi ha appena sparato.</summary>
        private int Shooter(Bot b, long now, out GangPoint at)
        {
            at = b.At;
            int best = 0;
            float bestScore = float.MaxValue;
            foreach (var f in _foes)
            {
                float d = f.At.To(b.At), score = d + (_shots.TryGetValue(f.Id, out long when) && now - when < ShotMs ? 0f : 1000f);
                if (d > MaxShot || score >= bestScore) continue;
                bestScore = score;
                best = f.Id;
                at = f.At;
            }
            return best;
        }

        private void Think(Bot b, long now)
        {
            GangFoe close = default(GangFoe);
            float best = float.MaxValue, mine = float.MaxValue;
            foreach (var f in _foes)
            {
                float d = f.At.To(b.At);
                if (f.Id == b.Mind.Target) mine = d;
                if (d < best) { best = d; close = f; }
                // Addosso si fa notare anche alle spalle; chi e' gia' il bersaglio non si perde di vista entro 70 metri.
                if (d <= TouchAt || d <= TrackAt && b.Mind.Fighting && f.Id == b.Mind.Target) b.Mind.See(f.Id, f.At, now);
            }
            if (best < NearAt && mine > best * 1.8f) b.Mind.Turn(close.Id, close.At, now);
            if (b.Mind.Step(b.At, b.Post, _foes.Any(f => f.Id == b.Mind.Target), _center, _radius + Chase, CanFlank(b), now)) Alarm(b, now);
        }

        /// <summary>Aggira uno solo alla volta, e solo se un compagno tiene gia' impegnato il bersaglio.</summary>
        private bool CanFlank(Bot b) => PostOf(b).Role == GangBook.Flanker
            && _bots.Any(o => o != b && o.Alive && o.Mind.State == GangDo.Combat) && !_bots.Any(o => o != b && o.Alive && o.Mind.State == GangDo.Flank);

        private void Alarm(Bot from, long now)
        {
            foreach (var o in _bots)
                if (o != from && o.Alive && o.At.To(from.At) <= AlarmAt) o.Mind.Attack(from.Mind.Target, from.Mind.Threat, o.At, CanFlank(o), now);
        }

        /// <summary>Un avversario e' in zona da un minuto e mezzo e nessuno viene colpito: chi resta scende vicino al centro.</summary>
        private void Unstick(float nearest, long now)
        {
            if (_quiet == 0 || nearest > _radius || Left == 0) { _quiet = now; return; }
            if (now - _quiet < StuckMs) return;
            _quiet = now;
            foreach (var b in _bots) if (b.Alive) { Remove(b); b.Down = true; Create(b, now); }
        }

        // ------------------------------------------------------------------ sensi, detti dai giocatori
        public void Seen(int net, int id, GangPoint at)
        {
            var b = _bots.FirstOrDefault(o => o.Alive && o.Net == net);
            if (b != null && at.To(b.At) <= PostOf(b).Sight + 15f) b.Mind.See(id, at, GetGameTimer());
        }

        public void Shot(int id, GangPoint at, bool silenced)
        {
            long now = GetGameTimer();
            _shots[id] = now;
            foreach (var b in _bots) if (b.Alive && at.To(b.At) <= (silenced ? HearAt / 4f : HearAt)) b.Mind.Hear(at, now);
        }

        /// <summary>Id di rete di chi difende che corrisponde a questo ped, 0 se non e' dei nostri.</summary>
        public int NetOf(int ped) => ped == 0 ? 0 : _bots.Where(b => b.Ped == ped).Select(b => b.Net).FirstOrDefault();

        // ------------------------------------------------------------------ mondo
        private void Create(Bot b, long now)
        {
            var post = PostOf(b);
            double angle = post.Angle * Math.PI / 180.0, ring = _radius * (b.Down ? 0.25f : post.Ring);
            b.Post = b.At = new GangPoint(_center.X + (float)(Math.Cos(angle) * ring), _center.Y + (float)(Math.Sin(angle) * ring), _center.Z);
            int ped = CreatePed(4, unchecked((uint)GetHashKey(post.Model)), b.Post.X, b.Post.Y, b.Post.Z, (post.Angle + 270) % 360, true, true);
            if (ped == 0) return;
            SetEntityRoutingBucket(ped, _bucket);
            b.Ped = ped;
            b.Net = NetworkGetNetworkIdFromEntity(ped);
            b.Mind = new GangMind();
            b.Born = now;
            b.LastHealth = 0;
        }

        private static void Remove(Bot b)
        {
            int ped = b.Ped;
            b.Ped = b.Net = 0;
            if (ped != 0 && DoesEntityExist(ped)) DeleteEntity(ped);
        }

        public IEnumerable<GangOrder> Orders() => _bots.Where(b => b.Alive).Select(b => new GangOrder
        {
            Net = b.Net, Gang = Gang, Index = b.Index, Down = b.Down, Do = b.Mind.State, Target = b.Mind.Target, Say = b.Mind.Say, SayId = b.Mind.SayId, Post = b.Post, Goal = b.Mind.State == GangDo.Combat ? b.Mind.Threat : b.Mind.Goal,
        });
    }
}
