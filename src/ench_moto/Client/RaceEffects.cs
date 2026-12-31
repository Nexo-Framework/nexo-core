using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Effetti fatti con Catalyst per le gare (risorsa nexo_effetti_gara): partenza, checkpoint, traguardo e ritorno in moto. Solo sulla RB Ring.
    /// Li vede solo chi guida. /effetti_gara li spegne e li riaccende. Se il gioco si chiude appena ne parte uno, al rientro restano spenti.
    /// </summary>
    internal sealed class RaceEffects
    {
        private const string Sounds = "HUD_MINI_GAME_SOUNDSET";
        private const int BackMs = 10000;
        private readonly FxGuard _guard = new FxGuard("effetti_gara");
        private bool _shot;
        private int _backUntil, _backVeh;

        public RaceEffects()
        {
            RegisterCommand("effetti_gara", new Action<int, List<object>, string>((s, a, r) => On.Try("effetti_gara", () =>
            {
                _guard.TakeCrash();
                _guard.Turn(!_guard.Off);
                Say(_guard.Off ? L.T("Effetti della gara spenti") : L.T("Effetti della gara accesi"));
            })), false);
        }

        private static void Say(string text) => BaseScript.TriggerEvent(Ev.CPush, Json.Obj("action", "notify", "kind", "info", "text", text));

        private static bool Here()
        {
            Vector3 p = GetEntityCoords(PlayerPedId(), true);
            return FxZone.RbRing(p.X, p.Y);
        }

        /// <summary>Una volta al secondo in gara: carica gli effetti quando si arriva sulla pista.</summary>
        public void Second()
        {
            if (!Here()) return;
            if (_guard.TakeCrash()) Say(L.T("Il gioco si era chiuso durante un effetto della gara: li ho spenti. /effetti_gara li riaccende"));
            _guard.Load();
        }

        public void Leave()
        {
            _backUntil = 0;
            _guard.Unload();
        }

        // ------------------------------------------------------------------ momenti della gara
        public void Start()
        {
            int veh = Bike();
            if (veh == 0 || _guard.Off || !Here()) return;
            Vector3 p = GetEntityCoords(veh, true);
            At("gara_via", p, GetEntityHeading(veh));
            Wake(veh);
            AnimpostfxPlay("RaceTurbo", 700, false);
            PlaySoundFrontend(-1, "GO", Sounds, true);
        }

        /// <summary>Nuovo obiettivo: il prossimo cancello puo' accendersi.</summary>
        public void Aim() => _shot = false;

        /// <summary>Checkpoint preso: scia di luce dietro la moto.</summary>
        public void Passed()
        {
            int veh = Bike();
            if (veh != 0) Wake(veh);
        }

        /// <summary>Chiesto il ritorno in pista, oppure caduta: l'effetto parte quando si e' in sella alla moto nuova.</summary>
        public void Back()
        {
            if (_backUntil != 0 && GetGameTimer() < _backUntil) return;
            _backVeh = GetVehiclePedIsIn(PlayerPedId(), true);
            _backUntil = GetGameTimer() + BackMs;
        }

        public void Frame(RaceGate gate, bool finish, bool hold, float radius)
        {
            int ped = PlayerPedId();
            if (IsEntityDead(ped)) { if (_backUntil == 0 || GetGameTimer() > _backUntil - 1000) { _backUntil = 0; Back(); } return; }
            int veh = _backUntil != 0 || gate != null && !_shot ? Bike() : 0;
            if (_backUntil != 0)
            {
                if (hold || GetGameTimer() > _backUntil) _backUntil = 0;
                else if (veh != 0 && veh != _backVeh && IsScreenFadedIn())
                {
                    _backUntil = 0;
                    if (!_guard.Off && Here())
                    {
                        At("gara_rientro", GetEntityCoords(veh, true), GetEntityHeading(veh));
                        PlaySoundFrontend(-1, "CHECKPOINT_PERFECT", Sounds, true);
                    }
                }
            }
            if (gate == null || hold || _shot || veh == 0) return;
            Vector3 p = GetEntityCoords(veh, true), v = GetEntityVelocity(veh);
            if (!FxZone.Crossing(p.X, p.Y, v.X, v.Y, gate.X, gate.Y, gate.Fx, gate.Fy, radius)) return;
            _shot = true;
            float heading = FxZone.Heading(gate.Fx, gate.Fy);
            var at = new Vector3(gate.X, gate.Y, gate.Z);
            if (!finish) { At("gara_passo", at, heading); return; }
            if (!_guard.Off && Here()) Fireworks(at, gate.Fx, gate.Fy, heading);
        }

        /// <summary>Fuochi uno dopo l'altro lungo il rettilineo: chi taglia il traguardo ci passa sotto.</summary>
        private async void Fireworks(Vector3 at, float fx, float fy, float heading)
        {
            PlaySoundFrontend(-1, "RACE_PLACED", "HUD_AWARDS", true);
            foreach (int ahead in new[] { 25, 85, 160 })
            {
                At("gara_arrivo", new Vector3(at.X + fx * ahead, at.Y + fy * ahead, at.Z), heading);
                await BaseScript.Delay(550);
            }
        }

        // ------------------------------------------------------------------ accensione
        private static int Bike()
        {
            int ped = PlayerPedId(), veh = GetVehiclePedIsIn(ped, false);
            return veh != 0 && GetPedInVehicleSeat(veh, -1) == ped ? veh : 0;
        }

        private void At(string effect, Vector3 p, float heading)
        {
            if (!Here() || !_guard.Use(effect)) return;
            StartParticleFxNonLoopedAtCoord(effect, p.X, p.Y, p.Z, 0f, 0f, heading, 1f, false, false, false);
        }

        private void Wake(int veh)
        {
            if (!Here() || !_guard.Use("gara_scia")) return;
            StartParticleFxNonLoopedOnEntity("gara_scia", veh, 0f, -0.4f, 0f, 0f, 0f, 0f, 1f, false, false, false);
        }
    }
}
