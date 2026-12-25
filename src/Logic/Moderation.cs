using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Ban per licenza (M9.1). Formato KVP: 1|licenza|motivo|creato|scadenza|admin (scadenza 0 = permanente); 2|... ha in coda gli altri account (id,id).</summary>
    internal sealed class BanEntry
    {
        public string License = "", Reason = "", By = "";
        public long Created, Expires;
        /// <summary>Altri account della stessa persona (Steam, Discord...): cambiare licenza non basta per rientrare.</summary>
        public readonly List<string> Others = new List<string>();

        public bool Matches(ICollection<string> ids) => ids.Contains(License) || Others.Any(ids.Contains);

        /// <summary>Aggiunge gli account non ancora noti; true = qualcosa di nuovo.</summary>
        public bool Link(IEnumerable<string> ids)
        {
            int before = Others.Count;
            foreach (string id in ids)
                if (Others.Count < 12 && id != License && !Others.Contains(id) && AccessRules.NormalId(id) == id) Others.Add(id);
            return Others.Count > before;
        }

        public bool Permanent => Expires == 0;
        public bool Active(long now) => Expires == 0 || Expires > now;

        public string Pack() => string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}{6}",
            Others.Count == 0 ? 1 : 2, Items.Esc(License), Items.Esc(Reason), Created, Expires, Items.Esc(By), Others.Count == 0 ? "" : "|" + string.Join(",", Others));

        public static BanEntry Parse(string text)
        {
            var p = (text ?? "").Split('|');
            if (!(p.Length == 6 && p[0] == "1") && !(p.Length == 7 && p[0] == "2")) return null;
            var b = new BanEntry { License = Items.Unesc(p[1]), Reason = Items.Unesc(p[2]), By = Items.Unesc(p[5]) };
            if (!ModerationRules.ValidLicense(b.License) || !ModerationRules.ValidText(b.Reason, 160) || b.By.Length > 64) return null;
            if (!long.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out b.Created) || b.Created < 0) return null;
            if (!long.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out b.Expires) || b.Expires < 0) return null;
            if (p.Length == 7) b.Link(p[6].Split(','));
            return b;
        }
    }

    /// <summary>Segnalazione dei giocatori (/report, M9.3). Formato KVP: 1|id|reporterCid|reporterName|testo|creato|stato|chiusoDa|chiusoIl|nota.</summary>
    internal sealed class Report
    {
        public const string Open = "open", Closed = "closed";
        public int Id;
        public string ReporterCid = "", ReporterName = "", Text = "", State = Open, ClosedBy = "", Note = "";
        public long Created, ClosedAt;

        public string Pack() => string.Format(CultureInfo.InvariantCulture, "1|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}",
            Id, Items.Esc(ReporterCid), Items.Esc(ReporterName), Items.Esc(Text), Created, State, Items.Esc(ClosedBy), ClosedAt, Items.Esc(Note));

        public static Report Parse(string text)
        {
            var p = (text ?? "").Split('|');
            if (p.Length != 10 || p[0] != "1") return null;
            if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) || id <= 0) return null;
            var r = new Report
            {
                Id = id, ReporterCid = Items.Unesc(p[2]), ReporterName = Items.Unesc(p[3]), Text = Items.Unesc(p[4]), State = p[6],
                ClosedBy = Items.Unesc(p[7]), Note = Items.Unesc(p[9]),
            };
            if (r.Text.Length < 1 || r.Text.Length > 200 || r.State != Open && r.State != Closed) return null;
            if (!long.TryParse(p[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.Created) || r.Created < 0) return null;
            if (!long.TryParse(p[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.ClosedAt) || r.ClosedAt < 0) return null;
            if (r.ClosedBy.Length > 64 || r.Note.Length > 200) return null;
            return r;
        }
    }

    internal static class ModerationRules
    {
        public static bool ValidLicense(string s)
            => !string.IsNullOrEmpty(s) && s.Length >= 3 && s.Length <= 100 && s.Trim() == s && s.All(c => c > ' ' && c < 127 && c != '|');

        public static long ExpiresAt(long now, int days)
        {
            if (days <= 0) return 0;
            if (days > 3650) days = 3650;
            return now + (long)days * 86400L;
        }

        public static bool ValidText(string s, int max) => !string.IsNullOrEmpty(s) && s.Length <= max && s.All(c => !char.IsControl(c));

        /// <summary>Pulisce un testo libero (spazi compattati, niente caratteri di controllo né |); false se vuoto.</summary>
        public static bool CleanText(string raw, int max, out string clean)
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
            if (clean.Length > max) clean = clean.Substring(0, max).Trim();
            return clean.Length > 0;
        }
    }

    internal sealed class AccessEntry
    {
        public int Seq;
        public long Time;
        public string License = "", Name = "", Result = "", Detail = "";
    }

    /// <summary>Storico accessi (M9.2): 1|seq|count|seq|time|license|name|result|detail;... con tetto e rotazione.</summary>
    internal sealed class AccessBook
    {
        public const int MaxCap = 1000;
        public readonly List<AccessEntry> Entries = new List<AccessEntry>();
        public int Seq;

        public static AccessBook Parse(string text, int cap = 0)
        {
            var book = new AccessBook();
            var parts = (text ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return book;
            var head = parts[0].Split('|');
            var inv = CultureInfo.InvariantCulture;
            if (head.Length < 3 || head[0] != "1" || !int.TryParse(head[1], NumberStyles.Integer, inv, out int seq) || !int.TryParse(head[2], NumberStyles.Integer, inv, out _)) return book;
            book.Seq = Math.Max(0, seq);
            for (int i = 1; i < parts.Length; i++)
            {
                var p = parts[i].Split('|');
                if (p.Length != 6 || !int.TryParse(p[0], NumberStyles.Integer, inv, out int n) || !long.TryParse(p[1], NumberStyles.Integer, inv, out long time)) continue;
                book.Entries.Add(new AccessEntry { Seq = n, Time = time, License = Items.Unesc(p[2]), Name = Items.Unesc(p[3]), Result = Items.Unesc(p[4]), Detail = Items.Unesc(p[5]) });
                if (n > book.Seq) book.Seq = n;
            }
            if (cap > 0) book.Trim(cap);
            return book;
        }

        public AccessEntry Add(string license, string name, string result, string detail, long time, int cap)
        {
            var e = new AccessEntry { Seq = ++Seq, Time = time, License = Cut(license, 100), Name = Cut(name, 40), Result = Cut(result, 16), Detail = Cut(detail, 160) };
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
                  .Append(Items.Esc(e.License)).Append('|').Append(Items.Esc(e.Name)).Append('|').Append(Items.Esc(e.Result)).Append('|').Append(Items.Esc(e.Detail));
            return sb.ToString();
        }

        public IEnumerable<AccessEntry> Newest(int limit, string filter = null)
        {
            if (limit <= 0) limit = 50;
            if (limit > 500) limit = 500;
            return Enumerable.Reverse(Entries).Where(e => Match(e, filter)).Take(limit);
        }

        public string ToJson(int limit, string filter = null)
            => Json.Arr(Newest(limit, filter).Select(e => Json.Obj("seq", e.Seq, "time", e.Time, "when", LedgerBook.FormatTime(e.Time),
                "license", e.License, "name", e.Name, "result", e.Result, "detail", e.Detail))).Text;

        private static bool Match(AccessEntry e, string filter)
        {
            if (string.IsNullOrEmpty(filter)) return true;
            return Has(e.License, filter) || Has(e.Name, filter) || Has(e.Result, filter) || Has(e.Detail, filter);
        }

        private static bool Has(string text, string filter) => (text ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;

        private static string Cut(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Trim();
            return s.Length > max ? s.Substring(0, max) : s;
        }
    }

    internal sealed class RecentEntry
    {
        public int Seq, Slot;
        public long Time;
        public string Cid = "", Name = "", License = "";
    }

    /// <summary>Ultimi personaggi giocati (M9.2): 1|seq|count|seq|time|cid|name|license|slot;... con tetto e rotazione.</summary>
    internal sealed class RecentBook
    {
        public const int MaxCap = 500;
        public readonly List<RecentEntry> Entries = new List<RecentEntry>();
        public int Seq;

        public static RecentBook Parse(string text, int cap = 0)
        {
            var book = new RecentBook();
            var parts = (text ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return book;
            var head = parts[0].Split('|');
            var inv = CultureInfo.InvariantCulture;
            if (head.Length < 3 || head[0] != "1" || !int.TryParse(head[1], NumberStyles.Integer, inv, out int seq) || !int.TryParse(head[2], NumberStyles.Integer, inv, out _)) return book;
            book.Seq = Math.Max(0, seq);
            for (int i = 1; i < parts.Length; i++)
            {
                var p = parts[i].Split('|');
                if (p.Length != 6 || !int.TryParse(p[0], NumberStyles.Integer, inv, out int n) || !long.TryParse(p[1], NumberStyles.Integer, inv, out long time)
                    || !int.TryParse(p[5], NumberStyles.Integer, inv, out int slot)) continue;
                book.Entries.Add(new RecentEntry { Seq = n, Time = time, Cid = Items.Unesc(p[2]), Name = Items.Unesc(p[3]), License = Items.Unesc(p[4]), Slot = slot });
                if (n > book.Seq) book.Seq = n;
            }
            if (cap > 0) book.Trim(cap);
            return book;
        }

        public RecentEntry Add(string cid, string name, string license, int slot, long time, int cap)
        {
            var e = new RecentEntry { Seq = ++Seq, Time = time, Cid = Cut(cid, 32), Name = Cut(name, 60), License = Cut(license, 100), Slot = slot };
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
                  .Append(Items.Esc(e.Cid)).Append('|').Append(Items.Esc(e.Name)).Append('|').Append(Items.Esc(e.License)).Append('|').Append(e.Slot.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        public IEnumerable<RecentEntry> Newest(int limit, string filter = null)
        {
            if (limit <= 0) limit = 50;
            if (limit > 500) limit = 500;
            return Enumerable.Reverse(Entries).Where(e => Match(e, filter)).Take(limit);
        }

        public string ToJson(int limit, string filter = null)
            => Json.Arr(Newest(limit, filter).Select(e => Json.Obj("seq", e.Seq, "time", e.Time, "when", LedgerBook.FormatTime(e.Time),
                "cid", e.Cid, "name", e.Name, "license", e.License, "slot", e.Slot))).Text;

        private static bool Match(RecentEntry e, string filter)
        {
            if (string.IsNullOrEmpty(filter)) return true;
            return Has(e.Cid, filter) || Has(e.Name, filter) || Has(e.License, filter);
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
