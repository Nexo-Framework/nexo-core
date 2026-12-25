using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Chi entra (sicurezza.cfg): controllo alla porta, prima che il gioco si carichi, con un messaggio che spiega cosa manca.
    /// Regole pure in Logic/Access.cs. Il personaggio resta legato alla licenza Rockstar: cambiare opzione non fa perdere dati.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string AllowPrefix = "allow:", HttpEvent = "__cfx_internal:httpResponse", DiscordApi = "https://discord.com/api/v10";
        private const int RoleCacheMs = 5 * 60000, StaleCacheMs = 24 * 3600000, HttpTimeoutMs = 10000;
        private static readonly string[] IdTypes = { "license", "license2", "steam", "discord", "fivem" };

        private sealed class Verdict { public Entry Is; public string Text = "", Note = ""; public bool Banned; }
        private sealed class HttpAnswer { public int Status; public string Body = ""; }
        private sealed class Known { public DiscordMember Member; public long At; }

        private readonly Dictionary<string, AllowEntry> _allowed = new Dictionary<string, AllowEntry>();
        private readonly HashSet<string> _admitted = new HashSet<string>();
        private readonly HashSet<int> _checking = new HashSet<int>();
        private readonly Dictionary<int, TaskCompletionSource<HttpAnswer>> _http = new Dictionary<int, TaskCompletionSource<HttpAnswer>>();
        private readonly Dictionary<string, Known> _members = new Dictionary<string, Known>();
        private readonly Quiet _doorLog = new Quiet();
        private long _discordPause;

        private void AddAccessControl()
        {
            _rpc["admin:allowed"] = (s, text, n) => AllowedJson();
            _rpc["admin:allow"] = (s, text, n) =>
            {
                var p = (text ?? "").Split(new[] { '|' }, 2);
                if (Allow(p[0], p.Length > 1 ? p[1] : "", s.Cid) == null) throw new UserError(L.T("Serve una licenza, uno Steam o un ID Discord valido"));
                return AllowedJson();
            };
            _rpc["admin:disallow"] = (s, text, n) =>
            {
                if (!Disallow(text, s.Cid)) throw new UserError(L.T("Non è nella lista"));
                return AllowedJson();
            };
            OnServer.Net(EventHandlers, "playerConnecting", (p, id, a) =>
            {
                // Chi sta entrando ha un numero provvisorio oltre 65535: chi e' gia' dentro non puo' fingere un ingresso.
                if (id > 65535 && a.Raw(2) is IDictionary<string, object> door) Connecting(p.Handle, a.Str(0) ?? "", door);
            });
            OnServer.Game(EventHandlers, HttpEvent, a =>
            {
                if (!_http.TryGetValue(a.Int(0), out var wait)) return;
                _http.Remove(a.Int(0));
                wait.TrySetResult(new HttpAnswer { Status = a.Int(1), Body = (a.Str(2) ?? "") + (a.Str(4) ?? "") });
            });
            Cmd.Add("approva|approve", new Action<int, List<object>, string>((src, args, raw) => On.Try("approva", () =>
            {
                var e = args.Count < 1 ? null : Allow(args[0].ToString(), string.Join(" ", args.Skip(1)), Who(src));
                if (e == null) Fail(L.T("Uso: approva <licenza | steam:... | ID Discord> [nome]")); else Log(L.T("approvato: {0}", e.Id));
            })), true);
            Cmd.Add("disapprova|unapprove", new Action<int, List<object>, string>((src, args, raw) => On.Try("disapprova", () =>
            {
                if (args.Count > 0 && Disallow(args[0].ToString(), Who(src))) Log(L.T("tolto dalla lista: {0}", args[0]));
                else Fail(L.T("Uso: disapprova <licenza | steam:... | ID Discord già in lista>"));
            })), true);
            Cmd.Add("approvati|approved", new Action<int, List<object>, string>((src, args, raw) => On.Try("approvati", () =>
            {
                Log(L.T("approvati: {0}", _allowed.Count));
                foreach (var e in _allowed.Values.OrderBy(x => x.Created)) Log(e.Id + " | " + e.Name + " | " + e.By);
            })), true);
            Cmd.Add("accessi|access", new Action<int, List<object>, string>((src, args, raw) => CheckSetup()), true);
        }

        private string Who(int src) => src > 0 ? _sessions.TryGetValue(src, out var s) ? s.Cid : "admin" : "console";

        private void LoadAccess()
        {
            int h = StartFindKvp(AllowPrefix);
            if (h != -1)
            {
                string k;
                while (!string.IsNullOrEmpty(k = FindKvp(h)))
                {
                    var e = AllowEntry.Parse(GetResourceKvpString(k));
                    if (e != null && AllowPrefix + e.Id == k) _allowed[e.Id] = e;
                    else Log(L.T("approvazione non valida in {0}, ignorata", k));
                }
                EndFindKvp(h);
            }
            CheckSetup();
        }

        private void AddAccessApi()
        {
            Export("AllowPlayer", new Func<object, object, bool>((id, name) => Allow(id as string, name as string, "sistema") != null));
            Export("DisallowPlayer", new Func<object, bool>(id => Disallow(id as string, "sistema")));
            Export("IsAllowed", new Func<object, bool>(id => AccessRules.NormalId(id as string) is string x && _allowed.ContainsKey(x)));
        }

        private static AccessRules Rules() => AccessRules.Read(k => GetConvar(k, ""));

        private static List<string> IdsOf(string handle)
        {
            var ids = new List<string>();
            foreach (string type in IdTypes)
            {
                string id = GetPlayerIdentifierByType(handle, type);
                if (!string.IsNullOrEmpty(id) && id.StartsWith(type + ":", StringComparison.Ordinal)) ids.Add(id);
            }
            return ids;
        }

        // ------------------------------------------------------------------ alla porta
        private async void Connecting(string handle, string name, IDictionary<string, object> door)
        {
            var defer = Call(door, "defer");
            var done = Call(door, "done");
            var update = Call(door, "update");
            if (defer == null || done == null) { Log(L.T("porta: risposta di FiveM non capita, il controllo si fa all'ingresso")); return; }
            string refusal = L.T("Errore nel controllo dell'accesso, riprova tra poco.");
            try
            {
                defer();
                await Delay(0); // FiveM chiede almeno un giro tra una chiamata e l'altra
                if (update != null) { update(L.T("Controllo dell'accesso...")); await Delay(0); }
                var ids = IdsOf(handle);
                var v = await Judge(handle, ids);
                string license = AccessRules.Find(ids, "license");
                if (v.Is == Entry.Open) { if (license.Length > 0) _admitted.Add(license); refusal = null; }
                else { refusal = v.Text; Refused(license, name, v); }
            }
            catch (Exception ex) { Log(L.T("porta: {0}", ex)); }
            try
            {
                await Delay(0);
                if (refusal == null) Handover(door);
                if (refusal == null) done(); else done(refusal);
            }
            catch (Exception ex) { Log(L.T("porta: {0}", ex)); }
        }

        /// <summary>La schermata di caricamento parte prima degli script: la lingua le arriva da qui (nuiHandoverData).</summary>
        private static void Handover(IDictionary<string, object> door)
        {
            try { Call(door, "handover")?.Invoke(new Dictionary<string, object> { { "lang", L.Lang } }); }
            catch (Exception ex) { Log(L.T("lingua della schermata di caricamento non inviata: {0}", ex.Message)); }
        }

        private static CallbackDelegate Call(IDictionary<string, object> door, string name) => door.TryGetValue(name, out object f) ? f as CallbackDelegate : null;

        /// <summary>Chi riprova in continuazione non deve riempire lo storico.</summary>
        private void Refused(string license, string name, Verdict v)
        {
            if (!_doorLog.Say((license.Length > 0 ? license : name) + "|" + v.Note, GetGameTimer(), 60000)) return;
            AddAccess(license, name, v.Banned ? "banned" : "denied", v.Note);
            Log(L.T("accesso negato{0}: {1}{2}", (v.Banned ? " (ban)" : ""), (license.Length > 0 ? license : name), (v.Banned ? "" : " - " + v.Note)));
        }

        private async Task<Verdict> Judge(string handle, List<string> ids)
        {
            if (!AccessRules.Has(ids, "license") && GetConvarInt("ench_dev", 0) != 1)
                return new Verdict { Is = Entry.Denied, Text = L.T("Licenza Rockstar non trovata."), Note = L.T("senza licenza") };
            var rules = Rules();
            // Vale per tutti, admin compresi: finche' e' acceso il server non e' raggiungibile da altri computer.
            if (rules.Local && !AccessRules.ThisComputer(GetPlayerEndpoint(handle)))
                return OtherComputer();
            var ban = FindBan(ids);
            if (ban != null) return new Verdict { Is = Entry.Denied, Text = rules.Message(BanMessage(ban)), Note = ban.Reason, Banned = true };
            // Il proprietario e lo staff con permessi passano sempre: un'opzione sbagliata non deve chiuderli fuori.
            if (rules.Free || rules.OnlyLocal || IsPlayerAceAllowed(handle, Perms.AdminAce) || _staff.ContainsKey(AccessRules.Find(ids, "license"))) return new Verdict();
            string missing = rules.Missing(ids, ids.Any(_allowed.ContainsKey), out string note);
            if (missing == null && rules.NeedsGuild)
            {
                var m = await MemberOf(rules.Guild, AccessRules.Find(ids, "discord").Substring(8));
                if (m == null) return new Verdict { Is = Entry.Unavailable, Text = rules.Message(L.T("Non riesco a controllare il tuo Discord adesso. Riprova tra un minuto.")), Note = L.T("Discord non risponde") };
                missing = rules.MissingRole(m, out note);
            }
            return missing == null ? new Verdict() : new Verdict { Is = Entry.Denied, Text = missing, Note = note };
        }

        /// <summary>
        /// Chi non e' passato dalla porta (ench_core riavviato, o spento durante l'ingresso) si ricontrolla qui.
        /// true = puo' proseguire subito; false = ci pensa Recheck, che poi richiama OnReady.
        /// </summary>
        private bool PassedDoor(Player player, int id, string key, List<string> ids)
        {
            var rules = Rules();
            // L'indirizzo si ricontrolla sulla connessione di gioco, che puo' essere diversa da quella usata alla porta.
            if (rules.Local && !AccessRules.ThisComputer(GetPlayerEndpoint(player.Handle)))
            {
                _admitted.Remove(key);
                var v = OtherComputer();
                Refused(key, player.Name, v); player.Drop(v.Text);
                return false;
            }
            if (_admitted.Remove(key) || rules.Free) return true;
            if (_checking.Add(id)) Recheck(player, id, key, ids);
            return false;
        }

        private static Verdict OtherComputer() => new Verdict
        {
            Is = Entry.Denied, Text = L.T("Questo server è in prova: entra solo chi gioca sul computer che lo ospita."), Note = L.T("altro computer"),
        };

        private async void Recheck(Player player, int id, string key, List<string> ids)
        {
            try
            {
                var v = await Judge(player.Handle, ids);
                if (!Srv.Online(id) || !IdsOf(player.Handle).SequenceEqual(ids)) return; // uscito nel frattempo
                if (v.Is == Entry.Denied) { Refused(key, player.Name, v); player.Drop(v.Text); return; }
                // E' gia' in gioco: un guasto di Discord non deve svuotare il server.
                if (v.Is == Entry.Unavailable) Log(L.T("accesso non ricontrollato ({0}): {1}", v.Note, key));
                _admitted.Add(key);
                OnReady(player, id);
            }
            catch (Exception ex) { Log(L.T("ricontrollo accesso: {0}", ex)); }
            finally { _checking.Remove(id); }
        }

        // ------------------------------------------------------------------ Discord
        /// <summary>null = Discord non risponde o il bot non e' configurato bene (il motivo va in console).</summary>
        private async Task<DiscordMember> MemberOf(string guild, string user)
        {
            string key = guild + "/" + user;
            _members.TryGetValue(key, out var known);
            if (known != null && GetGameTimer() - known.At < RoleCacheMs) return known.Member;
            var a = await DiscordGet("/guilds/" + guild + "/members/" + user);
            var m = a.Status == 200 ? DiscordMember.Parse(a.Body) : null;
            if (m != null)
            {
                if (_members.Count >= 1000) _members.Clear();
                // Si ricordano solo i membri: chi entra nel Discord adesso puo' riprovare subito.
                if (AccessOk(m)) _members[key] = new Known { Member = m, At = GetGameTimer() }; else _members.Remove(key);
                return m;
            }
            // 10004 = server Discord sconosciuto: e' un errore di configurazione, non un giocatore che manca.
            if (a.Status == 404 && !a.Body.Contains("10004")) { _members.Remove(key); return new DiscordMember(); }
            if (_doorLog.Say("discord", GetGameTimer(), 60000)) Log(L.T("ATTENZIONE Discord: {0}", DiscordProblem(a)));
            return known != null && GetGameTimer() - known.At < StaleCacheMs ? known.Member : null;
        }

        private static bool AccessOk(DiscordMember m) => Rules().MissingRole(m, out _) == null;

        private static string DiscordProblem(HttpAnswer a)
        {
            if (a.Status == -1) return L.T("manca ench_discord_token in secrets.cfg, o è scritto male");
            if (a.Status == 401) return L.T("token del bot rifiutato: controlla ench_discord_token in secrets.cfg");
            if (a.Status == 403 || a.Status == 404) return L.T("il bot non vede questo server: invitalo nel tuo Discord e controlla ench_access_guild");
            if (a.Status == 429) return L.T("troppe richieste, riprova tra poco");
            return L.T("nessuna risposta valida ({0})", a.Status);
        }

        private async Task<HttpAnswer> DiscordGet(string path)
        {
            string token = GetConvar("ench_discord_token", "").Trim();
            if (!AccessRules.ValidToken(token)) return new HttpAnswer { Status = -1 };
            var a = new HttpAnswer();
            for (int i = 0; i < 3; i++)
            {
                long wait = _discordPause - GetGameTimer();
                if (wait > 0) await Delay((int)wait);
                a = await HttpGet(DiscordApi + path, Json.Obj("Authorization", "Bot " + token, "User-Agent", "DiscordBot (https://discord.com, 1.0)"));
                if (a.Status != 429) return a;
                _discordPause = GetGameTimer() + DiscordMember.RetryMs(a.Body);
            }
            return a;
        }

        private async Task<HttpAnswer> HttpGet(string url, string headers)
        {
            // Niente rimbalzi: il token va solo a Discord.
            string request = Json.Obj("url", url, "method", "GET", "data", "", "headers", new Json.Raw(headers), "followLocation", false);
            int token = PerformHttpRequestInternal(request, System.Text.Encoding.UTF8.GetByteCount(request));
            if (token == -1) return new HttpAnswer();
            var wait = new TaskCompletionSource<HttpAnswer>();
            _http[token] = wait;
            await Task.WhenAny(wait.Task, Delay(HttpTimeoutMs));
            _http.Remove(token);
            return wait.Task.IsCompleted ? wait.Task.Result : new HttpAnswer();
        }

        /// <summary>All'avvio e col comando "accessi": dice cosa e' acceso e cosa manca, compreso un controllo vero del bot.</summary>
        private async void CheckSetup()
        {
            try
            {
                var r = Rules();
                Log(L.T("accesso: {0} | guardia: {1}", r.Describe(), GuardRules.Name(GuardRules.Mode(GetConvar("ench_guard", "1")))));
                foreach (string e in r.Errors) Log(L.T("ATTENZIONE sicurezza.cfg: {0}", e));
                if (r.Broken) Log(L.T("ATTENZIONE: finché non correggi sicurezza.cfg entrano solo gli admin"));
                if (r.Steam && !AccessRules.Yes(GetConvar("sv_enforceSteamAuth", "false")))
                    Log(L.T("ATTENZIONE: con ench_access_steam 1 serve anche \"set sv_enforceSteamAuth true\", altrimenti FiveM non chiede Steam ai giocatori"));
                if (!r.NeedsGuild) return;
                var a = await DiscordGet("/guilds/" + r.Guild);
                if (a.Status != 200) { Log(L.T("ATTENZIONE Discord: {0}", DiscordProblem(a))); return; }
                var lost = r.Roles.Where(x => !a.Body.Contains("\"" + x + "\"")).ToList();
                Log(lost.Count > 0 ? L.T("ATTENZIONE Discord: ruoli non trovati nel server: {0}", string.Join(", ", lost)) : L.T("Discord collegato: bot, server e ruoli a posto"));
            }
            catch (Exception ex) { Log(L.T("controllo accessi: {0}", ex)); }
        }

        // ------------------------------------------------------------------ lista approvati
        private AllowEntry Allow(string raw, string name, string by)
        {
            string id = AccessRules.NormalId(raw);
            if (id == null) return null;
            ModerationRules.CleanText(name, 40, out string clean);
            var e = new AllowEntry { Id = id, Name = clean, By = by, Created = LedgerBook.UnixNow() };
            _allowed[id] = e;
            SetResourceKvp(AllowPrefix + id, e.Pack());
            AddAction(by, "accesso:approva", id + (clean.Length > 0 ? " " + clean : ""));
            return e;
        }

        private bool Disallow(string raw, string by)
        {
            string id = AccessRules.NormalId(raw);
            if (id == null || !_allowed.Remove(id)) return false;
            DeleteResourceKvp(AllowPrefix + id);
            AddAction(by, "accesso:togli", id);
            return true;
        }

        private string AllowedJson()
        {
            var r = Rules();
            return Json.Obj("enabled", r.List, "rules", r.Describe(), "allowed", Json.Arr(_allowed.Values.OrderByDescending(e => e.Created)
                .Select(e => Json.Obj("id", e.Id, "name", e.Name, "by", e.By, "when", LedgerBook.FormatTime(e.Created)))));
        }
    }
}
