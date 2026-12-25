using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Misura la derapata 20 volte al secondo, solo mentre si e' in modalità Drift.</summary>
    public sealed class DriftClient : BaseScript
    {
        private const float MinSpeed = 8f;      // m/s, circa 29 km/h
        private const double MinAngle = 12, MaxAngle = 100;
        private const int GraceMs = 1200;       // pausa ammessa tra due curve della stessa serie

        private bool _on;
        private double _points;
        private int _lastDrift, _chainStart, _lastSample, _lastPush, _tuned;
        private float _body;

        public DriftClient()
        {
            On.Event(EventHandlers, Ev.CMode, a =>
            {
                bool on = a.Str(0) == "drift";
                if (on == _on) return;
                _on = on;
                Clear();
                if (on) Tick += Sample; else Tick -= Sample;
            });
            RegisterCommand("ench_drift_reset", new Action<int, List<object>, string>((s, a, r) => { if (_on) TriggerServerEvent("ench_drift:server:reset"); }), false);
            RegisterKeyMapping("ench_drift_reset", L.T("NEXO: rimetti l'auto (Drift)"), "keyboard", "BACK");
        }

        private async Task Sample()
        {
            await Delay(50);
            if (!_on) return;
            int now = GetGameTimer();
            int dt = Math.Min(now - _lastSample, 200);
            _lastSample = now;

            int ped = PlayerPedId();
            int veh = GetVehiclePedIsIn(ped, false);
            if (veh == 0 || GetPedInVehicleSeat(veh, -1) != ped) { Clear(); return; }
            if (_tuned != veh) { _tuned = veh; _body = GetVehicleBodyHealth(veh); Tune(veh); }

            // Un urto annulla la serie.
            float body = GetVehicleBodyHealth(veh);
            if (body < _body - 15f && _points > 0) { _points = 0; Push(0, 1, false); }
            _body = body;

            Vector3 v = GetEntitySpeedVector(veh, true); // x = lato, y = avanti
            double speed = Math.Sqrt(v.X * v.X + v.Y * v.Y);
            double angle = Math.Abs(Math.Atan2(v.X, v.Y)) * 180 / Math.PI;
            if (speed > MinSpeed && angle > MinAngle && angle < MaxAngle && IsVehicleOnAllWheels(veh))
            {
                if (_points <= 0) _chainStart = now;
                _lastDrift = now;
                _points += angle * speed * Mult(now) * dt / 5000.0;
            }
            else if (_points > 0 && now - _lastDrift > GraceMs)
            {
                if (_points >= 100) TriggerServerEvent("ench_drift:server:chain", (int)_points);
                Clear();
                return;
            }
            if (_points > 0 && now - _lastPush > 100) { _lastPush = now; Push((int)_points, Mult(now), true); }
        }

        private int Mult(int now) => Math.Min(5, 1 + (now - _chainStart) / 4000);

        private void Clear()
        {
            if (_points > 0) Push(0, 1, false);
            _points = 0;
        }

        private static void Push(int score, int mult, bool active)
            => TriggerEvent(Ev.CPush, Json.Obj("action", "drift", "score", score, "mult", mult, "active", active));

        /// <summary>Assetto da derapata, solo sulla propria auto.</summary>
        private static void Tune(int veh)
        {
            const string H = "CHandlingData";
            SetVehicleHandlingFloat(veh, H, "fDriveBiasFront", 0f);
            SetVehicleHandlingFloat(veh, H, "fSteeringLock", 55f);
            SetVehicleHandlingFloat(veh, H, "fTractionCurveMax", 1.75f);
            SetVehicleHandlingFloat(veh, H, "fTractionCurveMin", 1.45f);
            SetVehicleHandlingFloat(veh, H, "fTractionCurveLateral", 25f);
            SetVehicleHandlingFloat(veh, H, "fLowSpeedTractionLossMult", 0.4f);
        }
    }
}
