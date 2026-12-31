using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>NOS, temperatura delle gomme (da ENCH 2) e checkpoint della gara da disegnare. Lo stato della gara lo decide il server.</summary>
    public sealed partial class DriftClient
    {
        private readonly TyreHeat _tyres = new TyreHeat();
        private double _nos = Nos.Full;
        private bool _nosKey, _boosting;
        private readonly PadButton _padNos = new PadButton(PadButton.LB), _padReset = new PadButton(PadButton.View, 500); // VISUALE tenuto: un tocco cambia ancora la visuale
        private int _carPush;
        private string _lastCar = "";

        private int _goal;          // 0 = nessuna gara, 1 = checkpoint, 2 = traguardo
        private bool _hold;
        private int _heldCar;
        private Vector3 _cp, _after;
        private float _radius;
        private int _blip, _blipAfter;

        private void AddNos()
        {
            RegisterCommand("+ench_nos", new Action<int, List<object>, string>((s, a, r) => _nosKey = true), false);
            RegisterCommand("-ench_nos", new Action<int, List<object>, string>((s, a, r) => _nosKey = false), false);
            RegisterKeyMapping("+ench_nos", L.T("NEXO: NOS (Drift e iPower)"), "keyboard", "LSHIFT");
        }

        private void AddRace() => On.Event(EventHandlers, "ench_drift:client:race", a =>
        {
            int goal = a.Int(0);
            if (goal == 0) { StopRace(); return; }
            var cp = new Vector3(a.Float(2), a.Float(3), a.Float(4));
            if (_goal != 0 && !_hold && (cp.X != _cp.X || cp.Y != _cp.Y)) PlaySoundFrontend(-1, "CHECKPOINT_NORMAL", "HUD_MINI_GAME_SOUNDSET", true);
            _goal = goal;
            _hold = a.Bool(1);
            _cp = cp;
            _after = new Vector3(a.Float(5), a.Float(6), a.Float(7));
            _radius = a.Float(8);
            if (!_hold) Release();
            Mark(ref _blip, _cp, 0.95f);
            if (_goal == 1) Mark(ref _blipAfter, _after, 0.6f); else Unmark(ref _blipAfter);
        });

        private static void Mark(ref int blip, Vector3 at, float scale)
        {
            if (blip != 0 && DoesBlipExist(blip)) SetBlipCoords(blip, at.X, at.Y, at.Z);
            else blip = AddBlipForCoord(at.X, at.Y, at.Z);
            SetBlipSprite(blip, 1);
            SetBlipColour(blip, 5);
            SetBlipScale(blip, scale);
        }

        private static void Unmark(ref int blip)
        {
            if (blip != 0 && DoesBlipExist(blip)) RemoveBlip(ref blip);
            blip = 0;
        }

        private void StopRace()
        {
            _goal = 0;
            _hold = false;
            Release();
            Unmark(ref _blip);
            Unmark(ref _blipAfter);
        }

        private void Release()
        {
            if (_heldCar != 0 && DoesEntityExist(_heldCar)) FreezeEntityPosition(_heldCar, false);
            _heldCar = 0;
        }

        /// <summary>Ogni fotogramma: griglia, checkpoint e spinta del NOS (a scatti si sentirebbe).</summary>
        private Task Frame()
        {
            bool free = !IsNuiFocused() && !IsPauseMenuActive();
            _padNos.Step(free && !Manual); // in manuale LB e' la marcia giù e il NOS passa su A
            _padNosA.Step(free && Manual);
            if (_padNos.Down) DisableControlAction(0, 68, true); // LB: mira dal finestrino
            if (_padReset.Step(free)) TriggerServerEvent("ench_drift:server:reset");
            int ped = PlayerPedId();
            int veh = GetVehiclePedIsIn(ped, false);
            bool driver = veh != 0 && GetPedInVehicleSeat(veh, -1) == ped;
            On.Try("cambio", () => Gears(driver ? veh : 0));
            if (_goal != 0)
            {
                float size = _radius * 2f;
                DrawMarker(1, _cp.X, _cp.Y, _cp.Z - 1.5f, 0f, 0f, 0f, 0f, 0f, 0f, size, size, 5f, _goal == 2 ? 52 : 250, _goal == 2 ? 211 : 204, _goal == 2 ? 153 : 21, 110, false, false, 2, false, null, null, false);
                if (_goal == 1) DrawMarker(1, _after.X, _after.Y, _after.Z - 1.5f, 0f, 0f, 0f, 0f, 0f, 0f, size, size, 3f, 255, 255, 255, 40, false, false, 2, false, null, null, false);
                if (_hold && driver && _heldCar != veh) { Release(); _heldCar = veh; FreezeEntityPosition(veh, true); }
            }
            Boost(driver ? veh : 0, (_nosKey || _padNos.Down || _padNosA.Down) && !(Manual && _box.Gear <= 0) && !_hold);
            return Task.FromResult(0);
        }

        /// <summary>Effetto e spinta del NOS: veh = auto guidata (0 = nessuna), want = lo si sta usando.</summary>
        private void Boost(int veh, bool want)
        {
            _nosFx.Step(veh, _boosting); // dal fotogramma prima: qui sotto si decide quello di adesso
            _boosting = false;
            if (!want || veh == 0 || _nos <= 0.0 || IsPauseMenuActive() || !GetIsVehicleEngineRunning(veh) || GetVehicleCurrentGear(veh) <= 0 || !IsVehicleOnAllWheels(veh)) return;
            float dt = Math.Min(0.1f, GetFrameTime());
            Vector3 v = GetEntityVelocity(veh), f = GetEntityForwardVector(veh);
            if (Math.Sqrt(v.X * v.X + v.Y * v.Y) < 1.0) return;
            _boosting = true;
            _nos = Nos.Burn(_nos, dt);
            // Si aggiunge velocita' in avanti e resta quella di lato: SetVehicleForwardSpeed la cancellerebbe, interrompendo la derapata.
            float push = Nos.Push(GetEntitySpeed(veh), dt);
            if (push > 0f) SetEntityVelocity(veh, v.X + f.X * push, v.Y + f.Y * push, v.Z + f.Z * push);
        }

        /// <summary>Dal campione di 20 volte al secondo: ricarica il NOS, scalda le gomme e aggiorna il tachimetro.</summary>
        private void Measure(int veh, int now, double dt, double speed, double angle, bool drifting)
        {
            if (!_boosting) _nos = Nos.Refill(_nos, drifting, dt);
            _tyres.Step(dt, speed * 3.6, angle, GetVehicleCurrentRpm(veh), drifting, IsVehicleInBurnout(veh));
            if (now - _carPush < 100) return;
            _carPush = now;
            string json = Json.Obj("action", "driftCar", "nos", (int)Math.Round(_nos), "boost", _boosting, "turbo", _boosting || GetVehicleTurboPressure(veh) > 0.2f,
                "tyres", new Json.Raw("[" + (int)_tyres.FrontLeft + "," + (int)_tyres.FrontRight + "," + (int)_tyres.RearLeft + "," + (int)_tyres.RearRight + "]"));
            if (json == _lastCar) return;
            _lastCar = json;
            TriggerEvent(Ev.CPush, json);
        }
    }
}
