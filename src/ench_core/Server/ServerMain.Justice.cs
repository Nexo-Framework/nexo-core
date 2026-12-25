using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Polizia, arresto, carcere e multe (M4). Regole pure in Logic/Justice.cs; permessi dal flag
    /// `poteri = polizia` di lavori.cfg (pubblicato in ench_jobroles); stato del carcere nella sessione,
    /// pena rimasta in KVP jail:&lt;cid&gt;: uscire dal gioco la mette in pausa, non la cancella.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const int JailBucketBase = 8000;
        private const string JailPrefix = "jail:";
        private const float PoliceReach = 6f;

        private int JailSecondsDefault { get { return Math.Max(JusticeRules.MinSeconds, Math.Min(JusticeRules.MaxSeconds, GetConvarInt("ench_jail_seconds", 300))); } }
        private int FineMax { get { return Math.Max(1, Math.Min((int)JusticeRules.MaxFine, GetConvarInt("ench_fine_max", 1000))); } }

        private Place JailSpot
        {
            get
            {
                if (Place.TryParse(GetConvar("ench_jail_spot", "402.9,-996.8,-99.0,180"), out var p)) return p;
                return new Place { X = 402.9f, Y = -996.8f, Z = -99f, H = 180f };
            }
        }

        private void AddJusticeRpc()
        {
            _rpc["police:info"] = (s, text, n) => PoliceInfo(s);
            _rpc["police:arrest"] = (s, text, n) => { ArrestRpc(s, text, n); return PoliceInfo(s); };
            _rpc["police:release"] = (s, text, n) => { ReleaseRpc(s, n); return PoliceInfo(s); };
            _rpc["police:fine"] = (s, text, n) => { FineRpc(s, text, n); return PoliceInfo(s); };
            Cmd.Add("scarcera|release", new Action<int, List<object>, string>((src, args, raw) => On.Try("scarcera", () =>
            {
                if (args.Count < 1 || !int.TryParse(args[0].ToString(), out int id) || !_sessions.TryGetValue(id, out var t) || !t.Jailed) { Fail(L.T("Uso: scarcera <id> (deve essere in cella)")); return; }
                ReleasePlayer(t, null, L.T("scarcera admin"));
                Log(L.T("scarcerato: {0}", t.CharName));
            })), true);
        }

        private void AddJusticeApi()
        {
            Export("IsPolice", new Func<object, bool>(id => { var s = Find(id); return s != null && Perms.HasPolice(s.Id); }));
            Export("GetJail", new Func<object, object>(id =>
            {
                var s = Find(id);
                if (s == null) return null;
                return new Dictionary<string, object>
                {
                    { "id", s.Id }, { "jailed", s.Jailed }, { "left", JailLeft(s) }, { "total", s.Jailed ? s.JailTotal : 0 },
                    { "reason", s.Jailed ? s.JailReason : "" }, { "by", s.Jailed ? s.JailByCid : "" }, { "byGrade", s.Jailed ? s.JailByGrade : 0 },
                };
            }));
        }

        private static int JailLeft(Session s)
            => s.Jailed ? (int)Math.Max(0, Math.Ceiling((s.JailUntil - GetGameTimer()) / 1000.0)) : 0;

        private bool CanPolice(Session s, out string why)
        {
            why = null;
            if (!Ev.IsRp(s.Mode)) why = L.T("La polizia è attiva solo nel Full RP e nel Semi RP");
            else if (!s.Alive) why = L.T("Non puoi farlo adesso");
            else if (s.Jailed) why = L.T("Sei in cella");
            else if (!Perms.HasPolice(s.Id)) why = L.T("Solo gli agenti di polizia possono farlo");
            else if (!Perms.OnDuty(s.Id)) why = L.T("Devi essere in turno");
            return why == null;
        }

        private Session OtherSession(Session s, long n)
        {
            int id = (int)Math.Max(0, Math.Min(65535, n));
            if (id == s.Id || !_sessions.TryGetValue(id, out var t) || t.Slot < 0) throw new UserError(L.T("Giocatore non trovato"));
            return t;
        }

        private string PoliceInfo(Session s)
        {
            bool open = CanPolice(s, out string why);
            var near = new List<string>();
            if (open)
            {
                var me = PlayerPlace(s.Id);
                bool admin = Perms.Has(s.Id, AdminPerms.Moderation);
                foreach (var x in _sessions.Values.Where(o => o.Slot >= 0 && o.Id != s.Id && o.Mode == s.Mode)
                    .Select(o => new { S = o, D = PlayerPlace(o.Id).Distance(me) }).Where(x => x.D <= 25f).OrderBy(x => x.D))
                {
                    near.Add(Json.Obj("id", x.S.Id, "name", x.S.CharName, "distance", (int)Math.Round(x.D), "near", x.D <= PoliceReach,
                        "jailed", x.S.Jailed, "jailLeft", JailLeft(x.S), "canRelease", x.S.Jailed && (admin || JusticeRules.CanEarlyRelease(s.Grade, x.S.JailByGrade))));
                }
            }
            var role = Perms.Roles().Get(s.Job ?? "");
            string jobLabel = role != null && !string.IsNullOrEmpty(role.Label) ? role.Label : (s.Job ?? "");
            return Json.Obj("open", open, "why", why, "duty", Perms.OnDuty(s.Id), "job", s.Job ?? "", "jobLabel", jobLabel,
                "jailed", s.Jailed, "jailLeft", JailLeft(s), "jailTotal", s.Jailed ? s.JailTotal : 0, "jailReason", s.Jailed ? s.JailReason : "",
                "near", Json.Arr(near));
        }

        private void ArrestRpc(Session s, string text, long n)
        {
            if (!CanPolice(s, out string why)) throw new UserError(why);
            var target = OtherSession(s, n);
            if (target.Jailed) throw new UserError(L.T("È già in cella"));
            if (!target.Alive) throw new UserError(L.T("È a terra: prima rianimalo"));
            if (target.Mode != s.Mode) throw new UserError(L.T("Il giocatore non è qui"));
            if (PlayerPlace(target.Id).Distance(PlayerPlace(s.Id)) > PoliceReach) throw new UserError(L.T("Il giocatore deve essere vicino a te"));
            var p = (text ?? "").Trim().Split(new[] { '|' }, 2);
            int sec = 0;
            string reasonRaw = p.Length == 2 ? p[1] : p[0];
            if (p.Length == 2) int.TryParse(p[0], out sec);
            int seconds = JusticeRules.ClampSeconds(sec, JailSecondsDefault);
            if (!ModerationRules.CleanText(reasonRaw, 160, out string reason) || reason.Length < 2) reason = L.T("Arresto");
            JailPlayer(target, s, seconds, reason);
        }

        private void JailPlayer(Session target, Session by, int seconds, string reason)
        {
            var pos = Srv.Position(target.Id);
            target.JailReturn = new Place { X = pos.X, Y = pos.Y, Z = pos.Z, H = 0f };
            if (!string.IsNullOrEmpty(target.HouseInside)) // arrestato in casa: dopo la pena si riparte dalla porta
            {
                var home = _houseBook.Get(target.HouseInside);
                if (home != null) target.JailReturn = home.Door;
                target.HouseInside = "";
            }
            target.JailTotal = seconds;
            target.JailReason = reason;
            target.JailByCid = by == null ? "console" : by.Cid;
            target.JailByGrade = by == null ? 99 : by.Grade;
            EnterCell(target, seconds);
            SaveJail(target, true);
            Ui.Notify(Players[target.Id], "warn", L.T("Arrestato: {0} in cella — {1}", JusticeRules.Remaining(seconds), reason));
            AddAction(target.Cid, "carcere:arresto", L.T("{0} ({1}s) da {2}", reason, seconds, (by == null ? "sistema" : by.Cid)));
            TriggerEvent("nexo:playerJailed", target.Id, seconds, reason, by == null ? 0 : by.Id);
        }

        /// <summary>Chiude in cella per i secondi indicati: motivo, totale e ritorno sono già nella sessione.</summary>
        private void EnterCell(Session target, int seconds)
        {
            Player p = Players[target.Id];
            target.Jailed = true;
            target.JailUntil = GetGameTimer() + (long)seconds * 1000L;
            CloseStash(target);
            foreach (string w in target.Held.ToArray())
            {
                target.Held.Remove(w);
                p.TriggerEvent(Ev.CWeapon, w, -1);
            }
            PublishBags(target);
            var spot = JailSpot;
            SetPlayerRoutingBucket(p.Handle, JailBucketBase + target.Id);
            p.TriggerEvent(Ev.CJail, true, spot.X, spot.Y, spot.Z, spot.H, seconds, target.JailReason);
            TriggerEvent(Ev.LJail, Token.Get(), target.Id);
        }

        private static void SaveJail(Session s, bool now)
        {
            int left = JailLeft(s);
            if (left < 1) return; // il rilascio arriva al prossimo secondo
            string text = new JailRecord { Left = left, Total = Math.Max(left, s.JailTotal), ByGrade = s.JailByGrade, ByCid = s.JailByCid, Reason = s.JailReason, Return = s.JailReturn.ToString() }.Pack();
            if (now) SetResourceKvp(JailPrefix + s.Cid, text);
            else SetResourceKvpNoSync(JailPrefix + s.Cid, text);
        }

        private static void ClearJail(Session s)
        {
            s.Jailed = false;
            s.JailUntil = 0;
            s.JailTotal = 0;
            s.JailReason = "";
            s.JailByCid = "";
            s.JailByGrade = 0;
        }

        /// <summary>Esce dall'RP mentre è in cella (disconnessione o modalità spenta): la pena si ferma e riprende al rientro in città.</summary>
        private void SuspendJail(Session s)
        {
            if (!s.Jailed) return;
            if (JailLeft(s) < 1) DeleteResourceKvp(JailPrefix + s.Cid);
            else SaveJail(s, true);
            var ret = s.JailReturn;
            ClearJail(s);
            if (!s.Leaving)
            {
                Players[s.Id].TriggerEvent(Ev.CJail, false, ret.X, ret.Y, ret.Z, ret.H, 0, "");
                PublishBags(s);
            }
            TriggerEvent("nexo:playerReleased", s.Id, s.Leaving ? L.T("disconnesso") : L.T("modalità chiusa"), 0);
        }

        /// <summary>Appena entrato in città: se deve ancora scontare una pena torna in cella per il tempo rimasto.</summary>
        private void ResumeJail(Session s)
        {
            if (s.Jailed) return;
            string text = GetResourceKvpString(JailPrefix + s.Cid);
            if (string.IsNullOrEmpty(text)) return;
            var r = JailRecord.Parse(text);
            if (r == null) { Log(L.T("pena non valida in {0}{1}, ignorata", JailPrefix, s.Cid)); DeleteResourceKvp(JailPrefix + s.Cid); return; }
            if (!Place.TryParse(r.Return, out var ret))
            {
                var pos = Srv.Position(s.Id);
                ret = new Place { X = pos.X, Y = pos.Y, Z = pos.Z, H = 0f };
            }
            s.JailReturn = ret;
            s.JailTotal = r.Total;
            s.JailReason = r.Reason;
            s.JailByCid = r.ByCid;
            s.JailByGrade = r.ByGrade;
            EnterCell(s, r.Left);
            Ui.Notify(Players[s.Id], "warn", L.T("Devi ancora scontare {0} in cella — {1}", JusticeRules.Remaining(r.Left), r.Reason));
            AddAction(s.Cid, "carcere:ripresa", L.T("{0} ({1}s rimasti)", r.Reason, r.Left));
            TriggerEvent("nexo:playerJailed", s.Id, r.Left, r.Reason, 0);
        }

        private void ReleaseRpc(Session s, long n)
        {
            var target = OtherSession(s, n);
            if (!target.Jailed) throw new UserError(L.T("Non è in cella"));
            bool admin = Perms.Has(s.Id, AdminPerms.Moderation);
            if (!admin)
            {
                if (!CanPolice(s, out string why)) throw new UserError(why);
                if (target.Mode != s.Mode) throw new UserError(L.T("Il giocatore non è qui"));
                if (!JusticeRules.CanEarlyRelease(s.Grade, target.JailByGrade)) throw new UserError(L.T("Serve un grado superiore a chi lo ha arrestato"));
            }
            ReleasePlayer(target, s, admin ? L.T("scarcerazione da admin") : L.T("scarcerazione anticipata"));
        }

        private void ReleasePlayer(Session target, Session by, string why)
        {
            if (!target.Jailed) return;
            ClearJail(target);
            DeleteResourceKvp(JailPrefix + target.Cid);
            Player p = Players[target.Id];
            int bucket = target.Mode == Ev.RpFull ? FullRpBucket : target.Mode == Ev.RpSemi ? SemiRpBucket : LobbyBucket;
            SetPlayerRoutingBucket(p.Handle, bucket);
            var ret = target.JailReturn;
            p.TriggerEvent(Ev.CJail, false, ret.X, ret.Y, ret.Z, ret.H, 0, "");
            PublishBags(target);
            Ui.Notify(p, "ok", L.T("Sei stato rilasciato{0} ({1})", (by != null && by.Id != target.Id ? L.T(" da {0}", by.CharName) : ""), why));
            AddAction(target.Cid, "carcere:rilascio", why + (by != null ? L.T(" da {0}", by.Cid) : ""));
            TriggerEvent("nexo:playerReleased", target.Id, why, by == null ? 0 : by.Id);
        }

        private void FineRpc(Session s, string text, long n)
        {
            if (!CanPolice(s, out string why)) throw new UserError(why);
            var target = OtherSession(s, n);
            if (!target.Alive) throw new UserError(L.T("È a terra: prima rianimalo"));
            if (target.Mode != s.Mode) throw new UserError(L.T("Il giocatore non è qui"));
            if (PlayerPlace(target.Id).Distance(PlayerPlace(s.Id)) > PoliceReach) throw new UserError(L.T("Il giocatore deve essere vicino a te"));
            var p = (text ?? "").Split(new[] { '|' }, 2);
            if (p.Length < 2 || !long.TryParse(p[0], out long amount) || !JusticeRules.ValidFine(amount, FineMax))
                throw new UserError(L.T("Importo della multa non valido (1..{0})", FineMax));
            if (!ModerationRules.CleanText(p[1], 80, out string reason)) throw new UserError(L.T("Scrivi il motivo della multa"));
            int id = AddInvoice(target.Cid, s.Job, s.Cid, amount, reason, InvoiceDays);
            if (id <= 0) throw new UserError(L.T("Multa non valida"));
            AddAction(s.Cid, "multa:emessa", L.T("#{0} a {1} ${2} {3}", id, target.Cid, amount, reason));
            Ui.Notify(Players[s.Id], "ok", L.T("Multa #{0} emessa: ${1} a {2}", id, amount, target.CharName));
        }
    }
}
