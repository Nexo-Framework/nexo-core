using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Ponte tra gioco e interfaccia: menu e focus, HUD, richieste al server.</summary>
    public sealed class NuiClient : BaseScript
    {
        private const int RpcTimeoutMs = 5000, MaxPending = 8;

        private sealed class Pending { public CallbackDelegate Reply; public int Deadline; }

        private readonly Dictionary<int, Pending> _pending = new Dictionary<int, Pending>();
        private int _nextId, _hudInterval, _closedAt;
        private string _menu, _mode = Ev.Lobby, _lastHud = "", _lastStats = "";
        private readonly bool _hudAllowed = GetConvarInt("ench_hud_show", 1) != 0; // 0 = c'e' l'HUD di un altro script
        private bool _hudWanted = true, _hudShown, _spawned;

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
            });
            Callback("look", (data, cb) => { TriggerEvent("ench_core:client:previewLook", Text(data, "look")); cb(Ok()); });
            Callback("camera", (data, cb) => { TriggerEvent("ench_core:client:camera", Text(data, "part")); cb(Ok()); });
            Callback("turn", (data, cb) => { TriggerEvent("ench_core:client:turn", (float)Conv.Long(data.TryGetValue("deg", out var d) ? d : null)); cb(Ok()); });
            Callback("open", (data, cb) => { cb(Ok()); SetMenu(Text(data, "menu")); });
            Callback("pause", (data, cb) =>
            {
                cb(Ok());
                string what = Text(data, "what");
                SetMenu(null);
                if (what == "quit") TriggerServerEvent("ench_nui:server:quit");
                else NativePause(what == "map");
            });
            Callback("screens", (data, cb) => { TriggerEvent("ench_nui:client:screens", data.TryGetValue("on", out var on) && on is bool b && b); cb(Ok()); });
            Callback("command", (data, cb) =>
            {
                string c = Text(data, "text");
                cb(Ok());
                if (c.Length > 0 && c.Length <= 200) ExecuteCommand(c);
            });
            // Segnaposto sulla mappa (ESC > Mappa, clic destro): coordinate per il teletrasporto dal pannello o da /tp.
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
            On.Event(EventHandlers, "ench_nui:client:open", a => SetMenu(a.Str(0)));
            On.Event(EventHandlers, "ench_core:client:spawned", a =>
            {
                _spawned = true;
                if (_menu == "characters" || _menu == "creator" || _menu == "skin" || _menu == "cloth" || _menu == "armory") SetMenu(null);
                SendNuiMessage(Json.Obj("action", "spawned"));
                PushStats();
            });
            On.Event(EventHandlers, "ench_core:client:studioReady", a =>
            {
                _spawned = false;
                SetMenu(!a.Bool(0) ? "characters" : a.Bool(1) ? "skin" : "creator");
            });
            On.Event(EventHandlers, Ev.CStudio, a => { _spawned = false; SetMenu(null); });
            On.Event(EventHandlers, Ev.CMode, a =>
            {
                _mode = a.Str(0) ?? Ev.Lobby;
                if ((_menu == "inventory" || _menu == "shop") && !BagAllowed) SetMenu(null);
                if (_menu == "jobs" && !Ev.IsRp(_mode)) SetMenu(null);
                if ((_menu == "cloth" || _menu == "armory") && !Ev.IsRp(_mode)) SetMenu(null);
            });
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) SetNuiFocus(false, false); });

            // Altri script possono scrivere nella nostra chat con gli stessi nomi della chat di FiveM.
            On.Event(EventHandlers, "chat:addMessage", a => ForeignChat(a.Raw(0)));
            On.Event(EventHandlers, "chat:addSuggestion", a =>
            {
                if (a.Str(0) != null) SendNuiMessage(Json.Obj("action", "chatHint", "name", a.Str(0), "help", a.Str(1) ?? ""));
            });
            On.Event(EventHandlers, "chat:removeSuggestion", a => { if (a.Str(0) != null) SendNuiMessage(Json.Obj("action", "chatHint", "name", a.Str(0), "help", null)); });
            On.Event(EventHandlers, "chat:clear", a => SendNuiMessage(Json.Obj("action", "chatClear")));

            Key("ench_guida", L.T("NEXO: guida"), "F1", () => Toggle("guide"));
            Key("ench_modalita", L.T("NEXO: modalità"), "F5", () => Toggle("modes"));
            Key("ench_telefono", L.T("NEXO: telefono"), "F3", () => Toggle("phone"));
            Key("ench_inventario", L.T("NEXO: inventario"), "TAB", ToggleBag);
            Key("ench_inventario2", L.T("NEXO: inventario (secondo tasto)"), "F2", ToggleBag);
            for (int i = 0; i < 5; i++)
            {
                int slot = i;
                Key("ench_rapido" + (i + 1), L.T("NEXO: usa oggetto rapido {0}", (i + 1)), (i + 1).ToString(), () => QuickUse(slot));
            }
            // La chat si apre quando il tasto viene rilasciato, altrimenti la "t" finirebbe nel messaggio.
            RegisterCommand("+ench_chat", new Action<int, List<object>, string>((s, a, r) => { }), false);
            RegisterCommand("-ench_chat", new Action<int, List<object>, string>((s, a, r) => { if (_spawned && _menu == null && !IsPauseMenuActive()) SetMenu("chat"); }), false);
            RegisterKeyMapping("+ench_chat", "NEXO: chat", "keyboard", "T");
            Key("ench_rp", L.T("NEXO: Full RP e Semi RP"), "F4", () => Toggle("rp"));
            Key("ench_admin", L.T("NEXO: pannello admin"), "F10", () =>
            {
                if (_menu == "admin") SetMenu(null);
                else TriggerServerEvent("ench_nui:server:rpc", ++_nextId, "admin:open", "", "0");
            });
            Key("ench_hud", L.T("NEXO: mostra o nascondi HUD"), "F7", () => _hudWanted = !_hudWanted);

            string bag = "player:" + GetPlayerServerId(PlayerId());
            _mode = GetStateBagValue(bag, Ev.BagMode) as object as string ?? Ev.Lobby;
            AddStateBagChangeHandler("", bag, new Action<string, string, object, int, bool>((b, key, value, r, rep) => _lastStats = null));

            Tick += HudTick;
            Tick += PauseTick;
            Tick += SlowTick;
            TriggerEvent("ench_nui:client:hello");
        }

        // ================================================================== menu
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
        private const int ControlPause = 199, ControlPauseAlt = 200; // P, ESC

        /// <summary>ESC e P aprono il nostro menu; quello di GTA si apre solo da li' (mappa e impostazioni del gioco).</summary>
        private Task PauseTick()
        {
            if (!_spawned || IsPauseMenuActive()) return Task.FromResult(0);
            if (_menu == null && IsNuiFocused()) _closedAt = GetGameTimer(); // e' aperta la finestra di un altro script: il suo ESC non e' il nostro
            DisableControlAction(0, ControlPause, true);
            DisableControlAction(0, ControlPauseAlt, true);
            // Lo stesso ESC che ha appena chiuso un menu non deve aprire la pausa.
            if (_menu == null && GetGameTimer() - _closedAt > 350 && (IsDisabledControlJustReleased(0, ControlPause) || IsDisabledControlJustReleased(0, ControlPauseAlt))) SetMenu("pause");
            return Task.FromResult(0);
        }

        private static async void NativePause(bool map)
        {
            await Delay(100);
            ActivateFrontendMenu((uint)GetHashKey(map ? "FE_MENU_VERSION_MP_PAUSE" : "FE_MENU_VERSION_LANDING_MENU"), false, -1);
            if (!map) return;
            for (int i = 0; i < 40 && !IsPauseMenuActive(); i++) await Delay(50);
            await Delay(100);
            PauseMenuceptionGoDeeper(0); // entra subito nella mappa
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
            SetNuiFocus(menu != null, menu != null && menu != "chat");
            SendNuiMessage(Json.Obj("action", "setMenu", "menu", menu));
        }

        private static void Key(string command, string label, string key, Action run)
        {
            RegisterCommand(command, new Action<int, List<object>, string>((s, a, r) => run()), false);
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
        private async Task HudTick()
        {
            await Delay(_hudInterval);
            bool show = _hudWanted && _hudAllowed && _spawned && !IsPauseMenuActive();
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
            string json = Json.Obj("action", "hud", "health", health, "armor", GetPedArmour(ped), "clip", clip, "reserve", reserve,
                "inVehicle", veh != 0,
                "speed", veh == 0 ? 0 : (int)Math.Round(GetEntitySpeed(veh) * 3.6f),
                "rpm", veh == 0 ? 0 : (int)(GetVehicleCurrentRpm(veh) * 50f) * 2,
                "gear", veh == 0 ? 0 : GetVehicleCurrentGear(veh));
            if (json == _lastHud) return; // niente cambi = niente messaggio
            _lastHud = json;
            SendNuiMessage(json);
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
