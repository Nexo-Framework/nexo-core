using System;
using System.Collections.Generic;
using System.Linq;

namespace Nexo
{
    /// <summary>Chi è un lavoro per i permessi: aperto a tutti o su invito, gradi e regole di cassa/stipendio (M3).</summary>
    internal sealed class JobRole
    {
        public string Id, Label;
        public bool Open;
        public int Boss;
        public string[] Grades = new string[0];
        /// <summary>Cassa del lavoro attiva e grado minimo per gestirla (prelievi e fatture).</summary>
        public bool Cash = true;
        public int CashGrade = -1;
        /// <summary>Stipendio automatico ogni WageSeconds per chi è in turno.</summary>
        public bool Salary = true;
        public int WageSeconds = 600;
        /// <summary>Poteri di polizia (arresto, multa, scarcerazione anticipata), dal flag `poteri = polizia` (M4).</summary>
        public bool Police;
    }

    /// <summary>
    /// Regole pure dei permessi (M1.3) e formato GlobalState dei ruoli pubblicato da ench_jobs:
    /// "lavoro|1/0 aperto|ultimo grado|grado1~grado2~...|1/0 cassa|grado cassa|1/0 stipendio|secondi stipendio|nome;...".
    /// I campi oltre il quarto sono facoltativi (i ruoli vecchi valgono cassa sì, grado cassa = ultimo grado, stipendio sì, 600 s).
    /// </summary>
    internal sealed class JobRoles
    {
        public readonly Dictionary<string, JobRole> All = new Dictionary<string, JobRole>();

        public JobRole Get(string job) => job != null && All.TryGetValue(job, out var r) ? r : null;

        public static string Pack(IEnumerable<JobRole> roles)
            => string.Join(";", roles.Select(r =>
            {
                int cg = r.CashGrade >= 0 ? r.CashGrade : r.Boss;
                int sec = Math.Max(60, Math.Min(3600, r.WageSeconds));
                return string.Join("|", new[]
                {
                    r.Id, r.Open ? "1" : "0", r.Boss.ToString(System.Globalization.CultureInfo.InvariantCulture), string.Join("~", r.Grades ?? new string[0]),
                    r.Cash ? "1" : "0", cg.ToString(System.Globalization.CultureInfo.InvariantCulture), r.Salary ? "1" : "0", sec.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Items.Esc(r.Label ?? ""), r.Police ? "1" : "0",
                });
            }));

        public static JobRoles Parse(string text)
        {
            var roles = new JobRoles();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (string row in (text ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = row.Split('|');
                if (p.Length < 4 || !JobBook.ValidId(p[0]) || !int.TryParse(p[2], System.Globalization.NumberStyles.Integer, inv, out int boss) || boss < 0)
                    continue;
                var r = new JobRole
                {
                    Id = p[0], Open = p[1] == "1", Boss = boss,
                    Grades = p[3].Length == 0 ? new string[0] : p[3].Split('~'),
                };
                r.Cash = p.Length <= 4 || p[4] != "0";
                r.CashGrade = p.Length > 5 && int.TryParse(p[5], System.Globalization.NumberStyles.Integer, inv, out int cg) && cg >= 0 && cg <= boss ? cg : boss;
                r.Salary = p.Length <= 6 || p[6] != "0";
                r.WageSeconds = p.Length > 7 && int.TryParse(p[7], System.Globalization.NumberStyles.Integer, inv, out int sec) ? Math.Max(60, Math.Min(3600, sec)) : 600;
                r.Label = p.Length > 8 ? Items.Unesc(p[8]) : "";
                r.Police = p.Length > 9 && p[9] == "1";
                roles.All[p[0]] = r;
            }
            return roles;
        }

        /// <summary>Il grado può vedere il saldo e prelevare dalla cassa (grado >= grado cassa, se la cassa è attiva).</summary>
        public bool CanManageCash(string job, int grade)
        {
            var r = Get(job);
            return r != null && r.Cash && r.CashGrade >= 0 && grade >= r.CashGrade && grade <= r.Boss;
        }

        /// <summary>Il lavoro ha i poteri di polizia (flag `poteri = polizia` in lavori.cfg).</summary>
        public bool IsPolice(string job)
        {
            var r = Get(job);
            return r != null && r.Police;
        }

        public static bool HasJob(string current, string job) => !string.IsNullOrEmpty(job) && current == job;

        public static bool HasGrade(int grade, int minGrade) => minGrade >= 0 && grade >= minGrade;

        /// <summary>Capo: lavoro "su invito" (non aperto) e ultimo grado. Nei lavori aperti il capo non esiste.</summary>
        public static bool IsBoss(bool open, int grade, int boss) => !open && boss >= 0 && grade == boss;

        public bool IsBoss(string job, int grade)
        {
            var r = Get(job);
            return r != null && IsBoss(r.Open, grade, r.Boss);
        }
    }
}
