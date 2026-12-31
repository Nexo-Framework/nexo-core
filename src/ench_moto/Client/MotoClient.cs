using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Checkpoint, griglia e scia delle gare di moto. Lo stato della gara lo decide il server.</summary>
    public sealed class MotoClient : BaseScript
    {
        private bool _on;
        private int _goal;          // 0 = nessuna gara, 1 = checkpoint, 2 = traguardo
        private bool _hold;
        private int _held;
        private Vector3 _cp;
        private RaceGate _gate, _gateAfter;
        private readonly List<RaceGate.Quad> _quads = new List<RaceGate.Quad>();
        private int _blip, _blipAfter;
        private float _radius;
        private readonly RaceEffects _fx = new RaceEffects(); // solo RB Ring
        private readonly PadButton _padReset = new PadButton(PadButton.View, 500); // tenuto: un tocco resta il cambio di visuale di GTA

        public MotoClient()
        {
            On.Event(EventHandlers, Ev.CMode, a =>
            {
                string mode = a.Str(0);
                bool on = mode == "moto" || mode == "motocross";
                Stop(); // anche passando da una gara all'altra
                if (on == _on) return;
                _on = on;
                SetEnableVehicleSlipstreaming(on);
                SetPedCanBeKnockedOffVehicle(PlayerPedId(), on ? 2 : 0); // 2 = si cade solo negli urti forti
                if (on) { Tick += Frame; Tick += Ride; }
                else { Tick -= Frame; Tick -= Ride; _fx.Leave(); }
            });
            On.Event(EventHandlers, "ench_moto:client:goal", a =>
            {
                int goal = a.Int(0);
                if (goal == 0) { Stop(); return; }
                var cp = new Vector3(a.Float(2), a.Float(3), a.Float(4));
                if (_goal != 0 && !_hold && (cp.X != _cp.X || cp.Y != _cp.Y)) PlaySoundFrontend(-1, "CHECKPOINT_NORMAL", "HUD_MINI_GAME_SOUNDSET", true);
                bool wasHeld = _goal != 0 && _hold, moved = cp.X != _cp.X || cp.Y != _cp.Y;
                if (_goal != 0 && !_hold && moved) _fx.Passed();
                if (_goal == 0 || moved) _fx.Aim();
                _goal = goal;
                _hold = a.Bool(1);
                _cp = cp;
                if (wasHeld && !_hold) _fx.Start();
                var after = new Vector3(a.Float(5), a.Float(6), a.Float(7));
                float radius = _radius = a.Float(8);
                // Sul traguardo non c'e' un punto dopo: il cancello resta dritto rispetto a come si arriva.
                _gate = goal == 2 ? new RaceGate(cp.X, cp.Y, cp.Z, a.Float(9), a.Float(10), cp.X, cp.Y, radius, RaceGate.Look.Finish)
                    : new RaceGate(cp.X, cp.Y, cp.Z, a.Float(9), a.Float(10), after.X, after.Y, radius, RaceGate.Look.Next);
                _gateAfter = goal == 2 ? null : new RaceGate(after.X, after.Y, after.Z, cp.X, cp.Y, after.X, after.Y, radius, a.Bool(11) ? RaceGate.Look.AfterFinish : RaceGate.Look.After);
                if (!_hold) Release();
                Mark(ref _blip, _cp, 0.95f, _goal == 2);
                if (_goal == 1) Mark(ref _blipAfter, after, 0.6f, a.Bool(11)); else Unmark(ref _blipAfter);
            });
            // Scelta della pista e della moto dal menu NUI (toMod('moto', 'pick' o 'bike', id)).
            On.Event(EventHandlers, "ench_nui:client:mod:moto", a =>
            {
                string what = a.Str(0);
                if (!_on || what != "pick" && what != "bike") return;
                string key = a.Str(1) ?? "";
                if (key.Length > 0 && key.Length <= 24) TriggerServerEvent("ench_moto:server:" + what, key);
            });
            RegisterCommand("ench_moto_reset", new Action<int, List<object>, string>((s, a, r) => { if (_on) Reset(); }), false);
            RegisterKeyMapping("ench_moto_reset", L.T("NEXO: rimetti la moto (Moto Sprint e Cross)"), "keyboard", "BACK");
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) { Stop(); _fx.Leave(); } });
        }

        /// <summary>Il personaggio puo' cambiare a ogni comparsa: la tenuta in sella si rimette.</summary>
        private async Task Ride()
        {
            await Delay(1000);
            if (!_on) return;
            SetPedCanBeKnockedOffVehicle(PlayerPedId(), 2);
            _fx.Second();
        }

        private void Reset()
        {
            _fx.Back();
            TriggerServerEvent("ench_moto:server:reset");
        }

        private Task Frame()
        {
            if (_padReset.Step(!IsNuiFocused() && !IsPauseMenuActive())) Reset();
            _fx.Frame(_goal == 0 ? null : _gate, _goal == 2, _hold, _radius);
            if (_goal == 0) return Task.FromResult(0);
            var cam = GetGameplayCamCoord();
            _quads.Clear();
            _gateAfter?.Build(_quads, cam.X, cam.Y, 0f);
            _gate.Build(_quads, cam.X, cam.Y, GetGameTimer() % 60000 / 1000f);
            GateDraw.All(_quads);
            bool end = _goal == 2;
            for (int s = -1; s <= 1; s += 2) // di notte illumina la strada
                DrawLightWithRange(_gate.X + _gate.Rx * _gate.HalfWidth * s, _gate.Y + _gate.Ry * _gate.HalfWidth * s, _gate.Z + 3f, end || s > 0 ? 255 : 33, end || s > 0 ? 82 : 225, end || s > 0 ? 88 : 220, 16f, 4f);
            if (_hold)
            {
                int ped = PlayerPedId(), veh = GetVehiclePedIsIn(ped, false);
                if (veh != 0 && veh != _held && GetPedInVehicleSeat(veh, -1) == ped) { Release(); _held = veh; FreezeEntityPosition(veh, true); }
            }
            return Task.FromResult(0);
        }

        private static void Mark(ref int blip, Vector3 at, float scale, bool finish)
        {
            if (blip != 0 && DoesBlipExist(blip)) SetBlipCoords(blip, at.X, at.Y, at.Z);
            else blip = AddBlipForCoord(at.X, at.Y, at.Z);
            SetBlipSprite(blip, 1);
            SetBlipColour(blip, finish ? 1 : 3); // rosso il traguardo, azzurri gli altri
            SetBlipScale(blip, scale);
        }

        private static void Unmark(ref int blip)
        {
            if (blip != 0 && DoesBlipExist(blip)) RemoveBlip(ref blip);
            blip = 0;
        }

        private void Stop()
        {
            _goal = 0;
            _hold = false;
            Release();
            Unmark(ref _blip);
            Unmark(ref _blipAfter);
        }

        private void Release()
        {
            if (_held != 0 && DoesEntityExist(_held)) FreezeEntityPosition(_held, false);
            _held = 0;
        }
    }
}
