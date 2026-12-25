using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Lavoro del personaggio e movimenti di soldi chiesti da altre risorse.
    /// Il cuore ricorda solo nome del lavoro, grado e compiti fatti: che cosa significano lo decide ench_jobs.
    /// </summary>
    public sealed partial class ServerMain
    {
        private void AddJobs()
        {
            OnServer.Local(EventHandlers, Ev.LJob, a => With(a, s => SetJob(s, a.Str(1), a.Int(2), a.Int(3))));
            OnServer.Local(EventHandlers, Ev.LWage, a => With(a, s =>
            {
                int amount = a.Int(1);
                if (amount <= 0) return;
                string why = a.Str(2);
                AddCash(s, amount, why);
                if (why == L.T("Stipendio")) AddAction(s.Cid, "stipendio", (s.Job == "" ? "" : s.Job + " ") + "$" + amount);
                PushNotice(s.Cid, "money", "+$" + amount + "  " + why);
            }));
        }

        /// <summary>
        /// Sposta denaro: cash e bank del personaggio (serve la sessione) oppure society:lavoro (conto del lavoro, anche senza sessione).
        /// amount negativo toglie: false se non bastano, senza toccare niente.
        /// </summary>
        private bool Money(Session s, string account, long amount, string why = null)
        {
            if (amount == 0 || Math.Abs(amount) > MaxMoney || !Accounts.Valid(account)) return false;
            if (Accounts.IsSociety(account))
            {
                string job = Accounts.JobOf(account);
                long cur = SocietyBalance(job), after = cur + amount;
                if (after < 0 || after > MaxMoney) return false;
                SaveSociety(job, after);
                RecordMoney(s == null ? "sistema" : s.Cid, account, amount, after, why);
                TriggerEvent("nexo:moneyChanged", s == null ? 0 : s.Id, account, amount, after, why ?? "");
                return true;
            }
            if (s == null) return false;
            long before = account == Accounts.Cash ? s.Cash : s.Bank, next = before + amount;
            if (next < 0 || next > MaxMoney) return false;
            if (account == Accounts.Cash) s.Cash = next; else s.Bank = next;
            s.Dirty = true;
            s.Reason = why;
            RecordMoney(s.Cid, account, amount, next, why);
            PublishBags(s);
            return true;
        }

        private bool SetJob(Session s, string job, int grade, int done)
        {
            job = job ?? "";
            if ((job != "" && !JobBook.ValidId(job)) || grade < 0 || grade > 50) return false;
            bool changed = s.Job != job || s.Grade != grade;
            s.Job = job;
            s.Grade = job == "" ? 0 : grade;
            s.JobDone = job == "" ? 0 : Math.Max(0, done);
            s.Dirty = true;
            PublishBags(s);
            if (changed && !HomeJob(s.Job)) Players[s.Id].State.Set(Ev.BagDuty, false, true);
            if (changed)
            {
                AddAction(s.Cid, "lavoro", L.T("{0} grado {1}", (s.Job == "" ? L.T("nessuno") : s.Job), s.Grade));
                TriggerEvent("nexo:jobChanged", s.Id, s.Job, s.Grade);
            }
            return true;
        }
    }
}
