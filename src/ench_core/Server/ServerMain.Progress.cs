using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Esperienza, livelli, classifiche, fame e sete, costi della morte nell'RP.</summary>
    public sealed partial class ServerMain
    {
        private const int BoardRows = 8;

        private sealed class Record { public string Name; public long Xp; public int Kills, Wins, Drift; }

        /// <summary>Tutti i personaggi mai salvati, per le classifiche. Chiave = chiave di salvataggio.</summary>
        private readonly Dictionary<string, Record> _records = new Dictionary<string, Record>();
        private string _lastBoards = "";

        // ================================================================== esperienza
        private void AddXp(Session s, int amount, string why, bool win, int drift)
        {
            if (win) { s.Wins++; s.Dirty = true; }
            Player p = Players[s.Id];
            if (drift > s.DriftBest)
            {
                // Il primo punteggio non e' un record battuto: niente festa.
                if (s.DriftBest > 0) Ui.Announce(p, L.T("Nuovo record"), L.T("{0} punti", drift.ToString("N0", L.Culture)), 3500, "record");
                s.DriftBest = drift;
                s.Dirty = true;
            }
            if (amount > 0)
            {
                int before = Level.Of(s.Xp);
                s.Xp = Math.Min(MaxMoney, s.Xp + amount);
                s.Dirty = true;
                Ui.Push(p, Json.Obj("action", "xp", "amount", amount, "why", why));
                int after = Level.Of(s.Xp);
                if (after > before)
                {
                    int prize = Enumerable.Range(before + 1, after - before).Sum(l => l * GetConvarInt("ench_level_pay", 10));
                    AddCash(s, prize, L.T("Premio livello"));
                    Ui.Announce(p, L.T("Livello {0}", after), L.T("Premio ${0}", prize), 4000, "level");
                    Log(L.T("{0}: livello {1}", s.Name, after));
                }
            }
            PublishBags(s);
        }

        private void KillXp(Session killer, Session victim, long now)
        {
            // Come per i soldi: la stessa vittima vale poco se la elimini di continuo.
            bool fresh = !killer.PaidVictims.TryGetValue(victim.Key, out long last) || now - last >= 300000;
            AddXp(killer, GetConvarInt(fresh ? "ench_xp_kill" : "ench_xp_kill_repeat", fresh ? 100 : 20), L.T("Eliminazione"), false, 0);
        }

        // ================================================================== classifiche
        private void LoadRecords()
        {
            int h = StartFindKvp(Prefix);
            if (h == -1) return;
            string k;
            while (!string.IsNullOrEmpty(k = FindKvp(h)))
            {
                var c = Unpack(GetResourceKvpString(k), k);
                if (c == null) continue;
                Remember(k, c);
                _cids[c.Cid] = k;
            }
            EndFindKvp(h);
        }

        private void Remember(string key, CharData c)
            => _records[key] = new Record { Name = c.CharName, Xp = c.Xp, Kills = c.Kills, Wins = c.Wins, Drift = c.DriftBest };

        private void PublishBoards()
        {
            foreach (var s in _sessions.Values.Where(s => s.Slot >= 0)) Remember(KeyOf(s.Key, s.Slot), s);
            Func<Func<Record, long>, Json.Raw> top = by => Json.Arr(_records.Values.Where(r => by(r) > 0).OrderByDescending(by).ThenBy(r => r.Name).Take(BoardRows)
                .Select(r => Json.Obj("name", r.Name, "value", by(r), "level", Level.Of(r.Xp))));
            string json = Json.Obj("xp", top(r => r.Xp), "kills", top(r => r.Kills), "wins", top(r => r.Wins), "drift", top(r => r.Drift));
            if (json == _lastBoards) return;
            _lastBoards = json;
            GlobalState.Set(Ev.GlobalBoards, json, true);
        }

        /// <summary>Statistiche mostrate quando il personaggio entra nella lobby.</summary>
        private void Welcome(Session s)
        {
            Remember(KeyOf(s.Key, s.Slot), s);
            Ui.Push(Players[s.Id], Json.Obj("action", "welcome", "name", s.CharName, "xp", s.Xp, "kills", s.Kills, "deaths", s.Deaths, "wins", s.Wins, "drift", s.DriftBest,
                "rank", _records.Values.Count(r => r.Xp > s.Xp) + 1, "of", _records.Count));
        }

        // ================================================================== fame e sete
        /// <summary>Una volta al secondo per chi e' in lobby, Drift o RP.</summary>
        private void Needs(Session s)
        {
            int foodEvery = Math.Max(1, GetConvarInt("ench_food_minutes", 90)) * 60 / 100, waterEvery = Math.Max(1, GetConvarInt("ench_water_minutes", 60)) * 60 / 100;
            s.LifeSeconds++;
            bool changed = false;
            if (s.LifeSeconds % Math.Max(1, foodEvery) == 0 && s.Food > 0) { s.Food--; changed = true; if (s.Food == 25 || s.Food == 10) Ui.Notify(Players[s.Id], "warn", L.T("Hai fame: mangia qualcosa")); }
            if (s.LifeSeconds % Math.Max(1, waterEvery) == 0 && s.Water > 0) { s.Water--; changed = true; if (s.Water == 25 || s.Water == 10) Ui.Notify(Players[s.Id], "warn", L.T("Hai sete: bevi qualcosa")); }
            if (changed) { s.Dirty = true; PublishNeeds(s); }
            // A zero si perde salute piano piano. Si puo' morire solo nel Full RP.
            if (s.LifeSeconds % 5 == 0 && (s.Food == 0 || s.Water == 0)) Players[s.Id].TriggerEvent(Ev.CHurt, s.Food == 0 && s.Water == 0 ? 2 : 1, s.Mode == Ev.RpFull ? 0 : 30);
        }

        private void PublishNeeds(Session s)
        {
            StateBag st = Players[s.Id].State;
            TriggerEvent("nexo:needsChanged", s.Id, s.Food, s.Water);
            st.Set(Ev.BagFood, s.Food, true);
            st.Set(Ev.BagWater, s.Water, true);
        }

        // ================================================================== RP
        private void DeathCost(Session s, int cashPercent, int bill, bool loseWeapons)
        {
            long lost = s.Cash * Math.Max(0, Math.Min(100, cashPercent)) / 100;
            s.Cash -= lost;
            long paid = Math.Min(s.Bank, Math.Max(0, bill));
            s.Bank -= paid;
            s.Reason = L.T("Ospedale");
            if (lost > 0) RecordMoney(s.Cid, Accounts.Cash, -lost, s.Cash, L.T("Ospedale"));
            if (paid > 0) RecordMoney(s.Cid, Accounts.Bank, -paid, s.Bank, L.T("Ospedale"));
            int weapons = 0;
            if (loseWeapons && ForeignBag) weapons = (int)Conv.Long(Bridge("TakeWeapons", s.Id));
            else if (loseWeapons)
            {
                for (int i = 0; i < s.Bag.Length; i++)
                    if (s.Bag[i] != null && s.Bag[i].Def.Weapon != null) { s.Bag[i] = null; weapons++; }
                BagChanged(s);
            }
            // Chi muore di fame o sete riparte con qualcosa nello stomaco.
            s.Food = Math.Max(s.Food, 40);
            s.Water = Math.Max(s.Water, 40);
            s.Dirty = true;
            PublishBags(s);
            Ui.Notify(Players[s.Id], "warn", L.T("Ospedale: ${0}{1}{2}", paid, (lost > 0 ? L.T(", contanti persi: ${0}", lost) : ""), (weapons > 0 ? L.T(", armi perse") : "")));
        }

        private void RememberPlace(Session s)
        {
            if (!Ev.IsRp(s.Mode) || !s.Alive || !string.IsNullOrEmpty(s.HouseInside)) return;
            var v = s.Jailed ? new Vector3(s.JailReturn.X, s.JailReturn.Y, s.JailReturn.Z) : Srv.Position(s.Id); // mai la cella
            if (v.X == 0f && v.Y == 0f) return; // il personaggio non esiste piu'
            s.Places[s.Mode] = string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1:0.0},{2:0.0},0", v.X, v.Y, v.Z);
            s.Dirty = true;
        }
    }
}
