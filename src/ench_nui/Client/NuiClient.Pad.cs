using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Controller. Con mouse e tastiera non cambia niente: tutto vale solo se l'ultimo comando arriva dal pad.
    /// Fuori dai menu: freccia su = telefono, freccia giù tenuta = ruota dei menu. Dentro un menu il pad non arriva al browser, quindi i
    /// pulsanti si leggono qui e si mandano alla pagina come parole (web/src/lib/pad.ts); intanto il personaggio resta fermo.
    /// </summary>
    public sealed partial class NuiClient
    {
        private const int DpadDown = 19, DpadUp = 27, StickX = 195, StickY = 196, ScrollY = 198;
        private const int DeviceMs = 200, FirstRepeatMs = 380, RepeatMs = 110, ScrollMs = 50, GuardMs = 700; // un tocco involontario non cambia le scritte
        private static readonly int[] PadControls = { 201, 202, 203, 204, 205, 206, 207, 208, 199 };
        private static readonly string[] PadNames = { "a", "b", "x", "y", "lb", "rb", "lt", "rt", "start" };

        private readonly bool[] _padWas = new bool[PadControls.Length];
        private readonly List<string> _hub = new List<string>();
        private bool _padOn, _padInMenu, _padUpWas, _staffSeen;
        private int _padSince, _padRepeat, _padScroll, _padGuard;
        private string _padDir = "", _lastStick = "";

        private void AddPad() => Tick += PadTick;

        private static bool PadHeld(int control) => IsDisabledControlPressed(2, control) || IsControlPressed(2, control);

        private Task PadTick()
        {
            int now = GetGameTimer();
            bool pad = !IsUsingKeyboard(0);
            if (pad == _padOn) _padSince = now;
            else if (now - _padSince >= DeviceMs)
            {
                _padOn = pad;
                _padSince = now;
                SendDevice();
            }
            if (!_padOn)
            {
                _padInMenu = false;
                if (_hub.Count > 0) CloseHub(false);
                return Task.FromResult(0);
            }

            if (_menu != null && (GtaHidden || !IsPauseMenuActive()))
            {
                if (!_padInMenu)
                {
                    // I pulsanti già premuti quando il menu si apre non contano.
                    _padInMenu = true;
                    for (int i = 0; i < PadControls.Length; i++) _padWas[i] = PadHeld(PadControls[i]);
                    _padDir = Direction(false);
                    _padRepeat = now + FirstRepeatMs;
                }
                if (!_photoOn) HoldPlayer();
                SendStick(_gpsOn);
                ReadPad(now);
                _padGuard = now + GuardMs;
                _padUpWas = true;
                return Task.FromResult(0);
            }
            _padInMenu = false;
            SendStick(false);

            // Il pulsante che ha chiuso il menu non deve far ricaricare, saltare o sparare.
            if (now < _padGuard)
            {
                if (PadControls.Any(PadHeld)) HoldPlayer();
                else _padGuard = 0;
            }
            HubTick();
            // Finestra di un altro script: il focus ferma solo mouse e tastiera, quindi il personaggio si tiene fermo da qui.
            if (IsNuiFocused() && !IsNuiFocusKeepingInput() && !IsPauseMenuActive())
            {
                HoldPlayer();
                _padGuard = now + GuardMs;
            }
            bool up = IsDisabledControlPressed(0, DpadUp) || IsControlPressed(0, DpadUp);
            if (up && !_padUpWas && PadFree) OpenPhone();
            _padUpWas = up;
            return Task.FromResult(0);
        }

        /// <summary>Frecce libere: niente finestre, e non mentre si mira a piedi (lì regolano lo zoom).</summary>
        private bool PadFree => _spawned && _menu == null && !_wheelOpen && !IsNuiFocused() && !IsPauseMenuActive() && !IsEntityDead(PlayerPedId())
            && (IsPedInAnyVehicle(PlayerPedId(), false) || !(IsControlPressed(0, Aiming) || IsDisabledControlPressed(0, Aiming)));

        private static void HoldPlayer()
        {
            DisableAllControlActions(0);
            EnableControlAction(0, 249, true); // voce
        }

        private void ReadPad(int now)
        {
            for (int i = 0; i < PadControls.Length; i++)
            {
                bool held = PadHeld(PadControls[i]);
                if (held && !_padWas[i]) SendPad(PadNames[i]);
                _padWas[i] = held;
            }
            string dir = Direction(_gpsOn || _photoOn);
            if (dir != _padDir)
            {
                _padDir = dir;
                _padRepeat = now + FirstRepeatMs;
                if (dir.Length > 0) SendPad(dir);
            }
            else if (dir.Length > 0 && now >= _padRepeat)
            {
                _padRepeat = now + RepeatMs;
                SendPad(dir);
            }
            float scroll = GetDisabledControlNormal(2, ScrollY);
            if (!_photoOn && Math.Abs(scroll) > 0.35f && now >= _padScroll)
            {
                _padScroll = now + ScrollMs;
                SendPad(scroll > 0 ? "scrolldown" : "scrollup");
            }
        }

        private static void SendPad(string key) => SendNuiMessage(Json.Obj("action", "pad", "key", key));

        /// <summary>I controlli 187-190 possono rispondere anche alla levetta: con arrows valgono solo le frecce.</summary>
        private static string Direction(bool arrows)
        {
            if (arrows && (Axis(StickX) != 0 || Axis(StickY) != 0)) return "";
            if (PadHeld(188)) return "up";
            if (PadHeld(187)) return "down";
            if (PadHeld(189)) return "left";
            if (PadHeld(190)) return "right";
            float x = GetDisabledControlNormal(2, StickX), y = GetDisabledControlNormal(2, StickY);
            if (Math.Max(Math.Abs(x), Math.Abs(y)) < 0.55f) return "";
            return Math.Abs(x) > Math.Abs(y) ? (x > 0 ? "right" : "left") : (y > 0 ? "down" : "up");
        }

        /// <summary>-100..100 a passi di 5, con zona morta: pochi messaggi e nessuna deriva a levetta ferma.</summary>
        private static int Axis(int control)
        {
            float v = GetDisabledControlNormal(2, control);
            return Math.Abs(v) < 0.18f ? 0 : (int)Math.Round(v * 20f) * 5;
        }

        /// <summary>Mappa del telefono: levetta e grilletti servono con il valore vero.</summary>
        private bool _stickOn;
        private void SendStick(bool on)
        {
            if (!on && !_stickOn) return; // gia' a zero: niente testo da comporre a ogni fotogramma
            _stickOn = on;
            string json = Json.Obj("action", "padStick", "x", on ? Axis(StickX) : 0, "y", on ? Axis(StickY) : 0, "zoom", on ? Axis(208) - Axis(207) : 0);
            if (json == _lastStick) return;
            _lastStick = json;
            SendNuiMessage(json);
        }

        // ================================================================== ruota dei menu
        private void HubTick()
        {
            bool held = IsDisabledControlPressed(0, DpadDown) || IsControlPressed(0, DpadDown);
            if (_hub.Count == 0) { if (held && !_padHubWait && PadFree) OpenHub(); if (!held) _padHubWait = false; return; }
            if (!PadFree) { CloseHub(false); _padHubWait = true; return; }
            foreach (int c in WheelBlocks) DisableControlAction(0, c, true);
            AimWheel();
            int at = _wheelX * _wheelX + _wheelY * _wheelY < WheelDead * WheelDead ? -1 : Slice(_wheelX, _wheelY, _hub.Count);
            if (at != _wheelAt) { _wheelAt = at; SendNuiMessage(Json.Obj("action", "wheelAt", "at", at)); }
            if (!held) CloseHub(true);
        }
        private bool _padHubWait;

        private void OpenHub()
        {
            var items = new List<string>();
            void Add(string menu, string label) { _hub.Add(menu); items.Add(Json.Obj("icon", menu, "label", label, "ammo", -1)); }
            Add("modes", L.T("Modalità"));
            if (ModeMenus.TryGetValue(_mode, out var own)) Add(own, L.T("Menu della modalità"));
            if (BagAllowed) Add("inventory", L.T("Inventario"));
            Add("phone", L.T("Telefono"));
            if (Ev.IsRp(_mode)) Add("rp", "RP");
            Add("guide", L.T("Guida"));
            Add("pause", L.T("Pausa"));
            if (_staffSeen || !string.IsNullOrEmpty(GetStateBagValue("player:" + GetPlayerServerId(PlayerId()), Ev.BagPerms) as object as string)) Add("admin", "Admin");
            _wheelAt = -1;
            _wheelX = _wheelY = 0f;
            SendNuiMessage(Json.Obj("action", "wheel", "items", Json.Arr(items)));
        }

        private void CloseHub(bool take)
        {
            string menu = take && _wheelAt >= 0 && _wheelAt < _hub.Count ? _hub[_wheelAt] : null;
            _hub.Clear();
            SendNuiMessage(Json.Obj("action", "wheel", "items", Json.Arr(Enumerable.Empty<string>())));
            if (menu == null) return;
            if (menu == "admin") ExecuteCommand("ench_admin"); // decide il server
            else if (menu == "inventory") ToggleBag();
            else SetMenu(menu);
        }
    }
}
