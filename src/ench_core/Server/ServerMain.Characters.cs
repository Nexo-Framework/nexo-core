using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Scelta, creazione, modifica ed eliminazione dei personaggi.
    /// Soldi, statistiche, oggetti e aspetto appartengono al personaggio; la license identifica solo l'account.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const int MaxChars = 3, StudioBucket = 10000;

        /// <summary>Errore da mostrare al giocatore.</summary>
        private sealed class UserError : Exception { public UserError(string m) : base(m) { } }

        /// <summary>Richieste della NUI gestite qui: ench_nui controlla la frequenza e le gira con Ev.LRpc.</summary>
        private readonly Dictionary<string, Func<Session, string, long, string>> _rpc = new Dictionary<string, Func<Session, string, long, string>>();

        private void AddCharacterRpc()
        {
            _rpc["char:list"] = (s, text, n) => Json.Obj("max", MaxChars, "look", s.Slot < 0 ? null : s.Look,
                "first", s.Slot < 0 ? null : FirstOf(s), "last", s.Slot < 0 ? null : LastOf(s),
                "maleLook", Look.DefaultMale, "femaleLook", Look.DefaultFemale,
                "slots", Json.Arr(Enumerable.Range(0, MaxChars).Select(i =>
                {
                    var c = Read(s.Key, i);
                    return c == null ? "null" : Json.Obj("slot", i, "name", c.CharName, "cash", c.Cash, "bank", c.Bank, "kills", c.Kills, "deaths", c.Deaths, "xp", c.Xp, "look", c.Look);
                })));
            _rpc["char:play"] = (s, text, n) =>
            {
                NeedSelection(s);
                var c = Read(s.Key, Slot(n));
                if (c == null) throw new UserError(L.T("Questo posto è vuoto"));
                Play(s, (int)n, c);
                return "{}";
            };
            _rpc["char:create"] = (s, text, n) =>
            {
                NeedSelection(s);
                if (Read(s.Key, Slot(n)) != null) throw new UserError(L.T("Questo posto è già occupato"));
                var p = text.Split('|');
                if (p.Length != 3) throw new UserError(L.T("Dati non validi"));
                var look = Look.Parse(p[2]);
                if (look == null) throw new UserError(L.T("Aspetto non valido"));
                var c = new CharData
                {
                    CharName = PersonName(p[0], L.T("nome")) + " " + PersonName(p[1], L.T("cognome")), FirstLen = PersonName(p[0], L.T("nome")).Length, Cid = NewCid(), Look = Look.Pack(look), Bag = Items.Starter(),
                    Cash = GetConvarInt("ench_start_cash", 500), Bank = GetConvarInt("ench_start_bank", 500),
                };
                SetResourceKvp(KeyOf(s.Key, (int)n), Pack(c));
                _cids[c.Cid] = KeyOf(s.Key, (int)n);
                AddAction(c.Cid, "personaggio:creato", c.CharName);
                Play(s, (int)n, c);
                Log(L.T("{0} ha creato {1}", s.Name, c.CharName));
                return "{}";
            };
            _rpc["char:delete"] = (s, text, n) =>
            {
                NeedSelection(s);
                var c = Read(s.Key, Slot(n));
                if (c == null) throw new UserError(L.T("Questo posto è vuoto"));
                // Resta una copia: un amministratore puo' recuperarlo dal file di backup o dalla chiave "deleted:".
                SetResourceKvp("deleted:" + KeyOf(s.Key, (int)n), Pack(c));
                DeleteResourceKvp(KeyOf(s.Key, (int)n));
                _cids.Remove(c.Cid);
                DeleteResourceKvp(JailPrefix + c.Cid);
                TriggerEvent("nexo:characterDeleted", c.Cid);
                _records.Remove(KeyOf(s.Key, (int)n));
                AddAction(c.Cid, "personaggio:eliminato", c.CharName + " ($" + c.Cash + " + $" + c.Bank + ")");
                Log(L.T("{0} ha eliminato {1} (${2} + ${3})", s.Name, c.CharName, c.Cash, c.Bank));
                return "{}";
            };
            _rpc["char:look"] = (s, text, n) =>
            {
                if (s.Slot < 0 || !s.InStudio) throw new UserError(L.T("Non stai modificando l'aspetto"));
                if (text.Length > 0) // vuoto = annulla
                {
                    var look = Look.Parse(text);
                    if (look == null) throw new UserError(L.T("Aspetto non valido"));
                    s.Look = Look.Pack(look);
                    Save(s, true);
                }
                BackToLobby(s);
                return "{}";
            };
            // Dal comando /skin: rifa' il personaggio dalla creazione (nome, cognome, corpo e aspetto) tenendo soldi, oggetti e progressi.
            _rpc["char:skin"] = (s, text, n) =>
            {
                if (s.Slot < 0 || !s.InStudio || !s.SkinEdit) throw new UserError(L.T("Non stai modificando il personaggio"));
                var p = (text ?? "").Split('|');
                if (p.Length != 3) throw new UserError(L.T("Dati non validi"));
                var look = Look.Parse(p[2]);
                if (look == null) throw new UserError(L.T("Aspetto non valido"));
                string first = PersonName(p[0], L.T("nome")), last = PersonName(p[1], L.T("cognome"));
                string name = first + " " + last;
                s.CharName = name;
                s.FirstLen = first.Length;
                s.Look = Look.Pack(look);
                s.SkinEdit = false;
                Save(s, true);
                PublishBags(s);
                AddRecent(s.Cid, name, s.Key, s.Slot);
                AddAction(s.Cid, "personaggio:skin", name);
                Log(L.T("{0} ha rifatto il personaggio: {1}", s.Name, name));
                BackToLobby(s);
                Ui.Notify(Players[s.Id], "ok", L.T("Personaggio aggiornato"));
                return "{}";
            };
            // Dal telefono, solo nella lobby.
            _rpc["char:edit"] = (s, text, n) => { NeedLobby(s); Studio(s, true); return "{}"; };
            _rpc["char:switch"] = (s, text, n) =>
            {
                NeedLobby(s);
                Save(s, true);
                s.Slot = -1;
                Studio(s, false);
                return "{}";
            };
            OnServer.Local(EventHandlers, Ev.LSkin, a =>
            {
                if (!_sessions.TryGetValue(a.Int(0), out var s)) return;
                try
                {
                    NeedLobby(s);
                    if (s.Jailed) throw new UserError(L.T("Sei in cella"));
                    if (!string.IsNullOrEmpty(s.CraftId)) throw new UserError(L.T("Stai preparando: aspetta che finisca"));
                    Studio(s, true, true);
                }
                catch (UserError e) { Ui.Notify(Players[s.Id], "warn", e.Message); }
            });
        }

        private static int Slot(long n)
        {
            if (n < 0 || n >= MaxChars) throw new UserError(L.T("Posto non valido"));
            return (int)n;
        }

        private static void NeedSelection(Session s) { if (s.Slot >= 0) throw new UserError(L.T("Hai già scelto il personaggio")); }

        private static void NeedLobby(Session s)
        {
            if (s.Slot < 0 || s.InStudio || !s.Alive || s.Mode != Ev.Lobby) throw new UserError(L.T("Puoi farlo solo nella lobby"));
        }

        private static string FirstOf(Session s) => s.FirstLen <= 0 ? "" : s.CharName.Substring(0, Math.Min(s.FirstLen, s.CharName.Length));
        private static string LastOf(Session s) => s.CharName.Substring(Math.Min(Math.Max(s.FirstLen, 0), s.CharName.Length)).Trim();

        /// <summary>Solo lettere, spazi, apostrofi e trattini: niente simboli che romperebbero il salvataggio.</summary>
        private static string PersonName(string raw, string what)
        {
            string v = string.Join(" ", (raw ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
            if (v.Length < 2 || v.Length > 16 || !char.IsLetter(v[0]) || !v.All(c => char.IsLetter(c) || c == ' ' || c == '\'' || c == '-'))
                throw new UserError(L.T("Il {0} deve avere da 2 a 16 lettere", what));
            return char.ToUpperInvariant(v[0]) + v.Substring(1);
        }

        // ------------------------------------------------------------------ passaggi
        /// <summary>Porta il giocatore da solo nella stanza dei personaggi, invisibile agli altri.</summary>
        /// <param name="edit">false = scelta del personaggio, true = creatore aperto sul personaggio attuale.</param>
        /// <param name="skin">true = creatore completo (anche nome, cognome e corpo), come alla creazione.</param>
        private void Studio(Session s, bool edit, bool skin = false)
        {
            Player p = Players[s.Id];
            s.InStudio = true;
            s.SkinEdit = edit && skin;
            s.Alive = false;
            s.DeadSeconds = 0;
            s.LastSpot = null;
            PrepareBucket(StudioBucket + s.Id);
            SetPlayerRoutingBucket(p.Handle, StudioBucket + s.Id);
            p.TriggerEvent(Ev.CStudio, _studio.X, _studio.Y, _studio.Z, _studio.H, edit ? s.Look : FirstLook(s), edit, skin);
        }

        /// <summary>Aspetto del primo personaggio salvato, lo stesso che la pagina sceglie all'apertura: il gioco lo veste prima di mostrarlo. "" = nessuno.</summary>
        private string FirstLook(Session s)
        {
            for (int i = 0; i < MaxChars; i++)
            {
                var c = Read(s.Key, i);
                if (c != null) return c.Look ?? "";
            }
            return "";
        }

        private void Play(Session s, int slot, CharData c)
        {
            s.Slot = slot;
            s.CharName = c.CharName;
            s.Look = c.Look;
            s.Bag = c.Bag;
            BagLayout.Tidy(s.Bag);
            s.Cash = c.Cash;
            s.Bank = c.Bank;
            s.Kills = c.Kills;
            s.Deaths = c.Deaths;
            s.Food = c.Food;
            s.Water = c.Water;
            s.Xp = c.Xp;
            s.Wins = c.Wins;
            s.DriftBest = c.DriftBest;
            s.Places = c.Places;
            s.Job = c.Job;
            s.Grade = c.Grade;
            s.JobDone = c.JobDone;
            s.Cid = c.Cid;
            s.FirstLen = c.FirstLen;
            s.Extra = c.Extra;
            s.SaidCash = c.Cash;
            s.SaidBank = c.Bank;
            s.Counts = c.Bag.Where(b => b != null).GroupBy(b => b.Def.Name).ToDictionary(g => g.Key, g => g.Sum(b => b.Count));
            s.Dirty = false;
            Players[s.Id].State.Set(Ev.BagDuty, false, true);
            PublishBags(s);
            UpdateUnread(s);
            AddRecent(c.Cid, c.CharName, s.Key, slot);
            BackToLobby(s);
            Welcome(s);
        }

        private void BackToLobby(Session s)
        {
            Player p = Players[s.Id];
            s.InStudio = false;
            s.SkinEdit = false;
            s.Mode = Ev.Lobby;
            p.State.Set(Ev.BagMode, Ev.Lobby, true);
            SetPlayerRoutingBucket(p.Handle, LobbyBucket);
            p.TriggerEvent(Ev.CLook, s.Look);
            p.TriggerEvent(Ev.CMode, Ev.Lobby);
            Spawn(s, _lobby, 0);
        }

        // ------------------------------------------------------------------ richieste
        private void OnRpc(int id, int requestId, string name, string text, long n)
        {
            if (!Srv.Online(id)) return;
            bool ok = false;
            string result;
            try
            {
                if (!_sessions.TryGetValue(id, out var s)) throw new UserError(L.T("Ingresso ancora in corso"));
                if (!_rpc.TryGetValue(name ?? "", out var run)) throw new UserError(L.T("Richiesta sconosciuta"));
                if (s.Slot < 0 && !name.StartsWith("char:", StringComparison.Ordinal)) throw new UserError(L.T("Prima scegli un personaggio"));
                if (s.Jailed && !(name == "invoice:list" || name == "invoice:pay" || name == "police:info" || name == "admin:run")) throw new UserError(L.T("Sei in cella: puoi solo pagare le fatture"));
                if (!string.IsNullOrEmpty(s.CraftId) && name != "crim:list") throw new UserError(L.T("Stai preparando: aspetta che finisca"));
                result = run(s, text ?? "", n);
                ok = true;
            }
            catch (UserError e) { result = e.Message; }
            catch (Exception e)
            {
                Log(L.T("richiesta {0}: {1}", name, e));
                result = L.T("Errore del server");
            }
            Players[id].TriggerEvent("ench_nui:client:rpc", requestId, ok, result);
        }
    }
}
