using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Una riga del registro movimenti: chi, quanto, conto, motivo, quando, controparte.</summary>
    internal sealed class LedgerEntry
    {
        public int Seq;
        public long Time;
        public long Amount, After;
        public string Who, Account, Why, Other;
    }

    /// <summary>
    /// Registro dei movimenti di denaro (M1.2). Formato KVP versionato:
    /// 1|ultimaSequenza|numeroVoci|voce;voce;...
    /// voce = sequenza|quandoUnix|chi|conto|importo|saldoDopo|motivo|controparte (testi protetti con Items.Esc).
    /// Tetto e rotazione: le voci più vecchie si scartano quando si supera il tetto.
    /// </summary>
    internal sealed class LedgerBook
    {
        public const int MaxCap = 1000;
        public readonly List<LedgerEntry> Entries = new List<LedgerEntry>();
        public int Seq;

        public static LedgerBook Parse(string text, int cap = 0)
        {
            var book = new LedgerBook();
            var parts = (text ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return book;
            var head = parts[0].Split('|');
            if (head.Length < 3 || head[0] != "1"
                || !int.TryParse(head[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int seq)
                || !int.TryParse(head[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out _)) return book;
            book.Seq = Math.Max(0, seq);
            for (int i = 1; i < parts.Length; i++)
            {
                var p = parts[i].Split('|');
                if (p.Length != 8
                    || !int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)
                    || !long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long time)
                    || !long.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out long amount)
                    || !long.TryParse(p[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out long after)) continue;
                book.Entries.Add(new LedgerEntry { Seq = n, Time = time, Who = Items.Unesc(p[2]), Account = Items.Unesc(p[3]), Amount = amount, After = after, Why = Items.Unesc(p[6]), Other = Items.Unesc(p[7]) });
                if (n > book.Seq) book.Seq = n;
            }
            if (cap > 0) book.Trim(cap);
            return book;
        }

        public LedgerEntry Add(string who, string account, long amount, long after, string why, string other, long time, int cap)
        {
            var e = new LedgerEntry
            {
                Seq = ++Seq, Time = time, Amount = amount, After = after,
                Who = Cut(who, 80), Account = Cut(account, 48), Why = Cut(why, 80), Other = Cut(other, 80),
            };
            Entries.Add(e);
            Trim(cap);
            return e;
        }

        private void Trim(int cap)
        {
            if (cap > MaxCap) cap = MaxCap;
            if (cap > 0 && Entries.Count > cap) Entries.RemoveRange(0, Entries.Count - cap);
        }

        public string Pack()
        {
            var sb = new System.Text.StringBuilder(128);
            sb.Append("1|").Append(Seq.ToString(CultureInfo.InvariantCulture)).Append('|').Append(Entries.Count.ToString(CultureInfo.InvariantCulture));
            foreach (var e in Entries)
                sb.Append(';').Append(e.Seq.ToString(CultureInfo.InvariantCulture)).Append('|').Append(e.Time.ToString(CultureInfo.InvariantCulture)).Append('|')
                  .Append(Items.Esc(e.Who)).Append('|').Append(Items.Esc(e.Account)).Append('|')
                  .Append(e.Amount.ToString(CultureInfo.InvariantCulture)).Append('|').Append(e.After.ToString(CultureInfo.InvariantCulture)).Append('|')
                  .Append(Items.Esc(e.Why)).Append('|').Append(Items.Esc(e.Other));
            return sb.ToString();
        }

        /// <summary>Dal più recente; filtro pensato per l'admin (testo contenuto in conto, chi, motivo o controparte).</summary>
        public IEnumerable<LedgerEntry> Newest(int limit, string filter = null)
        {
            if (limit <= 0) limit = 50;
            if (limit > 500) limit = 500;
            return Enumerable.Reverse(Entries).Where(e => Match(e, filter)).Take(limit);
        }

        public string ToJson(int limit, string filter = null)
            => Json.Arr(Newest(limit, filter).Select(e => Json.Obj(
                "seq", e.Seq, "time", e.Time, "when", FormatTime(e.Time), "who", e.Who, "account", e.Account,
                "amount", e.Amount, "after", e.After, "why", e.Why, "other", e.Other))).Text;

        private static bool Match(LedgerEntry e, string filter)
        {
            if (string.IsNullOrEmpty(filter)) return true;
            return Has(e.Account, filter) || Has(e.Who, filter) || Has(e.Why, filter) || Has(e.Other, filter);
        }

        private static bool Has(string text, string filter) => (text ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;

        private static string Cut(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Trim();
            return s.Length > max ? s.Substring(0, max) : s;
        }

        public static long UnixNow() => (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;

        public static string FormatTime(long unix) => new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(unix).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }
}
