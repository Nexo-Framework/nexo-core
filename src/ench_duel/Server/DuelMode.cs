using System;
using System.Collections.Generic;
using System.Linq;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Duello 1 contro 1: coda, istanza separata per ogni coppia, vince chi arriva a 3 round.</summary>
    public sealed class DuelMode : ModeBase
    {
        private const int RoundsToWin = 3, RoundSeconds = 90, FirstBucket = 701, Prize = 30;
        private static readonly string[] Kits =
        {
            "WEAPON_COMBATPISTOL:90,WEAPON_KNIFE:1", "WEAPON_CARBINERIFLE:120,WEAPON_KNIFE:1",
            "WEAPON_PUMPSHOTGUN:40,WEAPON_KNIFE:1", "WEAPON_REVOLVER:30,WEAPON_KNIFE:1", "WEAPON_SMG:180,WEAPON_KNIFE:1",
        };

        private sealed class Match
        {
            public Member A, B;
            public Spot SpotA, SpotB;
            public string Place, Kit;
            public int Bucket, Left, Pause, Hold;
            public bool Over, Swap;
            public Member Other(Member m) => m == A ? B : A;
        }

        private sealed class Field { public string Name; public Spot A, B; }

        private readonly List<Field> _fields = new List<Field>();
        private readonly List<Match> _matches = new List<Match>();
        private readonly List<Member> _queue = new List<Member>();
        private readonly Spot _waiting = new Spot(-1037.7f, -2737.8f, 20.2f, 327f);

        public DuelMode() : base("duello", L.T("Duello"), L.T("Uno contro uno al meglio di 5 round. Entri in coda e parte da solo."), 700, 32, true)
        {
            foreach (var p in ReadData("data/campi.txt"))
                if (L.Word(p[0]) == "campo" && p.Length >= 4 && Spot.TryParse(p[2], out var a) && Spot.TryParse(p[3], out var b))
                    _fields.Add(new Field { Name = L.T(p[1]), A = a, B = b });
            if (_fields.Count == 0) throw new InvalidOperationException(L.T("nessun campo valido in data/campi.txt"));
        }

        internal override void OnEnter(Member m)
        {
            Queue(m);
            Ui.Announce(P(m), L.T("Duello"), L.T("In attesa di un avversario"), 3000, "enter");
        }

        private void Queue(Member m)
        {
            m.Score = 0;
            SetPlayerRoutingBucket(m.Id.ToString(), Bucket);
            if (!_queue.Contains(m)) _queue.Add(m);
            Ui.Push(P(m), MatchJson(L.T("Duello"), L.T("In coda: aspetto un avversario"), -1, new Member[0], x => ""));
            Spawn(m, _waiting, 0);
        }

        internal override void OnSpawned(Member m)
        {
            var g = Find(m);
            if (g == null || g.Over) return;
            Loadout(m, g.Kit, 0);
        }

        internal override void OnKilled(Member victim, Member killer, int weapon)
        {
            var g = Find(victim);
            if (g == null) { SpawnLater(victim, () => _waiting, 1000, 0); return; }
            if (g.Over || g.Pause > 0) return;
            RoundWon(g, g.Other(victim)); // anche se la vittima cade da sola il punto va all'altro
        }

        internal override void OnLeave(Member m)
        {
            _queue.Remove(m);
            var g = Find(m);
            if (g == null) return;
            var other = g.Other(m);
            _matches.Remove(g);
            if (!Members.ContainsKey(other.Id)) return;
            Ui.Notify(P(other), "info", L.T("L'avversario se n'è andato"));
            if (!g.Over) Pay(other, Prize / 3, L.T("Abbandono avversario"));
            Queue(other);
        }

        protected override void OnSecond()
        {
            _queue.RemoveAll(m => !Members.ContainsKey(m.Id));
            while (_queue.Count(m => m.Alive) >= 2)
            {
                var two = _queue.Where(m => m.Alive).Take(2).ToArray();
                _queue.Remove(two[0]);
                _queue.Remove(two[1]);
                Start(two[0], two[1]);
            }
            foreach (var g in _matches.ToArray())
            {
                if (g.Pause > 0)
                {
                    if (--g.Pause > 0) continue;
                    if (g.Over) { _matches.Remove(g); Queue(g.A); Queue(g.B); }
                    else Round(g);
                }
                else if (g.Hold > 0 && g.Left <= RoundSeconds - 2 && g.Left > RoundSeconds - 4 && (!g.A.Alive || !g.B.Alive))
                {
                    // Uno dei due sta ancora caricando la mappa: si resta fermi tutti e due e il round riparte da capo.
                    g.Hold--;
                    g.Left = RoundSeconds;
                    Both(g, m => P(m).TriggerEvent(Ev.CFreeze, 4000));
                }
                else if (--g.Left <= 0)
                {
                    int ha = Health(g.A), hb = Health(g.B);
                    if (ha == hb) { Both(g, x => Ui.Announce(P(x), L.T("Pari"), L.T("Si rigioca il round"), 2500)); g.Pause = 3; }
                    else RoundWon(g, ha > hb ? g.A : g.B);
                }
            }
        }

        private static int Health(Member m) => GetEntityHealth(GetPlayerPed(m.Id.ToString()));

        private void Start(Member a, Member b)
        {
            int bucket = FirstBucket;
            while (_matches.Any(x => x.Bucket == bucket)) bucket++;
            SetRoutingBucketPopulationEnabled(bucket, false);
            SetRoutingBucketEntityLockdownMode(bucket, "strict");
            var f = Pick(_fields);
            var g = new Match { A = a, B = b, SpotA = f.A, SpotB = f.B, Place = f.Name, Kit = Pick(Kits), Bucket = bucket };
            a.Score = b.Score = 0;
            _matches.Add(g);
            Both(g, m => SetPlayerRoutingBucket(m.Id.ToString(), bucket));
            Round(g);
        }

        private void Round(Match g)
        {
            g.Left = RoundSeconds;
            g.Hold = 4;
            // 4 s fermi: il tempo di caricare la zona e vedersi, uguale per entrambi.
            Both(g, m => P(m).TriggerEvent(Ev.CFreeze, 4000));
            Spawn(g.A, g.Swap ? g.SpotB : g.SpotA, 4000);
            Spawn(g.B, g.Swap ? g.SpotA : g.SpotB, 4000);
            g.Swap = !g.Swap;
            Both(g, m => Ui.Announce(P(m), "Round " + (g.A.Score + g.B.Score + 1), L.T("contro {0}", g.Other(m).Name), 3500));
            PushScore(g);
        }

        private void RoundWon(Match g, Member w)
        {
            w.Score++;
            g.Over = w.Score >= RoundsToWin;
            g.Pause = g.Over ? 6 : 3;
            PushScore(g);
            if (g.Over)
            {
                Both(g, m => Ui.Announce(P(m), m == w ? L.T("Hai vinto") : L.T("Hai perso"), g.A.Score + " - " + g.B.Score, 5000, m == w ? "win" : "lose"));
                Pay(w, Prize, L.T("Duello vinto"));
                Xp(w, 300, L.T("Duello vinto"), true);
            }
            else Ui.Notify(P(w), "ok", L.T("Round vinto"));
        }

        private void PushScore(Match g)
        {
            int round = g.A.Score + g.B.Score + (g.Pause > 0 ? 0 : 1);
            Both(g, m => Ui.Push(P(m), MatchJson(L.T("Duello"), g.Place, g.Pause > 0 ? -1 : g.Left, new Member[0], x => "",
                Json.Obj("kind", "duel", "mine", m.Score, "theirs", g.Other(m).Score, "enemy", g.Other(m).Name, "round", Math.Max(1, round), "to", RoundsToWin))));
        }

        private void Both(Match g, Action<Member> a) { a(g.A); a(g.B); }
        private Match Find(Member m) => _matches.FirstOrDefault(g => g.A == m || g.B == m);
    }
}
