using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// PvP Squadre: 3v3, 4v4 e 5v5. All'ingresso si sceglie formato, squadra (A o B), una sola arma e
    /// facoltativamente la mappa; senza voti le mappe ruotano da sole (Arena X5, Atoll, Bazaar, Topside).
    /// Chi sceglie la squadra A resta in coda per la A, chi sceglie la B per la B: la partita parte quando
    /// entrambe le squadre sono complete.
    /// </summary>
    public sealed class PvpSquadreMode : ModeBase
    {
        private const int BaseBucket = 1700, FirstMatchBucket = 51000;
        private const int FreezeSeconds = 4, RoundSeconds = 120, RoundPause = 5, EndPause = 6, LoadHolds = 4;
        private const int MinSize = 3, MaxSize = 5, Armor = 50, WinPay = 80, WinXp = 300;

        private struct Pt { public float X, Y; }

        private sealed class MapDef
        {
            public string Id, Name, Resource;
            public readonly List<Spot> TeamA = new List<Spot>();
            public readonly List<Spot> TeamB = new List<Spot>();
            public readonly List<Pt> Bound = new List<Pt>();
            public float MinZ, MaxZ;
        }

        private sealed class WeaponDef
        {
            public string Id, Label, Hash;
            public int Ammo;
        }

        private sealed class Choice
        {
            public string Weapon = "pistol", Map = "";
            public int Size = MinSize, Team, Rounds = RoundRule.Default;
        }

        private sealed class Match
        {
            public MapDef Map;
            public int Size, Bucket, Round = 1, Left, Pause, Hold, Rounds = RoundRule.Default;
            /// <summary>0 = attesa via, 1 = in corso, 2 = pausa tra i round, 3 = partita finita in attesa del ritorno in coda.</summary>
            public int Phase;
            public int ScoreA, ScoreB, Winner = -1;
            public readonly List<Member> TeamA = new List<Member>();
            public readonly List<Member> TeamB = new List<Member>();
            public IEnumerable<Member> All { get { return TeamA.Concat(TeamB); } }
        }

        private sealed class PlayerData
        {
            public Choice Choice = new Choice();
            public bool Queued, Eliminated;
            public Match Match;
            /// <summary>Ordine di ingresso in coda: i round li decide chi ha il numero piu' basso.</summary>
            public long Since;
            public int Team, Slot, Out;
        }

        private readonly List<MapDef> _maps = new List<MapDef>();
        private readonly List<WeaponDef> _weapons = new List<WeaponDef>();
        private readonly Dictionary<int, PlayerData> _data = new Dictionary<int, PlayerData>();
        private readonly Dictionary<string, List<int>> _queues = new Dictionary<string, List<int>>();
        private readonly List<Match> _matches = new List<Match>();
        private readonly Spot _waiting = new Spot(-1037.7f, -2737.8f, 20.2f, 327f);
        private string _mapsJson = "", _weaponsJson = "";
        private int _rotation;
        private long _turn;

        public PvpSquadreMode() : base(PvpSquadreNames.Mode, L.T("PvP Squadre"), L.T("3v3, 4v4 e 5v5 a squadre, mappe in rotazione. Scegli squadra A o B."), BaseBucket, 30, true)
        {
            LoadMaps();
            LoadWeapons();
            OnServer.Net(EventHandlers, PvpSquadreNames.ServerAction, (p, id, a) => OnAction(id, a.Str(0) ?? ""));
            ShieldTeams((x, y) => _data.TryGetValue(x, out var s) && _data.TryGetValue(y, out var t) && s.Match != null && s.Match == t.Match && s.Team == t.Team);
        }

        // ------------------------------------------------------------------ dati
        private static bool TryF(string text, out float value) => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        private static void ParseSpots(string text, List<Spot> into)
        {
            foreach (string raw in (text ?? "").Split(';'))
            {
                if (raw.Trim().Length == 0) continue;
                if (Spot.TryParse(raw, out Spot spot)) into.Add(spot);
            }
        }

        private static void ParseBound(string text, List<Pt> into)
        {
            foreach (string raw in (text ?? "").Split(';'))
            {
                string[] p = raw.Trim().Split(',');
                if (p.Length >= 2 && TryF(p[0], out float x) && TryF(p[1], out float y)) into.Add(new Pt { X = x, Y = y });
            }
        }

        private void LoadMaps()
        {
            foreach (string[] p in ReadData("data/mappe.txt"))
            {
                if (p.Length < 9 || p[0] != "mappa") { Log(L.T("riga non valida in mappe.txt: {0}", string.Join("|", p))); continue; }
                var map = new MapDef { Id = p[1], Name = p[2], Resource = p[3] };
                if (!TryF(p[7], out map.MinZ) || !TryF(p[8], out map.MaxZ)) { Log(L.T("mappa non valida: {0}", map.Id)); continue; }
                ParseSpots(p[4], map.TeamA);
                ParseSpots(p[5], map.TeamB);
                ParseBound(p[6], map.Bound);
                if (map.TeamA.Count < MaxSize || map.TeamB.Count < MaxSize || map.Bound.Count < 3)
                {
                    Log(L.T("mappa non valida: {0}", map.Id));
                    continue;
                }
                string state = GetResourceState(map.Resource);
                if (state != "started" && state != "starting")
                {
                    Log(L.T("mappa {0}: risorsa {1} non avviata, la salto", map.Id, map.Resource));
                    continue;
                }
                _maps.Add(map);
            }
            if (_maps.Count == 0) throw new InvalidOperationException(L.T("nessuna mappa valida in data/mappe.txt"));
            var list = new List<string>();
            foreach (MapDef m in _maps) list.Add(Json.Obj("id", m.Id, "name", m.Name));
            _mapsJson = "[" + string.Join(",", list) + "]";
        }

        private void AddWeapon(string id, string label, string hash, int ammo)
        {
            _weapons.Add(new WeaponDef { Id = id, Label = L.T(label), Hash = hash, Ammo = ammo });
        }

        private void LoadWeapons()
        {
            AddWeapon("pistol", "Pistola", "WEAPON_PISTOL", 72);
            AddWeapon("combatpistol", "Pistola da combattimento", "WEAPON_COMBATPISTOL", 72);
            AddWeapon("revolver", "Revolver", "WEAPON_REVOLVER", 24);
            AddWeapon("smg", "Mitraglietta", "WEAPON_SMG", 120);
            AddWeapon("pumpshotgun", "Fucile a pompa", "WEAPON_PUMPSHOTGUN", 40);
            AddWeapon("carbine", "Carabina", "WEAPON_CARBINERIFLE", 120);
            AddWeapon("specialcarbine", "Carabina speciale", "WEAPON_SPECIALCARBINE", 120);
            AddWeapon("marksman", "Fucile da tiratore", "WEAPON_MARKSMANRIFLE", 40);
            AddWeapon("knife", "Coltello", "WEAPON_KNIFE", 1);
            var list = new List<string>();
            foreach (WeaponDef w in _weapons) list.Add(Json.Obj("id", w.Id, "label", w.Label, "ammo", w.Ammo));
            _weaponsJson = "[" + string.Join(",", list) + "]";
        }

        private MapDef FindMap(string id) => _maps.FirstOrDefault(m => m.Id == id);
        private WeaponDef FindWeapon(string id) => _weapons.FirstOrDefault(w => w.Id == id);

        // ------------------------------------------------------------------ ingresso e uscita
        internal override void OnEnter(Member m)
        {
            var d = new PlayerData();
            d.Choice.Size = MinSize;
            d.Choice.Team = 0;
            d.Choice.Weapon = _weapons[0].Id;
            d.Choice.Map = "";
            _data[m.Id] = d;
            Spawn(m, _waiting, 0);
            Ui.Announce(P(m), L.T("PvP Squadre"), L.T("Scegli formato, squadra e arma con F6"), 3500, "enter");
            PushState(m);
            P(m).TriggerEvent("ench_nui:client:open", PvpSquadreNames.Mode);
        }

        internal override void OnLeave(Member m)
        {
            _data.Remove(m.Id);
            RemoveFromQueue(m.Id);
            Match g = FindMatch(m);
            if (g != null) CancelMatch(g, m);
            PushAllWaiting();
        }

        internal override void OnSpawned(Member m)
        {
            PlayerData d;
            if (!_data.TryGetValue(m.Id, out d)) return;
            if (d.Match != null && d.Match.Phase < 3)
            {
                // Con una squadra il gioco spegne il fuoco amico e non si colpiscono nemmeno gli avversari: i compagni li protegge ShieldTeams.
                P(m).TriggerEvent(Ev.CTeam, -1);
                P(m).TriggerEvent(PvpSquadreNames.ClientKit, d.Team);
                if (d.Eliminated) Loadout(m, "", 0);
                else Loadout(m, WeaponLine(d.Choice.Weapon), Armor);
            }
            else
            {
                P(m).TriggerEvent(Ev.CTeam, -1);
                P(m).TriggerEvent(PvpSquadreNames.ClientKit, -1);
                Loadout(m, "", 0);
            }
        }

        internal override void OnKilled(Member victim, Member killer, int weapon)
        {
            PlayerData d;
            if (!_data.TryGetValue(victim.Id, out d)) return;
            if (d.Match == null)
            {
                SpawnLater(victim, () => _waiting, 1200, 0);
                return;
            }
            Match g = d.Match;
            if (g.Phase <= 1)
            {
                if (!d.Eliminated)
                {
                    d.Eliminated = true;
                    PlayerData k;
                    if (killer != null && killer.Id != victim.Id && _data.TryGetValue(killer.Id, out k) && k.Team != d.Team) killer.Score++;
                }
                ReturnEliminated(g, victim);
            }
            if (g.Phase == 1) CheckRoundEnd(g);
            PushMatch(g);
        }

        private async void ReturnEliminated(Match g, Member m)
        {
            await Delay(3500);
            On.Try("eliminato", () =>
            {
                if (!Members.ContainsKey(m.Id)) return;
                PlayerData d;
                if (!_data.TryGetValue(m.Id, out d) || d.Match != g || !d.Eliminated || g.Phase > 1 || m.Alive) return;
                Spawn(m, _waiting, 0);
            });
        }

        // ------------------------------------------------------------------ azioni del menu F6
        private void OnAction(int id, string action)
        {
            Member m;
            if (!Members.TryGetValue(id, out m)) return;
            PlayerData d;
            if (!_data.TryGetValue(id, out d)) return;
            if (action.Length == 0 || action.Length > 160) return;

            if (action == "sync" || action == "hello")
            {
                PushState(m);
                return;
            }
            if (action.StartsWith("vote|", StringComparison.Ordinal))
            {
                if (d.Match != null) return;
                string mapId = action.Substring(5).Trim();
                if (mapId.Length > 0 && FindMap(mapId) == null) return;
                d.Choice.Map = mapId;
                PushState(m);
                PushAllWaiting();
                return;
            }
            if (action.StartsWith("select|", StringComparison.Ordinal))
            {
                if (d.Match != null || d.Queued) return;
                ApplyChoice(d, action.Split('|'));
                PushState(m);
                return;
            }
            if (action.StartsWith("join|", StringComparison.Ordinal))
            {
                if (d.Match != null) { Ui.Notify(P(m), "warn", L.T("Sei già in partita")); return; }
                if (!ApplyChoice(d, action.Split('|'))) { Ui.Notify(P(m), "warn", L.T("Formato, squadra o arma non validi")); return; }
                RemoveFromQueue(id);
                d.Queued = true;
                d.Since = ++_turn;
                string key = KeyOf(d.Choice);
                List<int> list;
                if (!_queues.TryGetValue(key, out list)) _queues[key] = list = new List<int>();
                if (!list.Contains(id)) list.Add(id);
                PushState(m);
                PushAllWaiting();
                TryStart(d.Choice.Size);
                return;
            }
            if (action == "leave" || action == "cancel")
            {
                if (d.Match != null) return;
                if (d.Queued)
                {
                    RemoveFromQueue(id);
                    d.Queued = false;
                    Ui.Notify(P(m), "info", L.T("Uscito dalla coda"));
                }
                PushState(m);
                PushAllWaiting();
            }
        }

        private bool ApplyChoice(PlayerData d, string[] p)
        {
            if (p.Length < 4) return false;
            int size;
            if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out size) || size < MinSize || size > MaxSize) return false;
            int team;
            string ts = p[2].Trim();
            if (ts == "A" || ts == "a" || ts == "0") team = 0;
            else if (ts == "B" || ts == "b" || ts == "1") team = 1;
            else return false;
            WeaponDef w = FindWeapon(p[3]);
            if (w == null) return false;
            string mapId = p.Length > 4 ? p[4].Trim() : d.Choice.Map;
            int rounds = d.Choice.Rounds;
            if ((mapId.Length > 0 && FindMap(mapId) == null) || !RoundRule.Read(p, 5, ref rounds)) return false;
            d.Choice.Size = size;
            d.Choice.Team = team;
            d.Choice.Weapon = w.Id;
            d.Choice.Map = mapId;
            d.Choice.Rounds = rounds;
            return true;
        }

        // ------------------------------------------------------------------ coda
        private static string KeyOf(Choice c) => c.Size.ToString(CultureInfo.InvariantCulture) + "|" + c.Team.ToString(CultureInfo.InvariantCulture);
        private static string KeyOf(int size, int team) => size.ToString(CultureInfo.InvariantCulture) + "|" + team.ToString(CultureInfo.InvariantCulture);

        private void RemoveFromQueue(int id)
        {
            foreach (KeyValuePair<string, List<int>> kv in _queues) kv.Value.Remove(id);
            List<string> empty = _queues.Where(kv => kv.Value.Count == 0).Select(kv => kv.Key).ToList();
            foreach (string key in empty) _queues.Remove(key);
        }

        private bool IsQueued(int id, string key)
        {
            PlayerData d;
            return Members.ContainsKey(id) && _data.TryGetValue(id, out d) && d.Queued && d.Match == null && KeyOf(d.Choice) == key;
        }

        /// <summary>Round decisi da chi, tra questi, e' in coda da piu' tempo. 0 = nessuno.</summary>
        private int RoundsOf(IEnumerable<int> ids) => ids.Where(_data.ContainsKey).Select(id => _data[id]).OrderBy(d => d.Since).Select(d => d.Choice.Rounds).FirstOrDefault();

        private int QueueRounds(int size)
        {
            string a = KeyOf(size, 0), b = KeyOf(size, 1);
            return RoundsOf(_queues.Where(kv => kv.Key == a || kv.Key == b).SelectMany(kv => kv.Value.Where(id => IsQueued(id, kv.Key))).ToList());
        }

        private int QueueCount(int size, int team)
        {
            string key = KeyOf(size, team);
            List<int> list;
            if (!_queues.TryGetValue(key, out list)) return 0;
            return list.Count(id => IsQueued(id, key));
        }

        private void TryStart(int size)
        {
            string ka = KeyOf(size, 0), kb = KeyOf(size, 1);
            List<int> a, b;
            if (!_queues.TryGetValue(ka, out a) || !_queues.TryGetValue(kb, out b)) return;
            a.RemoveAll(id => !IsQueued(id, ka));
            b.RemoveAll(id => !IsQueued(id, kb));
            while (a.Count >= size && b.Count >= size)
            {
                List<int> aa = a.GetRange(0, size), bb = b.GetRange(0, size);
                a.RemoveRange(0, size);
                b.RemoveRange(0, size);
                StartMatch(size, aa, bb);
            }
            if (a.Count == 0) _queues.Remove(ka);
            if (b.Count == 0) _queues.Remove(kb);
        }

        // ------------------------------------------------------------------ partita e round
        private int NextBucket()
        {
            int b = FirstMatchBucket;
            while (_matches.Any(g => g.Bucket == b)) b++;
            return b;
        }

        private MapDef ChooseMap(List<Member> participants)
        {
            int n = _maps.Count;
            int[] votes = new int[n];
            foreach (Member m in participants)
            {
                PlayerData d;
                if (!_data.TryGetValue(m.Id, out d) || d.Choice.Map.Length == 0) continue;
                int idx = _maps.FindIndex(x => x.Id == d.Choice.Map);
                if (idx >= 0) votes[idx]++;
            }
            int best = -1, bestVotes = 0;
            for (int k = 0; k < n; k++)
            {
                int idx = (_rotation + k) % n;
                if (votes[idx] > bestVotes) { bestVotes = votes[idx]; best = idx; }
            }
            if (best < 0) best = _rotation % n;
            _rotation = (best + 1) % n;
            return _maps[best];
        }

        private void StartMatch(int size, List<int> idsA, List<int> idsB)
        {
            var teamA = new List<Member>();
            var teamB = new List<Member>();
            foreach (int id in idsA)
            {
                Member m;
                PlayerData d;
                if (Members.TryGetValue(id, out m) && _data.TryGetValue(id, out d) && d.Queued && d.Match == null) teamA.Add(m);
            }
            foreach (int id in idsB)
            {
                Member m;
                PlayerData d;
                if (Members.TryGetValue(id, out m) && _data.TryGetValue(id, out d) && d.Queued && d.Match == null) teamB.Add(m);
            }
            if (teamA.Count != size || teamB.Count != size)
            {
                // Uno dei giocatori e' uscito mentre partiva la partita: chi c'e' torna in coda.
                foreach (Member m in teamA.Concat(teamB))
                {
                    PlayerData d;
                    if (!_data.TryGetValue(m.Id, out d)) continue;
                    d.Queued = true;
                    string key = KeyOf(d.Choice);
                    List<int> q;
                    if (!_queues.TryGetValue(key, out q)) _queues[key] = q = new List<int>();
                    if (!q.Contains(m.Id)) q.Add(m.Id);
                }
                PushAllWaiting();
                return;
            }
            MapDef map = ChooseMap(teamA.Concat(teamB).ToList());
            var g = new Match { Map = map, Size = size, Bucket = NextBucket(), Round = 1, Rounds = Math.Max(1, RoundsOf(idsA.Concat(idsB))) };
            _matches.Add(g);
            SetRoutingBucketPopulationEnabled(g.Bucket, false);
            SetRoutingBucketEntityLockdownMode(g.Bucket, "strict");
            for (int i = 0; i < teamA.Count; i++)
            {
                Member m = teamA[i];
                PlayerData d = _data[m.Id];
                d.Queued = false;
                d.Match = g;
                d.Team = 0;
                d.Slot = i;
                d.Out = 0;
                d.Eliminated = false;
                m.Score = 0;
                g.TeamA.Add(m);
                SetPlayerRoutingBucket(m.Id.ToString(CultureInfo.InvariantCulture), g.Bucket);
                P(m).TriggerEvent("ench_nui:client:closeMenu", PvpSquadreNames.Mode);
            }
            for (int i = 0; i < teamB.Count; i++)
            {
                Member m = teamB[i];
                PlayerData d = _data[m.Id];
                d.Queued = false;
                d.Match = g;
                d.Team = 1;
                d.Slot = i;
                d.Out = 0;
                d.Eliminated = false;
                m.Score = 0;
                g.TeamB.Add(m);
                SetPlayerRoutingBucket(m.Id.ToString(CultureInfo.InvariantCulture), g.Bucket);
                P(m).TriggerEvent("ench_nui:client:closeMenu", PvpSquadreNames.Mode);
            }
            PushAllWaiting();
            StartRound(g);
        }

        private void StartRound(Match g)
        {
            g.Phase = 0;
            g.Pause = FreezeSeconds;
            g.Hold = LoadHolds;
            g.Left = RoundSeconds;
            g.Winner = -1;
            foreach (Member m in g.All.ToArray())
            {
                PlayerData d;
                if (!Members.ContainsKey(m.Id) || !_data.TryGetValue(m.Id, out d) || d.Match != g) continue;
                d.Out = 0;
                d.Eliminated = false;
                Spot s = SpawnSpot(g, d.Team, d.Slot);
                P(m).TriggerEvent(Ev.CFreeze, FreezeSeconds * 1000);
                Spawn(m, s, FreezeSeconds * 1000);
                Ui.Announce(P(m), L.T("PvP Squadre"), g.Map.Name + " · " + TeamName(d.Team), 2500, "enter");
                PushState(m);
            }
            PushMatch(g);
        }

        private Spot SpawnSpot(Match g, int team, int slot)
        {
            // Ai lati pari della partita le squadre si scambiano i punti di partenza.
            bool swap = g.Round % 2 == 0;
            int side = swap ? 1 - team : team;
            List<Spot> list = side == 0 ? g.Map.TeamA : g.Map.TeamB;
            if (list.Count == 0) return _waiting;
            return list[Math.Min(slot, list.Count - 1)];
        }

        private bool Active(Member m)
        {
            PlayerData d;
            return _data.TryGetValue(m.Id, out d) && d.Match != null && !d.Eliminated;
        }

        private int TeamAlive(Match g, int team) => (team == 0 ? g.TeamA : g.TeamB).Count(Active);

        private int TeamHealth(IEnumerable<Member> team)
        {
            int sum = 0;
            foreach (Member m in team)
                if (Active(m) && m.Alive) sum += GetEntityHealth(GetPlayerPed(m.Id.ToString(CultureInfo.InvariantCulture)));
            return sum;
        }

        protected override void OnSecond()
        {
            foreach (Match g in _matches.ToArray())
            {
                if (g.Phase == 3)
                {
                    if (--g.Pause <= 0) FinishMatch(g);
                    continue;
                }
                if (g.Phase == 2)
                {
                    if (--g.Pause <= 0) { g.Round++; StartRound(g); }
                    continue;
                }
                if (g.Phase == 0)
                {
                    // Chi sta ancora caricando la mappa non parte in svantaggio: gli altri restano fermi, ma non all'infinito.
                    if (g.Pause <= 2 && g.Hold > 0 && g.All.Any(m => !m.Alive))
                    {
                        g.Hold--;
                        g.Pause = FreezeSeconds;
                        foreach (Member m in g.All) P(m).TriggerEvent(Ev.CFreeze, FreezeSeconds * 1000);
                        PushMatch(g);
                        continue;
                    }
                    if (--g.Pause <= 0)
                    {
                        g.Phase = 1;
                        g.Left = RoundSeconds;
                        AnnounceMatch(g, L.T("Via!"), g.Map.Name + " · " + g.ScoreA + " - " + g.ScoreB, 1500, null);
                        foreach (Member m in g.All) { PushState(m); }
                        PushMatch(g);
                    }
                    continue;
                }
                if (g.Left > 0) g.Left--;
                CheckBounds(g);
                CheckRoundEnd(g);
                PushMatch(g);
            }
        }

        private void CheckBounds(Match g)
        {
            foreach (Member m in g.All.ToArray())
            {
                PlayerData d;
                if (!m.Alive || !Members.ContainsKey(m.Id) || !_data.TryGetValue(m.Id, out d) || d.Match != g || d.Eliminated) continue;
                if (Inside(g.Map, Srv.Position(m.Id))) { d.Out = 0; continue; }
                d.Out++;
                if (d.Out == 2) Ui.Notify(P(m), "warn", L.T("Sei fuori dalla zona: rientra entro 8 secondi"));
                else if (d.Out > 8)
                {
                    d.Out = 0;
                    Spawn(m, SpawnSpot(g, d.Team, d.Slot), 2000);
                }
            }
        }

        private static bool Inside(MapDef map, Vector3 pos)
        {
            if (pos.Z < map.MinZ - 2f || pos.Z > map.MaxZ + 6f) return false;
            bool inside = false;
            int n = map.Bound.Count;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Pt a = map.Bound[i], b = map.Bound[j];
                if (((a.Y > pos.Y) != (b.Y > pos.Y)) && (pos.X < (b.X - a.X) * (pos.Y - a.Y) / (b.Y - a.Y) + a.X)) inside = !inside;
            }
            return inside;
        }

        private void CheckRoundEnd(Match g)
        {
            if (g.Phase != 1) return;
            int a0 = TeamAlive(g, 0), a1 = TeamAlive(g, 1);
            int win = -1;
            if (a0 == 0 && a1 == 0) win = -1;
            else if (a0 == 0) win = 1;
            else if (a1 == 0) win = 0;
            else if (g.Left <= 0)
            {
                if (a0 != a1) win = a0 > a1 ? 0 : 1;
                else
                {
                    int h0 = TeamHealth(g.TeamA), h1 = TeamHealth(g.TeamB);
                    if (h0 != h1) win = h0 > h1 ? 0 : 1;
                }
            }
            else return;

            if (win == 0) g.ScoreA++;
            else if (win == 1) g.ScoreB++;
            bool over = win >= 0 && (g.ScoreA >= g.Rounds || g.ScoreB >= g.Rounds);
            g.Winner = win;
            g.Phase = over ? 3 : 2;
            g.Pause = over ? EndPause : RoundPause;
            string score = g.ScoreA + " - " + g.ScoreB;
            foreach (Member m in g.All.ToArray())
            {
                PlayerData d;
                if (!_data.TryGetValue(m.Id, out d)) continue;
                bool won = win >= 0 && d.Team == win;
                string title = win < 0 ? L.T("Pari") : over ? (won ? L.T("Hai vinto") : L.T("Hai perso")) : (won ? L.T("Round vinto") : L.T("Round perso"));
                Ui.Announce(P(m), title, over ? g.Map.Name + " · " + score : score, 3000, win < 0 ? "info" : won ? "win" : "lose");
                if (over && won)
                {
                    Pay(m, RoundRule.Prize(WinPay, g.Rounds), L.T("PvP Squadre vinto"));
                    Xp(m, RoundRule.Prize(WinXp, g.Rounds), L.T("PvP Squadre vinto"), true);
                }
                PushState(m);
            }
            PushMatch(g);
        }

        private void FinishMatch(Match g)
        {
            if (!_matches.Remove(g)) return;
            foreach (Member m in g.All.ToArray())
            {
                if (!Members.ContainsKey(m.Id)) continue;
                PlayerData d;
                if (!_data.TryGetValue(m.Id, out d)) continue;
                d.Match = null;
                d.Team = 0;
                d.Queued = false;
                d.Out = 0;
                d.Eliminated = false;
                d.Choice.Map = "";
                SetPlayerRoutingBucket(m.Id.ToString(CultureInfo.InvariantCulture), BaseBucket);
                Spawn(m, _waiting, 0);
                Ui.Notify(P(m), "info", L.T("Partita finita: scegli una nuova squadra o mappa con F6"));
                PushState(m);
                P(m).TriggerEvent("ench_nui:client:open", PvpSquadreNames.Mode);
            }
            PushAllWaiting();
        }

        private void CancelMatch(Match g, Member leaver)
        {
            if (!_matches.Remove(g)) return;
            foreach (Member m in g.All.ToArray())
            {
                if (m == leaver || !Members.ContainsKey(m.Id)) continue;
                PlayerData d;
                if (!_data.TryGetValue(m.Id, out d)) continue;
                d.Match = null;
                d.Team = 0;
                d.Queued = false;
                d.Out = 0;
                d.Eliminated = false;
                d.Choice.Map = "";
                SetPlayerRoutingBucket(m.Id.ToString(CultureInfo.InvariantCulture), BaseBucket);
                Spawn(m, _waiting, 0);
                Ui.Notify(P(m), "warn", L.T("Partita annullata: un giocatore se n'è andato"));
                PushState(m);
                P(m).TriggerEvent("ench_nui:client:open", PvpSquadreNames.Mode);
            }
            PushAllWaiting();
        }

        private Match FindMatch(Member m) => _matches.FirstOrDefault(g => g.TeamA.Contains(m) || g.TeamB.Contains(m));

        // ------------------------------------------------------------------ messaggi
        private string WeaponLine(string id)
        {
            WeaponDef w = FindWeapon(id) ?? _weapons[0];
            return w.Hash + ":" + w.Ammo.ToString(CultureInfo.InvariantCulture);
        }

        private static string TeamName(int team) => team == 0 ? L.T("Squadra A") : L.T("Squadra B");

        private void AnnounceMatch(Match g, string title, string sub, int ms, Func<Member, string> kind)
        {
            foreach (Member m in g.All) Ui.Announce(P(m), title, sub, ms, kind == null ? "info" : kind(m));
        }

        private void PushAllWaiting()
        {
            foreach (int id in _data.Keys.ToArray())
            {
                Member m;
                PlayerData d;
                if (Members.TryGetValue(id, out m) && _data.TryGetValue(id, out d) && d.Match == null) PushState(m);
            }
        }

        private string CountsJson()
        {
            var list = new List<string>();
            for (int size = MinSize; size <= MaxSize; size++)
                list.Add(Json.Obj("size", size, "a", QueueCount(size, 0), "b", QueueCount(size, 1)));
            return "[" + string.Join(",", list) + "]";
        }

        private string VotesJson()
        {
            var counts = new Dictionary<string, int>();
            foreach (KeyValuePair<int, PlayerData> entry in _data)
            {
                PlayerData d = entry.Value;
                if (d.Match != null || !d.Queued || d.Choice.Map.Length == 0 || !IsQueued(entry.Key, KeyOf(d.Choice))) continue;
                string key = d.Choice.Size.ToString(CultureInfo.InvariantCulture) + "|" + d.Choice.Map;
                int n;
                counts.TryGetValue(key, out n);
                counts[key] = n + 1;
            }
            var list = new List<string>();
            foreach (KeyValuePair<string, int> kv in counts)
            {
                string[] p = kv.Key.Split('|');
                int size;
                if (p.Length != 2 || !int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out size)) continue;
                list.Add(Json.Obj("size", size, "map", p[1], "count", kv.Value));
            }
            return "[" + string.Join(",", list) + "]";
        }

        private string MatchStateJson(PlayerData d)
        {
            Match g = d.Match;
            string phase = g.Phase == 0 ? "countdown" : g.Phase == 1 ? "live" : g.Phase == 2 ? "roundend" : "over";
            return Json.Obj("map", g.Map.Name, "mapId", g.Map.Id, "size", g.Size, "round", g.Round, "rounds", g.Rounds,
                "scoreA", g.ScoreA, "scoreB", g.ScoreB, "myTeam", d.Team, "phase", phase,
                "seconds", g.Phase == 1 ? g.Left : -1, "aliveA", TeamAlive(g, 0), "aliveB", TeamAlive(g, 1),
                "pause", g.Pause, "winner", g.Winner);
        }

        private void PushState(Member m)
        {
            PlayerData d;
            if (!_data.TryGetValue(m.Id, out d)) return;
            string match = d.Match == null ? null : MatchStateJson(d);
            string rotation = _maps.Count == 0 ? "" : _maps[_rotation % _maps.Count].Id;
            string json = Json.Obj("action", "pvpsquadre", "data", new Json.Raw(Json.Obj(
                "maps", new Json.Raw(_mapsJson), "weapons", new Json.Raw(_weaponsJson),
                "selected", new Json.Raw(Json.Obj("size", d.Choice.Size, "team", d.Choice.Team, "weapon", d.Choice.Weapon, "map", d.Choice.Map, "rounds", d.Choice.Rounds)), "queueRounds", QueueRounds(d.Choice.Size),
                "queued", d.Queued, "rotation", rotation,
                "counts", new Json.Raw(CountsJson()), "votes", new Json.Raw(VotesJson()),
                "match", match == null ? null : new Json.Raw(match))));
            P(m).TriggerEvent(PvpSquadreNames.ClientState, json);
        }

        private void PushMatch(Match g)
        {
            if (g.Phase == 3 && g.Pause <= 0) return;
            int seconds = g.Phase == 1 ? g.Left : -1;
            string sub = g.Map.Name + " · " + g.Size + "v" + g.Size + " · " + g.ScoreA + " - " + g.ScoreB;
            List<Member> rows = g.All.OrderBy(m => { PlayerData d; return _data.TryGetValue(m.Id, out d) ? d.Team : 0; }).ThenByDescending(m => m.Score).ToList();
            string json = MatchJson(L.T("PvP Squadre"), sub, seconds, rows, m =>
            {
                PlayerData d;
                int team = _data.TryGetValue(m.Id, out d) ? d.Team : 0;
                return TeamName(team) + " · " + m.Score;
            });
            foreach (Member m in g.All) Ui.Push(P(m), json);
        }
    }
}
