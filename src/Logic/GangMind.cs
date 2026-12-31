using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Cosa sta facendo un NPC della Gang War: il client traduce questa parola in un compito di GTA.</summary>
    internal static class GangDo
    {
        public const string Patrol = "pattuglia", Investigate = "controlla", Warn = "avverte", Combat = "attacca", Flank = "aggira", Retreat = "ripiega", Back = "rientra", Follow = "segue";
    }

    /// <summary>Un posto nella banda: compito, arma, dove sta e quanto e' forte.</summary>
    internal sealed class GangPost
    {
        public string Role, Weapon, Model;
        /// <summary>Maglia del colore della banda: disegno e colore della parte 3 del ped, -1 = come capita.</summary>
        public int Top = -1, Color;
        /// <summary>Gradi intorno al centro e distanza in parti del raggio della zona.</summary>
        public int Angle;
        public float Ring;
        public int Accuracy, Sight, Health, Armour;
    }

    /// <summary>Le tre bande: Viola (Ballas), Verdi (Families), Rossi. Dieci difendono la zona, tre seguono ogni giocatore.</summary>
    internal static class GangBook
    {
        public const string Sniper = "cecchino", Guard = "guardia", Assault = "assalto", Flanker = "aggira", Brawler = "rissa";
        public static readonly string[] Roles = { Sniper, Guard, Assault, Flanker, Brawler };
        public const int Guards = 10, Crew = 3;
        /// <summary>L'arma con cui chi ti segue spara dal finestrino.</summary>
        public const string CarWeapon = "WEAPON_MICROSMG";

        /// <summary>Come si chiamano gli NPC di ogni banda, nell'ordine delle basi di zone.txt.</summary>
        public static readonly string[] Names = { "Ballas", "Families", "Rossi" };
        public static int Count => Names.Length;

        /// <summary>"modello:maglia:colore", uno per posto. In GTA una banda rossa non c'e': sono abitanti del ghetto con la maglia rossa.</summary>
        private static readonly string[][] Looks =
        {
            new[] { "g_m_y_ballaorig_01", "ig_ballasog", "g_m_y_ballaeast_01:0:1", "g_m_y_ballasout_01:0:1", "g_m_y_ballaorig_01", "g_f_y_ballas_01", "g_m_y_ballaeast_01:0:2", "g_m_y_ballasout_01:1:2", "g_f_y_ballas_01", "g_m_y_ballaeast_01:0:0",
                "g_m_y_ballasout_01:0:1", "g_m_y_ballaeast_01:0:1", "g_m_y_ballasout_01:1:2" },
            new[] { "g_m_y_famfor_01:0:1", "g_m_y_famca_01:1:1", "g_m_y_famdnf_01:0:0", "g_m_y_famdnf_01:0:2", "g_m_y_famfor_01:0:1", "g_f_y_families_01:1:1", "g_m_y_famca_01:1:1", "g_m_y_famdnf_01:0:1", "g_f_y_families_01:1:1", "g_m_y_famdnf_01:0:0",
                "g_m_y_famdnf_01:0:0", "g_m_y_famca_01:1:1", "g_m_y_famdnf_01:0:2" },
            new[] { "a_m_y_soucent_04:1:1", "a_m_m_og_boss_01:1:3", "a_m_y_stbla_01:0:2", "a_m_y_genstreet_02:1:0", "a_m_y_soucent_04:0:3", "a_m_m_afriamer_01:1:2", "a_m_y_soucent_04:1:1", "a_m_y_stbla_01:0:2", "a_m_m_soucent_01:0:3", "a_m_m_og_boss_01:1:3",
                "a_m_y_soucent_04:1:1", "a_m_y_stbla_01:0:2", "a_m_y_genstreet_02:1:0" },
        };

        private static readonly GangPost[] Posts =
        {
            P(Sniper, "WEAPON_SNIPERRIFLE", 45, 0.75f, 45, 150, 220, 0),
            P(Guard, "WEAPON_MG", 200, 0.25f, 25, 100, 300, 75),
            P(Assault, "WEAPON_PUMPSHOTGUN", 100, 0.45f, 30, 90, 240, 50),
            P(Assault, "WEAPON_ASSAULTRIFLE", 290, 0.6f, 30, 100, 220, 25),
            P(Assault, "WEAPON_SMG", 335, 0.4f, 30, 90, 220, 25),
            P(Assault, "WEAPON_MICROSMG", 150, 0.6f, 25, 90, 220, 0),
            P(Flanker, "WEAPON_COMPACTRIFLE", 245, 0.7f, 30, 100, 220, 25),
            P(Guard, "WEAPON_PISTOL", 15, 0.3f, 30, 85, 220, 0),
            P(Guard, "WEAPON_COMBATPISTOL", 170, 0.4f, 30, 85, 220, 0),
            P(Brawler, "WEAPON_BAT", 60, 0.35f, 50, 80, 260, 25),
            // da qui: chi segue un giocatore (angolo e distanza valgono intorno a lui)
            P(Assault, "WEAPON_ASSAULTRIFLE", 230, 0f, 35, 90, 300, 100),
            P(Assault, "WEAPON_SMG", 310, 0f, 35, 90, 300, 100),
            P(Assault, "WEAPON_PUMPSHOTGUN", 270, 0f, 35, 90, 300, 100),
        };

        private static readonly GangPost[][] All = Looks.Select(looks => Posts.Select((post, i) => Dress(post, looks[i])).ToArray()).ToArray();

        /// <summary>0-9 difende la zona, 10-12 segue un giocatore.</summary>
        public static GangPost Post(int gang, int index) => All[gang][index];
        public static bool Has(int gang, int index) => gang >= 0 && gang < All.Length && index >= 0 && index < Posts.Length;

        private static GangPost P(string role, string weapon, int angle, float ring, int accuracy, int sight, int health, int armour)
            => new GangPost { Role = role, Weapon = weapon, Angle = angle, Ring = ring, Accuracy = accuracy, Sight = sight, Health = health, Armour = armour };

        private static GangPost Dress(GangPost o, string look)
        {
            string[] p = look.Split(':');
            var post = P(o.Role, o.Weapon, o.Angle, o.Ring, o.Accuracy, o.Sight, o.Health, o.Armour);
            post.Model = p[0];
            if (p.Length == 3) { post.Top = int.Parse(p[1]); post.Color = int.Parse(p[2]); }
            return post;
        }

        /// <summary>Le frasi, dette sopra la testa. Chiave = momento, come in GangMind.Say.</summary>
        public static string[] Lines(int gang, string say)
        {
            string us = L.T(Names[gang]);
            switch (say)
            {
                case "avverte": return new[] { L.T("Ehi! Questa è zona dei {0}!", us), L.T("Fermo là! Qui comandiamo noi!"), L.T("Hai sbagliato strada, amico!") };
                case "sente": return new[] { L.T("Avete sentito?"), L.T("Chi spara a casa nostra?"), L.T("Vado a vedere.") };
                case "attacca": return new[] { L.T("Fatelo fuori!"), L.T("{0} fino alla fine!", us), L.T("Adesso te la vedi con noi!") };
                case "aggira": return new[] { L.T("Lo prendo di lato!"), L.T("Tenetelo impegnato!"), L.T("Faccio il giro!") };
                case "ripiega": return new[] { L.T("Mi hanno preso, copritemi!"), L.T("Indietro, indietro!") };
                case "perso": return new[] { L.T("Dov'è finito?"), L.T("L'ho perso di vista.") };
                case "caduto": return new[] { L.T("Ne hanno preso uno!"), L.T("Questa la paghi!") };
                default: return new string[0];
            }
        }
    }

    internal struct GangPoint
    {
        public float X, Y, Z;
        public GangPoint(float x, float y, float z) { X = x; Y = y; Z = z; }
        public float To(GangPoint o) => (float)Math.Sqrt((X - o.X) * (X - o.X) + (Y - o.Y) * (Y - o.Y) + (Z - o.Z) * (Z - o.Z));
        public float Flat(GangPoint o) => (float)Math.Sqrt((X - o.X) * (X - o.X) + (Y - o.Y) * (Y - o.Y));
    }

    /// <summary>
    /// Il "cervello" di un NPC, portato dalla Gang War di ENCH 2: stato, bersaglio, morale. Solo regole. Lo usa il server; la vista
    /// arriva dai giocatori, spari e ferite li vede il server.
    /// </summary>
    internal sealed class GangMind
    {
        public const int ReactionMs = 400, LostMs = 25000, FlankMs = 7000, RetreatMs = 8000, RetreatAgainMs = 40000, SearchMs = 15000, RetreatAt = 15, SwapMs = 4000, HomeMs = 8000;

        public string State { get; private set; } = GangDo.Patrol;
        public int Target { get; private set; }
        public GangPoint Threat { get; private set; }
        public GangPoint Goal { get; private set; }
        public float Morale { get; private set; } = 100f;
        public string Say { get; private set; } = "";
        public int SayId { get; private set; }
        private long _since, _seen, _retreat = -RetreatAgainMs, _swap, _home;

        public bool Fighting => State == GangDo.Combat || State == GangDo.Flank || State == GangDo.Retreat;
        public bool Alerted => Fighting || State == GangDo.Warn;

        private void Enter(string state, long now, string say = "")
        {
            State = state;
            _since = now;
            if (say.Length > 0) Speak(say);
        }

        public void Speak(string say) { Say = say; SayId++; }

        public void See(int id, GangPoint at, long now)
        {
            // Troppo lontano da casa: per qualche secondo rientra e basta. Gia' impegnato con un altro: resta su quello.
            if (State == GangDo.Back && now < _home || Alerted && Target != 0 && id != Target) return;
            Target = id;
            Threat = at;
            _seen = now;
            if (!Alerted) Enter(GangDo.Warn, now, "avverte");
        }

        public void Hear(GangPoint at, long now)
        {
            if (Alerted || State == GangDo.Back && now < _home) return;
            Threat = Goal = at;
            Enter(GangDo.Investigate, now, State == GangDo.Investigate ? "" : "sente");
        }

        /// <summary>Un altro avversario e' molto piu' vicino: passa a lui, non piu' di una volta ogni 4 secondi.</summary>
        public void Turn(int id, GangPoint at, long now)
        {
            if (State != GangDo.Combat || id == Target || now - _swap < SwapMs) return;
            _swap = _seen = now;
            Target = id;
            Threat = at;
        }

        /// <summary>Attacco immediato: colpito, oppure avvisato da un compagno.</summary>
        public void Attack(int id, GangPoint at, GangPoint self, bool flank, long now)
        {
            if (id == 0) { Hear(at, now); return; }
            _seen = now;
            Threat = at;
            if (Fighting) { if (Target == 0) Target = id; return; }
            Target = id;
            Engage(self, flank, now);
        }

        private void Engage(GangPoint self, bool flank, long now)
        {
            float dx = Threat.X - self.X, dy = Threat.Y - self.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (!flank || len <= 12f) { Enter(GangDo.Combat, now, "attacca"); return; }
            float side = (SayId & 1) == 0 ? 1f : -1f;
            Goal = new GangPoint(Threat.X - dx / len * 6f - dy / len * 14f * side, Threat.Y - dy / len * 6f + dx / len * 14f * side, Threat.Z);
            Enter(GangDo.Flank, now, "aggira");
        }

        /// <summary>Ferito o compagno caduto. Sotto la soglia ripiega, ma non piu' di una volta ogni 40 secondi.</summary>
        public void LoseMorale(float amount, GangPoint self, GangPoint center, float leash, long now)
        {
            Morale = Math.Max(0f, Morale - amount);
            if (Morale > RetreatAt || State != GangDo.Combat && State != GangDo.Flank || now - _retreat < RetreatAgainMs) return;
            _retreat = now;
            float dx = self.X - Threat.X, dy = self.Y - Threat.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.1f) { dx = 1f; dy = 0f; len = 1f; }
            var goal = new GangPoint(self.X + dx / len * 25f, self.Y + dy / len * 25f, self.Z);
            Goal = goal.Flat(center) <= leash ? goal : center;
            Enter(GangDo.Retreat, now, "ripiega");
        }

        /// <summary>Un secondo di pensiero. here = il bersaglio c'e' ancora. true = ha appena aperto il fuoco (allarme).</summary>
        public bool Step(GangPoint self, GangPoint post, bool here, GangPoint center, float leash, bool flank, long now)
        {
            long time = now - _since;
            if ((State == GangDo.Combat || State == GangDo.Flank || State == GangDo.Investigate) && self.Flat(center) > leash)
            {
                Target = 0;
                Goal = post;
                _home = now + HomeMs;
                Enter(GangDo.Back, now);
                return false;
            }
            switch (State)
            {
                case GangDo.Patrol: Morale = Math.Min(100f, Morale + 2f); break;
                case GangDo.Investigate: if (time > SearchMs || time > 4000 && self.Flat(Goal) < 4f) Enter(GangDo.Patrol, now); break;
                case GangDo.Back: if (time > SearchMs || self.Flat(post) < 8f) Enter(GangDo.Patrol, now); break;
                case GangDo.Warn:
                    if (!here) { Calm(now); break; }
                    if (now - _seen > 3000) { Target = 0; Goal = Threat; Enter(GangDo.Investigate, now); break; }
                    if (time < ReactionMs) break;
                    Engage(self, flank, now);
                    return true;
                case GangDo.Combat:
                    if (!here) Calm(now);
                    else if (now - _seen > LostMs) { Target = 0; Goal = Threat; Enter(GangDo.Investigate, now, "perso"); }
                    break;
                case GangDo.Flank:
                    if (!here) Calm(now);
                    else if (time > FlankMs || self.Flat(Goal) < 4f) { _seen = now; Enter(GangDo.Combat, now); }
                    break;
                case GangDo.Retreat:
                    if (time < RetreatMs) break;
                    Morale = Math.Max(Morale, 60f);
                    if (!here) Calm(now); else { _seen = now; Enter(GangDo.Combat, now); }
                    break;
            }
            return false;
        }

        private void Calm(long now) { Target = 0; Enter(GangDo.Patrol, now); }
    }

    /// <summary>Ordine del server per un NPC, scritto come testo "a|b|c"; piu' ordini sono separati da ";".</summary>
    internal sealed class GangOrder
    {
        public int Net, Gang, Index, SayId;
        /// <summary>Id del giocatore; con il meno davanti e' l'id di rete di uno dei suoi uomini.</summary>
        public int Target;
        public bool Down;
        public string Do, Say;
        public GangPoint Post, Goal;

        public override string ToString() => string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7:0.0}|{8:0.0}|{9:0.0}|{10:0.0}|{11:0.0}|{12:0.0}|{13}",
            Net, Index, Do, Target, Say, SayId, Down ? 1 : 0, Post.X, Post.Y, Post.Z, Goal.X, Goal.Y, Goal.Z, Gang);

        public static List<GangOrder> Parse(string text)
        {
            var list = new List<GangOrder>();
            foreach (string row in (text ?? "").Split(';'))
            {
                string[] p = row.Split('|');
                if (p.Length != 14) continue;
                var n = new float[p.Length];
                bool ok = true;
                foreach (int i in new[] { 0, 1, 3, 5, 6, 7, 8, 9, 10, 11, 12, 13 }) ok &= float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i]);
                if (!ok || !GangBook.Has((int)n[13], (int)n[1])) continue;
                list.Add(new GangOrder { Net = (int)n[0], Gang = (int)n[13], Index = (int)n[1], Do = p[2], Target = (int)n[3], Say = p[4], SayId = (int)n[5], Down = n[6] > 0, Post = new GangPoint(n[7], n[8], n[9]), Goal = new GangPoint(n[10], n[11], n[12]) });
            }
            return list;
        }
    }
}
