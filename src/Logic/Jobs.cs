using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Posizione senza dipendere dai tipi di FiveM. Testo: "x,y,z" oppure "x,y,z,direzione".</summary>
    internal struct Place
    {
        public float X, Y, Z, H;

        public static bool TryParse(string text, out Place place)
        {
            place = new Place();
            var p = (text ?? "").Split(',');
            if (p.Length < 3 || p.Length > 4) return false;
            var v = new float[4];
            for (int i = 0; i < p.Length; i++)
                if (!float.TryParse(p[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v[i])) return false;
            place = new Place { X = v[0], Y = v[1], Z = v[2], H = v[3] };
            return true;
        }

        public float Distance(Place o)
        {
            float dx = o.X - X, dy = o.Y - Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public override string ToString() => string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3}", X, Y, Z, H);
    }

    internal sealed class Grade
    {
        public string Name;
        /// <summary>Paga fissa ogni 10 minuti di turno.</summary>
        public int Wage;
        /// <summary>Aumento in percentuale sui compiti svolti.</summary>
        public int Bonus;
        /// <summary>Compiti finiti per arrivarci da soli; -1 = solo per nomina.</summary>
        public int Needs;
    }

    internal enum JobKind { Consegne, Corse, Interventi, Libero }

    internal sealed class Job
    {
        public string Id, Label, Desc, Car, Scenario, Scene, TaskLabel;
        public JobKind Kind;
        /// <summary>true = chiunque al centro impiego, false = assume solo un capo o un admin.</summary>
        public bool Open, Revives;
        public Place Base, CarSpot;
        public int Blip, Color, Stops, ActionSeconds, PayStop, PayEnd, PayKm;
        /// <summary>Deposito in sede: posti (0 = non c'e'), kg, grado minimo.</summary>
        public int StashSlots, StashKg, StashGrade;
        /// <summary>Cassa del lavoro attiva (conto society:&lt;id&gt;), grado minimo per gestirla (default ultimo grado).</summary>
        public bool Cash = true;
        public int CashGrade;
        /// <summary>Stipendio automatico ogni WageSeconds per chi e' in turno (default 600 s = 10 minuti).</summary>
        public bool Salary = true;
        public int WageSeconds = 600;
        /// <summary>Poteri speciali (M4): "" nessuno, "police" arresti/multe/scarcerazione.</summary>
        public string Powers = "";
        /// <summary>Armi date all'inizio del turno ("WEAPON_PISTOL:48,WEAPON_NIGHTSTICK:1") e armatura di servizio.</summary>
        public string ServiceWeapons = "";
        public int ServiceArmor;
        public readonly List<Grade> Grades = new List<Grade>();
        public readonly List<Place> Points = new List<Place>();

        public int Boss => Grades.Count - 1;
        public Grade At(int grade) => Grades[Math.Max(0, Math.Min(Boss, grade))];

        /// <summary>Grado che spetta dopo "done" compiti: sale da solo, mai verso il basso, mai oltre un grado per nomina.</summary>
        public int Promote(int grade, int done)
        {
            while (grade < Boss && Grades[grade + 1].Needs >= 0 && done >= Grades[grade + 1].Needs) grade++;
            return grade;
        }

        public int Pay(int amount, int grade, float multiplier) => (int)Math.Round(amount * (100 + At(grade).Bonus) / 100f * multiplier);
    }

    /// <summary>Elenco dei lavori letto da config/lavori.cfg. Nessuna chiamata a FiveM: si prova e si porta altrove cosi' com'e'.</summary>
    internal sealed class JobBook
    {
        public readonly Dictionary<string, Job> Jobs = new Dictionary<string, Job>();
        public readonly List<string> Errors = new List<string>();
        public readonly List<Place> Centers = new List<Place>();
        public readonly Dictionary<string, float> Multiplier = new Dictionary<string, float>();
        /// <summary>Secondi tra due stipendi automatici (da [generale] stipendi_ogni, 60..3600).</summary>
        public int WageSeconds = 600;

        public float MultiplierOf(string mode) => Multiplier.TryGetValue(mode ?? "", out float m) ? m : 1f;
        public Job Get(string id) => id != null && Jobs.TryGetValue(id, out var j) ? j : null;

        public static bool ValidId(string id) => !string.IsNullOrEmpty(id) && id.Length <= 24 && id.All(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_');

        public static JobBook Parse(string text)
        {
            var book = new JobBook();
            var ini = Ini.Parse(text);
            book.Errors.AddRange(ini.Errors);
            var lists = new Dictionary<string, List<Place>>();

            foreach (var s in ini.Sections)
            {
                if (s.Name == "generale")
                {
                    book.Centers.AddRange(book.Places(s, "centro_impiego"));
                    foreach (string m in new[] { "rpfull", "rpsemi" }) book.Multiplier[m] = Math.Max(0f, s.Num("paghe_" + m, 1f));
                    book.WageSeconds = Wage(s.Int("stipendi_ogni", 600));
                }
                else if (s.Name.StartsWith("punti:", StringComparison.Ordinal)) lists[s.Name.Substring(6).Trim()] = book.Places(s, "punto");
            }
            foreach (var s in ini.Sections)
            {
                if (s.Name == "generale" || s.Name.StartsWith("punti:", StringComparison.Ordinal)) continue;
                string error = book.Add(s, lists, book.WageSeconds);
                if (error != null) book.Errors.Add("[" + s.Name + "] " + error);
            }
            if (book.Centers.Count == 0) book.Errors.Add(L.T("[generale] manca centro_impiego: nessuno puo' farsi assumere"));
            return book;
        }

        private List<Place> Places(Ini.Section s, string key)
        {
            var list = new List<Place>();
            foreach (string t in s.All(key))
                if (Place.TryParse(t, out var p)) list.Add(p);
                else Errors.Add(L.T("[{0}] posizione non valida: {1}", s.Name, t));
            return list;
        }

        /// <summary>null se va bene, altrimenti il motivo: un lavoro sbagliato si salta, gli altri funzionano.</summary>
        private string Add(Ini.Section s, Dictionary<string, List<Place>> lists, int defaultWage)
        {
            if (!ValidId(s.Name)) return L.T("nome interno non valido: solo lettere minuscole, numeri e _");
            if (Jobs.ContainsKey(s.Name)) return L.T("lavoro scritto due volte");
            if (!Enum.TryParse(L.Word(s.Str("tipo", "libero")), true, out JobKind kind) || !Enum.IsDefined(typeof(JobKind), kind)) return L.T("tipo sconosciuto: {0}", s.Str("tipo"));
            var j = new Job
            {
                Id = s.Name, Kind = kind, Label = L.T(s.Str("nome", s.Name)), Desc = L.T(s.Str("descrizione")), Open = L.Word(s.Str("assunzione", "libera")) != "invito",
                Car = s.Str("auto"), Scenario = s.Str("gesto"), Scene = L.Word(s.Str("scena")), TaskLabel = L.T(s.Str("compito", "Compito")), Revives = s.Yes("rianima"),
                Blip = s.Int("icona", 408), Color = s.Int("colore", 0), Stops = Math.Max(1, Math.Min(20, s.Int("tappe", 5))), ActionSeconds = Math.Max(0, Math.Min(60, s.Int("durata", 4))),
                PayStop = Math.Max(0, s.Int("paga_compito", 0)), PayEnd = Math.Max(0, s.Int("paga_fine_giro", 0)), PayKm = Math.Max(0, s.Int("paga_km", 0)),
            };
            if (!Place.TryParse(s.Str("sede"), out j.Base)) return L.T("sede mancante o non valida");
            if (!Place.TryParse(s.Str("posto_auto", s.Str("sede")), out j.CarSpot)) return L.T("posto_auto non valido");
            foreach (string g in s.All("grado"))
            {
                var p = g.Split('|').Select(x => x.Trim()).ToArray();
                if (p.Length == 4) p[3] = L.Word(p[3]);
                int needs = 0;
                if (p.Length != 4 || p[0].Length == 0 || !int.TryParse(p[1], out int wage) || !int.TryParse(p[2], out int bonus) || (p[3] != "nomina" && !int.TryParse(p[3], out needs)) || wage < 0 || bonus < 0 || needs < 0)
                    return L.T("grado non valido: {0} (serve: nome | paga ogni 10 minuti | aumento % | compiti necessari oppure nomina)", g);
                j.Grades.Add(new Grade { Name = L.T(p[0]), Wage = wage, Bonus = bonus, Needs = p[3] == "nomina" ? -1 : needs });
            }
            if (j.Grades.Count == 0) return L.T("serve almeno un grado");
            j.Cash = On(s, "cassa", true);
            j.Salary = On(s, "stipendio", true);
            j.WageSeconds = Wage(s.Int("stipendi_ogni", defaultWage));
            string powers = s.Str("poteri", "").Trim().ToLowerInvariant();
            if (powers == "polizia" || powers == "police") j.Powers = "police";
            else if (powers.Length > 0 && powers != "no" && powers != "nessuno" && powers != "none") return L.T("poteri sconosciuti: {0} (ammessi: polizia oppure no)", s.Str("poteri"));
            string weapons = s.Str("armi_servizio", "").Trim();
            if (!JusticeRules.ValidWeapons(weapons)) return L.T("armi_servizio non valido: {0} (serve NOME_ARMA:colpi, separati da virgola)", weapons);
            j.ServiceWeapons = JusticeRules.CleanWeapons(weapons);
            j.ServiceArmor = Math.Max(0, Math.Min(100, s.Int("armatura_servizio", 0)));
            string cashGrade = s.Str("grado_cassa", "").Trim();
            if (cashGrade.Length == 0) j.CashGrade = j.Boss;
            else if (int.TryParse(cashGrade, out int cg) && cg >= 0 && cg <= j.Boss) j.CashGrade = cg;
            else
            {
                int byName = j.Grades.FindIndex(g => string.Equals(g.Name, L.T(cashGrade), StringComparison.OrdinalIgnoreCase));
                if (byName < 0) return L.T("grado_cassa non valido: {0} (numero da 0 a {1} oppure nome di un grado)", cashGrade, j.Boss);
                j.CashGrade = byName;
            }
            string stash = s.Str("deposito", "50 | 200 | 0");
            if (stash != "no")
            {
                var p = stash.Split('|');
                if (p.Length != 3 || !int.TryParse(p[0], out j.StashSlots) || !int.TryParse(p[1], out j.StashKg) || !int.TryParse(p[2], out j.StashGrade) || j.StashSlots < 1 || j.StashSlots > Stash.MaxSlots || j.StashKg < 1 || j.StashKg > 100000 || j.StashGrade < 0)
                    return L.T("deposito non valido: {0} (serve: posti | kg | grado minimo, da 0, oppure no)", stash);
            }
            string from = s.Str("punti");
            if (from.Length > 0)
            {
                if (!lists.TryGetValue(from.ToLowerInvariant(), out var l)) return L.T("elenco di punti sconosciuto: {0}", from);
                j.Points.AddRange(l);
            }
            j.Points.AddRange(Places(s, "punto"));
            if (kind != JobKind.Libero && j.Points.Count < 2) return L.T("servono almeno 2 punti");
            Jobs[j.Id] = j;
            return null;
        }

        private static int Wage(int seconds) => Math.Max(60, Math.Min(3600, seconds));

        /// <summary>si/1/true = attivo; no/0/false = spento; altro o assente = valore di riserva.</summary>
        private static bool On(Ini.Section s, string key, bool fallback)
        {
            string v = s.Str(key, fallback ? "si" : "no").Trim().ToLowerInvariant();
            if (v == "si" || v == "sì" || v == "yes" || v == "1" || v == "true") return true;
            if (v == "no" || v == "0" || v == "false") return false;
            return fallback;
        }
    }

    internal enum StepKind { Stop, BackToBase, Pickup, Dropoff, Call }

    /// <summary>Una cosa da fare: dove, cosa, quanto vale.</summary>
    internal sealed class Step
    {
        public StepKind Kind;
        public Place At;
        public int Pay, Number, Of;
        /// <summary>Conta come compito finito per la promozione.</summary>
        public bool Counts;
    }

    /// <summary>Turno di lavoro: decide il prossimo passo. Tempo, posizione e soldi li gestisce chi la usa.</summary>
    internal sealed class Shift
    {
        private readonly Job _job;
        private readonly Random _rng;
        private List<Place> _round;
        private int _index;
        private Place _last;

        public Step Now { get; private set; }

        public Shift(Job job, Random rng) { _job = job; _rng = rng; }

        /// <summary>null = questo lavoro non ha compiti automatici.</summary>
        public Step Next(Place me)
        {
            switch (_job.Kind)
            {
                case JobKind.Consegne: return Now = Round();
                case JobKind.Corse: return Now = Ride(me);
                case JobKind.Interventi: return Now = new Step { Kind = StepKind.Call, At = Far(me, 150f), Pay = _job.PayStop, Counts = true };
                default: return Now = null;
            }
        }

        private Step Round()
        {
            if (_round != null && _index == _round.Count)
            {
                _round = null;
                return new Step { Kind = StepKind.BackToBase, At = _job.Base, Pay = _job.PayEnd };
            }
            if (_round == null)
            {
                _round = _job.Points.OrderBy(p => _rng.Next()).Take(_job.Stops).ToList();
                _index = 0;
            }
            return new Step { Kind = StepKind.Stop, At = _round[_index++], Pay = _job.PayStop, Number = _index, Of = _round.Count, Counts = true };
        }

        private Step Ride(Place me)
        {
            if (Now == null || Now.Kind == StepKind.Dropoff) return new Step { Kind = StepKind.Pickup, At = _last = Far(me, 100f) };
            var to = Far(_last, 600f);
            return new Step { Kind = StepKind.Dropoff, At = to, Pay = _job.PayStop + (int)(_last.Distance(to) / 1000f * _job.PayKm), Counts = true };
        }

        /// <summary>Un punto a caso ad almeno "min" metri; se non ce n'e', il piu' lontano.</summary>
        private Place Far(Place from, float min)
        {
            var ok = _job.Points.Where(p => p.Distance(from) >= min).ToList();
            return ok.Count > 0 ? ok[_rng.Next(ok.Count)] : _job.Points.OrderByDescending(p => p.Distance(from)).First();
        }
    }
}
