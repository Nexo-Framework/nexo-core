using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Ruota rapida dell'inventario (ENCH 2): si tiene G, si punta e si lascia per usare l'oggetto. Quali oggetti ci sono lo sa la pagina,
    /// che chiede la borsa al server; qui solo tasto e mira. Con un oggetto in mano G lo rimette nell'inventario.
    /// </summary>
    public sealed partial class NuiClient
    {
        private bool _bagKey;
        private int _bagWheel; // spicchi, 0 = chiusa

        private void AddBagWheel()
        {
            RegisterCommand("+ench_ruota_borsa", new Action<int, List<object>, string>((s, a, r) =>
            {
                if (!_spawned || _menu != null || _outsideOpen || !BagAllowed || IsPauseMenuActive() || IsNuiFocused() || IsEntityDead(PlayerPedId())) return;
                string hand = GetStateBagValue("player:" + GetPlayerServerId(PlayerId()), Ev.BagHand) as object as string;
                if (!string.IsNullOrEmpty(hand)) { TriggerServerEvent(Ev.Hand, 0); return; }
                _bagKey = true;
                SendNuiMessage(Json.Obj("action", "bagWheel"));
            }), false);
            RegisterCommand("-ench_ruota_borsa", new Action<int, List<object>, string>((s, a, r) => { _bagKey = false; CloseBagWheel(true); }), false);
            RegisterKeyMapping("+ench_ruota_borsa", L.T("NEXO: ruota rapida degli oggetti (tieni premuto)"), "keyboard", "G");
            Callback("bagWheel", (data, cb) =>
            {
                int n = data.TryGetValue("n", out object v) ? (int)Conv.Long(v) : 0;
                cb(Json.Obj("ok", true));
                if (!_bagKey || n < 1 || _menu != null || _hub.Count > 0) { SendNuiMessage(Json.Obj("action", "wheel", "items", Json.Arr(Enumerable.Empty<string>()))); return; }
                _bagWheel = Math.Min(8, n);
                _wheelAt = -1;
                _wheelX = _wheelY = 0f;
            });
            Tick += BagWheelTick;
        }

        private Task BagWheelTick()
        {
            if (_bagWheel == 0) return Delay(50);
            if (_menu != null || !BagAllowed || IsPauseMenuActive() || IsNuiFocused() || IsEntityDead(PlayerPedId())) { CloseBagWheel(false); return Task.FromResult(0); }
            foreach (int c in WheelBlocks) DisableControlAction(0, c, true);
            AimWheel();
            int at = _wheelX * _wheelX + _wheelY * _wheelY < WheelDead * WheelDead ? -1 : Slice(_wheelX, _wheelY, _bagWheel);
            if (at != _wheelAt) { _wheelAt = at; SendNuiMessage(Json.Obj("action", "wheelAt", "at", at)); }
            return Task.FromResult(0);
        }

        private void CloseBagWheel(bool use)
        {
            if (_bagWheel == 0) return;
            _bagWheel = 0;
            SendNuiMessage(Json.Obj("action", "bagWheelEnd", "at", use ? _wheelAt : -1));
        }
    }
}
