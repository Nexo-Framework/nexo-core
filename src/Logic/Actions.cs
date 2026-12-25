using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Una riga del registro azioni: quando, chi, azione, dettaglio.</summary>
    internal sealed class ActionEntry
    {
        public int Seq;
        public long Time;
        public string Who, Action, Detail;
    }

    /// <summary>
    /// Registro azioni/moderazione (M1.5). Formato KVP versionato:
    /// 1|ultimaSequenza|numeroVoci|voce;voce;...
    /// voce = sequenza|quandoUnix|chi|azione|dettaglio (testi protetti con Items.Esc).
    /// Tetto e rotazione come il registro movimenti.
    /// </summary>
    internal sealed class ActionBook
    {
        public const int MaxCap = 1000;
        public readonly List<ActionEntry> Entries = new List<ActionEntry>();
        public int Seq;

        public static ActionBook Parse(string text, int cap = 0)
        {
            var book = new ActionBook();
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
                if (p.Length != 5
                    || !int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)
                    || !long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long time)) continue;
                book.Entries.Add(new ActionEntry { Seq = n, Time = time, Who = Items.Unesc(p[2]), Action = Items.Unesc(p[3]), Detail = Items.Unesc(p[4]) });
                if (n > book.Seq) book.Seq = n;
            }
            if (cap > 0) book.Trim(cap);
            return book;
        }

        public ActionEntry Add(string who, string action, string detail, long time, int cap)
        {
            var e = new ActionEntry { Seq = ++Seq, Time = time, Who = Cut(who, 80), Action = Cut(action, 48), Detail = Cut(detail, 240) };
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
                  .Append(Items.Esc(e.Who)).Append('|').Append(Items.Esc(e.Action)).Append('|').Append(Items.Esc(e.Detail));
            return sb.ToString();
        }

        public IEnumerable<ActionEntry> Newest(int limit, string filter = null)
        {
            if (limit <= 0) limit = 50;
            if (limit > 500) limit = 500;
            return Enumerable.Reverse(Entries).Where(e => Match(e, filter)).Take(limit);
        }

        public string ToJson(int limit, string filter = null)
            => Json.Arr(Newest(limit, filter).Select(e => Json.Obj(
                "seq", e.Seq, "time", e.Time, "when", LedgerBook.FormatTime(e.Time), "who", e.Who, "action", e.Action, "detail", e.Detail))).Text;

        private static bool Match(ActionEntry e, string filter)
        {
            if (string.IsNullOrEmpty(filter)) return true;
            return Has(e.Who, filter) || Has(e.Action, filter) || Has(e.Detail, filter);
        }

        private static bool Has(string text, string filter) => (text ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;

        private static string Cut(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Trim();
            return s.Length > max ? s.Substring(0, max) : s;
        }
    }
}
