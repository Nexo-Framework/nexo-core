using System;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Noclip dello staff (permesso noclip): vola attraverso i muri con WASD, spazio su, Ctrl giù, Shift veloce.</summary>
    public sealed partial class ClientMain
    {
        private const float NoclipSpeedSlow = 35f, NoclipSpeedFast = 120f;
        private static readonly int[] NoclipDisabled = { 22, 24, 25, 36, 37, 44, 140, 141, 142, 143, 257, 263, 264, 331 };
        private bool _noclip;

        /// <summary>Chiamato dal server (Ev.CNoclip): accende o spegne il volo.</summary>
        private void SetNoclip(bool on)
        {
            if (on == _noclip) return;
            if (!on) { StopNoclip(true); return; }
            int ped = PlayerPedId();
            _noclip = true;
            ClearPedTasksImmediately(ped);
            SetEntityCollision(ped, false, false);
            FreezeEntityPosition(ped, true);
            SetEntityVelocity(ped, 0f, 0f, 0f);
            SetPlayerInvincible(PlayerId(), true);
        }

        /// <summary>Spegne il volo (anche da solo se si muore, si viene arrestati o si ricompare) e lo dice al server.</summary>
        private void StopNoclip(bool tellServer)
        {
            if (!_noclip) return;
            _noclip = false;
            int ped = PlayerPedId();
            SetEntityCollision(ped, true, true);
            SetEntityVelocity(ped, 0f, 0f, 0f);
            SetPedCanRagdoll(ped, true);
            if (_frozenUntil == 0 && !_jailed) FreezeEntityPosition(ped, false);
            if (_protectUntil == 0 && !_jailed) SetPlayerInvincible(PlayerId(), false);
            if (tellServer) TriggerServerEvent("ench_nui:server:noclipOff");
        }

        /// <summary>Un giro di volo, chiamato da FrameTick quando il noclip è acceso.</summary>
        private void NoclipFrame()
        {
            int ped = PlayerPedId();
            if (IsEntityDead(ped) || _jailed) { StopNoclip(true); return; }
            foreach (int c in NoclipDisabled) DisableControlAction(0, c, true);
            DisablePlayerFiring(PlayerId(), true);

            Vector3 rot = GetGameplayCamRot(2);
            float pitch = rot.X * (float)(Math.PI / 180.0), yaw = rot.Z * (float)(Math.PI / 180.0);
            float cp = (float)Math.Cos(pitch);
            Vector3 forward = new Vector3((float)(-Math.Sin(yaw) * cp), (float)(Math.Cos(yaw) * cp), (float)Math.Sin(pitch));
            Vector3 right = new Vector3((float)Math.Cos(yaw), (float)Math.Sin(yaw), 0f);

            float fwd = (IsControlPressed(0, 32) ? 1f : 0f) - (IsControlPressed(0, 33) ? 1f : 0f);
            float side = (IsControlPressed(0, 35) ? 1f : 0f) - (IsControlPressed(0, 34) ? 1f : 0f);
            float up = (IsDisabledControlPressed(0, 22) ? 1f : 0f) - (IsDisabledControlPressed(0, 36) ? 1f : 0f);
            float dt = Math.Max(0.001f, Math.Min(0.1f, GetFrameTime()));
            float speed = (IsControlPressed(0, 21) ? NoclipSpeedFast : NoclipSpeedSlow) * dt;

            Vector3 pos = GetEntityCoords(ped, true);
            Vector3 next = new Vector3(
                pos.X + (forward.X * fwd + right.X * side) * speed,
                pos.Y + (forward.Y * fwd + right.Y * side) * speed,
                pos.Z + (forward.Z * fwd + up) * speed);
            SetEntityVelocity(ped, 0f, 0f, 0f);
            SetEntityCoordsNoOffset(ped, next.X, next.Y, next.Z, false, false, false);
        }
    }
}
