using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Maxischermi nel mondo: una pagina web (ui/screen) disegnata su un rettangolo, senza toccare modelli o texture del gioco.
    /// Una sola pagina per tutti gli schermi, creata solo quando ci si avvicina al primo. Si spengono da F3 > Impostazioni o con "setr ench_screens 0".
    /// </summary>
    public sealed class ScreenClient : BaseScript
    {
        private const int Width = 1024, Height = 576;
        private const float ShowDistance = 90f;
        private const string Txd = "nexo_screen", Txn = "page";

        private sealed class Screen
        {
            public string Mode;
            public float X, Y, Z, Fx, Fy, W, Lift;
            public bool Grounded;
        }

        private readonly List<Screen> _screens = new List<Screen>();
        private readonly string _bag;
        private long _dui;
        private bool _on, _ready;
        private Screen _near;
        private string _mode = Ev.Lobby, _stats, _boards, _match;

        public ScreenClient()
        {
            _bag = "player:" + GetPlayerServerId(PlayerId());
            _on = GetConvarInt("ench_screens", 1) == 1 && GetResourceKvpInt("screens_off") == 0;
            _mode = GetStateBagValue(_bag, Ev.BagMode) as object as string ?? Ev.Lobby;
            ReadScreens(GetStateBagValue("global", Ev.GlobalScreens) as object as string);
            _boards = GetStateBagValue("global", Ev.GlobalBoards) as object as string;

            AddStateBagChangeHandler(Ev.GlobalScreens, "global", new Action<string, string, object, int, bool>((b, k, v, r, rep) => On.Try("schermi", () => ReadScreens(v as string))));
            AddStateBagChangeHandler(Ev.GlobalBoards, "global", new Action<string, string, object, int, bool>((b, k, v, r, rep) => { _boards = v as string; Send("boards", _boards); }));
            On.Event(EventHandlers, Ev.CMode, a => { _mode = a.Str(0) ?? Ev.Lobby; _match = null; _near = null; Send("mode", "\"" + _mode + "\""); });
            On.Event(EventHandlers, "ench_nui:client:stats", a => { _stats = a.Str(0); Send("stats", _stats); });
            On.Event(EventHandlers, "ench_nui:client:screens", a =>
            {
                _on = a.Bool(0) && GetConvarInt("ench_screens", 1) == 1;
                SetResourceKvpInt("screens_off", a.Bool(0) ? 0 : 1);
                if (!_on) _near = null;
            });
            On.Event(EventHandlers, Ev.CPush, a =>
            {
                string json = a.Str(0);
                if (json == null || !json.StartsWith("{\"action\":\"match\"", StringComparison.Ordinal)) return;
                _match = json;
                Send("match", json);
            });
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName() && _dui != 0) DestroyDui(_dui); });
            Tick += Look;
            Tick += Draw;
        }

        private void ReadScreens(string text)
        {
            _screens.Clear();
            _near = null;
            var c = CultureInfo.InvariantCulture;
            foreach (string t in (text ?? "").Split(';'))
            {
                var p = t.Split('|');
                if (p.Length != 4) continue;
                var v = p[1].Split(',');
                if (v.Length != 4) continue;
                double rad = float.Parse(v[3], c) * Math.PI / 180;
                _screens.Add(new Screen
                {
                    Mode = p[0], X = float.Parse(v[0], c), Y = float.Parse(v[1], c), Z = float.Parse(v[2], c),
                    Fx = (float)-Math.Sin(rad), Fy = (float)Math.Cos(rad), W = float.Parse(p[2], c), Lift = float.Parse(p[3], c),
                });
            }
        }

        /// <summary>value e' gia' JSON.</summary>
        private void Send(string kind, string value)
        {
            if (_dui != 0 && _ready && value != null) SendDuiMessage(_dui, "{\"kind\":\"" + kind + "\",\"data\":" + value + "}");
        }

        private void SendAll()
        {
            Send("mode", "\"" + _mode + "\"");
            Send("boards", _boards);
            Send("stats", _stats);
            Send("match", _match);
        }

        private async Task Look()
        {
            await Delay(400);
            if (!_on) return;
            Vector3 me = GetEntityCoords(PlayerPedId(), true);
            Screen near = null;
            foreach (var s in _screens)
                if (s.Mode == _mode && Vector3.Distance(me, new Vector3(s.X, s.Y, s.Z)) < ShowDistance) near = s;
            if (near != null && !near.Grounded)
            {
                float z = 0f;
                if (GetGroundZFor_3dCoord(near.X, near.Y, near.Z + 3f, ref z, false) && Math.Abs(z - near.Z) < 5f) near.Z = z;
                near.Grounded = true;
            }
            if (near != null && _dui == 0) await Create();
            _near = near;
        }

        private async Task Create()
        {
            _dui = CreateDui("https://cfx-nui-" + GetCurrentResourceName() + "/ui/screen/index.html?lang=" + L.Lang, Width, Height);
            for (int i = 0; i < 100 && !IsDuiAvailable(_dui); i++) await Delay(50);
            CreateRuntimeTextureFromDuiHandle(CreateRuntimeTxd(Txd), Txn, GetDuiHandle(_dui));
            await Delay(1500); // il tempo di aprire la pagina, che poi riceve i dati
            _ready = true;
            SendAll();
            Resend();
        }

        /// <summary>Su un PC lento la pagina puo' metterci di piu': i dati si ripetono due volte.</summary>
        private async void Resend()
        {
            await Delay(3000);
            SendAll();
            await Delay(8000);
            SendAll();
        }

        private async Task Draw()
        {
            var s = _near;
            if (s == null || !_ready) { await Delay(200); return; }
            float hw = s.W / 2, h = s.W * Height / Width, rx = -s.Fy, ry = s.Fx; // r = destra dello schermo vista da chi lo guarda
            float x1 = s.X - rx * hw, y1 = s.Y - ry * hw, x2 = s.X + rx * hw, y2 = s.Y + ry * hw, z1 = s.Z + s.Lift, z2 = z1 + h;
            Quad(x1, y1, x2, y2, z1, z2, s.Fx * 0.02f, s.Fy * 0.02f);
            Quad(x2, y2, x1, y1, z1, z2, -s.Fx * 0.02f, -s.Fy * 0.02f); // anche il retro si legge
        }

        private static void Quad(float ax, float ay, float bx, float by, float z1, float z2, float ox, float oy)
        {
            ax += ox; bx += ox; ay += oy; by += oy;
            DrawSpritePoly(bx, by, z1, bx, by, z2, ax, ay, z2, 255, 255, 255, 255, Txd, Txn, 1f, 1f, 1f, 1f, 0f, 1f, 0f, 0f, 1f);
            DrawSpritePoly(ax, ay, z2, ax, ay, z1, bx, by, z1, 255, 255, 255, 255, Txd, Txn, 0f, 0f, 1f, 0f, 1f, 1f, 1f, 1f, 1f);
        }
    }
}
