using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Moderazione (M9): ban per licenza con scadenza, storico accessi, ultimi personaggi giocati,
    /// segnalazioni /report. Regole pure e formati in Logic/Moderation.cs; KVP in ench_core.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string BanPrefix = "ban:", ReportPrefix = "report:";
        private const string AccessKey = "access", RecentKey = "recent_chars";
        private const int RecentCap = 200;

        private AccessBook _access = new AccessBook();
        private RecentBook _recent = new RecentBook();
        private readonly Dictionary<int, Report> _reports = new Dictionary<int, Report>();
        private int _reportSeq;

        private int BanDaysDefault { get { return Math.Max(0, Math.Min(3650, GetConvarInt("ench_ban_days", 7))); } }
        private int AccessCap { get { return Math.Max(10, Math.Min(AccessBook.MaxCap, GetConvarInt("ench_access_cap", 300))); } }

        private void AddModeration()
        {
            _rpc["admin:bans"] = (s, text, n) => BansJson();
            _rpc["admin:ban"] = (s, text, n) => AdminBanRpc(s, text, n);
            _rpc["admin:unban"] = (s, text, n) =>
            {
                string license = (text ?? "").Trim();
                if (!UnbanLicense(license, s.Cid)) throw new UserError(L.T("Ban non trovato"));
                return BansJson();
            };
            _rpc["admin:history"] = (s, text, n) => _access.ToJson(LimitOf(n), text);
            _rpc["admin:characters"] = (s, text, n) => _recent.ToJson(LimitOf(n), text);
            _rpc["admin:reports"] = (s, text, n) => ReportList(LimitOf(n), text);
            _rpc["admin:reportClose"] = (s, text, n) => ReportClose(s, (int)Math.Min(int.MaxValue, n), text);
            OnServer.Local(EventHandlers, Ev.LReport, a =>
            {
                if (_sessions.TryGetValue(a.Int(0), out var s) && s.Slot >= 0) AddReport(s, a.Str(1));
            });
            Cmd.Add("ban", new Action<int, List<object>, string>((src, args, raw) => On.Try("ban", () => CmdBan(src, args))), true);
            Cmd.Add("unban", new Action<int, List<object>, string>((src, args, raw) => On.Try("unban", () => CmdUnban(src, args))), true);
            Cmd.Add("bans", new Action<int, List<object>, string>((src, args, raw) => On.Try("bans", () => CmdBans())), true);
        }

        private void LoadModeration()
        {
            _access = AccessBook.Parse(GetResourceKvpString(AccessKey));
            _recent = RecentBook.Parse(GetResourceKvpString(RecentKey));
            _reports.Clear();
            _reportSeq = 0;
            int h = StartFindKvp(ReportPrefix);
            if (h != -1)
            {
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(h)))
                {
                    var r = Report.Parse(GetResourceKvpString(k));
                    if (r == null || ReportPrefix + r.Id != k) { Log(L.T("segnalazione non valida in {0}, ignorata", k)); continue; }
                    _reports[r.Id] = r;
                    if (r.Id > _reportSeq) _reportSeq = r.Id;
                }
                EndFindKvp(h);
            }
            SweepExpiredBans();
        }

        private void AddModerationApi()
        {
            Export("BanLicense", new Func<object, object, object, bool>((license, days, reason) =>
                CreateBan(license as string, (int)Conv.Long(days), reason as string, "sistema") != null));
            Export("UnbanLicense", new Func<object, bool>(license => UnbanLicense(license as string, "sistema")));
            Export("GetBan", new Func<object, object>(license =>
            {
                string lic = (license as string ?? "").Trim();
                return ModerationRules.ValidLicense(lic) && ReadBan(lic) is BanEntry b ? BanInfo(b) : null;
            }));
            Export("GetBans", new Func<object>(() => ActiveBans().Select(b => (object)BanInfo(b)).ToList()));
            Export("GetAccessLog", new Func<object, object, object>((filter, limit) => _access.Newest(LimitOf(limit), filter as string)
                .Select(e => (object)new Dictionary<string, object> { { "seq", e.Seq }, { "time", e.Time }, { "when", LedgerBook.FormatTime(e.Time) }, { "license", e.License }, { "name", e.Name }, { "result", e.Result }, { "detail", e.Detail } }).ToList()));
            Export("GetRecentCharacters", new Func<object, object, object>((filter, limit) => _recent.Newest(LimitOf(limit), filter as string)
                .Select(e => (object)new Dictionary<string, object> { { "seq", e.Seq }, { "time", e.Time }, { "when", LedgerBook.FormatTime(e.Time) }, { "cid", e.Cid }, { "name", e.Name }, { "license", e.License }, { "slot", e.Slot } }).ToList()));
            Export("GetReports", new Func<object, object, object>((filter, limit) => _reports.Values
                .Where(r => string.IsNullOrEmpty(filter as string) || (r.ReporterCid + " " + r.ReporterName + " " + r.Text + " " + r.Note).IndexOf(filter as string, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(r => r.State == Report.Open ? 0 : 1).ThenByDescending(r => r.Id).Take(LimitOf(limit)).Select(r => (object)ReportInfo(r)).ToList()));
        }

        // ------------------------------------------------------------------ ban
        private BanEntry ReadBan(string license)
        {
            if (!ModerationRules.ValidLicense(license)) return null;
            string text = GetResourceKvpString(BanPrefix + license);
            if (text == null) return null;
            var ban = BanEntry.Parse(text);
            if (ban == null) return null;
            if (!ban.Active(LedgerBook.UnixNow()))
            {
                DeleteResourceKvp(BanPrefix + license);
                AddAction("sistema", "ban:scaduto", license);
                Log(L.T("ban scaduto rimosso: {0}", license));
                return null;
            }
            return ban;
        }

        /// <summary>Ban attivo su uno qualsiasi degli account. Chi torna con la licenza bannata lascia anche i nuovi account collegati.</summary>
        private BanEntry FindBan(List<string> ids)
        {
            var ban = ReadBan(AccessRules.Find(ids, "license"));
            if (ban == null) return ids.Count == 0 ? null : ActiveBans().FirstOrDefault(b => b.Matches(ids));
            if (ban.Link(ids)) SetResourceKvp(BanPrefix + ban.License, ban.Pack());
            return ban;
        }

        private BanEntry CreateBan(string license, int days, string reason, string by)
        {
            license = (license ?? "").Trim();
            if (!ModerationRules.ValidLicense(license)) return null;
            if (!ModerationRules.CleanText(reason, 160, out string clean) || clean.Length < 2) return null;
            long now = LedgerBook.UnixNow();
            var ban = new BanEntry
            {
                License = license, Reason = clean, By = (by ?? "sistema").Length > 64 ? (by ?? "sistema").Substring(0, 64) : (by ?? "sistema"),
                Created = now, Expires = ModerationRules.ExpiresAt(now, Math.Max(0, Math.Min(3650, days))),
            };
            foreach (var ids in Players.Select(p => IdsOf(p.Handle)).Where(ids => ids.Contains(license))) ban.Link(ids);
            SetResourceKvp(BanPrefix + ban.License, ban.Pack());
            AddAction(ban.By, "admin:ban", ban.License + " " + (ban.Permanent ? L.T("permanente") : L.T("{0} giorni", days)) + " " + ban.Reason);
            return ban;
        }

        private bool UnbanLicense(string license, string by)
        {
            license = (license ?? "").Trim();
            if (!ModerationRules.ValidLicense(license)) return false;
            if (GetResourceKvpString(BanPrefix + license) == null) return false;
            DeleteResourceKvp(BanPrefix + license);
            AddAction(by ?? "sistema", "admin:unban", license);
            return true;
        }

        private static string BanMessage(BanEntry b)
            => L.T("Sei bannato: {0}{1}", b.Reason, (b.Permanent ? L.T(" (permanente)") : L.T(" (fino al {0} UTC)", LedgerBook.FormatTime(b.Expires))));

        private void DropBanned(string license, string message)
        {
            // Anche chi non ha ancora una sessione, e chi e' bannato per Steam o Discord invece che per licenza.
            foreach (var p in Players.Where(p => IdsOf(p.Handle).Contains(license)).ToArray()) p.Drop(message);
        }

        private void SweepExpiredBans()
        {
            var keys = new List<string>();
            int h = StartFindKvp(BanPrefix);
            if (h == -1) return;
            string k;
            while (!string.IsNullOrEmpty(k = FindKvp(h))) keys.Add(k);
            EndFindKvp(h);
            long now = LedgerBook.UnixNow();
            foreach (string key in keys)
            {
                var ban = BanEntry.Parse(GetResourceKvpString(key));
                if (ban == null || ban.Active(now)) continue;
                DeleteResourceKvp(key);
                AddAction("sistema", "ban:scaduto", ban.License);
                Log(L.T("ban scaduto rimosso: {0}", ban.License));
            }
        }

        private List<BanEntry> ActiveBans()
        {
            var list = new List<BanEntry>();
            int h = StartFindKvp(BanPrefix);
            if (h == -1) return list;
            string k;
            long now = LedgerBook.UnixNow();
            while (!string.IsNullOrEmpty(k = FindKvp(h)))
            {
                var ban = BanEntry.Parse(GetResourceKvpString(k));
                if (ban != null && ban.Active(now)) list.Add(ban);
            }
            EndFindKvp(h);
            return list.OrderByDescending(b => b.Created).ToList();
        }

        private IDictionary<string, object> BanInfo(BanEntry b) => new Dictionary<string, object>
        {
            { "license", b.License }, { "reason", b.Reason }, { "created", b.Created }, { "expires", b.Expires }, { "permanent", b.Permanent }, { "by", b.By },
        };

        private string BansJson()
        {
            SweepExpiredBans();
            return Json.Obj("now", LedgerBook.UnixNow(), "bans", Json.Arr(ActiveBans().Select(b => Json.Obj("license", b.License, "reason", b.Reason,
                "created", b.Created, "when", LedgerBook.FormatTime(b.Created), "expires", b.Expires, "expiresWhen", b.Permanent ? "" : LedgerBook.FormatTime(b.Expires),
                "permanent", b.Permanent, "by", b.By))));
        }

        private string AdminBanRpc(Session admin, string text, long n)
        {
            var p = (text ?? "").Split(new[] { '|' }, 2);
            if (p.Length < 2 || !int.TryParse(p[0], out int days)) throw new UserError(L.T("Servono durata e motivo"));
            int id = (int)Math.Max(0, Math.Min(65535, n));
            if (id == admin.Id) throw new UserError(L.T("Non puoi bannare te stesso"));
            string license = null;
            if (_sessions.TryGetValue(id, out var target) && target != null) license = target.Key;
            else if (Srv.Online(id)) license = GetPlayerIdentifierByType(Players[id].Handle, "license");
            if (!ModerationRules.ValidLicense(license)) throw new UserError(L.T("Giocatore non trovato"));
            var ban = CreateBan(license, days, p[1], admin.Cid);
            if (ban == null) throw new UserError(L.T("Motivo o durata non validi"));
            DropBanned(license, BanMessage(ban));
            return BansJson();
        }

        private void CmdBan(int src, List<object> args)
        {
            if (args.Count < 2) { Fail(L.T("Uso: ban <id|licenza> [giorni, 0 = permanente] <motivo>")); return; }
            string who = (args[0] ?? "").ToString().Trim();
            int days = BanDaysDefault, next = 1;
            if (args.Count > 2 && int.TryParse((args[1] ?? "").ToString(), out int d)) { days = Math.Max(0, Math.Min(3650, d)); next = 2; }
            string reason = string.Join(" ", args.Skip(next).Select(x => (x ?? "").ToString()));
            string license = null;
            Session target = null;
            if (int.TryParse(who, out int id) && _sessions.TryGetValue(id, out target) && target != null) license = target.Key;
            else if (ModerationRules.ValidLicense(who)) license = AccessRules.NormalId(who) ?? who;
            if (license == null) { Fail(L.T("Giocatore o licenza non trovata: {0}", who)); return; }
            if (src > 0 && IdsOf(Players[src].Handle).Contains(license)) { Fail(L.T("Non puoi bannare te stesso")); return; }
            var ban = CreateBan(license, days, reason, Who(src));
            if (ban == null) { Fail(L.T("Uso: ban <id|licenza> [giorni, 0 = permanente] <motivo>")); return; }
            DropBanned(license, BanMessage(ban));
            Log(L.T("ban: {0} ({1}) {2}", license, (ban.Permanent ? L.T("permanente") : L.T("{0} giorni", days)), ban.Reason));
        }

        private void CmdUnban(int src, List<object> args)
        {
            if (args.Count < 1) { Fail(L.T("Uso: unban <licenza>")); return; }
            string license = (args[0] ?? "").ToString().Trim();
            if (UnbanLicense(license, Who(src))) Log(L.T("ban rimosso: {0}", license)); else Fail(L.T("ban non trovato: {0}", license));
        }

        private void CmdBans()
        {
            var bans = ActiveBans();
            Log(L.T("ban attivi: {0}", bans.Count));
            foreach (var b in bans) Log(b.License + " | " + b.Reason + " | " + (b.Permanent ? L.T("permanente") : L.T("fino al {0} UTC", LedgerBook.FormatTime(b.Expires))) + " | " + b.By);
        }

        // ------------------------------------------------------------------ accessi e personaggi
        private void AddAccess(string license, string name, string result, string detail)
        {
            _access.Add(license ?? "", name ?? "", result ?? "", detail ?? "", LedgerBook.UnixNow(), AccessCap);
            SetResourceKvpNoSync(AccessKey, _access.Pack());
        }

        private void AddRecent(string cid, string name, string license, int slot)
        {
            _recent.Add(cid ?? "", name ?? "", license ?? "", slot, LedgerBook.UnixNow(), RecentCap);
            SetResourceKvpNoSync(RecentKey, _recent.Pack());
        }

        // ------------------------------------------------------------------ segnalazioni
        private void AddReport(Session s, string text)
        {
            if (!ModerationRules.CleanText(text, 200, out string clean) || clean.Length < 3)
            {
                Ui.Notify(Players[s.Id], "warn", L.T("Scrivi il motivo: /report <testo>"));
                return;
            }
            var r = new Report { Id = ++_reportSeq, ReporterCid = s.Cid, ReporterName = s.CharName, Text = clean, Created = LedgerBook.UnixNow(), State = Report.Open };
            _reports[r.Id] = r;
            SetResourceKvp(ReportPrefix + r.Id, r.Pack());
            _feedbackDirty = true;
            AddAction(s.Cid, "report:aperto", "#" + r.Id + " " + clean);
            Ui.Notify(Players[s.Id], "ok", L.T("Segnalazione #{0} inviata agli amministratori", r.Id));
            foreach (var o in _sessions.Values.Where(o => o.Slot >= 0 && o.Id != s.Id).ToArray())
                if (Perms.Has(o.Id, AdminPerms.Reports)) Ui.Notify(Players[o.Id], "warn", L.T("Segnalazione #{0} da {1}: {2}", r.Id, s.CharName, clean));
            TriggerEvent("nexo:reportCreated", s.Id, r.Id, s.Cid, clean);
        }

        private IDictionary<string, object> ReportInfo(Report r) => new Dictionary<string, object>
        {
            { "id", r.Id }, { "reporterCid", r.ReporterCid }, { "reporterName", r.ReporterName }, { "text", r.Text }, { "created", r.Created },
            { "when", LedgerBook.FormatTime(r.Created) }, { "state", r.State }, { "closedBy", r.ClosedBy }, { "closedAt", r.ClosedAt },
            { "closedWhen", r.ClosedAt > 0 ? LedgerBook.FormatTime(r.ClosedAt) : "" }, { "note", r.Note },
        };

        private string ReportList(int limit, string filter)
        {
            var rows = _reports.Values.Where(r => string.IsNullOrEmpty(filter) || (r.ReporterCid + " " + r.ReporterName + " " + r.Text + " " + r.Note).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(r => r.State == Report.Open ? 0 : 1).ThenByDescending(r => r.Id).Take(limit)
                .Select(r => Json.Obj("id", r.Id, "reporterCid", r.ReporterCid, "reporterName", r.ReporterName, "text", r.Text, "created", r.Created,
                    "when", LedgerBook.FormatTime(r.Created), "state", r.State, "closedBy", r.ClosedBy, "closedAt", r.ClosedAt,
                    "closedWhen", r.ClosedAt > 0 ? LedgerBook.FormatTime(r.ClosedAt) : "", "note", r.Note)).ToList();
            return Json.Obj("open", _reports.Values.Count(r => r.State == Report.Open), "reports", Json.Arr(rows));
        }

        private string ReportClose(Session admin, int id, string note)
        {
            if (!_reports.TryGetValue(id, out var r)) throw new UserError(L.T("Segnalazione non trovata"));
            if (r.State == Report.Closed) throw new UserError(L.T("Segnalazione già chiusa"));
            string cleanNote = "";
            if (!string.IsNullOrWhiteSpace(note)) ModerationRules.CleanText(note, 200, out cleanNote);
            r.State = Report.Closed;
            r.ClosedBy = admin.Cid;
            r.ClosedAt = LedgerBook.UnixNow();
            r.Note = cleanNote ?? "";
            SetResourceKvp(ReportPrefix + r.Id, r.Pack());
            _feedbackDirty = true;
            AddAction(admin.Cid, "report:chiuso", "#" + r.Id + (r.Note.Length > 0 ? " " + r.Note : ""));
            var reporter = OnlineByCid(r.ReporterCid);
            if (reporter != null) Ui.Notify(Players[reporter.Id], "ok", L.T("La tua segnalazione #{0} è stata chiusa", r.Id));
            return ReportList(50, null);
        }
    }
}
