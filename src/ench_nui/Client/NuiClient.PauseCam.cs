using System;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Telecamera del menu pausa di ENCH 2: inquadra il personaggio a destra, il menu resta a sinistra. Solo a piedi e solo se nessun altro
    /// script sta usando una sua telecamera. Vista, durata e sfocatura in data/pausa.json ("telecamera").
    /// </summary>
    public sealed partial class NuiClient
    {
        private const int PauseCamWaitMs = 1500;
        private const float PauseCamDrift = 1.5f;

        private int _pauseCam = -1, _pauseEase, _pauseWaitUntil;
        private bool _pauseDof, _pauseHeld;
        private string _pauseView;
        private Vector3 _pauseFrom;

        private void AddPauseCam()
        {
            CamEnd.Listen(EventHandlers);
            Callback("pauseCamera", (data, cb) =>
            {
                cb(Ok());
                string view = Text(data, "view");
                if (_menu != "pause" || _pauseCam != -1 || (view != "primopiano" && view != "figura" && view != "aereo")) return;
                _pauseView = view;
                _pauseEase = (int)Math.Max(0, Math.Min(3000, Conv.Long(data.TryGetValue("ms", out var ms) ? ms : null)));
                _pauseDof = data.TryGetValue("dof", out var d) && d is bool b && b && view != "aereo";
                _pauseWaitUntil = GetGameTimer() + PauseCamWaitMs;
                HoldPauseView(true);
            });
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) EndPauseCam(true); });
        }

        /// <summary>Prima persona e visuali speciali di ench_camera si fermano finché la pausa è aperta.</summary>
        private void HoldPauseView(bool on)
        {
            if (on == _pauseHeld) return;
            _pauseHeld = on;
            TriggerEvent("ench_nui:client:view", "pausa", on);
        }

        /// <summary>Ogni fotogramma, da PauseTick.</summary>
        private void PauseCamTick()
        {
            if (_pauseView == null && _pauseCam == -1 && !_pauseHeld) return;
            int ped = PlayerPedId();
            if (_menu != "pause") { EndPauseCam(false); return; }
            if (IsEntityDead(ped) || IsPedInAnyVehicle(ped, true)) { EndPauseCam(true); return; }
            if (_pauseCam == -1)
            {
                if (_pauseView == null) return;
                if (GetRenderingCam() == -1) StartPauseCam(ped);
                else if (GetGameTimer() > _pauseWaitUntil) EndPauseCam(true); // è di un altro script: resta la sua
                return;
            }
            // Spinta, volo o teletrasporto: la telecamera è ferma e perderebbe il personaggio.
            Vector3 at = GetEntityCoords(ped, false);
            if ((at - _pauseFrom).LengthSquared() > PauseCamDrift * PauseCamDrift) { EndPauseCam(true); return; }
            if (_pauseDof) SetUseHiDof();
        }

        private void StartPauseCam(int ped)
        {
            // Posizioni rispetto al personaggio; il punto guardato è spostato di lato, così lui resta a destra del menu.
            Vector3 from, look;
            float fov;
            if (_pauseView == "primopiano") { from = new Vector3(0.15f, 1.15f, 0.65f); look = new Vector3(0.32f, 0f, 0.6f); fov = 40f; }
            else if (_pauseView == "figura") { from = new Vector3(0.35f, 3f, 0.35f); look = new Vector3(0.75f, 0f, 0f); fov = 45f; }
            else { from = new Vector3(0f, -6f, 14f); look = new Vector3(-3f, 0f, 0f); fov = 50f; }
            _pauseView = null;

            Vector3 at = GetEntityCoords(ped, false);
            Vector3 eye = GetOffsetFromEntityInWorldCoords(ped, from.X, from.Y, from.Z), aim = GetOffsetFromEntityInWorldCoords(ped, look.X, look.Y, look.Z);
            bool hit = false;
            Vector3 end = Vector3.Zero, normal = Vector3.Zero;
            int thing = 0;
            int probe = StartExpensiveSynchronousShapeTestLosProbe(at.X, at.Y, at.Z + 0.4f, eye.X, eye.Y, eye.Z, 1 | 16, ped, 4);
            GetShapeTestResult(probe, ref hit, ref end, ref normal, ref thing);
            if (hit) { EndPauseCam(true); return; } // muro o soffitto: resta la visuale normale

            _pauseCam = CreateCam("DEFAULT_SCRIPTED_CAMERA", true);
            if (_pauseCam == -1) { EndPauseCam(true); return; }
            _pauseFrom = at;
            SetCamCoord(_pauseCam, eye.X, eye.Y, eye.Z);
            PointCamAtCoord(_pauseCam, aim.X, aim.Y, aim.Z);
            SetCamFov(_pauseCam, fov);
            if (_pauseDof)
            {
                float far = (float)Math.Sqrt(from.X * from.X + from.Y * from.Y);
                SetCamUseShallowDofMode(_pauseCam, true);
                SetCamNearDof(_pauseCam, far * 0.5f);
                SetCamFarDof(_pauseCam, far + 1.2f);
                SetCamDofStrength(_pauseCam, 0.8f);
            }
            CamEnd.Show(_pauseCam, _pauseEase);
        }

        private void EndPauseCam(bool instant)
        {
            _pauseView = null;
            if (_pauseCam != -1)
            {
                CamEnd.Stop(_pauseCam, instant ? 0 : _pauseEase);
                _pauseCam = -1;
            }
            HoldPauseView(false);
        }
    }
}
