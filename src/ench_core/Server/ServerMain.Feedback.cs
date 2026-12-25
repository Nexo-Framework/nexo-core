using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Note dei giocatori (guida F1): esiti delle prove, idee e problemi. Una chiave KVP per nota, elenco in F10 e un file
    /// data/note_giocatori.csv sempre aggiornato, con dentro anche le segnalazioni /report. Regole in Logic/Feedback.cs.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string FeedbackPrefix = "feedback:", FeedbackImportKey = "feedback_import", FeedbackFile = "data/note_giocatori.csv";
        private const int FeedbackPerCharacter = 200;

        private readonly Dictionary<int, Feedback> _feedback = new Dictionary<int, Feedback>();
        private int _feedbackSeq;
        private bool _feedbackDirty;

        private static int FeedbackCap { get { return Math.Max(100, Math.Min(5000, GetConvarInt("ench_feedback_cap", 2000))); } }

        private void AddFeedbackRpc()
        {
            _rpc["guide:mark"] = (s, text, n) =>
            {
                var p = (text ?? "").Split(new[] { '|' }, 3);
                if (p.Length != 3 || p[0].Length == 0 || !Feedback.ValidTopic(p[0]) || (p[1] != Feedback.Ok && p[1] != Feedback.No)) throw new UserError(L.T("Prova non valida"));
                ModerationRules.CleanText(p[2], Feedback.MaxNote, out string note);
                AddFeedback(s, p[1], p[0], note);
                return "{}";
            };
            _rpc["guide:idea"] = (s, text, n) =>
            {
                if (!ModerationRules.CleanText(text, Feedback.MaxIdea, out string clean) || clean.Length < 3) throw new UserError(L.T("Scrivi almeno qualche parola"));
                AddFeedback(s, Feedback.Idea, "", clean);
                return "{}";
            };
            _rpc["admin:feedback"] = (s, text, n) => FeedbackJson(text, LimitOf(n));
            _rpc["admin:feedbackDone"] = (s, text, n) =>
            {
                if (!_feedback.TryGetValue((int)Math.Min(int.MaxValue, n), out var f)) throw new UserError(L.T("Nota non trovata"));
                bool done = f.State == Feedback.Open;
                f.State = done ? Feedback.Done : Feedback.Open;
                f.DoneBy = done ? s.Cid : "";
                f.DoneAt = done ? LedgerBook.UnixNow() : 0;
                SaveFeedback(f);
                return "{}";
            };
            Cmd.Add("note|feedback", new Action<int, List<object>, string>((src, args, raw) => On.Try("note", () => CmdFeedback(args))), true);
        }

        private void LoadFeedback()
        {
            _feedback.Clear();
            _feedbackSeq = 0;
            int h = StartFindKvp(FeedbackPrefix);
            if (h != -1)
            {
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(h)))
                {
                    var f = Feedback.Parse(GetResourceKvpString(k));
                    if (f == null || FeedbackPrefix + f.Id != k) { Log(L.T("nota non valida in {0}, ignorata", k)); continue; }
                    _feedback[f.Id] = f;
                    if (f.Id > _feedbackSeq) _feedbackSeq = f.Id;
                }
                EndFindKvp(h);
            }
            // Le prime prove della guida finivano nel registro azioni, che ruota: si copiano qui una volta sola.
            if (GetResourceKvpString(FeedbackImportKey) == null)
            {
                foreach (var a in _actions.Entries.Where(a => a.Action == "guida:prova"))
                {
                    var f = FeedbackRules.FromAction(a.Who, a.Detail, a.Time);
                    if (f == null) continue;
                    f.Id = ++_feedbackSeq;
                    _feedback[f.Id] = f;
                    SaveFeedback(f);
                }
                SetResourceKvp(FeedbackImportKey, "1");
            }
            _feedbackDirty = _feedback.Count > 0 || _reports.Count > 0;
        }

        private void AddFeedback(Session s, string kind, string topic, string text)
        {
            if (s.Slot < 0) throw new UserError(L.T("Prima scegli un personaggio"));
            var mine = _feedback.Values.Where(f => f.Cid == s.Cid).ToList();
            var last = mine.Where(f => f.Kind != Feedback.Idea && f.Topic == topic).OrderByDescending(f => f.Id).FirstOrDefault();
            if (kind != Feedback.Idea && last != null && last.Kind == kind && last.Text == text) return; // stesso esito premuto due volte
            if (mine.Count(f => f.State == Feedback.Open) >= FeedbackPerCharacter) throw new UserError(L.T("Hai già scritto molte note: aspetta che lo staff le legga"));
            var entry = new Feedback { Id = ++_feedbackSeq, Cid = s.Cid, Name = s.CharName, Kind = kind, Topic = topic, Text = text, Created = LedgerBook.UnixNow() };
            _feedback[entry.Id] = entry;
            SaveFeedback(entry);
            foreach (var old in FeedbackRules.Excess(_feedback.Values, FeedbackCap)) DropFeedback(old.Id);
        }

        private void SaveFeedback(Feedback f)
        {
            SetResourceKvp(FeedbackPrefix + f.Id, f.Pack());
            _feedbackDirty = true;
        }

        private void DropFeedback(int id)
        {
            _feedback.Remove(id);
            DeleteResourceKvp(FeedbackPrefix + id);
            _feedbackDirty = true;
        }

        private string FeedbackJson(string kind, int limit)
        {
            var rows = _feedback.Values.Where(f => string.IsNullOrEmpty(kind) || f.Kind == kind)
                .OrderBy(f => f.State == Feedback.Open ? 0 : 1).ThenByDescending(f => f.Id).Take(limit)
                .Select(f => Json.Obj("id", f.Id, "name", f.Name, "kind", f.Kind, "topic", f.Topic, "text", f.Text, "when", LedgerBook.FormatTime(f.Created), "state", f.State));
            return Json.Obj("total", _feedback.Count, "file", FeedbackFile, "rows", Json.Arr(rows.ToList()),
                "topics", Json.Arr(FeedbackRules.Summary(_feedback.Values).Select(t => Json.Obj("id", t.Id, "ok", t.Ok, "no", t.No)).ToList()));
        }

        /// <summary>Chiamata ogni 10 secondi: tante note insieme fanno una sola scrittura.</summary>
        private void WriteFeedbackFile()
        {
            if (!_feedbackDirty) return;
            _feedbackDirty = false;
            string open = L.T("aperta"), done = L.T("fatta");
            var sb = new StringBuilder("\uFEFF"); // cosi' Excel legge le lettere accentate
            sb.Append(FeedbackRules.CsvRow(L.T("numero"), L.T("data UTC"), L.T("giocatore"), L.T("personaggio"), L.T("tipo"), L.T("argomento"), L.T("testo"), L.T("stato")));
            foreach (var f in _feedback.Values.OrderBy(f => f.Id))
                sb.Append(FeedbackRules.CsvRow("N" + f.Id, LedgerBook.FormatTime(f.Created), f.Name, f.Cid, KindLabel(f.Kind), f.Topic, f.Text, f.State == Feedback.Open ? open : done));
            foreach (var r in _reports.Values.OrderBy(r => r.Id))
                sb.Append(FeedbackRules.CsvRow("S" + r.Id, LedgerBook.FormatTime(r.Created), r.ReporterName, r.ReporterCid, L.T("segnalazione"), "", r.Text, r.State == Report.Open ? open : done));
            string text = sb.ToString();
            if (!SaveResourceFile(GetCurrentResourceName(), FeedbackFile, text, Encoding.UTF8.GetByteCount(text))) Log(L.T("non riesco a scrivere {0}", FeedbackFile));
        }

        private static string KindLabel(string kind) => kind == Feedback.Ok ? L.T("funziona") : kind == Feedback.No ? L.T("NON VA") : L.T("idea");

        private void CmdFeedback(List<object> args)
        {
            string first = args.Count > 0 ? (args[0] ?? "").ToString().ToLowerInvariant() : "";
            if (first == "elimina" || first == "delete")
            {
                if (args.Count < 2 || !int.TryParse((args[1] ?? "").ToString().TrimStart('N', 'n'), out int id) || !_feedback.ContainsKey(id)) { Fail(L.T("Uso: note [quante] oppure note elimina <numero>")); return; }
                DropFeedback(id);
                Log(L.T("nota {0} eliminata", id));
                return;
            }
            int limit = int.TryParse(first, out int n) ? LimitOf(n) : 20;
            foreach (var f in _feedback.Values.OrderByDescending(f => f.Id).Take(limit).Reverse())
                Log("N" + f.Id + " " + LedgerBook.FormatTime(f.Created) + " | " + f.Name + " | " + KindLabel(f.Kind) + (f.Topic.Length > 0 ? " | " + f.Topic : "") + (f.Text.Length > 0 ? " | " + f.Text : ""));
            Log(L.T("note salvate: {0}. File: {1}", _feedback.Count, "ench_core/" + FeedbackFile));
        }
    }
}
