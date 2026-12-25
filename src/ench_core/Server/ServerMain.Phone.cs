using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Telefono completo (M7): messaggi tra personaggi con storico a tetto e antispam, rubrica, centro notifiche
    /// con badge (State Bag msgunread/noticesunread) e squillo di chiamata per risorse voce esterne.
    /// Regole e formati KVP in Logic/Phone.cs; qui RPC, KVP, avvisi e registri.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string MsgPrefix = "messages:", ContactPrefix = "contacts:", NoticePrefix = "notices:";
        private const int CallIntervalMs = 10000;

        private readonly Dictionary<string, MessageBook> _msgBooks = new Dictionary<string, MessageBook>();
        private readonly Dictionary<string, ContactBook> _contactBooks = new Dictionary<string, ContactBook>();
        private readonly Dictionary<string, NoticeBook> _noticeBooks = new Dictionary<string, NoticeBook>();
        private readonly Dictionary<int, List<long>> _msgTimes = new Dictionary<int, List<long>>();
        private readonly Dictionary<int, long> _lastCall = new Dictionary<int, long>();

        private int MsgCap { get { return MessageRules.ClampCap(GetConvarInt("ench_msg_cap", MessageRules.DefaultCap)); } }
        private int NoticeCap { get { return MessageRules.ClampNoticeCap(GetConvarInt("ench_notice_cap", MessageRules.DefaultNoticeCap)); } }

        private void AddPhoneRpc()
        {
            _rpc["msg:inbox"] = (s, text, n) => MsgInbox(s);
            _rpc["msg:chat"] = (s, text, n) => MsgChat(s, text, true);
            _rpc["msg:send"] = (s, text, n) => MsgSend(s, text);
            _rpc["contact:list"] = (s, text, n) => ContactList(s);
            _rpc["contact:add"] = (s, text, n) => { ContactAdd(s, text); return ContactList(s); };
            _rpc["contact:remove"] = (s, text, n) => { ContactRemove(s, text); return ContactList(s); };
            _rpc["phone:call"] = (s, text, n) => { PhoneCall(s, text); return "{}"; };
            _rpc["phone:notices"] = (s, text, n) => NoticeList(s);
            _rpc["phone:noticesRead"] = (s, text, n) => { NoticeRead(s, n); return NoticeList(s); };
        }

        private void LoadPhone()
        {
            _msgBooks.Clear();
            _contactBooks.Clear();
            _noticeBooks.Clear();
            int h = StartFindKvp(MsgPrefix);
            if (h != -1)
            {
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(h)))
                {
                    string owner = k.Substring(MsgPrefix.Length);
                    var book = MessageBook.Parse(GetResourceKvpString(k), MsgCap);
                    if (!MessageRules.ValidCid(owner) || (book.Seq == 0 && book.Entries.Count == 0)) { Log(L.T("messaggi non validi in {0}, ignorati", k)); continue; }
                    book.Owner = owner;
                    _msgBooks[owner] = book;
                }
                EndFindKvp(h);
            }
            h = StartFindKvp(ContactPrefix);
            if (h != -1)
            {
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(h)))
                {
                    string owner = k.Substring(ContactPrefix.Length);
                    var book = ContactBook.Parse(GetResourceKvpString(k));
                    if (!MessageRules.ValidCid(owner)) { Log(L.T("rubrica non valida in {0}, ignorata", k)); continue; }
                    if (book.Entries.Count > 0) _contactBooks[owner] = book;
                }
                EndFindKvp(h);
            }
            h = StartFindKvp(NoticePrefix);
            if (h != -1)
            {
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(h)))
                {
                    string owner = k.Substring(NoticePrefix.Length);
                    var book = NoticeBook.Parse(GetResourceKvpString(k), NoticeCap);
                    if (!MessageRules.ValidCid(owner) || (book.Seq == 0 && book.Entries.Count == 0)) { Log(L.T("notifiche non valide in {0}, ignorate", k)); continue; }
                    book.Owner = owner;
                    _noticeBooks[owner] = book;
                }
                EndFindKvp(h);
            }
        }

        // ------------------------------------------------------------------ libri e contatori
        private MessageBook MsgBookOf(string cid)
        {
            if (_msgBooks.TryGetValue(cid, out var b)) return b;
            return _msgBooks[cid] = new MessageBook { Owner = cid };
        }

        private ContactBook ContactBookOf(string cid)
        {
            if (_contactBooks.TryGetValue(cid, out var b)) return b;
            return _contactBooks[cid] = new ContactBook();
        }

        private NoticeBook NoticeBookOf(string cid)
        {
            if (_noticeBooks.TryGetValue(cid, out var b)) return b;
            return _noticeBooks[cid] = new NoticeBook { Owner = cid };
        }

        private void SaveMsgBook(MessageBook b) => SetResourceKvpNoSync(MsgPrefix + b.Owner, b.Pack());

        private void SaveContactBook(string cid, ContactBook b)
        {
            if (b.Entries.Count == 0) DeleteResourceKvp(ContactPrefix + cid);
            else SetResourceKvpNoSync(ContactPrefix + cid, b.Pack());
        }

        private void SaveNoticeBook(NoticeBook b) => SetResourceKvpNoSync(NoticePrefix + b.Owner, b.Pack());

        private int MsgUnreadOf(string cid) => _msgBooks.TryGetValue(cid, out var b) ? b.Unread(cid) : 0;
        private int NoticeUnreadOf(string cid) => _noticeBooks.TryGetValue(cid, out var b) ? b.Unread() : 0;

        /// <summary>Scrive i contatori non letti nello State Bag (badge del telefono).</summary>
        private void UpdateUnread(Session s)
        {
            var st = Players[s.Id].State;
            st.Set(Ev.BagMsgUnread, MsgUnreadOf(s.Cid), true);
            st.Set(Ev.BagNoticesUnread, NoticeUnreadOf(s.Cid), true);
        }

        /// <summary>
        /// Notifica del telefono: finisce nel centro notifiche del personaggio (anche offline) e, se è online,
        /// compare anche come avviso a schermo. La usano fatture, multe, stipendi, sequestri, case, messaggi e chiamate.
        /// </summary>
        private void PushNotice(string cid, string kind, string text, bool toast = true)
        {
            if (!MessageRules.ValidCid(cid) || string.IsNullOrEmpty(text)) return;
            if (!ModerationRules.CleanText(text, MessageRules.MaxNoticeText, out string clean)) return;
            if (!NoticeBook.ValidKind(kind)) kind = "info";
            var book = NoticeBookOf(cid);
            book.Add(kind, clean, LedgerBook.UnixNow(), NoticeCap);
            SaveNoticeBook(book);
            var online = OnlineByCid(cid);
            if (online == null) return;
            UpdateUnread(online);
            if (toast) Ui.Notify(Players[online.Id], kind, clean);
        }

        private static bool CanPhone(Session s, out string why)
        {
            why = null;
            if (s.Slot < 0) why = L.T("Prima scegli un personaggio");
            else if (!s.Alive) why = L.T("Non puoi usare il telefono adesso");
            else if (s.Jailed) why = L.T("Sei in cella");
            return why == null;
        }

        private string OtherName(Session s, string other)
        {
            if (_contactBooks.TryGetValue(s.Cid, out var book))
            {
                var c = book.Find(other);
                if (c != null) return c.Name;
            }
            var ch = ByCid(other);
            return ch != null ? ch.CharName : other;
        }

        // ------------------------------------------------------------------ messaggi (M7.2)
        private string MsgInbox(Session s)
        {
            if (!CanPhone(s, out string why)) throw new UserError(why);
            var chats = new List<string>();
            if (_msgBooks.TryGetValue(s.Cid, out var book))
            {
                foreach (var g in book.Entries.GroupBy(m => m.From == s.Cid ? m.To : m.From).OrderByDescending(g => g.Max(x => x.Time)).ThenByDescending(g => g.Max(x => x.Seq)))
                {
                    var last = g.OrderByDescending(x => x.Time).ThenByDescending(x => x.Seq).First();
                    chats.Add(Json.Obj("cid", g.Key, "name", OtherName(s, g.Key), "last", last.Text, "time", last.Time, "unread", g.Count(m => m.To == s.Cid && !m.Read)));
                }
            }
            return Json.Obj("me", s.Cid, "unread", MsgUnreadOf(s.Cid), "chats", Json.Arr(chats));
        }

        private string MsgChat(Session s, string raw, bool markRead)
        {
            string other = (raw ?? "").Trim();
            if (!MessageRules.ValidCid(other)) throw new UserError(L.T("Numero non valido"));
            if (other == s.Cid) throw new UserError(L.T("Non puoi scrivere a te stesso"));
            if (ByCid(other) == null) throw new UserError(L.T("Personaggio non trovato"));
            if (markRead && _msgBooks.TryGetValue(s.Cid, out var got) && got.MarkRead(s.Cid, other) > 0)
            {
                SaveMsgBook(got);
                UpdateUnread(s);
            }
            var list = _msgBooks.TryGetValue(s.Cid, out var book)
                ? book.With(s.Cid, other).Select(m => Json.Obj("id", m.Seq, "from", m.From, "to", m.To, "text", m.Text, "time", m.Time, "read", m.Read)).ToList()
                : new List<string>();
            return Json.Obj("me", s.Cid, "other", other, "name", OtherName(s, other), "messages", Json.Arr(list));
        }

        private string MsgSend(Session s, string text)
        {
            if (!CanPhone(s, out string why)) throw new UserError(why);
            var p = (text ?? "").Split(new[] { '|' }, 2);
            if (p.Length != 2) throw new UserError(L.T("Scrivi il destinatario e il messaggio"));
            string other = p[0].Trim();
            if (!MessageRules.ValidCid(other)) throw new UserError(L.T("Numero non valido"));
            if (other == s.Cid) throw new UserError(L.T("Non puoi scrivere a te stesso"));
            var target = ByCid(other);
            if (target == null) throw new UserError(L.T("Personaggio non trovato"));
            if (!MessageRules.CleanText(p[1], out string body)) throw new UserError(L.T("Scrivi un messaggio (massimo {0} caratteri)", MessageRules.MaxText));
            long now = GetGameTimer();
            if (!_msgTimes.TryGetValue(s.Id, out var times)) _msgTimes[s.Id] = times = new List<long>();
            times.RemoveAll(t => now - t >= 60000);
            if (!MessageRules.RateOk(times, now, out string rateWhy)) throw new UserError(rateWhy);
            times.Add(now);

            long unix = LedgerBook.UnixNow();
            var mine = MsgBookOf(s.Cid);
            mine.Add(s.Cid, other, body, unix, true, MsgCap);
            SaveMsgBook(mine);
            var theirs = MsgBookOf(other);
            theirs.Add(s.Cid, other, body, unix, false, MsgCap);
            SaveMsgBook(theirs);
            var online = OnlineByCid(other);
            if (online != null) UpdateUnread(online);
            string preview = body.Length > 60 ? body.Substring(0, 60) + "…" : body;
            PushNotice(other, "info", L.T("Messaggio da {0}: {1}", s.CharName, preview));
            AddAction(s.Cid, "telefono:messaggio", other);
            return MsgChat(s, other, false);
        }

        // ------------------------------------------------------------------ rubrica (M7.3)
        private string ContactList(Session s)
        {
            var list = _contactBooks.TryGetValue(s.Cid, out var book)
                ? book.Entries.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).Select(c => Json.Obj("cid", c.Cid, "name", c.Name, "online", OnlineByCid(c.Cid) != null)).ToList()
                : new List<string>();
            return Json.Obj("me", s.Cid, "contacts", Json.Arr(list));
        }

        private void ContactAdd(Session s, string text)
        {
            var p = (text ?? "").Split('|');
            string cid = p[0].Trim();
            if (!MessageRules.ValidCid(cid)) throw new UserError(L.T("Numero non valido"));
            if (cid == s.Cid) throw new UserError(L.T("Non puoi aggiungere te stesso"));
            var target = ByCid(cid);
            if (target == null) throw new UserError(L.T("Personaggio non trovato"));
            string name = target.CharName;
            if (p.Length > 1 && p[1].Trim().Length > 0)
            {
                if (!MessageRules.CleanName(p[1], out string custom)) throw new UserError(L.T("Nome non valido (massimo 24 caratteri)"));
                name = custom;
            }
            var book = ContactBookOf(s.Cid);
            bool existed = book.Find(cid) != null;
            if (!book.Add(cid, name)) throw new UserError(L.T("Rubrica piena (massimo {0} contatti)", MessageRules.MaxContacts));
            SaveContactBook(s.Cid, book);
            Ui.Notify(Players[s.Id], "ok", (existed ? L.T("Contatto aggiornato: ") : L.T("Aggiunto in rubrica: ")) + name);
        }

        private void ContactRemove(Session s, string text)
        {
            string cid = (text ?? "").Trim();
            if (!MessageRules.ValidCid(cid)) throw new UserError(L.T("Numero non valido"));
            var book = ContactBookOf(s.Cid);
            if (!book.Remove(cid)) throw new UserError(L.T("Contatto non trovato"));
            SaveContactBook(s.Cid, book);
            Ui.Notify(Players[s.Id], "info", L.T("Contatto rimosso"));
        }

        // ------------------------------------------------------------------ chiamate: solo squillo (M7.5)
        private void PhoneCall(Session s, string text)
        {
            if (!CanPhone(s, out string why)) throw new UserError(why);
            string targetCid = (text ?? "").Trim();
            if (!MessageRules.ValidCid(targetCid)) throw new UserError(L.T("Numero non valido"));
            if (targetCid == s.Cid) throw new UserError(L.T("Non puoi chiamare te stesso"));
            var target = OnlineByCid(targetCid);
            if (target == null || !target.Alive) throw new UserError(L.T("Non risponde"));
            long now = GetGameTimer();
            if (_lastCall.TryGetValue(s.Id, out long last) && now - last < CallIntervalMs) throw new UserError(L.T("Hai già chiamato da poco"));
            _lastCall[s.Id] = now;
            string name = s.CharName;
            PushNotice(targetCid, "info", L.T("Chiamata da {0} (squillo)", name));
            // Segnale per le risorse voce esterne (es. pma-voice): NEXO non gestisce la voce, manda solo lo squillo.
            TriggerEvent("nexo:phoneCall", s.Cid, targetCid, name);
            Ui.Notify(Players[s.Id], "ok", L.T("Chiamata a {0}: squillo inviato", target.CharName));
            AddAction(s.Cid, "telefono:chiamata", targetCid);
        }

        // ------------------------------------------------------------------ centro notifiche (M7.3)
        private string NoticeList(Session s)
        {
            if (!MessageRules.ValidCid(s.Cid)) throw new UserError(L.T("Prima scegli un personaggio"));
            var list = _noticeBooks.TryGetValue(s.Cid, out var book)
                ? Enumerable.Reverse(book.Entries).Select(n => Json.Obj("id", n.Seq, "time", n.Time, "when", LedgerBook.FormatTime(n.Time), "kind", n.Kind, "text", n.Text, "read", n.Read)).ToList()
                : new List<string>();
            return Json.Obj("unread", NoticeUnreadOf(s.Cid), "notices", Json.Arr(list));
        }

        private void NoticeRead(Session s, long n)
        {
            if (!_noticeBooks.TryGetValue(s.Cid, out var book)) return;
            int id = (int)Math.Max(0, Math.Min(int.MaxValue, n));
            if (book.MarkRead(id) > 0)
            {
                SaveNoticeBook(book);
                UpdateUnread(s);
            }
        }
    }
}
