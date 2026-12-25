using System;
using System.Collections.Generic;
using System.Linq;

namespace Nexo
{
    /// <summary>Due squadre, tre zone. Le zone danno punti; si conquistano restandoci senza nemici.</summary>
    public sealed class GangWarMode : ModeBase
    {
        private const int CaptureSeconds = 20, PointsToWin = 300, CapturePay = 25, ZonePayCooldown = 600;
        private const string Kit = "WEAPON_CARBINERIFLE:240,WEAPON_COMBATPISTOL:90,WEAPON_KNIFE:1";
        private const string Car = "baller";

        private sealed class Zone
        {
            public string Name; public Spot Center; public float Radius;
            public int Owner = -1, Taker = -1, Progress, PayWait;
        }
        private sealed class Team { public string Name; public Spot Base; public int Points; }

        private readonly List<Zone> _zones = new List<Zone>();
        private readonly List<Team> _teams = new List<Team>();
        private int _pause;
        private string _lastZones = "";

        public GangWarMode() : base("gangwar", "Gang War", L.T("Viola contro Verdi. Conquista e difendi le tre zone."), 500, 32, true)
        {
            foreach (var p in ReadData("data/zone.txt"))
            {
                if (p[0] == "base" && p.Length >= 3 && Spot.TryParse(p[2], out var b)) _teams.Add(new Team { Name = L.T(p[1]), Base = b });
                else if (L.Word(p[0]) == "zona" && p.Length >= 4 && Spot.TryParse(p[2], out var c) && int.TryParse(p[3], out int r))
                    _zones.Add(new Zone { Name = L.T(p[1]), Center = c, Radius = r });
            }
            if (_teams.Count != 2 || _zones.Count == 0) throw new InvalidOperationException(L.T("data/zone.txt: servono 2 basi e almeno 1 zona"));
        }

        // Tag = squadra (0 o 1)
        internal override void OnEnter(Member m)
        {
            int zero = Members.Values.Count(o => o != m && o.Tag == 0), one = Members.Count - 1 - zero;
            m.Tag = one < zero ? 1 : 0;
            Ui.Announce(P(m), L.T("Squadra {0}", _teams[m.Tag].Name), L.T("Conquista le zone"), 3500, "enter");
            Spawn(m, _teams[m.Tag].Base, 4000);
        }

        internal override void OnSpawned(Member m)
        {
            P(m).TriggerEvent(Ev.CTeam, m.Tag); // dopo la comparsa, che riaccende il fuoco amico
            Loadout(m, Kit, 100);
            var b = _teams[m.Tag].Base;
            // Le basi sono lontane dalle zone: si parte in auto, sfalsati per non sovrapporsi.
            GiveVehicle(m, Car, new Spot(b.X, b.Y + 4f * (m.Id % 3), b.Z, b.H));
            _lastZones = "";
            Push();
        }

        internal override void OnKilled(Member victim, Member killer, int weapon)
        {
            SpawnLater(victim, () => _teams[victim.Tag].Base, 5000, 4000);
            if (killer == null || killer.Tag == victim.Tag || _pause > 0) return;
            killer.Score++;
            AddPoints(killer.Tag, 2);
        }

        internal override void OnLeave(Member m) => Push();

        protected override void OnSecond()
        {
            if (Members.Count == 0) { if (_teams.Any(t => t.Points > 0) || _zones.Any(z => z.Owner >= 0)) Reset(); return; }
            if (_pause > 0) { if (--_pause == 0) Restart(); return; }

            var alive = Members.Values.Where(m => m.Alive).Select(m => new { M = m, Pos = Srv.Position(m.Id) }).ToList();
            foreach (var z in _zones)
            {
                if (z.PayWait > 0) z.PayWait--;
                var inside = alive.Where(a => z.Center.Distance2D(a.Pos) <= z.Radius && Math.Abs(a.Pos.Z - z.Center.Z) < 30f).Select(a => a.M).ToList();
                bool t0 = inside.Any(m => m.Tag == 0), t1 = inside.Any(m => m.Tag == 1);
                int alone = t0 == t1 ? -1 : t0 ? 0 : 1;
                if (alone < 0 || alone == z.Owner)
                {
                    if (!t0 && !t1 || alone == z.Owner) z.Progress = 0; // contesa: il progresso resta fermo
                }
                else
                {
                    if (z.Taker != alone) { z.Taker = alone; z.Progress = 0; }
                    if (++z.Progress >= CaptureSeconds) Capture(z, alone, inside);
                }
                if (z.Owner >= 0 && _pause == 0) AddPoints(z.Owner, 1, false);
            }
            PushZones();
            if (_pause == 0) Push();
        }

        private void Capture(Zone z, int team, List<Member> inside)
        {
            z.Owner = team;
            z.Progress = 0;
            NotifyAll("info", L.T("{0} conquistano {1}", _teams[team].Name, z.Name));
            // Paga solo se c'e' almeno un avversario in partita, una volta ogni 10 minuti per zona.
            if (z.PayWait > 0 || Members.Values.All(m => m.Tag == team)) return;
            z.PayWait = ZonePayCooldown;
            foreach (var m in inside) { Pay(m, CapturePay, L.T("Zona conquistata")); Xp(m, 150, L.T("Zona conquistata")); }
        }

        private int _halfTicks;
        private void AddPoints(int team, int n, bool now = true)
        {
            // Le zone danno 1 punto ogni 3 secondi circa.
            if (!now && ++_halfTicks % 3 != 0) return;
            _teams[team].Points += n;
            if (_teams[team].Points < PointsToWin || _pause > 0) return;
            _pause = 10;
            AnnounceAll(L.T("Vincono i {0}", _teams[team].Name), _teams[0].Points + " - " + _teams[1].Points, 8000, m => m.Tag == team ? "win" : "lose");
            if (Members.Values.Any(m => m.Tag != team)) foreach (var m in Members.Values.Where(m => m.Tag == team)) { Pay(m, 40, L.T("Vittoria di squadra")); Xp(m, 400, L.T("Vittoria di squadra"), true); }
        }

        private void Reset()
        {
            foreach (var t in _teams) t.Points = 0;
            foreach (var z in _zones) { z.Owner = z.Taker = -1; z.Progress = 0; }
        }

        private void Restart()
        {
            Reset();
            foreach (var m in Members.Values.ToArray()) { m.Score = 0; Spawn(m, _teams[m.Tag].Base, 4000); }
        }

        private void Push()
        {
            string sub = _teams[0].Name + " " + _teams[0].Points + "  -  " + _teams[1].Points + " " + _teams[1].Name;
            PushAll(MatchJson("Gang War", sub, -1, Members.Values.OrderByDescending(m => m.Score).Take(6), m => _teams[m.Tag].Name + " " + m.Score));
        }

        private void PushZones()
        {
            // "x,y,z,raggio,proprietario,avanzamento,nome;..." letto da GangWarClient
            string s = string.Join(";", _zones.Select(z => string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0},{1},{2},{3},{4},{5},{6}", z.Center.X, z.Center.Y, z.Center.Z, z.Radius, z.Owner, z.Progress * 100 / CaptureSeconds, z.Name)));
            if (s == _lastZones) return;
            _lastZones = s;
            foreach (var m in Members.Values) P(m).TriggerEvent("ench_gangwar:client:zones", s);
        }
    }
}
