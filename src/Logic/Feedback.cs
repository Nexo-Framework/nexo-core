using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Nexo
{
    /// <summary>
    /// Una nota scritta da un giocatore nella guida (F1): esito di una prova oppure idea/problema libero.
    /// Formato KVP: 1|id|cid|nome|tipo|argomento|testo|creato|stato|fattoDa|fattoIl (testi con Items.Esc).
    /// Si salvano solo personaggio e testo: niente licenza, IP o altri account.
    /// </summary>
    internal sealed class Feedback
    {
        public const string Ok = "ok", No = "no", Idea = "idea", Open = "open", Done = "done";
        public const int MaxNote = 300, MaxIdea = 500;
        public int Id;
        public string Cid = "", Name = "", Kind = Idea, Topic = "", Text = "", State = Open, DoneBy = "";
        public long Created, DoneAt;

        /// <summary>Chi ha scritto: le note importate dal vecchio registro hanno solo il nome.</summary>
        public string Author => Cid.Length > 0 ? Cid : "nome:" + Name;

        public string Pack() => string.Format(CultureInfo.InvariantCulture, "1|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}",
            Id, Items.Esc(Cid), Items.Esc(Name), Kind, Topic, Items.Esc(Text), Created, State, Items.Esc(DoneBy), DoneAt);

        public static Feedback Parse(string text)
        {
            var p = (text ?? "").Split('|');
            var inv = CultureInfo.InvariantCulture;
            if (p.Length != 11 || p[0] != "1" || !int.TryParse(p[1], NumberStyles.Integer, inv, out int id) || id <= 0) return null;
            if (!long.TryParse(p[7], NumberStyles.Integer, inv, out long created) || created < 0 || !long.TryParse(p[10], NumberStyles.Integer, inv, out long doneAt) || doneAt < 0) return null;
            var f = new Feedback
            {
                Id = id, Cid = Items.Unesc(p[2]), Name = Items.Unesc(p[3]), Kind = p[4], Topic = p[5], Text = Items.Unesc(p[6]),
                Created = created, State = p[8], DoneBy = Items.Unesc(p[9]), DoneAt = doneAt,
            };
            return ValidKind(f.Kind) && ValidTopic(f.Topic) && f.Text.Length <= MaxIdea && (f.State == Open || f.State == Done) ? f : null;
        }

        public static bool ValidKind(string kind) => kind == Ok || kind == No || kind == Idea;

        /// <summary>Nome della voce della guida (web/src/lib/guide.ts); vuoto = idea generale.</summary>
        public static bool ValidTopic(string topic) => topic != null && topic.Length <= 32 && topic.All(c => (c >= 'a' && c <= 'z') || c == '-');
    }

    /// <summary>Quanti dicono che una voce funziona e quanti no: conta solo l'ultimo esito di ogni persona.</summary>
    internal sealed class FeedbackTopic { public string Id; public int Ok, No; }

    internal static class FeedbackRules
    {
        public static List<FeedbackTopic> Summary(IEnumerable<Feedback> all) => all
            .Where(f => f.Kind != Feedback.Idea)
            .GroupBy(f => f.Topic + "|" + f.Author).Select(g => g.OrderByDescending(f => f.Id).First())
            .GroupBy(f => f.Topic)
            .Select(g => new FeedbackTopic { Id = g.Key, Ok = g.Count(f => f.Kind == Feedback.Ok), No = g.Count(f => f.Kind == Feedback.No) })
            .OrderByDescending(t => t.No).ThenByDescending(t => t.Ok).ThenBy(t => t.Id, StringComparer.Ordinal).ToList();

        /// <summary>Da togliere quando si supera il tetto: prima quelle gia' fatte, poi gli esiti buoni senza testo, poi le piu' vecchie.</summary>
        public static List<Feedback> Excess(ICollection<Feedback> all, int cap) => all.Count <= cap ? new List<Feedback>() : all
            .OrderBy(f => f.State == Feedback.Done ? 0 : f.Kind == Feedback.Ok && f.Text.Length == 0 ? 1 : 2).ThenBy(f => f.Id).Take(all.Count - cap).ToList();

        /// <summary>Riga del vecchio registro azioni ("negozio: NON VA - nota", anche in inglese); null se non e' un esito.</summary>
        public static Feedback FromAction(string who, string detail, long time)
        {
            string d = detail ?? "";
            int colon = d.IndexOf(": ", StringComparison.Ordinal);
            if (colon <= 0 || !Feedback.ValidTopic(d.Substring(0, colon))) return null;
            string rest = d.Substring(colon + 2);
            foreach (var kv in new[] { new[] { "funziona", Feedback.Ok }, new[] { "works", Feedback.Ok }, new[] { "NON VA", Feedback.No }, new[] { "DOES NOT WORK", Feedback.No } })
            {
                if (rest != kv[0] && !rest.StartsWith(kv[0] + " - ", StringComparison.Ordinal)) continue;
                string name = who ?? "";
                if (name.StartsWith("player:", StringComparison.Ordinal)) name = name.Substring(7);
                int hash = name.LastIndexOf('#');
                if (hash > 0) name = name.Substring(0, hash);
                ModerationRules.CleanText(rest.Length > kv[0].Length ? rest.Substring(kv[0].Length + 3) : "", Feedback.MaxNote, out string text);
                return new Feedback { Name = name, Kind = kv[1], Topic = d.Substring(0, colon), Text = text, Created = time };
            }
            return null;
        }

        /// <summary>Una riga di file CSV per Excel (separatore ;). Il testo dei giocatori non deve diventare una formula.</summary>
        public static string CsvRow(params string[] cells)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < cells.Length; i++)
            {
                string c = new string((cells[i] ?? "").Select(x => char.IsControl(x) ? ' ' : x).ToArray());
                if (c.TrimStart().Length > 0 && "=+-@".IndexOf(c.TrimStart()[0]) >= 0) c = "'" + c;
                sb.Append(i == 0 ? "" : ";").Append('"').Append(c.Replace("\"", "\"\"")).Append('"');
            }
            return sb.Append("\r\n").ToString();
        }
    }
}
