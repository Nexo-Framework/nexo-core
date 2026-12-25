using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Società, cassa del lavoro e fatture (M3). Le regole pure stanno in Logic/Jobs.cs (configurazione),
    /// Logic/Roles.cs (ruoli) e Logic/Invoices.cs; qui soldi, permessi, KVP, avvisi e registro azioni.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string InvoicePrefix = "invoice:", InvoiceIndexPrefix = "invoices:";

        private readonly Dictionary<int, Invoice> _invoices = new Dictionary<int, Invoice>();
        private int _invoiceSeq;

        private int InvoiceDays { get { return Math.Max(1, Math.Min(365, GetConvarInt("ench_invoice_days", 7))); } }

        private void AddEconomyRpc()
        {
            _rpc["society:info"] = (s, text, n) => SocietyInfo(s);
            _rpc["society:deposit"] = (s, text, n) => { SocietyDeposit(s, n); return SocietyInfo(s); };
            _rpc["society:withdraw"] = (s, text, n) => { SocietyWithdraw(s, n); return SocietyInfo(s); };
            _rpc["invoice:list"] = (s, text, n) => InvoiceList(s);
            _rpc["invoice:pay"] = (s, text, n) => { PayInvoiceCore(s, (int)Math.Min(int.MaxValue, n)); return InvoiceList(s); };
            _rpc["invoice:create"] = (s, text, n) => InvoiceCreateFromRpc(s, text, n);
        }

        private void AddEconomyApi()
        {
            Export("CreateInvoice", new Func<object, object, object, object, object, int>((debtor, issuerJob, amount, reason, dueDays) =>
            {
                string cid = (debtor as string ?? "").Trim();
                if (!InvoiceRules.ValidDebtor(cid) || ByCid(cid) == null) return 0;
                string job = (issuerJob as string ?? "").Trim();
                if (job.Length > 0 && !JobBook.ValidId(job)) return 0;
                int days = (int)Conv.Long(dueDays);
                if (days <= 0) days = InvoiceDays;
                return AddInvoice(cid, job, "", Conv.Long(amount), reason as string, days);
            }));
            Export("GetInvoice", new Func<object, object>(id => _invoices.TryGetValue((int)Math.Max(0, Math.Min(int.MaxValue, Conv.Long(id))), out var inv) ? InvoiceInfo(inv, LedgerBook.UnixNow()) : null));
            Export("GetInvoices", new Func<object, object>(cid => string.IsNullOrEmpty(cid as string) ? new List<object>() :
                _invoices.Values.Where(i => i.Debtor == (cid as string)).OrderByDescending(i => i.Id).Select(i => (object)InvoiceInfo(i, LedgerBook.UnixNow())).ToList()));
            Export("PayInvoice", new Func<object, object, bool>((cid, id) =>
            {
                var online = _sessions.Values.FirstOrDefault(o => o.Slot >= 0 && o.Cid == (cid as string));
                if (online == null) return false;
                try { PayInvoiceCore(online, (int)Math.Max(0, Math.Min(int.MaxValue, Conv.Long(id)))); return true; }
                catch (UserError) { return false; }
            }));
            Export("GetSocietyMoney", new Func<object, object>(job =>
            {
                string j = job as string ?? "";
                return JobBook.ValidId(j) ? SocietyBalance(j) : 0L;
            }));
        }

        private void LoadEconomy()
        {
            _invoices.Clear();
            _invoiceSeq = 0;
            int h = StartFindKvp(InvoicePrefix);
            if (h != -1)
            {
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(h)))
                {
                    var inv = Invoice.Parse(GetResourceKvpString(k));
                    if (inv == null || InvoicePrefix + inv.Id != k) { Log(L.T("fattura non valida in {0}, ignorata", k)); continue; }
                    _invoices[inv.Id] = inv;
                    if (inv.Id > _invoiceSeq) _invoiceSeq = inv.Id;
                }
                EndFindKvp(h);
            }
            foreach (string cid in _invoices.Values.Select(i => i.Debtor).Distinct().ToArray()) SaveInvoiceIndex(cid);
        }

        private void SaveInvoice(Invoice inv) => SetResourceKvp(InvoicePrefix + inv.Id, inv.Pack());

        private void SaveInvoiceIndex(string cid)
        {
            string key = InvoiceIndexPrefix + cid;
            var ids = _invoices.Values.Where(i => i.Debtor == cid).Select(i => i.Id).ToArray();
            if (ids.Length == 0) DeleteResourceKvp(key);
            else SetResourceKvp(key, InvoiceRules.IndexPack(ids));
        }

        // ------------------------------------------------------------------ fatture
        private int AddInvoice(string debtorCid, string issuerJob, string issuerCid, long amount, string reason, int dueDays)
        {
            if (amount < 1 || amount > MaxMoney || !InvoiceRules.ValidDebtor(debtorCid)) return 0;
            if (issuerJob.Length > 0 && !JobBook.ValidId(issuerJob)) return 0;
            if (!InvoiceRules.CleanReason(reason, out string why)) return 0;
            long now = LedgerBook.UnixNow();
            var inv = new Invoice
            {
                Id = ++_invoiceSeq, Debtor = debtorCid, IssuerJob = issuerJob, Issuer = (issuerCid ?? "").Trim(),
                Amount = amount, Reason = why, Created = now, Due = InvoiceRules.DueAt(now, dueDays), State = Invoice.Open,
            };
            _invoices[inv.Id] = inv;
            SaveInvoice(inv);
            SaveInvoiceIndex(inv.Debtor);
            AddAction(string.IsNullOrEmpty(issuerCid) ? "sistema" : issuerCid, "fattura:emessa", L.T("#{0} a {1} ${2} {3}", inv.Id, inv.Debtor, amount, why));
            var online = OnlineByCid(inv.Debtor);
            if (online != null) PushNotice(online.Cid, "warn", L.T("Nuova fattura #{0}: ${1} — {2}", inv.Id, amount, why));
            TriggerEvent("nexo:invoiceCreated", online != null ? online.Id : 0, inv.Id, inv.Debtor, inv.IssuerJob, amount, why, inv.Due);
            return inv.Id;
        }

        private Session OnlineByCid(string cid) => _sessions.Values.FirstOrDefault(o => o.Slot >= 0 && o.Cid == cid);

        private string JobLabel(string job)
        {
            if (string.IsNullOrEmpty(job)) return L.T("Sistema");
            var role = Perms.Roles().Get(job);
            return role != null && !string.IsNullOrEmpty(role.Label) ? role.Label : job;
        }

        private string InvoiceJson(Invoice inv, long now)
            => Json.Obj("id", inv.Id, "debtor", inv.Debtor, "issuerJob", inv.IssuerJob, "issuerLabel", JobLabel(inv.IssuerJob), "issuer", inv.Issuer,
                "amount", inv.Amount, "reason", inv.Reason, "created", inv.Created, "due", inv.Due, "state", InvoiceRules.Status(inv, now),
                "paidAt", inv.PaidAt, "paidBy", inv.PaidBy);

        private IDictionary<string, object> InvoiceInfo(Invoice inv, long now) => new Dictionary<string, object>
        {
            { "id", inv.Id }, { "debtor", inv.Debtor }, { "issuerJob", inv.IssuerJob }, { "issuerLabel", JobLabel(inv.IssuerJob) }, { "issuer", inv.Issuer },
            { "amount", inv.Amount }, { "reason", inv.Reason }, { "created", inv.Created }, { "due", inv.Due }, { "state", InvoiceRules.Status(inv, now) },
            { "paidAt", inv.PaidAt }, { "paidBy", inv.PaidBy },
        };

        private string InvoiceList(Session s)
        {
            long now = LedgerBook.UnixNow();
            var list = _invoices.Values.Where(i => i.Debtor == s.Cid)
                .OrderBy(i => InvoiceRules.Status(i, now) == Invoice.Paid ? 1 : 0).ThenByDescending(i => i.Id)
                .Select(i => InvoiceJson(i, now)).ToList();
            long openTotal = _invoices.Values.Where(i => i.Debtor == s.Cid && i.State != Invoice.Paid).Sum(i => i.Amount);
            return Json.Obj("money", s.Cash + s.Bank, "cash", s.Cash, "bank", s.Bank, "openTotal", openTotal, "invoices", Json.Arr(list));
        }

        private void PayInvoiceCore(Session s, int id)
        {
            if (!_invoices.TryGetValue(id, out var inv) || inv.Debtor != s.Cid) throw new UserError(L.T("Fattura non trovata"));
            if (!InvoiceRules.Payable(inv)) throw new UserError(L.T("Fattura già pagata"));
            long fee = inv.Amount;
            if (fee > s.Cash + s.Bank) throw new UserError(L.T("Non hai abbastanza soldi: servono ${0}", fee));
            if (!string.IsNullOrEmpty(inv.IssuerJob) && SocietyBalance(inv.IssuerJob) + fee > MaxMoney) throw new UserError(L.T("Il conto di chi ha emesso la fattura è pieno"));
            Charge(s, fee, L.T("Pagamento fattura"), "#" + id + " " + inv.Reason);
            if (!string.IsNullOrEmpty(inv.IssuerJob)) Money(s, Accounts.Society(inv.IssuerJob), fee, L.T("Pagamento fattura"));
            inv.State = Invoice.Paid;
            inv.PaidAt = LedgerBook.UnixNow();
            inv.PaidBy = s.Cid;
            SaveInvoice(inv);
            AddAction(s.Cid, "fattura:pagata", L.T("#{0} ${1} a {2}", id, fee, inv.IssuerJob == "" ? "sistema" : inv.IssuerJob));
            var issuerOnline = string.IsNullOrEmpty(inv.Issuer) ? null : OnlineByCid(inv.Issuer);
            if (issuerOnline != null) Ui.Notify(Players[issuerOnline.Id], "money", L.T("Fattura #{0} pagata: +${1}", id, fee));
            Ui.Notify(Players[s.Id], "money", L.T("Fattura #{0} pagata: -${1}", id, fee));
            TriggerEvent("nexo:invoicePaid", s.Id, id, inv.Debtor, inv.IssuerJob, fee);
        }

        private bool CanSociety(Session s, out string why)
        {
            why = null;
            if (!Ev.IsRp(s.Mode)) why = L.T("Le società ci sono solo nel Full RP e nel Semi RP");
            else if (!s.Alive) why = L.T("Non puoi farlo adesso");
            return why == null;
        }

        private string InvoiceCreateFromRpc(Session s, string text, long days)
        {
            if (!CanSociety(s, out string why)) throw new UserError(why);
            var role = Perms.Roles().Get(s.Job);
            if (role == null || !role.Cash || s.Grade < role.CashGrade) throw new UserError(L.T("Solo chi gestisce la cassa può emettere fatture"));
            var p = (text ?? "").Split(new[] { '|' }, 3);
            if (p.Length < 3 || !int.TryParse(p[0], out int targetId) || !long.TryParse(p[1], out long amount)) throw new UserError(L.T("Dati della fattura non validi"));
            if (targetId == s.Id || !_sessions.TryGetValue(targetId, out var target) || target.Slot < 0) throw new UserError(L.T("Giocatore non trovato"));
            if (!target.Alive || target.Mode != s.Mode) throw new UserError(L.T("Il giocatore non è qui"));
            if (PlayerPlace(target.Id).Distance(PlayerPlace(s.Id)) > 10f) throw new UserError(L.T("Il giocatore deve essere vicino a te"));
            int dueDays = (int)Math.Max(0, Math.Min(365, days));
            if (dueDays == 0) dueDays = InvoiceDays;
            int id = AddInvoice(target.Cid, s.Job, s.Cid, amount, p[2], dueDays);
            if (id <= 0) throw new UserError(L.T("Fattura non valida: controlla importo e motivo"));
            Ui.Notify(Players[s.Id], "ok", L.T("Fattura #{0} emessa: ${1} a {2}", id, amount, target.CharName));
            return Json.Obj("id", id, "due", _invoices[id].Due);
        }

        // ------------------------------------------------------------------ cassa società
        private string SocietyInfo(Session s)
        {
            bool open = CanSociety(s, out string why);
            var roles = Perms.Roles();
            string job = s.Job ?? "";
            var role = roles.Get(job);
            bool cassa = role != null && role.Cash && job.Length > 0;
            bool canManage = cassa && role.CashGrade >= 0 && s.Grade >= role.CashGrade && s.Grade <= role.Boss;
            bool duty = Perms.OnDuty(s.Id);
            bool canDeposit = open && cassa && duty;
            long balance = cassa ? SocietyBalance(job) : 0;
            string gradeName = role != null && s.Grade >= 0 && s.Grade < role.Grades.Length ? role.Grades[s.Grade] : "";
            string cashGradeName = cassa && role.CashGrade >= 0 && role.CashGrade < role.Grades.Length ? role.Grades[role.CashGrade] : "";
            var members = new List<string>();
            if (canManage)
            {
                var me = PlayerPlace(s.Id);
                foreach (var o in _sessions.Values.Where(o => o.Slot >= 0 && o.Job == job && o.Id != s.Id).OrderBy(o => o.Grade).ThenBy(o => o.CharName))
                    members.Add(Json.Obj("id", o.Id, "name", o.CharName, "grade", o.Grade,
                        "gradeName", o.Grade >= 0 && o.Grade < role.Grades.Length ? role.Grades[o.Grade] : "", "duty", Perms.OnDuty(o.Id),
                        "near", PlayerPlace(o.Id).Distance(me) <= 10f));
            }
            string jobLabel = role != null && !string.IsNullOrEmpty(role.Label) ? role.Label : job;
            return Json.Obj("open", open, "why", why, "job", job, "jobLabel", jobLabel, "cassa", cassa,
                "grade", s.Grade, "gradeName", gradeName, "cashGrade", cassa ? role.CashGrade : 0, "cashGradeName", cashGradeName,
                "canManage", canManage, "duty", duty, "canDeposit", canDeposit,
                "balance", canManage ? (object)balance : null, "money", s.Cash + s.Bank,
                "ledger", new Json.Raw(canManage ? _ledger.ToJson(12, Accounts.Society(job)) : "[]"),
                "members", Json.Arr(members));
        }

        private void SocietyDeposit(Session s, long amount)
        {
            if (!CanSociety(s, out string why)) throw new UserError(why);
            var role = Perms.Roles().Get(s.Job);
            if (role == null || !role.Cash) throw new UserError(L.T("Questo lavoro non ha una cassa"));
            if (!Perms.OnDuty(s.Id)) throw new UserError(L.T("Devi essere in turno per versare nella cassa"));
            if (amount <= 0 || amount > MaxMoney) throw new UserError(L.T("Importo non valido"));
            if (amount > s.Cash + s.Bank) throw new UserError(L.T("Non hai abbastanza soldi"));
            if (SocietyBalance(s.Job) + amount > MaxMoney) throw new UserError(L.T("La cassa del lavoro è piena"));
            Charge(s, amount, L.T("Versamento cassa"), s.Job);
            Money(s, Accounts.Society(s.Job), amount, L.T("Versamento cassa"));
            AddAction(s.Cid, "societa:versamento", s.Job + " $" + amount);
            Ui.Notify(Players[s.Id], "money", L.T("Versati nella cassa di {0}: ${1}", role.Label, amount));
        }

        private void SocietyWithdraw(Session s, long amount)
        {
            if (!CanSociety(s, out string why)) throw new UserError(why);
            var role = Perms.Roles().Get(s.Job);
            if (role == null || !role.Cash) throw new UserError(L.T("Questo lavoro non ha una cassa"));
            if (!Perms.Roles().CanManageCash(s.Job, s.Grade)) throw new UserError(L.T("Non hai i permessi per prelevare dalla cassa"));
            if (amount <= 0 || amount > MaxMoney) throw new UserError(L.T("Importo non valido"));
            if (SocietyBalance(s.Job) < amount) throw new UserError(L.T("La cassa non ha abbastanza soldi"));
            if (s.Bank + amount > MaxMoney) throw new UserError(L.T("Non puoi ricevere altri soldi in banca"));
            if (!Money(s, Accounts.Society(s.Job), -amount, L.T("Prelievo cassa"))) throw new UserError(L.T("Prelievo non riuscito"));
            Money(s, Accounts.Bank, amount, L.T("Prelievo cassa"));
            AddAction(s.Cid, "societa:prelievo", s.Job + " $" + amount);
            Ui.Notify(Players[s.Id], "money", L.T("Prelevati dalla cassa di {0}: ${1}", role.Label, amount));
        }
    }
}
