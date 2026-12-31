using System;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Levetta destra come pedali (StickPedals), letta dai comandi di gioco. Ha tre nomi diversi (menu, script, visuale) e non tutti
    /// rispondono alla guida: vale il primo che si muove.
    /// </summary>
    internal sealed class RightStick
    {
        private static readonly int[] Pad = { 2, 0, 0 }, X = { 197, 220, 1 }, Y = { 198, 221, 2 };
        /// <summary>Il massimo letto da ognuno dei tre nomi: finisce nel log quando si scende.</summary>
        public readonly float[] Seen = new float[3];
        public readonly StickPedals Pedals = new StickPedals();

        public void Read()
        {
            float x = 0, y = 0;
            for (int i = 0; i < 3; i++)
            {
                float sx = Axis(Pad[i], X[i]), sy = Axis(Pad[i], Y[i]);
                Seen[i] = Math.Max(Seen[i], Math.Abs(sy));
                if (Math.Max(Math.Abs(x), Math.Abs(y)) < 0.15f) { x = sx; y = sy; }
            }
            Pedals.Step(x, y);
        }

        private static float Axis(int pad, int control)
        {
            float a = GetControlNormal(pad, control), b = GetDisabledControlNormal(pad, control);
            return Math.Abs(a) > Math.Abs(b) ? a : b;
        }
    }

    internal static class Thrust
    {
        /// <summary>Spinge o frena lungo il mezzo (m/s2) cambiando la velocita', come il NOS del Drift. Una frenata si ferma a zero.</summary>
        public static void Along(int veh, float accel, float dt, float ahead)
        {
            float step = accel * dt;
            if (step * ahead < 0 && Math.Abs(step) > Math.Abs(ahead)) step = -ahead;
            Vector3 v = GetEntityVelocity(veh), f = GetEntityForwardVector(veh);
            SetEntityVelocity(veh, v.X + f.X * step, v.Y + f.Y * step, v.Z + f.Z * step);
        }
    }

    /// <summary>Cruscotto della risorsa (html/): segue l'HUD di Nexo e sparisce sotto i menu. Al massimo 30 messaggi al secondo e solo se qualcosa cambia.</summary>
    internal sealed class DashPage
    {
        private const int EveryMs = 33, BeatMs = 500;
        private readonly string _action;
        private bool _wanted = GetExternalKvpInt("ench_nui", "nexo_hud") != 1, _menu, _editing, _shown;
        private int _at, _beat;
        private string _last = "", _place;

        /// <summary>piece = nome del pezzo nella schermata F7 (web/src/store/hudLayout.ts).</summary>
        public DashPage(string action, string piece, EventHandlerDictionary handlers)
        {
            _action = action;
            On.Event(handlers, "ench_nui:client:hudWanted", a => _wanted = a.Bool(0));
            On.Event(handlers, "ench_nui:client:menu", a => { string m = a.Str(0); _menu = !string.IsNullOrEmpty(m) && m != "chat" && m != "hud"; _editing = m == "hud"; });
            On.Event(handlers, "ench_nui:client:mod:hud", a =>
            {
                int[] p = a.Str(0) == "posti" ? DialPlace.Piece(a.Str(1), piece) : null;
                if (p == null) return;
                _place = Json.Obj("action", "hudPosto", "x", p[0], "y", p[1], "s", p[2], "r", p[3], "off", p[4]);
                SendNuiMessage(_place);
            });
            BaseScript.TriggerEvent("ench_nui:client:hudAsk", "");
        }

        public void Show(bool on)
        {
            on = on && (_wanted || _editing) && !_menu && !IsPauseMenuActive() && !IsScreenFadedOut();
            if (on == _shown) return;
            _shown = on;
            _last = "";
            if (on && _place != null) SendNuiMessage(_place); // la pagina puo' essersi caricata dopo
            if (!on) SendNuiMessage(Json.Obj("action", _action, "show", false));
            BaseScript.TriggerEvent(GearSetup.CDash, on);
        }

        /// <summary>Vero quando e' ora di preparare un nuovo messaggio.</summary>
        public bool Due()
        {
            int now = GetGameTimer();
            if (!_shown || now - _at < EveryMs) return false;
            _at = now;
            return true;
        }

        public void Send(string json)
        {
            if (json == _last && GetGameTimer() - _beat < BeatMs) return;
            _last = json;
            _beat = GetGameTimer();
            SendNuiMessage(json);
        }
    }
}
