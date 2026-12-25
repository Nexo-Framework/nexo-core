using System;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Helper unici lato server per i permessi (M1.3): lavoro, grado, capo, turno e ACE.
    /// I dati del personaggio stanno nelle State Bag scritte da ench_core/ench_jobs; i ruoli dei lavori
    /// (aperto/invito, ultimo grado, nomi) in GlobalState ench_jobroles pubblicato da ench_jobs (lavori.cfg).
    /// </summary>
    internal static class Perms
    {
        public const string AdminAce = "ench.admin";

        public static string JobOf(int id)
        {
            string job = GetStateBagValue("player:" + id, Ev.BagJob) as object as string;
            return job ?? "";
        }

        public static int GradeOf(int id) => (int)Conv.Long(GetStateBagValue("player:" + id, Ev.BagGrade) as object);

        public static bool OnDuty(int id)
        {
            object v = GetStateBagValue("player:" + id, Ev.BagDuty) as object;
            return v is bool b && b;
        }

        public static JobRoles Roles()
        {
            string text = GetStateBagValue("global", Ev.GlobalJobRoles) as object as string;
            return JobRoles.Parse(text ?? "");
        }

        public static bool HasJob(int id, string job) => JobRoles.HasJob(JobOf(id), job);

        /// <summary>Il lavoro del giocatore ha i poteri di polizia (flag `poteri = polizia` in lavori.cfg).</summary>
        public static bool HasPolice(int id) => Roles().IsPolice(JobOf(id));

        public static bool HasGrade(int id, string job, int minGrade) => JobRoles.HasJob(JobOf(id), job) && JobRoles.HasGrade(GradeOf(id), minGrade);

        /// <summary>Capo del proprio lavoro (solo lavori "su invito", ultimo grado). False se il lavoro non è tra i ruoli pubblicati.</summary>
        public static bool IsBoss(int id)
        {
            string job = JobOf(id);
            return job.Length > 0 && Roles().IsBoss(job, GradeOf(id));
        }

        public static bool IsBossOf(int id, string job) => JobRoles.HasJob(JobOf(id), job) && Roles().IsBoss(job, GradeOf(id));

        public static bool HasAce(int id, string ace) => id > 0 && IsPlayerAceAllowed(id.ToString(), string.IsNullOrEmpty(ace) ? AdminAce : ace);

        /// <summary>
        /// ExecuteCommand gira con i permessi della risorsa, non dell'admin: senza "add_ace resource.nome command.x allow" FiveM rifiuta
        /// in console e lo script non lo sa. Qui l'errore da mostrare, null se i permessi ci sono.
        /// </summary>
        public static string MissingCommand(params string[] commands)
        {
            string resource = GetCurrentResourceName();
            foreach (string c in commands)
                if (!IsPrincipalAceAllowed("resource." + resource, "command." + c)) return L.T("Manca un permesso in server.cfg: add_ace resource.{0} command.{1} allow", resource, c);
            return null;
        }

        /// <summary>Proprietario del server (ACE ench.admin in secrets.cfg): ha sempre tutti i permessi.</summary>
        public static bool IsOwner(int id) => HasAce(id, AdminAce);
        public static bool IsOwner(Player p) => !(p is null) && int.TryParse(p.Handle, out int id) && IsOwner(id);

        /// <summary>Permessi dello staff scritti in State Bag da ench_core ("*" o elenco separato da virgola, "" = nessuno).</summary>
        public static string BagPermsOf(int id) => id > 0 ? GetStateBagValue("player:" + id, Ev.BagPerms) as object as string ?? "" : "";

        /// <summary>True se il giocatore è proprietario o ha almeno un permesso dello staff (può aprire F10).</summary>
        public static bool IsStaff(int id) => id > 0 && (IsOwner(id) || AdminPerms.Any(BagPermsOf(id)));

        public static bool IsStaff(Player p) => !(p is null) && int.TryParse(p.Handle, out int id) && IsStaff(id);

        /// <summary>True se il giocatore è proprietario o ha quel permesso dello staff.</summary>
        public static bool Has(int id, string perm) => id > 0 && AdminPerms.Valid(perm) && (IsOwner(id) || AdminPerms.Has(BagPermsOf(id), perm));

        /// <summary>True se il giocatore è proprietario o ha almeno uno dei permessi indicati (elenco vuoto = qualsiasi staff).</summary>
        public static bool HasAny(int id, string[] perms)
        {
            if (id <= 0) return false;
            if (IsOwner(id)) return true;
            string packed = BagPermsOf(id);
            if (perms == null || perms.Length == 0) return AdminPerms.Any(packed);
            return AdminPerms.HasAny(packed, perms);
        }

        /// <summary>Admin = staff (proprietario o membro con permessi).</summary>
        public static bool IsAdmin(int id) => IsStaff(id);

        public static bool IsAdmin(Player p) => !(p is null) && int.TryParse(p.Handle, out int id) && IsAdmin(id);
    }
}
