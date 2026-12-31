using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Cambio manuale con frizione sulle auto del Drift e tachimetri. I conti sono gli stessi della Mirage (Gearbox): qui cambiano i giri,
    /// che seguono le ruote dietro quando pattinano, e la retromarcia. Marce e forza arrivano dal modello, il resto da data/cambio.txt.
    /// </summary>
    public sealed partial class DriftClient
    {
        private const string KvpGear = "drift_manuale", KvpNoClutch = "drift_senza_frizione", KvpDial = "drift_tachimetro";
        private const int PadHoldMs = 400, DialHoldMs = 500, PhoneUp = 27;
        private static readonly string[] Dials = { "corsa", "doppio", "olografico", "touge", "nexo" }; // nexo = quello di prima, lo disegna ench_nui
        private static readonly string[] DialNames = { "Corsa", "Doppio quadrante", "Olografico", "Touge", "Nexo" };

        private readonly GearSetup _set = GearSetup.Car(LoadResourceFile(GetCurrentResourceName(), "data/cambio.txt"));
        private Gearbox _box;
        private readonly AutoClutch _auto = new AutoClutch();
        private DashPage _dash;
        private readonly RightStick _right = new RightStick();
        private bool _wantManual = GetResourceKvpInt(KvpGear) == 1, _noClutch = GetResourceKvpInt(KvpNoClutch) == 1, _fits, _clutchKey, _pedals, _engineOff, _held, _told, _wasStalled;
        private float[] _ratios = new float[0];
        private float _clutch, _lever, _trigger, _hand, _gas, _stop, _braked, _best;
        private int _dial = Math.Max(0, Math.Min(Dials.Length - 1, GetResourceKvpInt(KvpDial)));
        private int _geared, _keysAt, _warnAt, _stalls;
        private double _angle;
        private readonly PadButton _padUp = new PadButton(PadButton.RB), _padDown = new PadButton(PadButton.LB), _padNosA = new PadButton(PadButton.A),
            _padMode = new PadButton(PadButton.B, PadHoldMs), _padDial = new PadButton(PhoneUp, DialHoldMs);

        private bool Manual => _wantManual && _fits && _geared != 0;
        private static bool FreeInput => !IsPauseMenuActive() && !IsNuiFocused();

        private void AddGear()
        {
            _set.NoClutch = _noClutch;
            _box = new Gearbox(_set);
            _dash = new DashPage("auto", "quadrante", EventHandlers);
            AddDials();
            Bind("ench_drift_su", L.T("NEXO Drift: marcia su"), "UP", () => Change(1));
            Bind("ench_drift_giu", L.T("NEXO Drift: marcia giù"), "DOWN", () => Change(-1));
            Bind("ench_drift_cambio", L.T("NEXO Drift: cambio automatico o manuale"), "U", Toggle);
            Bind("ench_drift_senza_frizione", L.T("NEXO Drift: togli o rimetti la frizione"), "O", () => { if (_on && _geared != 0 && FreeInput) SetNoClutch(!_noClutch); });
            On.Event(EventHandlers, "ench_nui:client:mod:cambiodrift", a =>
            {
                string what = a.Str(0);
                if (what == "leggi") PushGears();
                else if (!_on) return;
                else if (what == "manuale") SetManual(!_wantManual);
                else if (what == "frizione") SetNoClutch(!_noClutch);
            });
            Bind("tachimetro", L.T("NEXO Drift: cambia tachimetro"), "J", NextDial);
            RegisterCommand("+ench_drift_frizione", new Action<int, List<object>, string>((s, a, r) => _clutchKey = true), false);
            RegisterCommand("-ench_drift_frizione", new Action<int, List<object>, string>((s, a, r) => _clutchKey = false), false);
            RegisterKeyMapping("+ench_drift_frizione", L.T("NEXO Drift: frizione (tieni premuto)"), "keyboard", "X");
            On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) { LeaveCar(); _nosFx.Leave(); } });
        }

        private static void Bind(string command, string label, string key, Action run)
        {
            RegisterCommand(command, new Action<int, List<object>, string>((s, a, r) => On.Try(command, run)), false);
            RegisterKeyMapping(command, label, "keyboard", key);
        }

        private static void Say(string text) => TriggerEvent(Ev.CPush, Json.Obj("action", "notify", "kind", "info", "text", text));

        // ------------------------------------------------------------------ comandi
        private void Change(int step)
        {
            if (!_on || !Manual || !FreeInput) return;
            if (_box.Shift(step, _noClutch ? 0 : _clutch, _box.Gear < 0 ? Math.Max(0, -Ahead(_geared)) * 3.6f : WheelKmh(_geared)))
            {
                PlaySoundFrontend(-1, "NAV_UP_DOWN", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);
                return;
            }
            bool grind = _set.NeedClutch && !_noClutch && _clutch < Gearbox.ClutchIn && _box.Gear + step >= -1 && _box.Gear + step <= _set.Gears;
            float health = GetVehicleEngineHealth(_geared);
            if (grind && !_box.Stalled && health > 850) SetVehicleEngineHealth(_geared, Math.Max(850, health - _set.Grind));
            if (grind && GetGameTimer() > _warnAt) { _warnAt = GetGameTimer() + 4000; Say(L.T("Tira la frizione per cambiare marcia")); }
            PlaySoundFrontend(-1, "ERROR", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);
        }

        private void Toggle()
        {
            if (_on && _geared != 0 && FreeInput) SetManual(!_wantManual);
        }

        /// <summary>Dal tasto, dal pad o dalla guida F1.</summary>
        private void SetManual(bool on)
        {
            if (on && _geared != 0 && !_fits) { Say(L.T("Su questa auto il cambio manuale non funziona: resta automatica")); return; }
            _wantManual = on;
            SetResourceKvpInt(KvpGear, on ? 1 : 0);
            ApplyGears();
        }

        /// <summary>Togliere la frizione ha senso solo cambiando a mano: accende anche il manuale.</summary>
        private void SetNoClutch(bool off)
        {
            _noClutch = _set.NoClutch = off;
            SetResourceKvpInt(KvpNoClutch, off ? 1 : 0);
            if (off && !_wantManual) { _wantManual = true; SetResourceKvpInt(KvpGear, 1); }
            ApplyGears();
        }

        private void ApplyGears()
        {
            PushGears();
            if (_geared == 0) return;
            ResetGears();
            if (Manual) Lock(_geared); else Free(_geared);
            Hint();
        }

        /// <summary>Stato dei pulsanti nella guida F1.</summary>
        private void PushGears() => TriggerEvent(Ev.CPush, Json.Obj("action", "gearbox", "id", "drift", "manual", _wantManual, "clutch", !_noClutch));

        /// <summary>Da fermi si parte in folle; senza frizione direttamente in prima, cosi' basta il gas.</summary>
        private void ResetGears()
        {
            _box.Reset(WheelKmh(_geared));
            _auto.Reset();
            if (_noClutch && _box.Gear == 0) _box.Shift(1, 1, 0);
        }

        private void NextDial()
        {
            if (!_on && !_guest || !FreeInput) return;
            _dial = (_dial + 1) % Dials.Length;
            SetResourceKvpInt(KvpDial, _dial);
            PlaySoundFrontend(-1, "NAV_LEFT_RIGHT", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);
            Say(L.T("Tachimetro: {0}", L.T(DialNames[_dial])));
            SendDials();
        }

        private void Hint()
        {
            bool pad = !IsUsingKeyboard(0);
            Say(Manual && _noClutch
                ? pad ? L.T("Cambio manuale senza frizione: RB marcia su, LB marcia giù, LT frena, levetta destra su il freno a mano, A il NOS")
                    : L.T("Cambio manuale senza frizione: FRECCIA SU e GIÙ le marce, O rimette la frizione")
                : Manual
                ? pad ? L.T("Cambio manuale: LT la frizione, LB marcia giù, RB marcia su, levetta destra giù il freno e su il freno a mano, A il NOS. Tieni B per tornare automatico")
                    : L.T("Cambio manuale: FRECCIA SU e GIÙ le marce, X la frizione, U torna automatico")
                : pad ? L.T("Cambio automatico: tieni premuto B per il manuale con la frizione")
                    : L.T("Cambio automatico: premi U per il manuale con la frizione"));
            if (!_told) Say(pad ? L.T("Tachimetro: tieni premuta la freccia su per cambiarlo") : L.T("Tachimetro: premi J per cambiarlo"));
            _told = true;
        }

        /// <summary>Pedali del controller in manuale, uguali alla Mirage: LT frizione, levetta destra freno (giù) e freno a mano (su).</summary>
        private void Pedals(float dt, bool free)
        {
            _lever = GearSetup.Clamp(_lever + (_clutchKey ? 9f : -3.5f) * dt, 0, 1);
            if (!IsUsingKeyboard(0)) _keysAt = GetGameTimer();
            _pedals = Manual && GetGameTimer() - _keysAt < 400;
            DisableControlAction(0, PhoneUp, true);
            if (!IsUsingKeyboard(0)) DisableControlAction(0, 80, true); // B: telecamera da film, qui e' del cambio
            if (!_pedals) { _right.Pedals.Release(); _trigger = 0; }
            else
            {
                foreach (int c in new[] { 76, 68, 69, 70, 73, 99, 100 }) DisableControlAction(0, c, true); // freno a mano, mira, armi, abbassarsi
                if (!_noClutch) DisableControlAction(0, 72, true); // LT e' la frizione: il freno passa alla levetta. Senza frizione resta il freno.
                _trigger = 0;
                if (free)
                {
                    if (!_noClutch) _trigger = Pressed(72);
                    if (!IsControlPressed(0, 19) && !IsDisabledControlPressed(0, 19)) _right.Read(); // freccia giù tenuta: levetta della ruota dei menu
                }
                if (_right.Pedals.Pedals) { DisableControlAction(0, 1, true); DisableControlAction(0, 2, true); }
            }
            _clutch = Manual ? Math.Max(_lever, _trigger) : 0;
            _hand = _right.Pedals.HandBrake;
            if (_padUp.Step(free) && _pedals) Change(1);
            if (_padDown.Step(free) && _pedals) Change(-1);
            if (_padMode.Step(free)) Toggle();
            if (_padDial.Step(free)) NextDial();
        }

        private static float Pressed(int control) => Math.Max(GetControlNormal(0, control), GetDisabledControlNormal(0, control));
        private static float Ahead(int veh) => GetEntitySpeedVector(veh, true).Y;

        /// <summary>km/h delle ruote dietro quando pattinano, altrimenti quelli dell'auto: bloccarle col freno a mano non spegne il motore.</summary>
        private static float WheelKmh(int veh)
        {
            float rear = (Math.Abs(GetVehicleWheelSpeed(veh, 2)) + Math.Abs(GetVehicleWheelSpeed(veh, 3))) / 2;
            return Math.Max(rear, Math.Max(0, Ahead(veh))) * 3.6f;
        }

        // ------------------------------------------------------------------ auto guidata
        /// <summary>Ogni fotogramma, dall'auto che si guida (0 = nessuna).</summary>
        private void Gears(int veh)
        {
            if (veh != _geared) { LeaveCar(); if (veh != 0) EnterCar(veh); }
            if (veh == 0) return;
            float dt = Math.Min(0.05f, GetFrameTime());
            Pedals(dt, FreeInput);
            _gas = Pressed(71);
            _stop = Math.Max(_pedals && !_noClutch ? 0 : Pressed(72), _right.Pedals.Brake);
            if (Manual) Drive(veh, dt);
            _best = Math.Max(_best, GetEntitySpeed(veh) * 3.6f);
            Dash(veh, Manual, Manual ? (_box.Gear == 0 ? GearSetup.HudNeutral : Math.Max(0, _box.Gear)) : Ahead(veh) < -0.5f ? 0 : Math.Max(1, GetVehicleCurrentGear(veh)), (int)_set.MaxRpm,
                (int)(Manual ? _set.Tacho(_box.Engine) : _set.TachoGame(GetVehicleCurrentRpm(veh))), Manual && _box.Stalled, _clutch, _stop, _gas, GetVehicleHandbrake(veh) || _hand > 0.45f);
        }

        private void EnterCar(int veh)
        {
            _geared = veh;
            _best = _braked = 0;
            _stalls = 0;
            float flat = GetVehicleEstimatedMaxSpeed(veh) * 3.6f, force = GetVehicleHandlingFloat(veh, "CHandlingData", "fInitialDriveForce");
            int gears = Math.Max(0, Math.Min(8, GetVehicleHandlingInt(veh, "CHandlingData", "nInitialDriveGears")));
            _ratios = Enumerable.Range(1, gears).Select(g => GetVehicleGearRatio(veh, g)).ToArray();
            _fits = _set.Fit(flat, _ratios, force);
            Debug.WriteLine(string.Format(CultureInfo.InvariantCulture, "[ench_drift] auto {0}: base {1:0} km/h, forza {2:0.000}, rapporti {3}, marce al limitatore {4}", GetDisplayNameFromVehicleModel((uint)GetEntityModel(veh)),
                flat, force, string.Join(" ", _ratios.Select(r => r.ToString("0.00", CultureInfo.InvariantCulture))), _fits ? string.Join(" ", _set.Speeds.Select(s => s.ToString("0", CultureInfo.InvariantCulture))) : "non leggibili: resta automatica"));
            ResetGears();
            if (Manual) Lock(veh);
            if (!_told) Hint();
        }

        private void LeaveCar()
        {
            if (_geared == 0) return;
            if (DoesEntityExist(_geared)) Free(_geared);
            if (_best > 40) Debug.WriteLine(string.Format(CultureInfo.InvariantCulture, "[ench_drift] massima {0:0} km/h, cambio {1}, motore spento {2} volte, levetta destra {3:0.00} {4:0.00} {5:0.00}, freno piu' forte {6:0.00}",
                _best, !Manual ? "automatico" : _noClutch ? "manuale senza frizione" : "manuale", _stalls, _right.Seen[0], _right.Seen[1], _right.Seen[2], _braked));
            _right.Seen[0] = _right.Seen[1] = _right.Seen[2] = 0;
            _geared = 0;
            _fits = _clutchKey = _pedals = false;
            _clutch = _lever = _trigger = _hand = 0;
            _right.Pedals.Release();
            _dash.Show(false);
        }

        /// <summary>Il gioco vede una marcia sola, l'ultima: cosi' non cambia mai da solo. Tiro e limitatore di ogni marcia li calcola Gearbox.</summary>
        private void Lock(int veh)
        {
            SetVehicleGearRatio(veh, 1, _ratios[_ratios.Length - 1]);
            if (GetVehicleHighGear(veh) != 1) SetVehicleHighGear(veh, 1);
            if (GetVehicleCurrentGear(veh) > 1) { SetVehicleCurrentGear(veh, 1); SetVehicleNextGear(veh, 1); }
        }

        private void Free(int veh)
        {
            Engine(veh, true);
            Hold(veh, false);
            if (_ratios.Length == 0) return;
            SetVehicleGearRatio(veh, 1, _ratios[0]);
            if (GetVehicleHighGear(veh) != _ratios.Length) SetVehicleHighGear(veh, _ratios.Length);
        }

        private void Drive(int veh, float dt)
        {
            Lock(veh);
            float ahead = Ahead(veh), side = Math.Abs(GetEntitySpeedVector(veh, true).X), kmh = WheelKmh(veh);
            bool reverse = _box.Gear < 0, ground = IsVehicleOnAllWheels(veh) || !IsEntityInAir(veh), brake = _stop > 0.1f;
            if (reverse) kmh = Math.Max(0, -ahead) * 3.6f;
            else if (ahead < -0.5f && side < 3 && _gas < 0.3f) kmh = 0; // scivola indietro in salita: la ruota non trascina il motore
            float clutch = _noClutch ? Math.Max(_lever, _auto.Step(dt, _box.Engine, _box.Gear == 0 ? 0 : kmh / _set.Speeds[Math.Max(1, _box.Gear) - 1], IsEntityPositionFrozen(veh))) : _clutch;
            _box.Step(dt, kmh, _gas, clutch, brake, GetEntityPitch(veh), ground);
            if (_box.Stalled && !_wasStalled) _stalls++;
            _wasStalled = _box.Stalled;
            Engine(veh, !_box.Stalled || _box.Cranking);
            if (_box.Power <= 0) SetVehicleClutch(veh, 0f);
            SetVehicleCurrentRpm(veh, _box.Rpm);
            SetVehicleCheatPowerIncrease(veh, _box.Power);

            float push = _box.Push;
            if (reverse)
            {
                // Per il gioco il gas a marcia indietro e' un freno, e il freno la retromarcia: qui decidono solo i pedali veri.
                DisableControlAction(0, 71, true);
                DisableControlAction(0, 72, true);
                push = -push;
            }
            float own = reverse ? _stop : _right.Pedals.Brake; // il freno sulla levetta non passa dal gioco; quello normale si', tranne in retro
            if (own > 0.1f && ground)
            {
                if (Math.Abs(ahead) > 0.5f) { push -= Math.Sign(ahead) * _set.Stop * own; _braked = Math.Max(_braked, own); }
                SetVehicleBrakeLights(veh, true);
            }
            if (push != 0) Thrust.Along(veh, push, dt, ahead);
            // Da fermi il freno tiene ferma l'auto: senno' il gioco partirebbe in retromarcia.
            bool still = brake && (reverse ? ahead > -0.8f : ahead < 0.8f);
            if (still) DisableControlAction(0, 72, true);
            Hold(veh, still || _hand > 0.45f);
        }

        private void Engine(int veh, bool on)
        {
            if (on != _engineOff) { if (!on && GetIsVehicleEngineRunning(veh)) SetVehicleEngineOn(veh, false, true, true); return; }
            _engineOff = !on;
            SetVehicleEngineOn(veh, on, !on, !on);
            if (!on) Say(L.T("Motore spento: tira la frizione e dai gas per riaccenderlo"));
        }

        private void Hold(int veh, bool on)
        {
            if (on == _held) return;
            _held = on;
            SetVehicleHandbrake(veh, on);
        }

        // ------------------------------------------------------------------ tachimetro
        private void Dash(int veh, bool manual, int gear, int max, int rpm, bool stalled, float clutch, float brake, float gas, bool hand)
        {
            _dash.Show(Dials[_dial] != "nexo");
            if (!_dash.Due()) return;
            _dash.Send(Json.Obj("action", "auto", "show", true, "style", Dials[_dial], "place", DialPlace.ToJson(_places[_dial]), "max", max,
                "rpm", rpm, "speed", (int)Math.Round(GetEntitySpeed(veh) * 3.6f),
                "gear", gear, "manual", manual, "stalled", stalled,
                "clutch", Math.Round(clutch, 2), "brake", Math.Round(brake, 2), "gas", Math.Round(gas, 2), "hand", hand,
                "angle", GetEntitySpeed(veh) > MinSpeed ? (int)_angle : 0, "nos", (int)Math.Round(_nos), "boost", _boosting,
                "score", (int)_points, "mult", _points > 0 ? Mult(GetGameTimer()) : 1,
                "tyres", new Json.Raw("[" + (int)_tyres.FrontLeft + "," + (int)_tyres.FrontRight + "," + (int)_tyres.RearLeft + "," + (int)_tyres.RearRight + "]")));
        }
    }
}
