using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Soldi e salvataggio. I dati stanno nel KVP del server (archivio incluso in FiveM: niente MariaDB sul portatile).
    /// Per passare a oxmysql basta riscrivere Load e Save.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string Prefix = "char:";
        private const long MaxMoney = Accounts.Max;

        // ------------------------------------------------------------------ archivio
        private static string KeyOf(string license, int slot) => Prefix + license + ":" + slot;

        /// <summary>null se il posto e' vuoto.</summary>
        private static CharData Read(string license, int slot)
        {
            return Unpack(GetResourceKvpString(KeyOf(license, slot)), KeyOf(license, slot));
        }

        private static CharData Unpack(string text, string key)
        {
            // Formato: 1|nome|contanti|banca|uccisioni|morti|oggetti|aspetto
            // La versione 2 aggiunge |fame|sete|esperienza|vittorie|record drift|posto Full RP|posto Semi RP
            // La versione 3 aggiunge |lavoro|grado|compiti fatti
            // La versione 4 aggiunge |codice personaggio|lunghezza del nome|dati degli altri script
            var p = (text ?? "").Split('|');
            if (p.Length < 8) return null;
            bool v2 = p.Length >= 15;
            var c = new CharData
            {
                CharName = p[1], Cash = Num(p[2]), Bank = Num(p[3]), Kills = (int)Num(p[4]), Deaths = (int)Num(p[5]),
                Bag = Items.Unpack(p[6]), Look = Look.Parse(p[7]) == null ? Look.DefaultMale : p[7],
                Food = v2 ? (int)Num(p[8]) : 100, Water = v2 ? (int)Num(p[9]) : 100, Xp = v2 ? Num(p[10]) : 0, Wins = v2 ? (int)Num(p[11]) : 0, DriftBest = v2 ? (int)Num(p[12]) : 0,
            };
            if (v2) { c.Places[Ev.RpFull] = p[13]; c.Places[Ev.RpSemi] = p[14]; }
            if (p.Length >= 18) { c.Job = p[15]; c.Grade = (int)Num(p[16]); c.JobDone = (int)Num(p[17]); }
            if (p.Length >= 21) { c.Cid = p[18]; c.FirstLen = (int)Num(p[19]); c.Extra = Items.Unesc(p[20]); }
            // Personaggi nati prima della versione 4: codice ricavato dalla chiave, sempre lo stesso finche' non si salva.
            if (c.Cid == "") c.Cid = CidFrom(Hash(key));
            if (c.FirstLen < 1) c.FirstLen = Math.Max(1, c.CharName.IndexOf(' '));
            return c;
        }

        // ------------------------------------------------------------------ codice del personaggio
        /// <summary>Codice -> chiave di salvataggio, per trovare anche chi non e' collegato.</summary>
        private readonly Dictionary<string, string> _cids = new Dictionary<string, string>();
        private static readonly Random CidRng = new Random();

        /// <summary>Tre lettere e cinque cifre, la forma che si aspettano gli script per QBCore.</summary>
        private static string CidFrom(ulong n)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < 3; i++) { sb.Append((char)('A' + (int)(n % 26))); n /= 26; }
            return sb.Append((n % 100000).ToString("00000", CultureInfo.InvariantCulture)).ToString();
        }

        private static ulong Hash(string t) { ulong h = 14695981039346656037UL; foreach (char ch in t) h = unchecked((h ^ ch) * 1099511628211UL); return h; }

        private string NewCid()
        {
            string cid;
            do cid = CidFrom((ulong)CidRng.Next() * 7919UL + (ulong)CidRng.Next()); while (_cids.ContainsKey(cid));
            return cid;
        }

        private static long Num(string v) => long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long n) ? n : 0;

        private static string Pack(CharData c) => string.Format(CultureInfo.InvariantCulture, "4|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}|{10}|{11}|{12}|{13}|{14}|{15}|{16}|{17}|{18}|{19}",
            c.CharName, c.Cash, c.Bank, c.Kills, c.Deaths, Items.Pack(c.Bag), c.Look, c.Food, c.Water, c.Xp, c.Wins, c.DriftBest, c.Place(Ev.RpFull), c.Place(Ev.RpSemi), c.Job, c.Grade, c.JobDone, c.Cid, c.FirstLen, Items.Esc(c.Extra));

        private static void Save(Session s, bool now)
        {
            string key = KeyOf(s.Key, s.Slot);
            // Quello che ha in mano si salva dentro la borsa: se il server cade non si perde.
            var bag = s.Bag;
            if (s.Hand != null) { s.Bag = BagLayout.Copy(bag); BagLayout.PutBack(s.Bag, s.Hand); }
            string text = Pack(s);
            s.Bag = bag;
            if (now) SetResourceKvp(key, text);
            else SetResourceKvpNoSync(key, text);
            s.Dirty = false;
        }

        private void SaveAll()
        {
            foreach (var s in _sessions.Values.Where(s => s.Slot >= 0)) { Save(s, false); if (s.Jailed) SaveJail(s, false); }
            FlushResourceKvp();
        }

        /// <summary>Copia leggibile di personaggi, depositi, conti società, app telefono e registri in data/backup-N.txt (7 file a rotazione, uno per giorno della settimana).</summary>
        private static void Backup()
        {
            var sb = new StringBuilder("# " + DateTime.UtcNow.ToString("u", CultureInfo.InvariantCulture) + "\n");
            foreach (string prefix in new[] { Prefix, StashPrefix, AccountPrefix, PhonePrefix, VehiclePrefix, VehicleIndexPrefix, InvoicePrefix, InvoiceIndexPrefix, BanPrefix, ReportPrefix, FeedbackPrefix, HousePrefix, JailPrefix, MsgPrefix, ContactPrefix, NoticePrefix })
            {
                int h = StartFindKvp(prefix);
                if (h == -1) continue;
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(h))) sb.Append(k).Append('=').Append(GetResourceKvpString(k)).Append('\n');
                EndFindKvp(h);
            }
            foreach (string key in new[] { LedgerKey, ActionsKey, AccessKey, RecentKey, FeedbackImportKey })
            {
                string v = GetResourceKvpString(key);
                if (v != null) sb.Append(key).Append('=').Append(v).Append('\n');
            }
            string text = sb.ToString();
            SaveResourceFile(GetCurrentResourceName(), "data/backup-" + (int)DateTime.UtcNow.DayOfWeek + ".txt", text, Encoding.UTF8.GetByteCount(text));
        }

        // ------------------------------------------------------------------ conti società
        private static string SocietyKey(string job) => AccountPrefix + Accounts.Society(job);

        /// <summary>Saldo del conto società; 0 se non è mai stato usato.</summary>
        private long SocietyBalance(string job)
        {
            if (_societies.TryGetValue(job, out long b)) return b;
            long bal = 0;
            if (Accounts.Unpack(GetResourceKvpString(SocietyKey(job)), out long v)) bal = v;
            _societies[job] = bal;
            return bal;
        }

        private void SaveSociety(string job, long balance)
        {
            _societies[job] = balance;
            string key = SocietyKey(job);
            if (balance == 0) DeleteResourceKvp(key);
            else SetResourceKvpNoSync(key, Accounts.Pack(balance));
        }

        // ------------------------------------------------------------------ movimenti
        private void AddCash(Session s, long amount, string why = null, string other = null)
        {
            long before = s.Cash;
            s.Cash = Math.Max(0, Math.Min(MaxMoney, s.Cash + amount));
            s.Dirty = true;
            s.Reason = why;
            long diff = s.Cash - before;
            if (diff != 0) RecordMoney(s.Cid, Accounts.Cash, diff, s.Cash, why, other);
            PublishBags(s);
        }

        /// <summary>amount > 0 versa in banca, amount &lt; 0 preleva.</summary>
        private void MoveBank(Session s, long amount)
        {
            Player p = Players[s.Id];
            if (amount == 0 || amount > s.Cash || -amount > s.Bank) { Ui.Notify(p, "error", L.T("Importo non disponibile")); return; }
            string why = amount > 0 ? L.T("Versamento in banca") : L.T("Prelievo dal banco");
            s.Cash -= amount;
            s.Bank += amount;
            s.Dirty = true;
            s.Reason = why;
            RecordMoney(s.Cid, Accounts.Cash, -amount, s.Cash, why, Accounts.Bank);
            RecordMoney(s.Cid, Accounts.Bank, amount, s.Bank, why, Accounts.Cash);
            PublishBags(s);
            Ui.Notify(p, "money", (amount > 0 ? L.T("Versati $") : L.T("Prelevati $")) + Math.Abs(amount));
        }

        private void PublishBags(Session s)
        {
            StateBag st = Players[s.Id].State;
            st.Set(Ev.BagChar, s.CharName, true);
            st.Set(Ev.BagCash, s.Cash, true);
            st.Set(Ev.BagBank, s.Bank, true);
            st.Set(Ev.BagKills, s.Kills, true);
            st.Set(Ev.BagDeaths, s.Deaths, true);
            st.Set(Ev.BagXp, s.Xp, true);
            st.Set(Ev.BagWins, s.Wins, true);
            st.Set(Ev.BagDrift, s.DriftBest, true);
            st.Set(Ev.BagJob, s.Job, true);
            st.Set(Ev.BagGrade, s.Grade, true);
            st.Set(Ev.BagJobDone, s.JobDone, true);
            st.Set(Ev.BagJail, s.Jailed, true);
            PublishNeeds(s);
            string why = s.Reason;
            s.Reason = null;
            long cash = s.Cash - s.SaidCash, bank = s.Bank - s.SaidBank;
            s.SaidCash = s.Cash;
            s.SaidBank = s.Bank;
            if (cash != 0) TriggerEvent("nexo:moneyChanged", s.Id, "cash", cash, s.Cash, why ?? "");
            if (bank != 0) TriggerEvent("nexo:moneyChanged", s.Id, "bank", bank, s.Bank, why ?? "");
        }

        /// <summary>Premio con tetto orario (ench_hour_cap, 300 $ l'ora).</summary>
        private void Pay(Session s, int amount, string why)
        {
            if (amount <= 0) return;
            long now = GetGameTimer();
            if (s.HourStart == 0 || now - s.HourStart > 3600000) { s.HourStart = now; s.HourEarned = 0; }
            amount = Math.Min(amount, GetConvarInt("ench_hour_cap", 300) - s.HourEarned);
            if (amount <= 0) return;
            s.HourEarned += amount;
            AddCash(s, amount, why);
            Ui.Notify(Players[s.Id], "money", "+$" + amount + "  " + why);
        }

        private void PayKill(Session killer, Session victim, long now)
        {
            // La stessa vittima paga una volta ogni 5 minuti.
            if (killer.PaidVictims.TryGetValue(victim.Key, out long last) && now - last < 300000) return;
            killer.PaidVictims[victim.Key] = now;
            Pay(killer, GetConvarInt("ench_kill_pay", 10), L.T("Eliminazione"));
        }
    }
}
