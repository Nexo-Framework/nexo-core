using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Ponte tra gioco e interfaccia: menu e focus, HUD, richieste al server.</summary>
    public sealed partial class NuiClient : BaseScript
    {
        private const int RpcTimeoutMs = 5000, MaxPending = 8;

        private sealed class Pending { public CallbackDelegate Reply; public int Deadline; }

        private readonly Dictionary<int, Pending> _pending = new Dictionary<int, Pending>();
        private int _nextId, _hudInterval, _closedAt;
        private string _menu, _mode = Ev.Lobby, _lastHud = "", _lastStats = "";
        private readonly bool _hudAllowed = GetConvarInt("ench_hud_show", 1) != 0; // 0 = c'e' l'HUD di un altro script
        private bool _hudWanted = true, _hudShown, _spawned, _keepInput;

        public NuiClient()
        {
            _hudInterval = Math.Max(33, GetConvarInt("ench_hud_ms", 66));

            Callback("close", (data, cb) => { SetMenu(null); cb(Ok()); });
            Callback("rpc", OnNuiRpc);
            Callback("lang", (data, cb) => cb(new Dictionary<string, object> { { "ok", true }, { "lang", L.Lang } }));
            Callback("ready", (data, cb) =>
            {
                // La pagina ha finito di caricarsi (o si e' ricaricata): le si ripete la situazione.
                cb(Ok());
                _hudShown = false;
                _lastStats = null;
                SendNuiMessage(Json.Obj("action", "setMenu", "menu", _menu));
                SendDevice();
                SendSettings();
                SendHudWanted();
                TriggerEvent("ench_nui:client:ready"); // le altre risorse ripetono i loro pannelli
            });
            // Pannelli di altre risorse NEXO: la pagina manda (modulo, azione, testo) e la risorsa ascolta ench_nui:client:mod:<modulo>.
            Callback("mod", (data, cb) =>
            {
                string mod = Text(data, "mod"), text = Text(data, "text");
                cb(Ok());
                if (mod.Length > 0 && mod.Length <= 20 && mod.All(char.IsLower) && text.Length <= 4096) TriggerEvent("ench_nui:client:mod:" + mod, Text(data, "do"), text);
            });
            Callback("look", (data, cb) => { TriggerEvent("ench_core:client:previewLook", Text(data, "look"), data.TryGetValue("swap", out var swap) && swap is bool b && b); cb(Ok()); });
            Callback("camera", (data, cb) => { TriggerEvent("ench_core:client:camera", Text(data, "part")); cb(Ok()); });
            Callback("zoom", (data, cb) => { TriggerEvent("ench_core:client:zoom", (float)Conv.Long(data.TryGetValue("pct", out var z) ? z : null) / 100f); cb(Ok()); });
            Callback("turn", (data, cb) => { TriggerEvent("ench_core:client:turn", (float)Conv.Long(data.TryGetValue("deg", out var d) ? d : null)); cb(Ok()); });
            Callback("open", (data, cb) => { cb(Ok()); SetMenu(Text(data, "menu")); });
            Callback("pause", (data, cb) =>
            {
                cb(Ok());
                string what = Text(data, "what");
                SetMenu(null);
                if (what == "quit") TriggerServerEvent("ench_nui:server:quit");
                else NativePause();
            });
            Callback("screens", (data, cb) => { TriggerEvent("ench_nui:client:screens", data.TryGetValue("on", out var on) && on is bool b && b); cb(Ok()); });
            Callback("command", (data, cb) =>
            {
                string c = Text(data, "text");
                cb(Ok());
                if (c.Length > 0 && c.Length <= 200) ExecuteCommand(c);
            });
            // Segnaposto sulla mappa (tasto M, clic destro): coordinate per il teletrasporto dal pannello o da /tp.
            // Effetti del noclip scelti in F11, uno per l'entrata e uno per l'uscita: li legge ench_core quando si vola (0 nuvola, 1 olografico). Senza valori risponde e basta.
            Callback("noclipFx", (data, cb) =>
            {
                foreach (string side in new[] { "in", "out" })
                    if (data.TryGetValue(side, out object v)) SetResourceKvpInt("noclip_olo_" + side, Conv.Long(v) == 1 ? 1 : 0);
                cb(new Dictionary<string, object> { { "ok", true }, { "in", GetResourceKvpInt("noclip_olo_in") }, { "out", GetResourceKvpInt("noclip_olo_out") } });
            });
            Callback("waypoint", (data, cb) =>
            {
                int blip = GetFirstBlipInfoId(8);
                Vector3 pos = blip != 0 ? GetBlipInfoIdCoord(blip) : new Vector3(0f, 0f, 0f);
                if (blip == 0 || (pos.X == 0f && pos.Y == 0f))
                {
                    cb(Fail(L.T("Metti un segnaposto sulla mappa")));
                    return;
                }
                cb(new Dictionary<string, object> { { "ok", true }, { "x", pos.X }, { "y", pos.Y }, { "z", pos.Z } });
            });

            On.Event(EventHandlers, Ev.CPush, a => SendNuiMessage(a.Str(0)));
            On.Event(EventHandlers, "ench_nui:client:rpc", a => OnRpcResult(a.Int(0), a.Bool(1), a.Str(2)));
            // Un altro script fa camminare con un menu aperto: il gioco riceve anche i tasti. Vale solo per il menu di adesso (vedi SetMenu).
            On.Event(EventHandlers, "ench_nui:client:keepInput", a => { _keepInput = a.Bool(0) && _menu != null; if (!_photoOn) SetNuiFocusKeepInput(_keepInput); });
            On.Event(EventHandlers, "ench_nui:client:open", a => { if (a.Str(0) == "phone") OpenPhone(); else SetMenu(a.Str(0)); });
            On.Event(EventHandlers, "ench_nui:client:closeMenu", a => { if (_menu != null && _menu == a.Str(0)) SetMenu(null); });
            On.Event(EventHandlers, "ench_core:client:spawned", a =>
            {
                _spawned = true;
                if (_menu == "characters" || _menu == "creator" || _menu == "skin" || _menu == "cloth" || _menu == "armory" || _menu == "dealer") SetMenu(null);
                SendNuiMessage(Json.Obj("action", "spawned"));
                PushStats();
            });
            On.Event(EventHandlers, "ench_core:client:studioReady", a =>
            {
                _spawned = false;
                SetMenu(!a.Bool(0) ? "characters" : a.Bool(1) ? "skin" : "creator");
            });
            On.Event(EventHandlers, Ev.CStudio, a => { SetTorch(false); _spawned = false; SetMenu(null); });
            On.Event(EventHandlers, Ev.CMode, a =>
            {
                _mode = a.Str(0) ?? Ev.Lobby;
                if ((_menu == "inventory" || _menu == "shop") && !BagAllowed) SetMenu(null);
                if (_menu == "lab" && _mode != Ev.Lobby || _menu == HandMenu) SetMenu(null);
                if (_menu == "jobs" && !Ev.IsRp(_mode)) SetMenu(null);
                if (ModeMenus.ContainsValue(_menu ?? "") && !ModeMenus.ContainsKey(_mode)) SetMenu(null);
                if ((_menu == "cloth" || _menu == "armory" || _menu == "dealer") && !Ev.IsRp(_mode)) SetMenu(null);
            });
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) { EndPhoto(); EndZoomCam(); SetNuiFocus(false, false); } });

            // Altri script possono scrivere nella nostra chat con gli stessi nomi della chat di FiveM.
            On.Event(EventHandlers, "chat:addMessage", a => ForeignChat(a.Raw(0)));
            On.Event(EventHandlers, "chat:addSuggestion", a =>
            {
                if (a.Str(0) != null) SendNuiMessage(Json.Obj("action", "chatHint", "name", a.Str(0), "help", a.Str(1) ?? ""));
            });
            On.Event(EventHandlers, "chat:removeSuggestion", a => { if (a.Str(0) != null) SendNuiMessage(Json.Obj("action", "chatHint", "name", a.Str(0), "help", null)); });
            On.Event(EventHandlers, "chat:clear", a => SendNuiMessage(Json.Obj("action", "chatClear")));

            Key("ench_guida", L.T("NEXO: guida"), "F1", () => Toggle("guide"));
            Key("ench_menu_modalita", L.T("NEXO: menu della modalità"), "F6", () => { if (ModeMenus.TryGetValue(_mode, out var own)) Toggle(own); });
            Key("ench_modalita", L.T("NEXO: modalità"), "F5", () => Toggle("modes"));
            AddOutsidePhone();
            Key("ench_inventario", L.T("NEXO: inventario"), "TAB", ToggleBag);
            Key("ench_inventario2", L.T("NEXO: inventario (secondo tasto)"), "F2", ToggleBag);
            for (int i = 0; i < BagLayout.Pockets; i++)
            {
                int slot = i;
                Key("ench_rapido" + (i + 1), L.T("NEXO: usa oggetto rapido {0}", (i + 1)), (i + 1).ToString(), () => QuickUse(slot));
            }
            // La chat si apre quando il tasto viene rilasciato, altrimenti la "t" finirebbe nel messaggio.
            RegisterCommand("+ench_chat", new Action<int, List<object>, string>((s, a, r) => { }), false);
            RegisterCommand("-ench_chat", new Action<int, List<object>, string>((s, a, r) => { if (_spawned && _menu == null && !_outsideOpen && !IsPauseMenuActive()) SetMenu("chat"); }), false);
            On.Event(EventHandlers, GearSetup.CHud, a => _gear = a.Int(0));
            On.Event(EventHandlers, GearSetup.CDash, a => _ownDash = a.Bool(0));
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == "ench_mirage" || a.Str(0) == "ench_drift") _ownDash = false; });
            RegisterKeyMapping("+ench_chat", "NEXO: chat", "keyboard", "T");
            Key("ench_rp", L.T("NEXO: Full RP e Semi RP"), "F4", () => Toggle("rp"));
            Key("ench_admin", L.T("NEXO: pannello admin"), "F10", () =>
            {
                if (_menu == "admin") SetMenu(null);
                else TriggerServerEvent("ench_nui:server:rpc", ++_nextId, "admin:open", "", "0");
            });
            // Menu admin rapido: come F10, si apre solo se il server dice di sì.
            Key("ench_admin_rapido", L.T("NEXO: menu admin rapido"), "F11", () =>
            {
                if (_menu == "adminquick") SetMenu(null);
                else if (_menu == null) TriggerServerEvent("ench_nui:server:rpc", ++_nextId, "admin:quick", "", "0");
            });
            On.Event(EventHandlers, Ev.CNoclipHint, a => SendNuiMessage(Json.Obj("action", "noclip", "on", a.Bool(0), "step", a.Int(1), "max", a.Int(2), "speed", a.Int(3))));
            Key("ench_hud", L.T("NEXO: sposta e ridimensiona HUD"), "F7", () => Toggle("hud"));
            // Un'altra risorsa disegna un pezzo dell'HUD e chiede dove metterlo; la minimappa manda anche la sua misura (JSON).
            On.Event(EventHandlers, "ench_nui:client:hudAsk", a =>
            {
                string map = a.Str(0);
                SendNuiMessage(string.IsNullOrEmpty(map) ? Json.Obj("action", "hudAsk") : Json.Obj("action", "hudAsk", "map", new Json.Raw(map)));
            });

            string bag = "player:" + GetPlayerServerId(PlayerId());
            _mode = GetStateBagValue(bag, Ev.BagMode) as object as string ?? Ev.Lobby;
            AddStateBagChangeHandler("", bag, new Action<string, string, object, int, bool>((b, key, value, r, rep) => _lastStats = null));

            Tick += HudTick;
            Tick += PauseTick;
            Tick += SlowTick;
            AddWheel();
            AddBagWheel();
            AddHandEditor();
            AddAim();
            AddPhone();
            AddTorch();
            AddPad();
            AddSettings();
            AddPauseCam();
            Tick += Hello;
        }

        /// <summary>
        /// Chiede a ench_core se si è già in gioco: serve quando questa risorsa riparte da sola. Non dal costruttore, perché la risposta
        /// è immediata e FiveM consegna gli eventi solo a script già registrati: andrebbe persa e i tasti (F3, F5...) resterebbero spenti.
        /// </summary>
        private async Task Hello()
        {
            Tick -= Hello;
            for (int i = 0; i < 20 && !_spawned; i++)
            {
                TriggerEvent("ench_nui:client:hello");
                if (_spawned || _menu != null) return; // in gioco, o nella scelta del personaggio
                await Delay(500);
            }
        }

        // ================================================================== menu
        /// <summary>Modalità con un menu proprio sul tasto F6.</summary>
        private static readonly Dictionary<string, string> ModeMenus = new Dictionary<string, string> { { "aimlab", "aimlab" }, { "ipower", "ipower" }, { "pvp", "pvp" }, { "pvpsquadre", "pvpsquadre" }, { "moto", "motopick" }, { "gangwar", "gangpick" } };

        private void Toggle(string menu) { if (_spawned) SetMenu(_menu == menu ? null : menu); }

        /// <summary>Nelle modalita' con le armi l'inventario non serve: li' TAB e i numeri restano liberi.</summary>
        private bool BagAllowed => Ev.IsLife(_mode) && !ForeignBag;

        /// <summary>Con un inventario di altri (Quasar, ox...) TAB, F2 e i numeri sono suoi. Lo decide ench_bridge.</summary>
        private static bool ForeignBag { get { string v = GetConvar("ench_inventory_active", "nexo"); return v != "nexo" && v != ""; } }

        private void ToggleBag()
        {
            if (!BagAllowed) return;
            // In auto si apre anche il cruscotto: lo controlla e lo apre il server.
            if (_spawned && _menu == null && Ev.IsRp(_mode) && IsPedInAnyVehicle(PlayerPedId(), false)) TriggerServerEvent(Ev.Trunk, 0);
            else Toggle("inventory");
        }

        private void QuickUse(int slot)
        {
            if (_spawned && _menu == null && BagAllowed) SendNuiMessage(Json.Obj("action", "quickUse", "slot", slot));
        }

        // ================================================================== menu pausa
        private const int ControlPause = 199, ControlPauseAlt = 200; // P e START del pad, ESC

        /// <summary>ESC (o START del pad) apre il nostro menu, P non fa niente; quello di GTA si apre solo da li' (impostazioni del gioco); la mappa e' in resources/nexo_mappa, tasto M.</summary>
        private Task PauseTick()
        {
            PauseCamTick();
            bool keyboard = IsUsingKeyboard(2);
            if (keyboard) DisableControlAction(0, ControlPause, true); // P spento sempre, anche prima di entrare
            if (GtaPageTick()) return Task.FromResult(0);
            if (!_spawned || IsPauseMenuActive()) return Task.FromResult(0);
            if (_menu == null && IsNuiFocused()) _closedAt = GetGameTimer(); // e' aperta la finestra di un altro script: il suo ESC non e' il nostro
            DisableControlAction(0, ControlPause, true);
            DisableControlAction(0, ControlPauseAlt, true);
            // Lo stesso ESC (o START tenuto premuto) che ha appena chiuso un menu non deve aprire la pausa.
            if (_menu != null) _pauseWait = true;
            else if (_pauseWait)
            {
                _pauseWait = IsDisabledControlPressed(0, ControlPause) || IsDisabledControlPressed(0, ControlPauseAlt);
                return Task.FromResult(0);
            }
            if (_menu == null && GetGameTimer() - _closedAt > 350 && (!keyboard && IsDisabledControlJustReleased(0, ControlPause) || IsDisabledControlJustReleased(0, ControlPauseAlt))) SetMenu("pause");
            return Task.FromResult(0);
        }

        private bool _pauseWait;

        private static async void NativePause()
        {
            await Delay(100);
            await GtaClosed(); // le opzioni di GTA aperte sotto al nostro menu
            ActivateFrontendMenu((uint)GetHashKey("FE_MENU_VERSION_LANDING_MENU"), false, -1);
        }

        private static void ForeignChat(object message)
        {
            var m = message as IDictionary<string, object>;
            string from = "", text = message as string ?? "";
            if (m != null && m.TryGetValue("args", out var raw) && raw is System.Collections.IEnumerable list && !(raw is string))
            {
                var parts = list.Cast<object>().Select(x => x == null ? "" : x.ToString()).ToArray();
                from = parts.Length > 1 ? parts[0] : "";
                text = string.Join(" ", parts.Length > 1 ? parts.Skip(1) : parts);
            }
            if (text.Length == 0) return;
            SendNuiMessage(Json.Obj("action", "chat", "from", from, "id", 0, "admin", false, "text", text.Length > 400 ? text.Substring(0, 400) : text, "kind", "system"));
        }

        private void SetMenu(string menu)
        {
            if (_menu != null && menu == null) _closedAt = GetGameTimer();
            if (_menu == "inventory" && menu != "inventory" && Ev.IsRp(_mode)) TriggerServerEvent(Ev.StashClose);
            if (_menu == "cloth" && menu != "cloth") TriggerEvent("ench_core:client:clothEnd");
            _menu = menu;
            if (menu == "admin") _staffSeen = true;
            _keepInput = false;
            EndPhoto();
            SetNuiFocusKeepInput(false);
            SetNuiFocus(menu != null, menu != null && menu != "chat");
            SendNuiMessage(Json.Obj("action", "setMenu", "menu", menu));
            TriggerEvent("ench_nui:client:menu", menu);
        }

        /// <summary>Un tasto di NEXO. Tace mentre è aperto il telefono di un altro script, che lascia passare i tasti.</summary>
        private void Key(string command, string label, string key, Action run)
        {
            RegisterCommand(command, new Action<int, List<object>, string>((s, a, r) => { if (!_outsideOpen) run(); }), false);
            RegisterKeyMapping(command, label, "keyboard", key);
        }

        // ================================================================== richieste della NUI
        private void Callback(string name, Action<IDictionary<string, object>, CallbackDelegate> run)
        {
            RegisterNuiCallbackType(name);
            EventHandlers["__cfx_nui:" + name] += new Action<IDictionary<string, object>, CallbackDelegate>((data, cb) =>
            {
                try { run(data ?? new Dictionary<string, object>(), cb); }
                catch (Exception ex) { Debug.WriteLine("[ench_nui] " + name + ": " + ex); cb(Fail(L.T("Errore del client"))); }
            });
        }

        private static string Text(IDictionary<string, object> data, string key) => data.TryGetValue(key, out var v) ? v as string ?? "" : "";

        private static Dictionary<string, object> Ok() => new Dictionary<string, object> { { "ok", true } };
        private static Dictionary<string, object> Fail(string e) => new Dictionary<string, object> { { "ok", false }, { "error", e } };

        private void OnNuiRpc(IDictionary<string, object> data, CallbackDelegate cb)
        {
            string name = data.TryGetValue("name", out var a) ? a as string : null;
            string s = data.TryGetValue("s", out var b) ? b as string ?? "" : "";
            long n = data.TryGetValue("n", out var c) ? Conv.Long(c) : 0;
            if (string.IsNullOrEmpty(name) || name.Length > 64 || s.Length > 1024) { cb(Fail(L.T("Richiesta non valida"))); return; }
            if (_pending.Count >= MaxPending) { cb(Fail(L.T("Troppe richieste"))); return; }
            int id = ++_nextId;
            _pending[id] = new Pending { Reply = cb, Deadline = GetGameTimer() + RpcTimeoutMs };
            TriggerServerEvent("ench_nui:server:rpc", id, name, s, n.ToString());
        }

        private void OnRpcResult(int id, bool ok, string result)
        {
            if (!_pending.TryGetValue(id, out var p)) return;
            _pending.Remove(id);
            p.Reply(ok ? new Dictionary<string, object> { { "ok", true }, { "json", result } } : Fail(result));
        }

        // ================================================================== HUD
        private bool _ownDash; // la Mirage e le auto del Drift mostrano il loro cruscotto: qui il tachimetro si toglie
        private int _gear = GearSetup.HudOff; // marcia del cambio manuale (ench_mirage), -1 = folle

        private async Task HudTick()
        {
            await Delay(_hudInterval);
            bool show = (_hudWanted || _menu == "hud") && _hudAllowed && _spawned && !IsPauseMenuActive();
            if (show != _hudShown)
            {
                _hudShown = show;
                _lastHud = "";
                SendNuiMessage(Json.Obj("action", "hudVisible", "visible", show));
            }
            if (!show) return;

            int ped = PlayerPedId();
            int health = Math.Max(0, Math.Min(100, GetEntityHealth(ped) - 100)); // i giocatori hanno 100..200, 100 = morto
            int veh = GetVehiclePedIsIn(ped, false);
            uint weapon = (uint)GetSelectedPedWeapon(ped);
            int clip = -1, reserve = 0;
            if (veh == 0 && GetWeaponClipSize(weapon) > 1)
            {
                GetAmmoInClip(ped, weapon, ref clip);
                reserve = Math.Max(0, GetAmmoInPedWeapon(ped, weapon) - clip);
            }
            bool drifting = veh != 0 && (_mode == "drift" || _mode == "ipower"); // stessi tachimetri
            string json = Json.Obj("action", "hud", "health", health, "armor", GetPedArmour(ped), "clip", clip, "reserve", reserve,
                "inVehicle", veh != 0 && !_ownDash,
                "speed", veh == 0 ? 0 : (int)Math.Round(GetEntitySpeed(veh) * 3.6f),
                "rpm", veh == 0 ? 0 : (int)(GetVehicleCurrentRpm(veh) * 50f) * 2,
                "gear", veh == 0 ? 0 : _gear > GearSetup.HudOff ? _gear : GetVehicleCurrentGear(veh),
                "manual", veh != 0 && _gear > GearSetup.HudOff,
                "angle", drifting ? DriftAngle(veh) : 0,
                "handbrake", drifting && GetVehicleHandbrake(veh));
            if (json == _lastHud) return; // niente cambi = niente messaggio
            _lastHud = json;
            SendNuiMessage(json);
        }

        /// <summary>Gradi tra il muso dell'auto e la direzione in cui va davvero. Da quasi ferma non ha senso: 0.</summary>
        private static int DriftAngle(int veh)
        {
            Vector3 v = GetEntitySpeedVector(veh, true); // x = lato, y = avanti
            if (v.X * v.X + v.Y * v.Y < 64f) return 0; // 8 m/s, come DriftClient
            return (int)Math.Round(Math.Abs(Math.Atan2(v.X, v.Y)) * 180 / Math.PI);
        }

        private async Task SlowTick()
        {
            await Delay(250);
            if (_lastStats == null) PushStats();
            if (_pending.Count == 0) return;
            int now = GetGameTimer();
            foreach (var kv in _pending.Where(k => now >= k.Value.Deadline).ToArray())
            {
                _pending.Remove(kv.Key);
                kv.Value.Reply(Fail(L.T("Il server non risponde")));
            }
        }

        private void PushStats()
        {
            int me = GetPlayerServerId(PlayerId());
            string bag = "player:" + me;
            string json = Json.Obj("action", "stats", "id", me,
                "cash", Conv.Long((object)GetStateBagValue(bag, Ev.BagCash)), "bank", Conv.Long((object)GetStateBagValue(bag, Ev.BagBank)),
                "kills", Conv.Long((object)GetStateBagValue(bag, Ev.BagKills)), "deaths", Conv.Long((object)GetStateBagValue(bag, Ev.BagDeaths)),
                "xp", Conv.Long((object)GetStateBagValue(bag, Ev.BagXp)), "wins", Conv.Long((object)GetStateBagValue(bag, Ev.BagWins)), "drift", Conv.Long((object)GetStateBagValue(bag, Ev.BagDrift)),
                "food", Conv.Long((object)GetStateBagValue(bag, Ev.BagFood)), "water", Conv.Long((object)GetStateBagValue(bag, Ev.BagWater)),
                "job", GetStateBagValue(bag, Ev.BagJob) as object as string ?? "",
                "name", GetStateBagValue(bag, Ev.BagChar) as object as string ?? "",
                "msgUnread", Conv.Long((object)GetStateBagValue(bag, Ev.BagMsgUnread)),
                "noticesUnread", Conv.Long((object)GetStateBagValue(bag, Ev.BagNoticesUnread)),
                "mode", (GetStateBagValue(bag, Ev.BagMode) as object as string) ?? Ev.Lobby);
            _lastStats = json;
            SendNuiMessage(json);
            TriggerEvent("ench_nui:client:stats", json); // per i maxischermi
        }
    }
}
