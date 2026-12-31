using System;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Noclip dello staff (permesso noclip): il personaggio sparisce e si vola attraverso i muri con WASD. E o Spazio salgono, Q o Ctrl
    /// scendono, la rotella cambia velocità, Shift va veloce, Alt va piano. All'uscita si ricompare in piedi sul terreno sotto.
    /// </summary>
    public sealed partial class ClientMain
    {
        /// <summary>Metri al secondo di ogni marcia della rotella.</summary>
        private static readonly float[] NoclipSpeeds = { 2f, 5f, 10f, 20f, 35f, 60f, 100f, 180f };
        private const float NoclipFast = 3f, NoclipSlow = 0.25f;
        private const int NcUp = 38, NcUp2 = 22, NcDown = 44, NcDown2 = 36, NcFast = 21, NcSlow = 19;
        private static readonly int[] NcWheelUp = { 15, 17, 241 }, NcWheelDown = { 14, 16, 242 };
        // Rotella, armi, corpo a corpo, riparo, uso, salita in auto, chiamata: mentre si vola servono solo i tasti del volo.
        private static readonly int[] NoclipDisabled = { 14, 15, 16, 17, 19, 21, 22, 23, 24, 25, 36, 37, 38, 44, 45, 46, 51, 52, 140, 141, 142, 143, 241, 242, 257, 263, 264, 331 };
        private const string NcAsset = "scr_rcbarry2", NcPuff = "scr_clown_appears", NcSounds = "PLAYER_SWITCH_CUSTOM_SOUNDSET";
        private const string OwnAsset = "nexo_noclip";
        private bool _noclip, _landing; // _landing: volo finito, personaggio ancora nascosto in attesa del terreno
        private int _noclipRun, _noclipStep = 4, _noclipBoost;

        /// <summary>Chiamato dal server (Ev.CNoclip): accende o spegne il volo.</summary>
        private void SetNoclip(bool on)
        {
            if (on == _noclip) return;
            if (!on) { Land(); return; }
            int ped = PlayerPedId();
            _noclip = true;
            _landing = false;
            int run = ++_noclipRun;
            _noclipBoost = 0;
            ClearPedTasksImmediately(ped);
            SetEntityCollision(ped, false, false);
            FreezeEntityPosition(ped, true);
            SetEntityVelocity(ped, 0f, 0f, 0f);
            SetPlayerInvincible(PlayerId(), true);
            NoclipHint();
            Flash(ped, true);
            Vanish(ped, run);
        }

        /// <summary>Il personaggio svanisce in un attimo, poi non lo vede più nessuno.</summary>
        private async void Vanish(int ped, int run)
        {
            for (int a = 255; a > 0 && _noclip && run == _noclipRun; a -= 51) { SetEntityAlpha(ped, a, 0); await Delay(35); }
            if (_noclip && run == _noclipRun) SetEntityVisible(ped, false, false);
            ResetEntityAlpha(ped);
        }

        /// <summary>Uscita scelta dallo staff: aspetta il terreno, posa il personaggio in piedi e lo fa ricomparire con l'effetto.</summary>
        private async void Land()
        {
            int ped = PlayerPedId(), run;
            Vector3 at = GetEntityCoords(ped, true);
            NoclipEnd();
            _landing = true;
            run = _noclipRun;
            try
            {
                int limit = GetGameTimer() + 3000;
                float ground = 0f;
                bool found = GetGroundZFor_3dCoord(at.X, at.Y, at.Z + 1f, ref ground, false);
                while (!found && GetGameTimer() < limit)
                {
                    RequestCollisionAtCoord(at.X, at.Y, at.Z);
                    await Delay(50);
                    if (run != _noclipRun) return;
                    found = GetGroundZFor_3dCoord(at.X, at.Y, at.Z + 1f, ref ground, false);
                }
                float water = 0f;
                if (GetWaterHeight(at.X, at.Y, at.Z, ref water) && water > ground) { ground = water; found = true; } // in mare non si finisce sul fondo
                if (found) SetEntityCoordsNoOffset(ped, at.X, at.Y, ground + 1f, false, false, false);
                else PutOnGround(ped, at.X, at.Y, at.Z); // sotto la mappa o in mare aperto
            }
            catch (Exception ex) { Debug.WriteLine("[ench_core] noclip: " + ex); }
            if (run != _noclipRun) return;
            Solid(ped);
            Flash(ped, false);
            for (int a = 51; a < 255; a += 51)
            {
                SetEntityAlpha(ped, a, 0);
                await Delay(35);
                if (run != _noclipRun) break;
            }
            ResetEntityAlpha(ped);
        }

        /// <summary>Spegne il volo subito, senza effetti (morte, arresto, comparsa, teletrasporto).</summary>
        private void StopNoclip(bool tellServer)
        {
            if (!_noclip && !_landing) return;
            NoclipEnd(tellServer);
            int ped = PlayerPedId();
            ResetEntityAlpha(ped);
            Solid(ped);
        }

        private void NoclipEnd(bool tellServer = true)
        {
            _noclip = false;
            _noclipRun++;
            TriggerEvent(Ev.CNoclipHint, false, 0, 0, 0);
            if (tellServer) TriggerServerEvent("ench_nui:server:noclipOff");
        }

        private void Solid(int ped)
        {
            _landing = false;
            SetEntityVisible(ped, true, false);
            SetEntityCollision(ped, true, true);
            SetEntityVelocity(ped, 0f, 0f, 0f);
            SetPedCanRagdoll(ped, true);
            if (_frozenUntil == 0 && !_jailed) FreezeEntityPosition(ped, false);
            if (_protectUntil == 0 && !_jailed) SetPlayerInvincible(PlayerId(), false);
        }

        /// <summary>Nuvola nel punto in cui si sparisce o si ricompare (la vedono anche gli altri), lampo sullo schermo e suono.</summary>
        private static async void Flash(int ped, bool leaving)
        {
            Vector3 p = GetEntityCoords(ped, true);
            AnimpostfxPlay(leaving ? "SwitchShortNeutralIn" : "FocusOut", leaving ? 700 : 500, false);
            PlaySoundFrontend(-1, leaving ? "Short_Transition_In" : "Short_Transition_Out", NcSounds, true);
            // Effetto scelto in F11 (memoria di ench_nui): 0 nuvola del gioco, 1 olografico fatto con Catalyst (risorsa nexo_effetti).
            bool own = GetExternalKvpInt("ench_nui", leaving ? "noclip_olo_in" : "noclip_olo_out") == 1;
            if (own && await Puff(OwnAsset, leaving ? "noclip_via" : "noclip_arrivo", p, 1f)) return;
            await Puff(NcAsset, NcPuff, p, 0.8f);
        }

        private static async Task<bool> Puff(string asset, string effect, Vector3 p, float scale)
        {
            if (asset == OwnAsset && GetResourceState("nexo_effetti") != "started") return false;
            RequestNamedPtfxAsset(asset);
            for (int i = 0; i < 10 && !HasNamedPtfxAssetLoaded(asset); i++) await Delay(25);
            if (!HasNamedPtfxAssetLoaded(asset)) return false;
            UseParticleFxAssetNextCall(asset);
            bool shown = StartNetworkedParticleFxNonLoopedAtCoord(effect, p.X, p.Y, p.Z - 0.3f, 0f, 0f, 0f, scale, false, false, false);
            if (asset != OwnAsset) RemoveNamedPtfxAsset(asset); // il nostro resta caricato: non si toglie mentre si vede ancora
            return shown;
        }

        /// <summary>Striscia con tasti e velocità, disegnata da ench_nui.</summary>
        private void NoclipHint() =>
            TriggerEvent(Ev.CNoclipHint, true, _noclipStep + 1, NoclipSpeeds.Length, (int)Math.Round(NoclipSpeeds[_noclipStep] * NoclipBoost() * 3.6f));

        private float NoclipBoost() => _noclipBoost == 1 ? NoclipFast : _noclipBoost == -1 ? NoclipSlow : 1f;

        private static bool Tapped(int[] controls)
        {
            foreach (int c in controls) if (IsDisabledControlJustPressed(0, c)) return true;
            return false;
        }

        /// <summary>Un giro di volo, chiamato da FrameTick quando il noclip è acceso.</summary>
        private void NoclipFrame()
        {
            int ped = PlayerPedId();
            if (IsEntityDead(ped) || _jailed) { StopNoclip(true); return; }
            foreach (int c in NoclipDisabled) DisableControlAction(0, c, true);
            DisablePlayerFiring(PlayerId(), true);
            if (IsPauseMenuActive() || IsNuiFocused()) return;

            int step = _noclipStep + (Tapped(NcWheelUp) ? 1 : 0) - (Tapped(NcWheelDown) ? 1 : 0);
            step = Math.Max(0, Math.Min(NoclipSpeeds.Length - 1, step));
            int boost = IsDisabledControlPressed(0, NcFast) ? 1 : IsDisabledControlPressed(0, NcSlow) ? -1 : 0;
            if (step != _noclipStep || boost != _noclipBoost) { _noclipStep = step; _noclipBoost = boost; NoclipHint(); }

            Vector3 rot = GetGameplayCamRot(2);
            float pitch = rot.X * (float)(Math.PI / 180.0), yaw = rot.Z * (float)(Math.PI / 180.0);
            float cp = (float)Math.Cos(pitch);
            Vector3 forward = new Vector3((float)(-Math.Sin(yaw) * cp), (float)(Math.Cos(yaw) * cp), (float)Math.Sin(pitch));
            Vector3 right = new Vector3((float)Math.Cos(yaw), (float)Math.Sin(yaw), 0f);

            float fwd = (IsControlPressed(0, 32) ? 1f : 0f) - (IsControlPressed(0, 33) ? 1f : 0f);
            float side = (IsControlPressed(0, 35) ? 1f : 0f) - (IsControlPressed(0, 34) ? 1f : 0f);
            float up = (IsDisabledControlPressed(0, NcUp) || IsDisabledControlPressed(0, NcUp2) ? 1f : 0f)
                - (IsDisabledControlPressed(0, NcDown) || IsDisabledControlPressed(0, NcDown2) ? 1f : 0f);
            float dt = Math.Max(0.001f, Math.Min(0.1f, GetFrameTime()));
            float speed = NoclipSpeeds[_noclipStep] * NoclipBoost() * dt;

            Vector3 pos = GetEntityCoords(ped, true);
            Vector3 next = new Vector3(
                pos.X + (forward.X * fwd + right.X * side) * speed,
                pos.Y + (forward.Y * fwd + right.Y * side) * speed,
                pos.Z + (forward.Z * fwd + up) * speed);
            SetEntityVelocity(ped, 0f, 0f, 0f);
            SetEntityHeading(ped, rot.Z);
            SetEntityCoordsNoOffset(ped, next.X, next.Y, next.Z, false, false, false);
        }
    }
}
