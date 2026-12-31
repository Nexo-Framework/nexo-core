using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Risponde alle richieste dell'interfaccia. Solo nomi in elenco, con limite di frequenza e permessi controllati qui
    /// (ACE ench.admin = proprietario, oppure permessi dello staff scelti in F10 > Permessi).
    /// </summary>
    public sealed class NuiServer : BaseScript
    {
        private readonly Random _rng = new Random();
        private readonly Dictionary<string, long> _chatAt = new Dictionary<string, long>();
        private HashSet<string> _words;
        private static readonly string[] StaffOnly = new string[0];

        private sealed class Rpc { public Func<Player, string, long, string> Run; public int CooldownMs; public string[] Perms; public bool Core, External; }
        private sealed class MoveSpot { public int Who; public float X, Y, Z; public int Bucket; }

        /// <summary>Errore da mostrare al giocatore.</summary>
        private sealed class RpcError : Exception { public RpcError(string m) : base(m) { } }

        private readonly Dictionary<string, Rpc> _rpc = new Dictionary<string, Rpc>();
        private readonly Dictionary<string, long> _last = new Dictionary<string, long>();
        private readonly HashSet<int> _noclip = new HashSet<int>();
        private readonly Dictionary<int, List<MoveSpot>> _history = new Dictionary<int, List<MoveSpot>>();
        private const int HistoryKept = 20;

        public NuiServer()
        {
            Tick += RenewUpdater;
            Open("ping", 500, (p, s, n) => Json.Obj("ok", true));
            Open("modes:list", 300, (p, s, n) => Json.Obj(
                "current", Bag(p, Ev.BagMode) as string ?? Ev.Lobby,
                "online", Players.Count(),
                "modes", new Json.Raw(GetStateBagValue("global", Ev.GlobalModes) as object as string ?? "[]")));
            Open("modes:set", 1000, (p, s, n) =>
            {
                if (string.IsNullOrEmpty(s) || s.Length > 32) throw new RpcError(L.T("Modalità non valida"));
                TriggerEvent(Ev.LSetMode, Token.Get(), int.Parse(p.Handle), s);
                return "{}";
            });
            Open("bank:move", 500, (p, s, n) =>
            {
                if (n == 0 || Math.Abs(n) > 1000000000) throw new RpcError(L.T("Importo non valido"));
                TriggerEvent(Ev.LBank, Token.Get(), int.Parse(p.Handle), (int)n);
                return "{}";
            });
            // Gestite da ench_core (personaggi, inventario, registri): qui solo la frequenza e i permessi, la risposta arriva da lui.
            foreach (string name in new[] { "char:list", "inv:get", "inv:move", "inv:use", "inv:drop", "inv:put", "inv:sort", "inv:near", "inv:store", "inv:exam", "lab:get", "lab:new", "lab:set", "lab:put", "lab:sort", "lab:exam", "shop:list", "shop:buy" }) Core(name, 150);
            foreach (string name in new[] { "char:play", "char:create", "char:delete", "char:look", "char:skin", "char:edit", "char:switch", "rp:rent", "cloth:buy", "cloth:buyAll", "armory:buy" }) Core(name, 1000);
            foreach (string name in new[] { "cloth:list", "armory:list", "casa:info" }) Core(name, 300);
            foreach (string name in new[] { "casa:affitta", "casa:compra", "casa:entra", "casa:esci" }) Core(name, 1000);
            Core("casa:armadio", 500);
            foreach (string name in new[] { "inv:hand", "inv:give" }) Core(name, 500);
            foreach (string name in new[] { "msg:inbox", "msg:chat", "contact:list", "phone:notices", "phone:noticesRead" }) Core(name, 300);
            Core("msg:send", 1000);
            foreach (string name in new[] { "contact:add", "contact:remove" }) Core(name, 500);
            Core("phone:call", 5000);
            Core("crim:list", 300);
            foreach (string name in new[] { "crim:raccogli", "crim:prepara", "crim:vendi" }) Core(name, 1000);
            foreach (string name in new[] { "garage:list", "dealer:list" }) Core(name, 300);
            foreach (string name in new[] { "garage:summon", "garage:park", "garage:sell", "garage:release", "dealer:buy", "dealer:buyHere" }) Core(name, 1000);
            foreach (string name in new[] { "society:info", "invoice:list", "police:info" }) Core(name, 300);
            foreach (string name in new[] { "society:deposit", "society:withdraw", "invoice:create", "invoice:pay", "police:arrest", "police:release", "police:fine" }) Core(name, 1000);

            // Pannello admin: ogni RPC chiede il permesso della sua scheda (o del modulo).
            Core("admin:ledger", 500, AdminPerms.Commands);
            CoreAny("admin:log", 500, AdminPerms.Commands, AdminPerms.Access);
            foreach (string name in new[] { "admin:bans", "admin:ban", "admin:unban" }) Core(name, 500, AdminPerms.Moderation);
            foreach (string name in new[] { "admin:history", "admin:characters", "admin:allowed", "admin:allow", "admin:disallow" }) Core(name, 500, AdminPerms.Access);
            foreach (string name in new[] { "admin:reports", "admin:reportClose" }) Core(name, 500, AdminPerms.Reports);
            foreach (string name in new[] { "admin:staff", "admin:staffSet", "admin:staffRemove" }) Core(name, 500, AdminPerms.Permissions);

            // Personalizzazione del server (F10 > Server): meteo, orario e punti di spawn, con scrittura dei file e riavvio risorse.
            foreach (string name in new[] { "admin:server", "admin:weather", "admin:clock", "admin:spawn", "admin:handList", "admin:handSave" }) Core(name, 500, AdminPerms.Server);

            Add("admin:resources", 500, AdminPerms.Resources, (p, s, n) => ResourcesJson());
            Add("admin:resource", 500, AdminPerms.Resources, (p, s, n) => ResourceAction(p, s));
            Add("admin:update", 1000, AdminPerms.Resources, (p, s, n) => ApplyUpdate(p));
            Add("admin:command", 500, AdminPerms.Commands, (p, s, n) => AdminCommand(p, s));

            Open("phone:apps", 500, (p, s, n) => GetStateBagValue("global", Ev.GlobalPhoneApps) as object as string ?? "[]");
            Open("boards", 500, (p, s, n) => GetStateBagValue("global", Ev.GlobalBoards) as object as string ?? "{\"xp\":[],\"kills\":[],\"wins\":[],\"drift\":[]}");
            // Guida in gioco (F1): esiti e idee li salva ench_core; qui il passaggio al posto da provare, per lo staff col teletrasporto.
            Core("guide:mark", 300);
            Core("guide:idea", 5000);
            Core("admin:feedback", 300, AdminPerms.Notes);
            Core("admin:feedbackDone", 200, AdminPerms.Notes);
            Open("guide:info", 300, (p, s, n) =>
            {
                int id = int.Parse(p.Handle);
                return Json.Obj("admin", Perms.IsOwner(id), "go", Perms.Has(id, AdminPerms.Teleport));
            });
            Add("guide:go", 1000, AdminPerms.Teleport, (p, s, n) => { GuideGo(p, s); return "{}"; });
            Open("chat:send", 800, (p, s, n) => { Chat(p, s); return "{}"; });
            AddStaff("admin:open", 500, (p, s, n) => { SyncNoclip(p); p.TriggerEvent("ench_nui:client:open", "admin"); return "{}"; });
            AddStaff("admin:quick", 500, (p, s, n) => { SyncNoclip(p); p.TriggerEvent("ench_nui:client:open", "adminquick"); return "{}"; });
            AddStaff("admin:me", 300, (p, s, n) => AdminMe(p));
            AddStaff("admin:players", 500, (p, s, n) => AdminPlayers());
            Add("admin:goto", 300, AdminPerms.Teleport, (p, s, n) =>
            {
                var t = Target(n);
                Remember(p, p);
                Audit.Log(p, "admin:goto", "id " + t.Handle);
                Move(p, t);
                return "{}";
            });
            Add("admin:bring", 300, AdminPerms.Teleport, (p, s, n) =>
            {
                var t = Target(n);
                Remember(p, t);
                Audit.Log(p, "admin:bring", "id " + t.Handle);
                Move(t, p);
                return "{}";
            });
            Add("admin:tp", 500, AdminPerms.Teleport, (p, s, n) => TeleportWaypoint(p, s));
            Add("admin:back", 500, AdminPerms.Teleport, (p, s, n) => TeleportBack(p));
            Add("admin:noclip", 300, AdminPerms.Noclip, (p, s, n) => ToggleNoclip(p));
            OnServer.Net(EventHandlers, "ench_nui:server:noclipOff", (p, id, a) => { if (int.TryParse(p.Handle, out int who)) _noclip.Remove(who); });
            Add("admin:heal", 300, AdminPerms.Players, (p, s, n) => { var t = Target(n); Audit.Log(p, "admin:heal", "id " + t.Handle); t.TriggerEvent(Ev.CHeal); return "{}"; });
            Add("admin:lobby", 300, AdminPerms.Players, (p, s, n) => { var t = Target(n); Audit.Log(p, "admin:lobby", "id " + t.Handle); TriggerEvent(Ev.LSetMode, Token.Get(), int.Parse(t.Handle), Ev.Lobby); return "{}"; });
            Add("admin:kick", 300, AdminPerms.Players, (p, s, n) =>
            {
                var t = Target(n);
                if (t.Handle == p.Handle) throw new RpcError(L.T("Non puoi espellere te stesso"));
                Audit.Log(p, "admin:kick", "id " + t.Handle);
                t.Drop(L.T("Sei stato espulso da un amministratore."));
                return "{}";
            });
            Add("admin:item", 300, AdminPerms.Economy, (p, s, n) =>
            {
                var t = Target(n);
                Audit.Log(p, "admin:item", "id " + t.Handle + " " + s);
                TriggerEvent(Ev.LGive, Token.Get(), int.Parse(t.Handle), s, 1, int.Parse(p.Handle));
                return "{}";
            });
            Add("admin:cash", 300, AdminPerms.Economy, (p, s, n) =>
            {
                if (!int.TryParse(s, out int amount) || amount == 0 || Math.Abs((long)amount) > 1000000) throw new RpcError(L.T("Importo tra 1 e 1.000.000"));
                var t = Target(n);
                Audit.Log(p, "admin:cash", "id " + t.Handle + " " + amount);
                TriggerEvent(Ev.LMoney, Token.Get(), int.Parse(t.Handle), amount);
                return "{}";
            });

            // Le altre risorse aggiungono le loro richieste da sole; quelle di casa non si possono sostituire.
            OnServer.Local(EventHandlers, Ev.LRpcAdd, a =>
            {
                string name = a.Str(0);
                if (string.IsNullOrEmpty(name) || (_rpc.TryGetValue(name, out var old) && !old.External)) return;
                _rpc[name] = new Rpc { CooldownMs = a.Int(1), External = true };
            });

            OnServer.Net(EventHandlers, "ench_nui:server:rpc", (p, id, a) => OnRpc(p, a.Int(0), a.Str(1), a.Str(2), a.Str(3)));
            // Torcia del telefono: "direzione;altezza" in gradi, vuoto = spenta. Solo il server può scriverla (sv_stateBagStrictMode).
            OnServer.Net(EventHandlers, Ev.Torch, (p, id, a) => { if (TorchText.Valid(a.Str(0))) p.State.Set(Ev.BagTorch, a.Str(0), true); });
            OnServer.Net(EventHandlers, "ench_nui:server:quit", (p, id, a) => p.Drop(L.T("Sei uscito da NEXO. A presto!")));
            OnServer.Net(EventHandlers, "playerDropped", (p, id, a) => OnDropped(p));
        }

        private void Reg(string name, int cooldownMs, string[] perms, Func<Player, string, long, string> run)
            => _rpc[name] = new Rpc { CooldownMs = cooldownMs, Perms = perms, Run = run };
        private void Open(string name, int cooldownMs, Func<Player, string, long, string> run) => Reg(name, cooldownMs, null, run);
        private void Add(string name, int cooldownMs, string perm, Func<Player, string, long, string> run) => Reg(name, cooldownMs, new[] { perm }, run);
        private void AddStaff(string name, int cooldownMs, Func<Player, string, long, string> run) => Reg(name, cooldownMs, StaffOnly, run);
        private void Core(string name, int cooldownMs) => _rpc[name] = new Rpc { CooldownMs = cooldownMs, Core = true };
        private void Core(string name, int cooldownMs, string perm) => _rpc[name] = new Rpc { CooldownMs = cooldownMs, Core = true, Perms = new[] { perm } };
        private void CoreAny(string name, int cooldownMs, params string[] perms) => _rpc[name] = new Rpc { CooldownMs = cooldownMs, Core = true, Perms = perms };

        private static Json.Raw Quoted(IEnumerable<string> values) => Json.Arr(values.Select(v => "\"" + (v ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""));

        private static int IdOf(Player p) => int.Parse(p.Handle);
        private static void RequirePerm(Player p, string perm)
        {
            if (!Perms.Has(IdOf(p), perm)) throw new RpcError(L.T("Non hai i permessi"));
        }

        private static bool IsJailed(Player p) => Bag(p, Ev.BagJail) is bool jailed && jailed;

        private string AdminMe(Player p)
        {
            int id = IdOf(p);
            SyncNoclip(p);
            string packed = Perms.BagPermsOf(id);
            return Json.Obj("owner", Perms.IsOwner(id), "perms", Quoted(AdminPerms.Expand(packed)), "all", AdminPerms.IsAll(packed), "noclip", _noclip.Contains(id));
        }

        /// <summary>Se i permessi non comprendono più il noclip, lo spegne (chiamata quando si riapre il pannello o si chiede admin:me).</summary>
        private void SyncNoclip(Player p)
        {
            int id = IdOf(p);
            if (!_noclip.Contains(id) || Perms.Has(id, AdminPerms.Noclip)) return;
            _noclip.Remove(id);
            p.TriggerEvent(Ev.CNoclip, false);
        }

        // ------------------------------------------------------------------ teletrasporto, ritorno e noclip
        private void Remember(Player admin, Player who)
        {
            int adminId = IdOf(admin);
            if (!_history.TryGetValue(adminId, out var list)) _history[adminId] = list = new List<MoveSpot>();
            if (list.Count >= HistoryKept) list.RemoveAt(0);
            var pos = Srv.Position(IdOf(who));
            list.Add(new MoveSpot { Who = IdOf(who), X = pos.X, Y = pos.Y, Z = pos.Z, Bucket = GetPlayerRoutingBucket(who.Handle) });
        }

        private string TeleportWaypoint(Player p, string text)
        {
            int id = IdOf(p);
            if (IsJailed(p)) throw new RpcError(L.T("Sei in cella"));
            if (GetPlayerRoutingBucket(p.Handle) >= 8000) throw new RpcError(L.T("Prima esci da qui"));
            if (!AdminPerms.TryParsePoint(text, out float x, out float y, out float z)) throw new RpcError(L.T("Punto non valido"));
            Remember(p, p);
            Audit.Log(p, "admin:tp", string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1:0.0},{2:0.0}", x, y, z));
            p.TriggerEvent(Ev.CTeleport, x, y, z, true);
            Ui.Notify(p, "ok", L.T("Teletrasportato al segnaposto"));
            return "{}";
        }

        private string TeleportBack(Player p)
        {
            if (IsJailed(p)) throw new RpcError(L.T("Sei in cella"));
            int adminId = IdOf(p);
            if (!_history.TryGetValue(adminId, out var list) || list.Count == 0) throw new RpcError(L.T("Nessun punto precedente"));
            var last = list[list.Count - 1];
            list.RemoveAt(list.Count - 1);
            if (!Srv.Online(last.Who)) throw new RpcError(L.T("Il giocatore non è più online"));
            var target = Players[last.Who];
            SetPlayerRoutingBucket(target.Handle, last.Bucket);
            target.TriggerEvent(Ev.CTeleport, last.X, last.Y, last.Z);
            Audit.Log(p, "admin:back", "id " + last.Who);
            return "{}";
        }

        private string ToggleNoclip(Player p)
        {
            if (IsJailed(p)) throw new RpcError(L.T("Sei in cella"));
            int id = IdOf(p);
            bool on = !_noclip.Contains(id);
            if (on) _noclip.Add(id); else _noclip.Remove(id);
            p.TriggerEvent(Ev.CNoclip, on);
            Ui.Notify(p, "info", on ? L.T("Noclip acceso") : L.T("Noclip spento"));
            Audit.Log(p, "admin:noclip", on ? "on" : "off");
            return Json.Obj("on", on);
        }

        // ------------------------------------------------------------------ pannello Risorse e Comandi (F10)
        private static readonly HashSet<string> ResourceVerb = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "start", "stop", "restart", "ensure" };

        /// <summary>Comandi di ench_core ammessi dal pannello: girano dentro ench_core, che risponde con le righe della console.</summary>
        private static readonly HashSet<string> CoreCommand = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "soldi", "money", "dai", "give", "xp", "salva", "save", "stato", "serverstate", "movimenti", "transactions", "azioni", "actions", "note", "feedback", "kvp",
            "ban", "unban", "bans", "scarcera", "release", "approva", "approve", "disapprova", "unapprove", "approvati", "approved", "accessi", "access",
        };

        /// <summary>Risorse che dal pannello non si fermano né si riavviano: senza ench_core si ferma tutto, senza ench_nui sparisce il pannello.</summary>
        private static readonly HashSet<string> Protected = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ench_core", "ench_nui", Updater };

        /// <summary>Risorsa Lua che copia gli aggiornamenti e riavvia a server acceso, riaccendendo anche chi dipende da ciò che si ferma.</summary>
        private const string Updater = "ench_aggiorna";

        private static bool ResourceExists(string name) => RealName(name) != null;

        /// <summary>Nome con le maiuscole vere, null se la risorsa non c'è.</summary>
        private static string RealName(string name)
        {
            int count = GetNumResources();
            for (int i = 0; i < count; i++)
                if (string.Equals(GetResourceByFindIndex(i), name, StringComparison.OrdinalIgnoreCase)) return GetResourceByFindIndex(i);
            return null;
        }

        private static bool ProtectedResource(string name) => Protected.Contains(name);

        /// <summary>Permessi della risorsa ench_nui per i comandi della console; "restart" ed "ensure" usano anche "stop" e "start".</summary>
        private static void NeedCommand(string verb)
        {
            string missing = verb == "restart" || verb == "ensure" ? Perms.MissingCommand(verb, "stop", "start") : Perms.MissingCommand(verb);
            if (missing != null) throw new RpcError(missing);
        }

        private static string[] CommandParts(string text)
        {
            string raw = (text ?? "").Trim();
            if (raw.Length == 0 || raw.Length > 300 || raw.Any(char.IsControl)) throw new RpcError(L.T("Comando non valido"));
            return raw.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>Comandi che esegue un'altra risorsa: risponde lei alla stessa richiesta, con il risultato vero. Falso = ci pensa AdminCommand.</summary>
        private bool ForwardCommand(Player p, int requestId, string text)
        {
            var parts = CommandParts(text);
            string head = parts[0].TrimStart('/').ToLowerInvariant();
            bool job = head == "lavoro" || head == "setjob";
            if (!job && !CoreCommand.Contains(head)) return false;
            if (job && GetResourceState("ench_jobs") != "started") throw new RpcError(L.T("La risorsa {0} è ferma", "ench_jobs"));
            string req = AdminPerms.CommandPerm(head);
            if (req == null) throw new RpcError(L.T("Non hai i permessi"));
            RequirePerm(p, req);
            string args = string.Join(" ", parts.Skip(1));
            TriggerEvent(job ? Ev.LRpcCall : Ev.LRpc, Token.Get(), int.Parse(p.Handle), requestId, job ? "jobs:admin" : "admin:run", job ? args : (head + " " + args).Trim(), 0);
            return true;
        }

        private string ResourcesJson()
        {
            var list = new List<string>();
            int count = GetNumResources();
            for (int i = 0; i < count; i++)
            {
                string name = GetResourceByFindIndex(i);
                if (string.IsNullOrEmpty(name)) continue;
                list.Add(Json.Obj("name", name, "state", GetResourceState(name) ?? "unknown", "protected", ProtectedResource(name)));
            }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            string update = GetResourceState(Updater) == "started" ? GetConvar("ench_aggiorna_stato", "") : "";
            return Json.Obj("resources", Json.Arr(list), "update", update.StartsWith("{", StringComparison.Ordinal) ? new Json.Raw(update) : null);
        }

        private string ApplyUpdate(Player p)
        {
            NeedUpdater();
            Audit.Log(p, "admin:risorsa", "aggiorna");
            Debug.WriteLine("[ench_nui] admin " + p.Name + ": aggiorna");
            TriggerEvent(Updater + ":applica", int.Parse(p.Handle));
            return ResourcesJson();
        }

        /// <summary>ench_aggiorna non può riavviare se stessa: quando i suoi file cambiano ("renew") o gira ancora una versione che non lo dice, lo fa ench_nui, a lavoro finito.</summary>
        private async Task RenewUpdater()
        {
            await Delay(10000);
            string state = GetResourceState(Updater) == "started" ? GetConvar("ench_aggiorna_stato", "") : "";
            bool old = state.StartsWith("{", StringComparison.Ordinal) && !state.Contains("\"busy\":true") && (!state.Contains("\"renew\":") || state.Contains("\"renew\":true"));
            _renew = old ? _renew + 1 : 0;
            if (_renew != 2 || Perms.MissingCommand("restart", "stop", "start") != null) return; // due letture di fila: l'ultimo avviso è già partito
            ExecuteCommand("refresh");
            ExecuteCommand("restart " + Updater);
        }

        private int _renew;

        private static void NeedUpdater()
        {
            if (GetResourceState(Updater) != "started") throw new RpcError(L.T("La risorsa {0} è ferma", Updater));
        }

        private string ResourceAction(Player p, string text)
        {
            var parts = (text ?? "").Split('|');
            if (parts.Length != 2) throw new RpcError(L.T("Richiesta non valida"));
            string action = parts[0].Trim().ToLowerInvariant(), name = parts[1].Trim();
            if (action != "start" && action != "stop" && action != "restart") throw new RpcError(L.T("Azione non valida"));
            name = RealName(name) ?? throw new RpcError(L.T("Risorsa non trovata"));
            bool isProtected = ProtectedResource(name);
            if (isProtected && (action == "stop" || (action == "restart" && string.Equals(name, Updater, StringComparison.OrdinalIgnoreCase)))) throw new RpcError(L.T("Questa risorsa non si può fermare dal pannello"));
            if (action == "restart" && isProtected) NeedUpdater();
            string state = GetResourceState(name) ?? "";
            if (action == "start" && state == "started") throw new RpcError(L.T("La risorsa è già avviata"));
            if (action == "stop" && state != "started" && state != "starting") throw new RpcError(L.T("La risorsa è già ferma"));
            // Il riavvio passa da ench_aggiorna: FiveM ferma anche le risorse che dipendono da questa e da solo non le riaccende.
            if (action == "restart" && state == "started" && GetResourceState(Updater) == "started") TriggerEvent(Updater + ":riavvia", int.Parse(p.Handle), name);
            else
            {
                NeedCommand(action);
                if (action == "start") ExecuteCommand("refresh"); // file o manifest appena cambiati
                ExecuteCommand(action + " " + name);
            }
            Audit.Log(p, "admin:risorsa", action + " " + name);
            Debug.WriteLine("[ench_nui] admin " + p.Name + ": " + action + " " + name);
            return ResourcesJson();
        }

        /// <summary>Comandi che non sono di ench_core. In console vanno solo quelli delle risorse, "refresh" ed "esempio", ricostruiti pezzo per pezzo: niente ";" né argomenti in più.
        /// Le righe che cominciano con "/" sono i comandi della chat (skin, report, soccorso, auto) e girano sul giocatore admin come se li avesse scritti lui.</summary>
        private string AdminCommand(Player p, string text)
        {
            string[] parts = CommandParts(text);
            bool slash = parts[0].StartsWith("/", StringComparison.Ordinal);
            string head = parts[0].TrimStart('/').ToLowerInvariant();
            if (slash && (head == "skin" || head == "report" || head == "soccorso" || head == "sos" || head == "auto" || head == "car" || head == "back" || head == "torna" || head == "noclip" || head == "nc"))
            {
                int me = int.Parse(p.Handle);
                string rest = parts.Length > 1 ? string.Join(" ", parts.Skip(1)) : "";
                string line0 = "/" + head + (rest.Length > 0 ? " " + rest : "");
                if (head == "skin") { RequirePerm(p, AdminPerms.Commands); TriggerEvent(Ev.LSkin, Token.Get(), me); }
                else if (head == "report")
                {
                    RequirePerm(p, AdminPerms.Commands);
                    if (rest.Length == 0) throw new RpcError(L.T("Scrivi il motivo: /report <testo>"));
                    TriggerEvent(Ev.LReport, Token.Get(), me, rest);
                }
                else if (head == "soccorso" || head == "sos") { RequirePerm(p, AdminPerms.Commands); TriggerEvent(Ev.LSOS, Token.Get(), me); }
                else if (head == "auto" || head == "car") { RequirePerm(p, AdminPerms.Commands); TriggerEvent(Ev.LDriftCar, Token.Get(), me, head == "car" && parts.Length > 1 ? parts[1] : rest); }
                else if (head == "back" || head == "torna") { RequirePerm(p, AdminPerms.Teleport); TeleportBack(p); }
                else { RequirePerm(p, AdminPerms.Noclip); ToggleNoclip(p); }
                Audit.Log(p, "admin:comando", line0.Length > 200 ? line0.Substring(0, 200) : line0);
                Debug.WriteLine("[ench_nui] admin " + p.Name + ": comando " + line0);
                return "{}";
            }
            if (head == "schermo" || head == "screen")
            {
                RequirePerm(p, AdminPerms.Commands);
                int me = int.Parse(p.Handle);
                string arg = parts.Length > 1 ? string.Join(" ", parts.Skip(1)) : "";
                TriggerEvent(Ev.LScreen, Token.Get(), me, arg);
                Audit.Log(p, "admin:comando", ("schermo " + arg).Trim());
                return "{}";
            }
            string line;
            if (ResourceVerb.Contains(head))
            {
                RequirePerm(p, AdminPerms.Resources);
                if (parts.Length != 2 || !ResourceExists(parts[1])) throw new RpcError(L.T("Risorsa non trovata"));
                if (ProtectedResource(parts[1]) && head != "start") throw new RpcError(L.T("Questa risorsa non si può fermare dal pannello"));
                line = head + " " + parts[1];
            }
            else if (head == "refresh" && parts.Length == 1)
            {
                RequirePerm(p, AdminPerms.Commands);
                line = head;
            }
            else if (head == "esempio" && parts.Length == 2 && int.TryParse(parts[1], out int who))
            {
                RequirePerm(p, AdminPerms.Commands);
                if (!ResourceExists("esempio_nexo") || GetResourceState("esempio_nexo") != "started") throw new RpcError(L.T("La risorsa {0} è ferma", "esempio_nexo"));
                line = head + " " + who;
            }
            else throw new RpcError(L.T("Comando non consentito"));
            NeedCommand(head);
            ExecuteCommand(line);
            Audit.Log(p, "admin:comando", line);
            Debug.WriteLine("[ench_nui] admin " + p.Name + ": comando " + line);
            return "{}";
        }

        /// <summary>Posti della guida: elenco pubblicato dal server e pezzo di testo che distingue la voce ("" = tutte).</summary>
        private static readonly Dictionary<string, string[]> Places = new Dictionary<string, string[]>
        {
            { "negozio", new[] { Ev.GlobalShops, "" } }, { "vestiti", new[] { Ev.GlobalCloth, "" } }, { "armeria", new[] { Ev.GlobalArmories, "" } },
            { "deposito", new[] { Ev.GlobalDeposits, "" } }, { "casa", new[] { Ev.GlobalHouses, "" } },
            { "garage", new[] { Ev.GlobalGarages, "garage|" } }, { "sequestro", new[] { Ev.GlobalGarages, "sequestro|" } },
            { "raccolta", new[] { Ev.GlobalActivity, "|raccolta|" } }, { "laboratorio", new[] { Ev.GlobalActivity, "|stazione|" } }, { "mercato", new[] { Ev.GlobalActivity, "|mercato|" } },
            { "centro", new[] { Ev.GlobalJobs, "*|" } }, { "corriere", new[] { Ev.GlobalJobs, "corriere|" } }, { "taxi", new[] { Ev.GlobalJobs, "taxi|" } },
            { "police", new[] { Ev.GlobalJobs, "police|" } }, { "medico", new[] { Ev.GlobalJobs, "medico|" } },
        };

        /// <summary>Porta l'amministratore al posto piu' vicino di quel tipo. Mai da dentro una casa o una cella: hanno un'istanza a parte.</summary>
        private void GuideGo(Player p, string place)
        {
            if (!Places.TryGetValue(place, out var where)) throw new RpcError(L.T("Posto sconosciuto"));
            if (!Ev.IsRp(Bag(p, Ev.BagMode) as string)) throw new RpcError(L.T("Prima entra in città con F4"));
            if (GetPlayerRoutingBucket(p.Handle) >= 8000) throw new RpcError(L.T("Prima esci da qui"));
            var here = Srv.Position(int.Parse(p.Handle));
            Spot best = null;
            foreach (string row in (GetStateBagValue("global", where[0]) as object as string ?? "").Split(';'))
            {
                if (where[1].StartsWith("|", StringComparison.Ordinal) ? !row.Contains(where[1]) : !row.StartsWith(where[1], StringComparison.Ordinal)) continue;
                // Le coordinate sono l'unico campo con almeno due virgole di soli numeri.
                Spot spot = null;
                foreach (string field in row.Split('|')) if (Spot.TryParse(field, out var found)) { spot = found; break; }
                if (spot != null && (best == null || spot.Distance2D(here) < best.Distance2D(here))) best = spot;
            }
            if (best == null) throw new RpcError(L.T("Questo posto non c'è sulla mappa del server"));
            Remember(p, p);
            Audit.Log(p, "guida:vai", place);
            p.TriggerEvent(Ev.CTeleport, best.X, best.Y, best.Z);
        }

        private void Chat(Player p, string text)
        {
            text = new string(text.Where(c => !char.IsControl(c)).ToArray()).Trim();
            if (text.Length == 0) return;
            if (text.Length > 200) throw new RpcError(L.T("Messaggio troppo lungo"));
            int me = int.Parse(p.Handle);
            // /report <testo>: segnalazione agli amministratori (M9.3), non un messaggio in chat.
            if (text.Equals("/report", StringComparison.OrdinalIgnoreCase) || text.StartsWith("/report ", StringComparison.OrdinalIgnoreCase))
            {
                string report = text.Length > 7 ? text.Substring(7).Trim() : "";
                if (report.Length == 0) { Ui.Notify(p, "warn", L.T("Scrivi il motivo: /report <testo>")); return; }
                TriggerEvent(Ev.LReport, Token.Get(), me, report);
                return;
            }
            // /soccorso: chiamata ai medici in turno (M4.5), non un messaggio in chat.
            if (text.Equals("/soccorso", StringComparison.OrdinalIgnoreCase) || text.Equals("/sos", StringComparison.OrdinalIgnoreCase))
            {
                TriggerEvent(Ev.LSOS, Token.Get(), me);
                return;
            }
            // /skin: rifai il personaggio dalla creazione (nome, cognome, corpo e aspetto), non un messaggio in chat.
            if (text.Equals("/skin", StringComparison.OrdinalIgnoreCase))
            {
                TriggerEvent(Ev.LSkin, Token.Get(), me);
                return;
            }
            // /auto <modello> (o /car): cambia l'auto nel Drift, come il comando del server.
            var auto = text.Split(new[] { ' ' }, 2);
            if (auto[0].Equals("/auto", StringComparison.OrdinalIgnoreCase) || auto[0].Equals("/car", StringComparison.OrdinalIgnoreCase))
            {
                TriggerEvent(Ev.LDriftCar, Token.Get(), me, auto.Length > 1 ? auto[1].Trim() : "");
                return;
            }
            // /gara (o /race): gare a checkpoint nel Drift.
            if (auto[0].Equals("/gara", StringComparison.OrdinalIgnoreCase) || auto[0].Equals("/race", StringComparison.OrdinalIgnoreCase))
            {
                TriggerEvent(Ev.LDriftRace, Token.Get(), me, auto.Length > 1 ? auto[1].Trim() : "");
                return;
            }
            // Strumenti dello staff dalla chat: /noclip (/nc) e /back (/torna).
            if (text.Equals("/noclip", StringComparison.OrdinalIgnoreCase) || text.Equals("/nc", StringComparison.OrdinalIgnoreCase))
            {
                RequirePerm(p, AdminPerms.Noclip);
                ToggleNoclip(p);
                return;
            }
            if (text.Equals("/back", StringComparison.OrdinalIgnoreCase) || text.Equals("/torna", StringComparison.OrdinalIgnoreCase))
            {
                RequirePerm(p, AdminPerms.Teleport);
                TeleportBack(p);
                return;
            }
            string mode = Bag(p, Ev.BagMode) as string;
            // Da vicino si parla nell'RP (sempre), in Extraction e Rush District (con "/v"). "//" davanti = tutto il server; "/l" = colleghi.
            bool everyone = text.StartsWith("//", StringComparison.Ordinal), team = text.StartsWith("/l ", StringComparison.Ordinal);
            string job = Bag(p, Ev.BagJob) as string;
            if (team && string.IsNullOrEmpty(job)) throw new RpcError(L.T("Non hai un lavoro"));
            string kind = null;
            if (everyone || team) text = text.Substring(everyone ? 2 : 3).Trim();
            else kind = ChatRules.Command(ref text);
            if (kind == null) kind = team ? "job" : Ev.IsRp(mode) && !everyone ? "near" : "all";
            bool local = !everyone && !team && kind != "all";
            float range = ChatRules.Range(mode, kind);
            if (local && range <= 0) throw new RpcError(L.T("Qui la chat da vicino non c'è"));
            if (kind == "dice") text = L.T("tira i dadi: {0} e {1}", _rng.Next(1, 7), _rng.Next(1, 7));
            if (text.Length == 0) return;
            long now = GetGameTimer();
            int slow = ChatRules.SlowMs(mode);
            if (_chatAt.TryGetValue(p.Handle, out long before) && now - before < slow) throw new RpcError(L.T("Un attimo: qui si scrive un messaggio ogni {0} s", (slow / 1000f).ToString("0.#")));
            _chatAt[p.Handle] = now;
            text = ChatRules.Clean(text, _words ?? (_words = ChatRules.ReadWords(LoadResourceFile(GetCurrentResourceName(), "data/filtro.txt"))));
            if (kind == "try") text += _rng.Next(2) == 0 ? L.T(" (ci riesce)") : L.T(" (non ci riesce)");
            string from = local || team ? Bag(p, Ev.BagChar) as string ?? p.Name : p.Name;
            Debug.WriteLine("[chat] " + p.Name + (local ? L.T(" (vicino, {0})", from) : "") + ": " + text);
            string json = Json.Obj("action", "chat", "from", from, "id", me, "admin", !local && Perms.IsStaff(p), "text", text, "kind", kind);
            var here = Srv.Position(me);
            int bucket = GetPlayerRoutingBucket(p.Handle);
            foreach (var o in Players)
                if (team ? Bag(o, Ev.BagJob) as string == job : !local || (GetPlayerRoutingBucket(o.Handle) == bucket && Vector3.Distance(Srv.Position(int.Parse(o.Handle)), here) <= range)) Ui.Push(o, json);
        }

        private void OnRpc(Player p, int requestId, string name, string s, string number)
        {
            if (requestId <= 0) return;
            bool ok = false;
            string result;
            try
            {
                if (name == null || !_rpc.TryGetValue(name, out var rpc)) throw new RpcError(L.T("Richiesta sconosciuta"));
                if (rpc.Perms != null && !Perms.HasAny(int.Parse(p.Handle), rpc.Perms)) throw new RpcError(L.T("Non hai i permessi"));
                string key = p.Handle + "|" + name;
                long now = GetGameTimer();
                if (_last.TryGetValue(key, out long last) && now - last < rpc.CooldownMs) throw new RpcError(L.T("Troppo veloce, riprova"));
                _last[key] = now;
                long.TryParse(number, out long n);
                if (rpc.Core || rpc.External) { TriggerEvent(rpc.Core ? Ev.LRpc : Ev.LRpcCall, Token.Get(), int.Parse(p.Handle), requestId, name, s ?? "", (int)n); return; }
                if (name == "admin:command" && ForwardCommand(p, requestId, s ?? "")) return;
                result = rpc.Run(p, s ?? "", n);
                ok = true;
                if (rpc.Perms != null && name != "admin:players" && name != "admin:open") Debug.WriteLine("[ench_nui] admin " + p.Name + ": " + name + " " + n + " " + s);
            }
            catch (RpcError e) { result = e.Message; }
            catch (Exception e)
            {
                Debug.WriteLine("[ench_nui] rpc " + name + ": " + e);
                result = L.T("Errore del server");
            }
            p.TriggerEvent("ench_nui:client:rpc", requestId, ok, result);
        }

        private static object Bag(Player p, string key) => GetStateBagValue("player:" + p.Handle, key);

        private Player Target(long id)
        {
            if (id <= 0 || id > 65535 || !Srv.Online((int)id)) throw new RpcError(L.T("Giocatore non trovato"));
            return Players[(int)id];
        }

        private static void Move(Player who, Player to)
        {
            var pos = Srv.Position(int.Parse(to.Handle));
            SetPlayerRoutingBucket(who.Handle, GetPlayerRoutingBucket(to.Handle));
            who.TriggerEvent(Ev.CTeleport, pos.X, pos.Y, pos.Z);
        }

        private string AdminPlayers() => Json.Obj("players", Json.Arr(Players.Select(p => Json.Obj(
            "id", int.Parse(p.Handle), "name", p.Name, "ping", GetPlayerPing(p.Handle),
            "mode", Bag(p, Ev.BagMode) as string ?? Ev.Lobby,
            "money", Conv.Long(Bag(p, Ev.BagCash)) + Conv.Long(Bag(p, Ev.BagBank)),
            "job", Perms.JobOf(int.Parse(p.Handle)), "grade", Perms.GradeOf(int.Parse(p.Handle))))),
            // Lavori di lavori.cfg con i nomi dei gradi: F10 li mostra senza un elenco scritto a mano.
            "jobs", Json.Arr(Perms.Roles().All.Values.Select(r => Json.Obj("id", r.Id, "label", string.IsNullOrEmpty(r.Label) ? r.Id : r.Label, "grades", Quoted(r.Grades)))));

        private void OnDropped(Player p)
        {
            if (int.TryParse(p.Handle, out int id)) { _noclip.Remove(id); _history.Remove(id); }
            foreach (string k in _last.Keys.Where(k => k.StartsWith(p.Handle + "|", StringComparison.Ordinal)).ToArray()) _last.Remove(k);
        }
    }
}
