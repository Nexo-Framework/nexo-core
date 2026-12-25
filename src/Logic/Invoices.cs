using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>
    /// Fattura o multa (M3.3). Formato KVP: 1|id|debitore|lavoroEmittente|emittente|importo|motivo|creata|scadenza|stato|pagataIl|pagataDa.
    /// Stato salvato: open (aperta) o paid (pagata); "expired" (scaduta) si calcola dalla scadenza.
    /// </summary>
    internal sealed class Invoice
    {
        public const string Open = "open", Paid = "paid", Expired = "expired";
        public int Id;
        public string Debtor = "", IssuerJob = "", Issuer = "", Reason = "", State = Open, PaidBy = "";
        public long Amount, Created, Due, PaidAt;

        public string Pack() => string.Format(CultureInfo.InvariantCulture, "1|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}|{10}",
            Id, Items.Esc(Debtor), Items.Esc(IssuerJob), Items.Esc(Issuer), Amount, Items.Esc(Reason), Created, Due, State, PaidAt, Items.Esc(PaidBy));

        public static Invoice Parse(string text)
        {
            var p = (text ?? "").Split('|');
            if (p.Length != 12 || p[0] != "1") return null;
            if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) || id <= 0) return null;
            var inv = new Invoice
            {
                Id = id, Debtor = Items.Unesc(p[2]), IssuerJob = Items.Unesc(p[3]), Issuer = Items.Unesc(p[4]),
                Reason = Items.Unesc(p[6]), State = p[9], PaidBy = Items.Unesc(p[11]),
            };
            if (!InvoiceRules.ValidDebtor(inv.Debtor) || (inv.IssuerJob.Length > 0 && !JobBook.ValidId(inv.IssuerJob))) return null;
            if (inv.Issuer.Length > 32 || inv.Issuer.IndexOf('|') >= 0) return null;
            if (!long.TryParse(p[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out inv.Amount) || inv.Amount < 1 || inv.Amount > Accounts.Max) return null;
            if (!InvoiceRules.ValidReason(inv.Reason)) return null;
            if (!long.TryParse(p[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out inv.Created) || inv.Created < 0) return null;
            if (!long.TryParse(p[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out inv.Due) || inv.Due < 0) return null;
            if (inv.State != Open && inv.State != Paid) return null;
            if (!long.TryParse(p[10], NumberStyles.Integer, CultureInfo.InvariantCulture, out inv.PaidAt) || inv.PaidAt < 0) return null;
            if (inv.State == Paid && inv.PaidAt <= 0) return null;
            if (inv.PaidBy.Length > 32) return null;
            return inv;
        }
    }

    /// <summary>Regole pure delle fatture: stato (aperta, scaduta, pagata), scadenza, validazione, indice per debitore.</summary>
    internal static class InvoiceRules
    {
        public const int MaxReason = 80, MaxDays = 3650;

        public static string Status(Invoice inv, long now)
        {
            if (inv == null) return "";
            if (inv.State == Invoice.Paid) return Invoice.Paid;
            return inv.Due > 0 && now > inv.Due ? Invoice.Expired : Invoice.Open;
        }

        public static bool Payable(Invoice inv) => inv != null && inv.State != Invoice.Paid;

        public static long DueAt(long created, int days)
        {
            if (days <= 0) return 0;
            if (days > MaxDays) days = MaxDays;
            return created + (long)days * 86400L;
        }

        public static bool ValidDebtor(string cid)
            => !string.IsNullOrEmpty(cid) && cid.Trim() == cid && cid.Length <= 32 && cid.All(c => c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_' || c == '-');

        public static bool ValidReason(string reason)
            => !string.IsNullOrEmpty(reason) && reason.Length <= MaxReason && reason.All(c => !char.IsControl(c));

        /// <summary>Pulisce il motivo (spazi compattati, caratteri di controllo tolti); false se vuoto o troppo lungo.</summary>
        public static bool CleanReason(string raw, out string clean)
        {
            clean = "";
            if (string.IsNullOrEmpty(raw)) return false;
            var chars = new List<char>(raw.Length);
            bool space = false;
            foreach (char c in raw.Trim())
            {
                if (char.IsControl(c) || c == '|') { space = true; continue; }
                if (c == ' ' || c == '\t') { space = true; continue; }
                if (space && chars.Count > 0) chars.Add(' ');
                space = false;
                chars.Add(c);
            }
            clean = new string(chars.ToArray());
            if (clean.Length > MaxReason) clean = clean.Substring(0, MaxReason).Trim();
            return clean.Length > 0;
        }

        public static string IndexPack(IEnumerable<int> ids)
            => "1|" + string.Join(";", (ids ?? Enumerable.Empty<int>()).Distinct().OrderBy(x => x).Select(x => x.ToString(CultureInfo.InvariantCulture)));

        public static List<int> IndexParse(string text)
        {
            var list = new List<int>();
            var p = (text ?? "").Split('|');
            if (p.Length < 2 || p[0] != "1") return list;
            foreach (string t in p[1].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) && id > 0 && !list.Contains(id)) list.Add(id);
            return list;
        }
    }
}
