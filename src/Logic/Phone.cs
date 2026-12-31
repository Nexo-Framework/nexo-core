using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Un messaggio del telefono (M7.2): chi scrive, a chi, quando, testo e se è stato letto.</summary>
    internal sealed class PhoneMessage
    {
        public int Seq;
        public long Time;
        public string From = "", To = "", Text = "";
        public bool Read;
    }

    /// <summary>Regole pure del telefono: testi, nomi, limiti, antispam dei messaggi e tetti dei registri.</summary>
    internal static class MessageRules
    {
        public const int MaxText = 160, MaxHistory = 500, MaxCap = 500, MinCap = 10, DefaultCap = 50;
        public const long MinIntervalMs = 1500;
        public const int MaxPerMinute = 20;
        public const int MaxContacts = 50;
        public const int MaxNoticeCap = 200, MinNoticeCap = 5, DefaultNoticeCap = 30;
        public const int MaxNoticeText = 200;

        public static bool ValidCid(string cid)
            => !string.IsNullOrEmpty(cid) && cid.Length <= 16 && cid.All(c => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'));

        /// <summary>Testo del messaggio: niente caratteri di controllo né |, spazi compattati, 1..160 caratteri.</summary>
        public static bool CleanText(string raw, out string clean) => ModerationRules.CleanText(raw, MaxText, out clean);

        public static bool CleanName(string raw, out string clean) => ModerationRules.CleanText(raw, 24, out clean);

        /// <summary>Antispam: un messaggio ogni MinIntervalMs e al massimo MaxPerMinute in un minuto.</summary>
        public static bool RateOk(IList<long> sentAtMs, long now, out string why)
        {
            why = null;
            int recent = 0;
            long last = long.MinValue;
            if (sentAtMs != null)
                foreach (long t in sentAtMs)
                {
                    if (now - t < 60000) recent++;
                    if (t > last) last = t;
                }
            if (last != long.MinValue && now - last < MinIntervalMs) { why = L.T("Stai scrivendo troppo veloce: aspetta un attimo"); return false; }
            if (recent >= MaxPerMinute) { why = L.T("Troppi messaggi in un minuto: aspetta un po'"); return false; }
            return true;
        }

        public static int ClampCap(int cap) => Math.Max(MinCap, Math.Min(MaxCap, cap));
        public static int ClampNoticeCap(int cap) => Math.Max(MinNoticeCap, Math.Min(MaxNoticeCap, cap));
    }

    /// <summary>
    /// Storico dei messaggi di un personaggio (M7.2). Formato KVP messages:&lt;cid&gt;:
    /// 1|ultimaSequenza|numeroVoci;sequenza|quandoUnix|da|a|letto(0/1)|testo;... con tetto e rotazione.
    /// </summary>
    internal sealed class MessageBook
    {
        public string Owner = "";
        public int Seq;
        public readonly List<PhoneMessage> Entries = new List<PhoneMessage>();

        public static MessageBook Parse(string text, int cap = 0)
        {
            var book = new MessageBook();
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
                if (p.Length != 6 || !int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)
                    || !long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long time)
                    || (p[4] != "0" && p[4] != "1")) continue;
                string from = Items.Unesc(p[2]), to = Items.Unesc(p[3]), body = Items.Unesc(p[5]);
                if (!MessageRules.ValidCid(from) || !MessageRules.ValidCid(to) || body.Length < 1 || body.Length > MessageRules.MaxText) continue;
                book.Entries.Add(new PhoneMessage { Seq = n, Time = time, From = from, To = to, Text = body, Read = p[4] == "1" });
                if (n > book.Seq) book.Seq = n;
            }
            if (cap > 0) book.Trim(cap);
            return book;
        }

        public PhoneMessage Add(string from, string to, string text, long time, bool read, int cap)
        {
            var m = new PhoneMessage { Seq = ++Seq, Time = time, From = from, To = to, Text = text, Read = read };
            Entries.Add(m);
            Trim(cap);
            return m;
        }

        public void Trim(int cap)
        {
            if (cap > MessageRules.MaxHistory) cap = MessageRules.MaxHistory;
            if (cap > 0 && Entries.Count > cap) Entries.RemoveRange(0, Entries.Count - cap);
        }

        /// <summary>Messaggi tra il proprietario e un altro personaggio, dal più vecchio.</summary>
        public IEnumerable<PhoneMessage> With(string owner, string other)
            => Entries.Where(m => (m.From == owner && m.To == other) || (m.From == other && m.To == owner)).OrderBy(m => m.Seq);

        public int Unread(string owner, string other = null)
            => Entries.Count(m => m.To == owner && !m.Read && (other == null || m.From == other));

        public int MarkRead(string owner, string other)
        {
            int n = 0;
            foreach (var m in Entries) if (m.To == owner && m.From == other && !m.Read) { m.Read = true; n++; }
            return n;
        }

        public string Pack()
        {
            var sb = new System.Text.StringBuilder(128);
            sb.Append("1|").Append(Seq.ToString(CultureInfo.InvariantCulture)).Append('|').Append(Entries.Count.ToString(CultureInfo.InvariantCulture));
            foreach (var m in Entries)
                sb.Append(';').Append(m.Seq.ToString(CultureInfo.InvariantCulture)).Append('|').Append(m.Time.ToString(CultureInfo.InvariantCulture)).Append('|')
                  .Append(Items.Esc(m.From)).Append('|').Append(Items.Esc(m.To)).Append('|').Append(m.Read ? "1" : "0").Append('|').Append(Items.Esc(m.Text));
            return sb.ToString();
        }
    }

    internal sealed class Contact
    {
        public string Cid = "", Name = "";
    }

    /// <summary>Rubrica di un personaggio (M7.3). Formato KVP contacts:&lt;cid&gt;: 1|numero;codice|nome;...</summary>
    internal sealed class ContactBook
    {
        public readonly List<Contact> Entries = new List<Contact>();

        public Contact Find(string cid) => Entries.FirstOrDefault(c => c.Cid == cid);

        public static ContactBook Parse(string text)
        {
            var book = new ContactBook();
            var parts = (text ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return book;
            var head = parts[0].Split('|');
            if (head.Length < 2 || head[0] != "1") return book;
            for (int i = 1; i < parts.Length; i++)
            {
                var p = parts[i].Split('|');
                if (p.Length != 2) continue;
                string cid = Items.Unesc(p[0]), name = Items.Unesc(p[1]);
                if (!MessageRules.ValidCid(cid) || name.Length < 1 || name.Length > 32 || book.Find(cid) != null) continue;
                book.Entries.Add(new Contact { Cid = cid, Name = name });
            }
            return book;
        }

        /// <summary>true se aggiunto o aggiornato; false se la rubrica è piena.</summary>
        public bool Add(string cid, string name)
        {
            var c = Find(cid);
            if (c != null) { c.Name = name; return true; }
            if (Entries.Count >= MessageRules.MaxContacts) return false;
            Entries.Add(new Contact { Cid = cid, Name = name });
            return true;
        }

        public bool Remove(string cid) => Entries.RemoveAll(c => c.Cid == cid) > 0;

        public string Pack()
        {
            var sb = new System.Text.StringBuilder(64);
            sb.Append("1|").Append(Entries.Count.ToString(CultureInfo.InvariantCulture));
            foreach (var c in Entries) sb.Append(';').Append(Items.Esc(c.Cid)).Append('|').Append(Items.Esc(c.Name));
            return sb.ToString();
        }
    }

    internal sealed class PhoneNotice
    {
        public int Seq;
        public long Time;
        public string Kind = "info", Text = "";
        public bool Read;
    }

    /// <summary>
    /// Centro notifiche del telefono (M7.3). Formato KVP notices:&lt;cid&gt;:
    /// 1|ultimaSequenza|numeroVoci;sequenza|quandoUnix|tipo|letta(0/1)|testo;... con tetto e rotazione.
    /// </summary>
    internal sealed class NoticeBook
    {
        public string Owner = "";
        public int Seq;
        public readonly List<PhoneNotice> Entries = new List<PhoneNotice>();

        public static bool ValidKind(string kind) => kind == "info" || kind == "ok" || kind == "warn" || kind == "error" || kind == "money";

        public static NoticeBook Parse(string text, int cap = 0)
        {
            var book = new NoticeBook();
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
                if (p.Length != 5 || !int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)
                    || !long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long time)
                    || !ValidKind(p[2]) || (p[3] != "0" && p[3] != "1")) continue;
                string body = Items.Unesc(p[4]);
                if (body.Length < 1 || body.Length > MessageRules.MaxNoticeText) continue;
                book.Entries.Add(new PhoneNotice { Seq = n, Time = time, Kind = p[2], Text = body, Read = p[3] == "1" });
                if (n > book.Seq) book.Seq = n;
            }
            if (cap > 0) book.Trim(cap);
            return book;
        }

        public PhoneNotice Add(string kind, string text, long time, int cap)
        {
            if (!ValidKind(kind)) kind = "info";
            var n = new PhoneNotice { Seq = ++Seq, Time = time, Kind = kind, Text = text, Read = false };
            Entries.Add(n);
            Trim(cap);
            return n;
        }

        public void Trim(int cap)
        {
            if (cap > MessageRules.MaxNoticeCap) cap = MessageRules.MaxNoticeCap;
            if (cap > 0 && Entries.Count > cap) Entries.RemoveRange(0, Entries.Count - cap);
        }

        public int Unread() => Entries.Count(n => !n.Read);

        /// <summary>Segna letta una notifica (id &gt; 0) o tutte (id = 0); dice quante ne ha segnate.</summary>
        public int MarkRead(int id)
        {
            int n = 0;
            foreach (var x in Entries)
            {
                if (x.Read || (id > 0 && x.Seq != id)) continue;
                x.Read = true;
                n++;
            }
            return n;
        }

        public string Pack()
        {
            var sb = new System.Text.StringBuilder(128);
            sb.Append("1|").Append(Seq.ToString(CultureInfo.InvariantCulture)).Append('|').Append(Entries.Count.ToString(CultureInfo.InvariantCulture));
            foreach (var n in Entries)
                sb.Append(';').Append(n.Seq.ToString(CultureInfo.InvariantCulture)).Append('|').Append(n.Time.ToString(CultureInfo.InvariantCulture)).Append('|')
                  .Append(n.Kind).Append('|').Append(n.Read ? "1" : "0").Append('|').Append(Items.Esc(n.Text));
            return sb.ToString();
        }
    }

    /// <summary>Direzione della torcia mandata dal client: "gradi;gradi", vuoto = spenta.</summary>
    internal static class TorchText
    {
        public static bool Valid(string s)
        {
            if (s == null || s.Length > 9) return false;
            if (s.Length == 0) return true;
            string[] p = s.Split(';');
            return p.Length == 2 && int.TryParse(p[0], out int yaw) && int.TryParse(p[1], out int pitch) && yaw >= -720 && yaw <= 720 && pitch >= -90 && pitch <= 90;
        }
    }
}
