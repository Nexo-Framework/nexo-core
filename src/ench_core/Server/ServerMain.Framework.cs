using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Strumenti comuni del framework (M1): conti società, registro movimenti, registro azioni,
    /// app del telefono, notifiche e misura del KVP. Formati e chiavi in docs/DATA_AND_CONFIG.md.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string AccountPrefix = "account:", LedgerKey = "ledger", ActionsKey = "actions", PhonePrefix = "phone:";

        private readonly Dictionary<string, long> _societies = new Dictionary<string, long>();
        private readonly Dictionary<string, PhoneApp> _phoneApps = new Dictionary<string, PhoneApp>();
        private LedgerBook _ledger = new LedgerBook();
        private ActionBook _actions = new ActionBook();

        private int LedgerCap { get { int n = GetConvarInt("ench_ledger_cap", 200); return Math.Max(10, Math.Min(LedgerBook.MaxCap, n)); } }
        private int ActionsCap { get { int n = GetConvarInt("ench_log_cap", 300); return Math.Max(10, Math.Min(ActionBook.MaxCap, n)); } }

        private void AddFramework()
        {
            _rpc["admin:ledger"] = (s, text, n) => _ledger.ToJson(LimitOf(n), text);
            _rpc["admin:log"] = (s, text, n) => _actions.ToJson(LimitOf(n), text);
            OnServer.Local(EventHandlers, Ev.LAudit, a => AddAction(a.Str(0), a.Str(1), a.Str(2)));
            Cmd.Add("movimenti|transactions", new Action<int, List<object>, string>((src, args, raw) => PrintLedger(args)), true);
            Cmd.Add("azioni|actions", new Action<int, List<object>, string>((src, args, raw) => PrintActions(args)), true);
            Cmd.Add("kvp", new Action<int, List<object>, string>((src, args, raw) => On.Try("kvp", () => PrintKvp())), true);
        }

        private void LoadFramework()
        {
            _ledger = LedgerBook.Parse(GetResourceKvpString(LedgerKey));
            _actions = ActionBook.Parse(GetResourceKvpString(ActionsKey));
            _societies.Clear();
            int h = StartFindKvp(AccountPrefix);
            if (h != -1)
            {
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(h)))
                {
                    string acc = k.Substring(AccountPrefix.Length);
                    if (Accounts.IsSociety(acc) && Accounts.Unpack(GetResourceKvpString(k), out long bal)) _societies[Accounts.JobOf(acc)] = bal;
                }
                EndFindKvp(h);
            }
            _phoneApps.Clear();
            h = StartFindKvp(PhonePrefix);
            if (h != -1)
            {
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(h)))
                {
                    var app = PhoneApps.Unpack(GetResourceKvpString(k));
                    if (app != null && PhonePrefix + app.Id == k) _phoneApps[app.Id] = app;
                    else Log(L.T("app del telefono non valida in {0}, ignorata", k));
                }
                EndFindKvp(h);
            }
            PublishPhoneApps();
        }

        private void AddFrameworkApi()
        {
            Export("GetMoney", new Func<object, object, object>((id, account) =>
            {
                string acc = account as string;
                if (!Accounts.Valid(acc)) return -1L;
                if (Accounts.IsSociety(acc)) return SocietyBalance(Accounts.JobOf(acc));
                var s = Find(id);
                return s == null ? -1L : (acc == Accounts.Cash ? s.Cash : s.Bank);
            }));
            Export("GetMoneyOffline", new Func<object, object, object>((cid, account) =>
            {
                string acc = account as string;
                if (!Accounts.Valid(acc)) return -1L;
                var c = ByCid(cid as string);
                if (c == null) return -1L;
                if (Accounts.IsSociety(acc)) return SocietyBalance(Accounts.JobOf(acc));
                return acc == Accounts.Cash ? c.Cash : c.Bank;
            }));

            // --- permessi (M1.3)
            Export("HasJob", new Func<object, object, bool>((id, job) => { var s = Find(id); return s != null && Perms.HasJob(s.Id, job as string); }));
            Export("HasGrade", new Func<object, object, object, bool>((id, job, grade) => { var s = Find(id); return s != null && Perms.HasGrade(s.Id, job as string, (int)Conv.Long(grade)); }));
            Export("IsBoss", new Func<object, bool>(id => { var s = Find(id); return s != null && Perms.IsBoss(s.Id); }));
            Export("OnDuty", new Func<object, bool>(id => { var s = Find(id); return s != null && Perms.OnDuty(s.Id); }));
            Export("IsAdmin", new Func<object, bool>(id => { var s = Find(id); return s != null && Perms.IsAdmin(s.Id); }));

            // --- notifiche, registro azioni, app del telefono
            Export("Notify", new Func<object, object, object, bool>((id, kind, text) =>
            {
                var s = Find(id);
                string k = kind as string ?? "info", t = (text as string ?? "").Trim();
                if (s == null || t.Length == 0 || t.Length > 240) return false;
                if (k != "info" && k != "ok" && k != "warn" && k != "error" && k != "money") k = "info";
                PushNotice(s.Cid, k, t);
                return true;
            }));
            Export("LogAction", new Func<object, object, object, bool>((who, action, detail) =>
            {
                string a = (action as string ?? "").Trim();
                if (a.Length == 0) return false;
                AddAction(who as string ?? "sistema", a, detail as string ?? "");
                return true;
            }));
            Export("RegisterPhoneApp", new Func<object, object, object, object, object, object, bool>((id, label, icon, color, rpc, modes) =>
            {
                var app = PhoneApps.Create(id as string, label as string, icon as string, color as string, rpc as string, modes as string);
                if (app == null || (!_phoneApps.ContainsKey(app.Id) && _phoneApps.Count >= PhoneApps.MaxApps)) return false;
                _phoneApps[app.Id] = app;
                SetResourceKvp(PhonePrefix + app.Id, PhoneApps.Pack(app));
                PublishPhoneApps();
                return true;
            }));
            Export("UnregisterPhoneApp", new Func<object, bool>(id =>
            {
                string key = (id as string ?? "").Trim();
                if (!_phoneApps.Remove(key)) return false;
                DeleteResourceKvp(PhonePrefix + key);
                PublishPhoneApps();
                return true;
            }));

            // --- registri e misura del KVP (M1.2, M1.5, M1.6)
            Export("GetLedger", new Func<object, object, object>((filter, limit) => _ledger.Newest(LimitOf(limit), filter as string)
                .Select(e => (object)new Dictionary<string, object>
                {
                    { "seq", e.Seq }, { "time", e.Time }, { "when", LedgerBook.FormatTime(e.Time) }, { "who", e.Who }, { "account", e.Account },
                    { "amount", e.Amount }, { "after", e.After }, { "why", e.Why }, { "other", e.Other },
                }).ToList()));
            Export("GetActions", new Func<object, object, object>((filter, limit) => _actions.Newest(LimitOf(limit), filter as string)
                .Select(e => (object)new Dictionary<string, object>
                {
                    { "seq", e.Seq }, { "time", e.Time }, { "when", LedgerBook.FormatTime(e.Time) }, { "who", e.Who }, { "action", e.Action }, { "detail", e.Detail },
                }).ToList()));
            Export("GetStorageStats", new Func<object>(() => MeasureKvp()));
        }

        private static int LimitOf(object v)
        {
            long n = Conv.Long(v);
            return n <= 0 ? 50 : (int)Math.Min(500, n);
        }

        // ------------------------------------------------------------------ registri
        /// <summary>Segna un movimento di denaro nel registro (M1.2).</summary>
        private void RecordMoney(string who, string account, long amount, long after, string why, string other = null)
        {
            if (amount == 0) return;
            _ledger.Add(who, account, amount, after, why, other, LedgerBook.UnixNow(), LedgerCap);
            SetResourceKvpNoSync(LedgerKey, _ledger.Pack());
        }

        /// <summary>Segna un'azione nel registro azioni/moderazione (M1.5).</summary>
        private void AddAction(string who, string action, string detail)
        {
            if (string.IsNullOrEmpty(action) || action.Trim().Length == 0) return;
            _actions.Add(who ?? "", action, detail ?? "", LedgerBook.UnixNow(), ActionsCap);
            SetResourceKvpNoSync(ActionsKey, _actions.Pack());
            Print(L.T("[azione] {0} | {1}{2}", (who ?? ""), L.T(action), (string.IsNullOrEmpty(detail) ? "" : " | " + detail)));
        }

        private static void CommandArgs(List<object> args, out string filter, out int limit)
        {
            filter = "";
            limit = 50;
            foreach (var arg in args)
            {
                string t = arg == null ? "" : arg.ToString();
                if (int.TryParse(t, out int n) && n > 0) limit = Math.Min(500, n);
                else filter = t;
            }
        }

        private void PrintLedger(List<object> args)
        {
            CommandArgs(args, out string filter, out int limit);
            var rows = _ledger.Newest(limit, filter).ToList();
            Log(L.T("movimenti: {0}{1}", rows.Count, (filter.Length > 0 ? L.T(" (filtro {0})", filter) : "")));
            foreach (var e in rows)
                Log(L.T("movimento #{0} {1} {2} {3} {4}{5} -> {6} | {7}{8}", e.Seq, LedgerBook.FormatTime(e.Time), e.Who, e.Account, (e.Amount >= 0 ? "+" : ""), e.Amount, e.After, e.Why, (string.IsNullOrEmpty(e.Other) ? "" : " | " + e.Other)));
        }

        private void PrintActions(List<object> args)
        {
            CommandArgs(args, out string filter, out int limit);
            var rows = _actions.Newest(limit, filter).ToList();
            Log(L.T("azioni: {0}{1}", rows.Count, (filter.Length > 0 ? L.T(" (filtro {0})", filter) : "")));
            foreach (var e in rows)
                Log(L.T("azione #{0} {1} {2} | {3}{4}", e.Seq, LedgerBook.FormatTime(e.Time), e.Who, L.T(e.Action), (string.IsNullOrEmpty(e.Detail) ? "" : " | " + e.Detail)));
        }

        // ------------------------------------------------------------------ app del telefono
        private void PublishPhoneApps()
        {
            string json = Json.Arr(_phoneApps.Values.OrderBy(a => a.Id).Select(a => Json.Obj(
                "id", a.Id, "label", a.Label, "icon", a.Icon, "color", a.Color, "rpc", a.Rpc, "modes", a.Modes))).Text;
            GlobalState.Set(Ev.GlobalPhoneApps, json, false);
        }

        // ------------------------------------------------------------------ misura del KVP (M1.6)
        /// <summary>Numero di chiavi, dimensione in caratteri, chiave più grande e tempi di scrittura/flush/lettura di una prova da 4 KB.</summary>
        private IDictionary<string, object> MeasureKvp()
        {
            int keys = 0;
            long chars = 0, biggestChars = 0;
            string biggestKey = "";
            int h = StartFindKvp("");
            if (h != -1)
            {
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(h)))
                {
                    string v = GetResourceKvpString(k) ?? "";
                    keys++;
                    chars += k.Length + v.Length;
                    if (v.Length > biggestChars) { biggestChars = v.Length; biggestKey = k; }
                }
                EndFindKvp(h);
            }
            const string Probe = "probe:kvp";
            string payload = new string('x', 4096);
            long t0 = GetGameTimer();
            SetResourceKvp(Probe, payload);
            long t1 = GetGameTimer();
            FlushResourceKvp();
            long t2 = GetGameTimer();
            string back = GetResourceKvpString(Probe);
            long t3 = GetGameTimer();
            DeleteResourceKvp(Probe);
            FlushResourceKvp();
            long t4 = GetGameTimer();
            return new Dictionary<string, object>
            {
                { "keys", keys }, { "chars", chars }, { "biggestKey", biggestKey }, { "biggestChars", biggestChars },
                { "probeChars", back == payload ? payload.Length : 0 },
                { "writeMs", t1 - t0 }, { "flushMs", t2 - t1 }, { "readMs", t3 - t2 }, { "deleteMs", t4 - t3 },
            };
        }

        private void PrintKvp()
        {
            var s = MeasureKvp();
            Log(L.T("kvp: {0} chiavi, {1} caratteri, piu' grande {2} ({3}) | prova 4 KB: scrittura {4} ms, flush {5} ms, lettura {6} ms, cancellazione {7} ms", s["keys"], s["chars"], s["biggestKey"], s["biggestChars"], s["writeMs"], s["flushMs"], s["readMs"], s["deleteMs"]));
        }
    }
}
