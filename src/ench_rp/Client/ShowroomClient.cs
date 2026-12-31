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
    /// Auto esposte nei concessionari (data/concessionario.txt, pubblicate in ench_showroom). Le vede solo chi e' vicino e non esistono
    /// per il server: niente furti, niente doppioni. Acquisto, soldi e posti li controlla il server (dealer:buyHere).
    /// </summary>
    public sealed class ShowroomClient : BaseScript
    {
        private const float SpawnNear = 70f, DropFar = 95f, LabelNear = 7f, UseNear = 3.2f;
        private const int ControlUse = 38; // E

        private sealed class Stand { public Vector3 At; public float Heading; public Car Default, Shown; public int Entity; public bool Busy; }
        private sealed class Car { public string Model, Label; public int Color1, Color2; }

        private readonly List<Stand> _stands = new List<Stand>();
        private bool _on, _open;
        private int _near = -1, _cam;

        public ShowroomClient()
        {
            CamEnd.Listen(EventHandlers);
            On.Event(EventHandlers, Ev.CMode, a => Set(Ev.IsRp(a.Str(0))));
            Target.Init(EventHandlers, id => { if (_on && !_open && id.StartsWith("auto:") && int.TryParse(id.Substring(5), out int i) && i >= 0 && i < _stands.Count) Use(_stands[i]); });
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) Set(false); });
            On.Event(EventHandlers, "ench_nui:client:menu", a => { bool open = a.Str(0) == "dealer"; if (_open && !open) EndCamera(); _open = open; });
            // La pagina chiede di vedere un modello: modello|nome|colore1|colore2, dal catalogo del server.
            On.Event(EventHandlers, "ench_nui:client:mod:dealer", a =>
            {
                var p = (a.Str(1) ?? "").Split('|');
                if (_on && _open && a.Str(0) == "show" && p.Length == 4 && int.TryParse(p[2], out int c1) && int.TryParse(p[3], out int c2))
                    Show(new Car { Model = p[0], Label = p[1], Color1 = c1, Color2 = c2 });
            });
            Set(Ev.IsRp(GetStateBagValue("player:" + GetPlayerServerId(PlayerId()), Ev.BagMode) as object as string)); // riavvio a partita in corso
        }

        private void Set(bool on)
        {
            if (on == _on) return;
            _on = on;
            if (!on)
            {
                Tick -= Look; Tick -= Draw;
                EndCamera();
                foreach (var s in _stands) Drop(s);
                _stands.Clear();
                Target.Clear("auto:");
                _near = -1;
                return;
            }
            var inv = CultureInfo.InvariantCulture;
            foreach (string t in (GetStateBagValue("global", Ev.GlobalShowroom) as object as string ?? "").Split(';'))
            {
                var p = t.Split('|'); // modello|scritta|x,y,z,dir|colore1|colore2
                if (p.Length != 5) continue;
                var v = p[2].Split(',');
                var car = new Car { Model = p[0], Label = p[1], Color1 = int.Parse(p[3], inv), Color2 = int.Parse(p[4], inv) };
                _stands.Add(new Stand { At = new Vector3(float.Parse(v[0], inv), float.Parse(v[1], inv), float.Parse(v[2], inv)), Heading = float.Parse(v[3], inv), Default = car, Shown = car });
            }
            if (_stands.Count == 0) return;
            Tick += Look;
            Tick += Draw;
        }

        // ------------------------------------------------------------------ auto
        private async Task Look()
        {
            await Delay(400);
            Vector3 me = GetEntityCoords(PlayerPedId(), true);
            int near = -1;
            float best = LabelNear;
            for (int i = 0; i < _stands.Count; i++)
            {
                var s = _stands[i];
                float d = Vector3.Distance(me, s.At);
                if (d < best) { best = d; near = i; }
                if (d > DropFar) { Drop(s); s.Shown = s.Default; }
                else if (d < SpawnNear && !DoesEntityExist(s.Entity) && !s.Busy) await Place(s);
            }
            _near = near;
            Target.Begin("auto:");
            for (int i = 0; i < _stands.Count; i++)
            {
                var s = _stands[i];
                if (_open || !DoesEntityExist(s.Entity) || Vector3.Distance(me, s.At) > 12f) continue;
                Target.Set("auto:" + i, new Vector3(s.At.X, s.At.Y, s.At.Z + 0.7f), L.T("Guarda e compra"), s.Shown.Label, use: UseNear);
            }
            Target.End("auto:");
        }

        private async Task Place(Stand s)
        {
            s.Busy = true;
            try
            {
                var car = s.Shown;
                uint model = (uint)GetHashKey(car.Model);
                if (!IsModelInCdimage(model) || !IsModelAVehicle(model)) return;
                RequestModel(model);
                for (int i = 0; i < 100 && !HasModelLoaded(model); i++) await Delay(50);
                if (!HasModelLoaded(model) || !_on || car != s.Shown) { SetModelAsNoLongerNeeded(model); return; }
                // Il pavimento e' dell'interno: finche' non c'e', l'auto cadrebbe sotto.
                int room = GetInteriorAtCoords(s.At.X, s.At.Y, s.At.Z + 1f);
                if (room != 0) { PinInteriorInMemory(room); for (int i = 0; i < 60 && !IsInteriorReady(room); i++) await Delay(50); }
                RequestCollisionAtCoord(s.At.X, s.At.Y, s.At.Z);
                Drop(s);
                if (!_on || car != s.Shown) { SetModelAsNoLongerNeeded(model); return; }
                int v = CreateVehicle(model, s.At.X, s.At.Y, s.At.Z + 0.6f, s.Heading, false, false);
                SetModelAsNoLongerNeeded(model);
                if (v == 0) return;
                s.Entity = v;
                SetEntityAsMissionEntity(v, true, true);
                SetVehicleColours(v, car.Color1, car.Color2);
                SetVehicleDirtLevel(v, 0f);
                SetVehicleNumberPlateText(v, "NEXO");
                SetVehicleDoorsLocked(v, 3);
                SetEntityInvincible(v, true);
                SetVehicleOnGroundProperly(v);
                FreezeEntityPosition(v, true);
            }
            finally { s.Busy = false; }
        }

        private static void Drop(Stand s)
        {
            int v = s.Entity;
            s.Entity = 0;
            if (v != 0 && DoesEntityExist(v)) { SetEntityAsMissionEntity(v, true, true); DeleteVehicle(ref v); }
        }

        /// <summary>Mostra il modello scelto nel posto piu' vicino e gli mette davanti la telecamera.</summary>
        private async void Show(Car car)
        {
            Vector3 me = GetEntityCoords(PlayerPedId(), true);
            var s = _stands.OrderBy(x => Vector3.Distance(me, x.At)).FirstOrDefault();
            if (s == null || Vector3.Distance(me, s.At) > SpawnNear) return;
            if (s.Shown.Model != car.Model || !DoesEntityExist(s.Entity))
            {
                s.Shown = car;
                for (int i = 0; i < 100 && s.Busy; i++) await Delay(50);
                if (s.Shown != car) return; // nel frattempo ne ha scelta un'altra
                Drop(s);
                await Place(s);
            }
            if (_open && DoesEntityExist(s.Entity)) StartCamera(s.Entity);
        }

        // ------------------------------------------------------------------ telecamera
        private static readonly float[][] Views = { new[] { 2.8f, 5.2f }, new[] { -2.8f, 5.2f }, new[] { 2.8f, -5.2f }, new[] { -2.8f, -5.2f }, new[] { 5f, 1f }, new[] { -5f, 1f } };

        private void StartCamera(int car)
        {
            Vector3 to = GetOffsetFromEntityInWorldCoords(car, 0f, 0f, 0.3f), from = to;
            foreach (var v in Views)
            {
                from = GetOffsetFromEntityInWorldCoords(car, v[0], v[1], 1.1f);
                // Il primo lato senza muri o altre auto in mezzo.
                int ray = StartExpensiveSynchronousShapeTestLosProbe(from.X, from.Y, from.Z, to.X, to.Y, to.Z, 1 | 2 | 16, car, 4);
                bool hit = false;
                Vector3 end = new Vector3(), normal = new Vector3();
                int entity = 0;
                GetShapeTestResult(ray, ref hit, ref end, ref normal, ref entity);
                if (!hit) break;
            }
            if (_cam == 0)
            {
                TriggerEvent("ench_nui:client:view", "dealer", true); // la prima persona si fa da parte
                _cam = CreateCam("DEFAULT_SCRIPTED_CAMERA", true);
            }
            SetCamCoord(_cam, from.X, from.Y, from.Z);
            PointCamAtCoord(_cam, to.X, to.Y, to.Z);
            SetCamFov(_cam, 50f);
            SetCamActive(_cam, true);
            CamEnd.Show(_cam, 400);
        }

        private void EndCamera()
        {
            if (_cam == 0) return;
            CamEnd.Stop(_cam, 300);
            _cam = 0;
            TriggerEvent("ench_nui:client:view", "dealer", false);
        }

        // ------------------------------------------------------------------ scritta e tasto
        private async Task Draw()
        {
            if (_open || _near < 0 || _near >= _stands.Count || !DoesEntityExist(_stands[_near].Entity)) { await Delay(200); return; }
            var s = _stands[_near];
            Text3D(s.At.X, s.At.Y, s.At.Z + 2.1f, s.Shown.Label);
            if (Target.Ready) return;
            int ped = PlayerPedId();
            if (Vector3.Distance(GetEntityCoords(ped, true), s.At) > UseNear || IsPedInAnyVehicle(ped, false)) return;
            BeginTextCommandDisplayHelp("STRING");
            AddTextComponentSubstringPlayerName("~INPUT_CONTEXT~ " + L.T("Guarda e compra"));
            EndTextCommandDisplayHelp(0, false, true, -1);
            if (IsControlJustPressed(0, ControlUse)) Use(s);
        }

        private static void Use(Stand s)
        {
            TriggerEvent(Ev.CPush, Json.Obj("action", "dealerCar", "model", s.Shown.Model));
            TriggerEvent("ench_nui:client:open", "dealer");
        }

        private static void Text3D(float x, float y, float z, string text)
        {
            SetDrawOrigin(x, y, z, 0);
            SetTextFont(4);
            SetTextScale(0f, 0.42f);
            SetTextColour(255, 255, 255, 230);
            SetTextOutline();
            SetTextCentre(true);
            BeginTextCommandDisplayText("STRING");
            AddTextComponentSubstringPlayerName(text);
            EndTextCommandDisplayText(0f, 0f);
            ClearDrawOrigin();
        }
    }
}
