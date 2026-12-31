using System;
using System.Collections.Generic;
using System.Linq;

namespace Nexo
{
    internal sealed class Arena
    {
        public string Name;
        public Spot Center;
        public float Radius;
        public readonly List<Spot> Spawns = new List<Spot>();
    }

    /// <summary>
    /// Partita continua tutti contro tutti: con un solo giocatore e' riscaldamento, da due parte il timer,
    /// alla fine premio al vincitore e nuova arena. Arene in data/arene.txt.
    /// </summary>
    public abstract class FfaMode : ModeBase
    {
        private const int PauseSeconds = 8, WinXp = 500;
        private readonly string _title;
        private readonly int _matchSeconds, _prize;
        private readonly List<Arena> _arenas = new List<Arena>();
        private int _arenaIndex, _left, _pause;
        private bool _live;

        internal Arena Current => _arenas[_arenaIndex];
        internal bool Paused => _pause > 0;

        protected FfaMode(string id, string label, string desc, int bucket, int max, bool killPays, int matchSeconds, int prize)
            : base(id, label, desc, bucket, max, killPays)
        {
            _title = label; _matchSeconds = matchSeconds; _prize = prize;
            foreach (var p in ReadData("data/arene.txt"))
            {
                if (p[0] == "arena" && p.Length >= 4 && Spot.TryParse(p[2], out var c) && int.TryParse(p[3], out int r))
                    _arenas.Add(new Arena { Name = L.T(p[1]), Center = c, Radius = r });
                else if (p[0] == "spawn" && p.Length >= 2 && _arenas.Count > 0 && Spot.TryParse(p[1], out var s))
                    _arenas[_arenas.Count - 1].Spawns.Add(s);
                else Log(L.T("riga non valida in arene.txt: {0}", string.Join("|", p)));
            }
            _arenas.RemoveAll(a => a.Spawns.Count == 0);
            if (_arenas.Count == 0) throw new InvalidOperationException(L.T("nessuna arena valida in data/arene.txt"));
            _arenaIndex = Rng.Next(_arenas.Count);
        }

        internal abstract string Arms(Member m);
        internal virtual int Armor => 50;
        /// <summary>Applica le regole dell'uccisione. Ritorna true se killer ha vinto la partita.</summary>
        internal abstract bool Score(Member victim, Member killer, int weapon);
        internal virtual string ValueOf(Member m) => m.Score.ToString();
        /// <summary>Riquadro proprio della modalità sopra la classifica (JSON), null = nessuno.</summary>
        internal virtual string Panel(Member m) => null;
        internal virtual void ResetMember(Member m) { }
        protected virtual void OnNewMatch() { }
        internal virtual int Rank(Member m) => m.Score;

        internal sealed override void OnEnter(Member m)
        {
            ResetMember(m);
            Spawn(m, FarSpot(Current.Spawns, m), 3000);
            Ui.Announce(P(m), _title, Current.Name, 3000, "enter");
        }

        internal sealed override void OnSpawned(Member m)
        {
            if (!Paused) Loadout(m, Arms(m), Armor);
            Push();
        }

        internal sealed override void OnKilled(Member victim, Member killer, int weapon)
        {
            SpawnLater(victim, () => FarSpot(Current.Spawns, victim), 3000, 2500);
            if (Paused) return;
            bool won = Score(victim, killer, weapon);
            Push();
            if (won) End(killer);
        }

        internal override void OnLeave(Member m) => Push();

        protected sealed override void OnSecond()
        {
            if (Members.Count == 0) { _live = false; _pause = 0; return; }
            if (Paused)
            {
                if (--_pause == 0) NextMatch();
                return;
            }
            CheckZone(Current.Center, Current.Radius, () => Pick(Current.Spawns));

            if (!_live && Members.Count >= 2) StartMatch();
            else if (_live && Members.Count < 2) { _live = false; Push(); }
            else if (_live && --_left <= 0) End(Ranking().First());
            else if (_live && _left % 10 == 0) Push(); // riallinea il timer, che la NUI fa scorrere da sola
        }

        private void StartMatch()
        {
            _live = true;
            _left = _matchSeconds;
            foreach (var m in Members.Values)
            {
                m.Score = m.Kills = m.Deaths = 0;
                ResetMember(m);
                if (m.Alive) Loadout(m, Arms(m), Armor);
            }
            AnnounceAll(L.T("Si comincia"), Current.Name, 2500);
            Push();
        }

        private void End(Member winner)
        {
            bool real = _live;
            _live = false;
            _pause = PauseSeconds;
            AnnounceAll(L.T("{0} vince", winner.Name), ValueOf(winner), PauseSeconds * 1000 - 1000, m => m == winner ? "win" : "lose");
            if (!real) return;
            Pay(winner, _prize, L.T("Vittoria"));
            Xp(winner, WinXp, L.T("Vittoria"), true);
        }

        private void NextMatch()
        {
            _arenaIndex = (_arenaIndex + 1) % _arenas.Count;
            OnNewMatch();
            foreach (var m in Members.Values.ToArray())
            {
                m.Score = m.Kills = m.Deaths = 0;
                ResetMember(m);
                Spawn(m, FarSpot(Current.Spawns, m), 3000);
            }
        }

        private IEnumerable<Member> Ranking() => Members.Values.OrderByDescending(Rank).ThenBy(m => m.Deaths);

        internal void Push()
        {
            string sub = Paused ? L.T("Prossima arena tra poco") : _live ? Current.Name : L.T("{0} - riscaldamento, in attesa di un avversario", Current.Name);
            var top = Ranking().Take(8).ToList();
            foreach (var m in Members.Values) Ui.Push(P(m), MatchJson(_title, sub, _live && !Paused ? _left : -1, top, ValueOf, Panel(m)));
        }
    }
}
