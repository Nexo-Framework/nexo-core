using System;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// In iPower: gli stessi NOS, effetti e tachimetri del Drift, con le stesse scelte fatte da F1. Marce, energia e sfide restano a ench_ipower,
    /// che circa 30 volte al secondo dice qui marcia, giri, pedali e se l'auto e' bloccata.
    /// </summary>
    public sealed partial class DriftClient
    {
        private const string CGuestCar = "ench_ipower:client:auto";
        private const int Free0 = 0, Grid = 2, StaleMs = 500; // 1 = colpita da un EMP o eliminata
        private readonly PadButton _padNosX = new PadButton(PadButton.X); // A e' l'impulso EMP o niente, LB e RB le marce
        private bool _guest, _guestTold;
        private int _gAt = -StaleMs, _gBlock, _gGear, _gRpm, _gMax;
        private bool _gManual, _gHand, _gStalled;
        private float _gClutch, _gBrake, _gGas;

        private void AddGuest() => On.Event(EventHandlers, CGuestCar, a =>
        {
            _gAt = GetGameTimer();
            _gBlock = a.Int(0);
            _gManual = a.Bool(1);
            _gGear = a.Int(2);
            _gRpm = a.Int(3);
            _gMax = a.Int(4);
            _gClutch = a.Float(5);
            _gBrake = a.Float(6);
            _gGas = a.Float(7);
            _gHand = a.Bool(8);
            _gStalled = a.Bool(9);
        });

        private Task GuestFrame()
        {
            On.Try("ipower", () =>
            {
                bool free = FreeInput, pad = !IsUsingKeyboard(0);
                int ped = PlayerPedId(), veh = GetVehiclePedIsIn(ped, false);
                if (veh != 0 && (GetPedInVehicleSeat(veh, -1) != ped || !IsThisModelACar((uint)GetEntityModel(veh)))) veh = 0;
                _padNosX.Step(free && veh != 0);
                if (veh == 0)
                {
                    _dash.Show(false);
                    _boosting = false;
                    _nosFx.Step(0, false);
                    return;
                }
                DisableControlAction(0, PhoneUp, true); // freccia su: cambia il tachimetro
                if (pad) { DisableControlAction(0, 99, true); DisableControlAction(0, 100, true); } // X: armi dal finestrino
                if (_padDial.Step(free)) NextDial();

                bool live = GetGameTimer() - _gAt < StaleMs, manual = live && _gManual;
                int block = live ? _gBlock : Free0;
                if (block == Grid) _nos = Nos.Full; // ogni manche parte con il NOS pieno per tutti
                Boost(veh, (_nosKey || _padNosX.Down) && free && block == Free0 && !(manual && _gGear <= 0));

                float ahead = Ahead(veh);
                Dash(veh, manual, manual ? _gGear : ahead < -0.5f ? 0 : Math.Max(1, GetVehicleCurrentGear(veh)), manual ? _gMax : (int)_set.MaxRpm,
                    manual ? _gRpm : (int)_set.TachoGame(GetVehicleCurrentRpm(veh)), manual && _gStalled,
                    manual ? _gClutch : 0, live ? _gBrake : Pressed(72), live ? _gGas : Pressed(71), GetVehicleHandbrake(veh) || manual && _gHand);
                if (_guestTold || !free) return;
                _guestTold = true;
                Say(pad ? L.T("NOS: tieni premuto X. Effetti, tachimetro e cambio si scelgono nella guida F1") : L.T("NOS: tieni premuto SHIFT. Effetti, tachimetro e cambio si scelgono nella guida F1"));
            });
            return Task.FromResult(0);
        }
    }
}
