using System.Globalization;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// Cambio manuale in iPower, con gli stessi conti del Drift (Gearbox). La frizione si puo' togliere: le marce si cambiano sempre a mano,
/// ma stacca e attacca da sola (AutoClutch) e il pedale o il grilletto sinistro resta il freno. Le due scelte sono di ogni giocatore e restano salvate.
/// </summary>
public sealed partial class IpowerClient
{
    private const string KvpManual = "ipower_manuale", KvpNoClutch = "ipower_senza_frizione";
    private const int PadToggleMs = 400, PhoneUp = 27;

    private readonly GearSetup _set = GearSetup.Car(LoadResourceFile(GetCurrentResourceName(), "data/cambio.txt"));
    private Gearbox _box = null!;
    private readonly AutoClutch _auto = new();
    private readonly RightStick _right = new();
    private readonly PadButton _padUp = new(PadButton.RB), _padDown = new(PadButton.LB), _padEmp = new(PadButton.A), _padMode = new(PadButton.B, PadToggleMs);
    private bool _wantManual = GetResourceKvpInt(KvpManual) == 1, _noClutch = GetResourceKvpInt(KvpNoClutch) == 1;
    private bool _fits, _clutchKey, _pedals, _boxOff, _held, _padEmpHit, _gearTold;
    private float[] _ratios = Array.Empty<float>();
    private float _clutch, _lever, _trigger, _hand, _gas, _stop;
    private const int DashMs = 33;
    private int _dashAt, _geared, _keysAt, _warnAt, _hudGear = GearSetup.HudOff;

    private bool Manual => _wantManual && _fits && _geared != 0;
    private static bool FreeInput => !IsPauseMenuActive() && !IsNuiFocused();

    private void RegisterGears()
    {
        _set.NeedClutch = !_noClutch;
        _box = new Gearbox(_set);
        Bind("ench_ipower_su", L.T("NEXO iPower: marcia su"), "UP", () => Change(1));
        Bind("ench_ipower_giu", L.T("NEXO iPower: marcia giù"), "DOWN", () => Change(-1));
        Bind("ench_ipower_cambio", L.T("NEXO iPower: cambio automatico o manuale"), "U", () => { if (_on && FreeInput) SetManual(!_wantManual); });
        Bind("ench_ipower_senza_frizione", L.T("NEXO iPower: togli o rimetti la frizione"), "O", () => { if (_on && FreeInput) SetNoClutch(!_noClutch); });
        RegisterCommand("+ench_ipower_frizione", new Action<int, List<object>, string>((s, a, r) => _clutchKey = true), false);
        RegisterCommand("-ench_ipower_frizione", new Action<int, List<object>, string>((s, a, r) => _clutchKey = false), false);
        RegisterKeyMapping("+ench_ipower_frizione", L.T("NEXO iPower: frizione (tieni premuto)"), "keyboard", "X");
        On.Event(EventHandlers, "ench_nui:client:mod:cambioipower", a => GearAction(a.Str(0) ?? ""));
        On.Event(EventHandlers, "ench_nui:client:ready", a => { _hudGear = GearSetup.HudOff; PushGears(); });
        Tick += OnGearTick;
    }

    private static void Bind(string command, string label, string key, Action run)
    {
        RegisterCommand(command, new Action<int, List<object>, string>((s, a, r) => On.Try(command, run)), false);
        RegisterKeyMapping(command, label, "keyboard", key);
    }

    private static void Say(string text) => TriggerEvent(Ev.CPush, Json.Obj("action", "notify", "kind", "info", "text", text));

    /// <summary>Stato dei pulsanti nel menu F6 e nella guida F1.</summary>
    private void PushGears() => TriggerEvent(Ev.CPush, Json.Obj("action", "gearbox", "id", "ipower", "manual", _wantManual, "clutch", !_noClutch));

    // ------------------------------------------------------------------ scelte
    /// <summary>Dal menu F6 e dalla guida F1.</summary>
    private void GearAction(string what)
    {
        if (what == "leggi") PushGears();
        else if (!_on) return;
        else if (what == "manuale") SetManual(!_wantManual);
        else if (what == "frizione") SetNoClutch(!_noClutch);
    }

    /// <summary>NOS e tachimetri li tiene ench_drift: qui gli si dice marcia, giri, pedali e se l'auto e' bloccata (0 libera, 1 EMP o eliminata, 2 in griglia).</summary>
    private void TellDash()
    {
        int now = GetGameTimer();
        if (now - _dashAt < DashMs) return;
        _dashAt = now;
        int block = _duelFrozen || _duel != null && _duel.Phase != "running" ? 2 : _engineCut || now < _empStunnedUntil || _duel is { Alive: false } ? 1 : 0;
        TriggerEvent("ench_ipower:client:auto", block, Manual, _box.Gear == 0 ? GearSetup.HudNeutral : Math.Max(0, _box.Gear), (int)_set.Tacho(_box.Engine), (int)_set.MaxRpm,
            _clutch, _stop, _gas, _hand > 0.45f, Manual && _box.Stalled);
    }

    private void SetManual(bool on)
    {
        if (on && _geared != 0 && !_fits) Say(L.T("Su questa auto il cambio manuale non funziona: resta automatica"));
        _wantManual = on;
        SetResourceKvpInt(KvpManual, on ? 1 : 0);
        ApplyGears();
    }

    /// <summary>Togliere la frizione ha senso solo cambiando a mano: accende anche il manuale.</summary>
    private void SetNoClutch(bool off)
    {
        _noClutch = off;
        _set.NeedClutch = !off;
        SetResourceKvpInt(KvpNoClutch, off ? 1 : 0);
        if (off && !_wantManual) { _wantManual = true; SetResourceKvpInt(KvpManual, 1); }
        ApplyGears();
    }

    private void ApplyGears()
    {
        PushGears();
        if (_geared != 0)
        {
            ResetGears();
            if (Manual) Lock(_geared); else Unlock(_geared);
        }
        Hint();
    }

    private void Hint()
    {
        _gearTold = true;
        bool pad = !IsUsingKeyboard(0);
        Say(!_wantManual
            ? pad ? L.T("Cambio automatico: tieni premuto B per il manuale") : L.T("Cambio automatico: premi U per il manuale")
            : _noClutch
                ? pad ? L.T("Cambio manuale senza frizione: RB marcia su, LB marcia giù, LT frena, A l'impulso EMP") : L.T("Cambio manuale senza frizione: FRECCIA SU e GIÙ le marce, O rimette la frizione")
                : pad ? L.T("Cambio manuale: LT la frizione, RB marcia su, LB marcia giù, levetta destra giù il freno, A l'impulso EMP") : L.T("Cambio manuale: X la frizione, FRECCIA SU e GIÙ le marce, O toglie la frizione"));
    }

    /// <summary>Da fermi si parte in folle; senza frizione direttamente in prima, cosi' al via basta il gas.</summary>
    private void ResetGears()
    {
        if (_geared == 0) return;
        _box.Reset(WheelKmh(_geared));
        _auto.Reset();
        if (_noClutch && _box.Gear == 0) _box.Shift(1, 1, 0);
    }

    private void Change(int step)
    {
        if (!_on || !Manual || !FreeInput) return;
        if (_box.Shift(step, _noClutch ? 0 : _clutch, _box.Gear < 0 ? Math.Max(0, -Ahead(_geared)) * 3.6f : WheelKmh(_geared)))
        {
            PlaySoundFrontend(-1, "NAV_UP_DOWN", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);
            return;
        }
        if (_set.NeedClutch && _clutch < Gearbox.ClutchIn && GetGameTimer() > _warnAt) { _warnAt = GetGameTimer() + 4000; Say(L.T("Tira la frizione per cambiare marcia")); }
        PlaySoundFrontend(-1, "ERROR", "HUD_FRONTEND_DEFAULT_SOUNDSET", true);
    }

    // ------------------------------------------------------------------ pedali
    private static float Pressed(int control) => Math.Max(GetControlNormal(0, control), GetDisabledControlNormal(0, control));
    private static float Ahead(int veh) => GetEntitySpeedVector(veh, true).Y;

    /// <summary>km/h delle ruote dietro quando pattinano, altrimenti quelli dell'auto.</summary>
    private static float WheelKmh(int veh)
    {
        float rear = (Math.Abs(GetVehicleWheelSpeed(veh, 2)) + Math.Abs(GetVehicleWheelSpeed(veh, 3))) / 2;
        return Math.Max(rear, Math.Max(0, Ahead(veh))) * 3.6f;
    }

    private void ReadPedals(float dt)
    {
        bool free = FreeInput, keys = IsUsingKeyboard(0);
        _lever = GearSetup.Clamp(_lever + (_clutchKey ? 9f : -3.5f) * dt, 0, 1);
        if (!keys) { _keysAt = GetGameTimer(); DisableControlAction(0, 80, true); } // B: telecamera da film, qui e' del cambio
        _pedals = Manual && GetGameTimer() - _keysAt < 400;
        bool stick = _pedals && !_noClutch;
        _trigger = 0;
        if (Manual) DisableControlAction(0, PhoneUp, true);
        if (_pedals) foreach (int c in new[] { 76, 68, 69, 70, 73, 99, 100 }) DisableControlAction(0, c, true); // RB e LB sono le marce
        if (!_pedals) _right.Pedals.Release();
        else
        {
            if (stick) DisableControlAction(0, 72, true); // LT e' la frizione: il freno passa alla levetta
            if (free && stick) _trigger = Pressed(72);
            if (free && !IsControlPressed(0, 19) && !IsDisabledControlPressed(0, 19)) _right.Read(); // freccia giu' tenuta: ruota dei menu
            if (_right.Pedals.Pedals) { DisableControlAction(0, 1, true); DisableControlAction(0, 2, true); }
        }
        _clutch = Manual ? Math.Max(_lever, _trigger) : 0;
        _hand = _right.Pedals.HandBrake;
        _gas = Pressed(71);
        _stop = Math.Max(stick ? 0 : Pressed(72), _right.Pedals.Brake);
        if (_padUp.Step(free) && _pedals) Change(1);
        if (_padDown.Step(free) && _pedals) Change(-1);
        if (_padEmp.Step(free) && _pedals) _padEmpHit = true;
        if (_padMode.Step(free)) SetManual(!_wantManual);
    }

    /// <summary>Impulso EMP: E da tastiera e LB dal pad; in manuale LB scala la marcia, quindi dal pad passa su A.</summary>
    private bool EmpDown()
    {
        if (!_pedals) { _padEmpHit = false; return IsControlPressed(0, IpowerTuning.EmpControl); }
        bool hit = _padEmpHit;
        _padEmpHit = false;
        return hit;
    }

    // ------------------------------------------------------------------ auto guidata
    private Task OnGearTick()
    {
        if (!_on && _geared == 0) return Delay(100);
        try
        {
            int ped = PlayerPedId(), veh = _on && ped != 0 ? GetVehiclePedIsIn(ped, false) : 0;
            if (veh != 0 && (GetPedInVehicleSeat(veh, -1) != ped || !IsThisModelACar((uint)GetEntityModel(veh)))) veh = 0;
            if (veh != _geared) { LeaveGears(); if (veh != 0) EnterGears(veh); }
            if (veh == 0) return Task.CompletedTask;
            float dt = Math.Min(0.05f, GetFrameTime());
            ReadPedals(dt);
            if (Manual) Drive(veh, dt);
            HudGear(Manual ? _box.Gear == 0 ? GearSetup.HudNeutral : Math.Max(0, _box.Gear) : GearSetup.HudOff);
            TellDash();
        }
        catch (Exception ex) { Log("cambio: " + ex.Message); }
        return Task.CompletedTask;
    }

    private void HudGear(int gear)
    {
        if (gear == _hudGear) return;
        _hudGear = gear;
        TriggerEvent(GearSetup.CHud, gear);
    }

    private void EnterGears(int veh)
    {
        _geared = veh;
        float flat = GetVehicleEstimatedMaxSpeed(veh) * 3.6f, force = GetVehicleHandlingFloat(veh, "CHandlingData", "fInitialDriveForce");
        int gears = Math.Max(0, Math.Min(8, GetVehicleHandlingInt(veh, "CHandlingData", "nInitialDriveGears")));
        _ratios = new float[gears];
        for (int g = 0; g < gears; g++) _ratios[g] = GetVehicleGearRatio(veh, g + 1);
        _fits = _set.Fit(flat, _ratios, force);
        Log(string.Format(CultureInfo.InvariantCulture, "auto {0}: base {1:0} km/h, forza {2:0.000}, {3} marce, manuale {4}, cambio {5}", GetDisplayNameFromVehicleModel((uint)GetEntityModel(veh)),
            flat, force, gears, _fits ? "possibile" : "NON possibile", !_wantManual ? "automatico" : _noClutch ? "manuale senza frizione" : "manuale con frizione"));
        ResetGears();
        PushGears();
        if (Manual) Lock(veh);
        if (!_gearTold) Hint();
    }

    private void LeaveGears()
    {
        HudGear(GearSetup.HudOff);
        if (_geared == 0) return;
        if (DoesEntityExist(_geared)) Unlock(_geared);
        _geared = 0;
        _fits = _clutchKey = _pedals = _padEmpHit = false;
        _clutch = _lever = _trigger = _hand = 0;
        _right.Pedals.Release();
    }

    /// <summary>Il gioco vede una marcia sola, l'ultima: cosi' non cambia mai da solo. Tiro e limitatore di ogni marcia li calcola Gearbox.</summary>
    private void Lock(int veh)
    {
        SetVehicleGearRatio(veh, 1, _ratios[_ratios.Length - 1]);
        if (GetVehicleHighGear(veh) != 1) SetVehicleHighGear(veh, 1);
        if (GetVehicleCurrentGear(veh) > 1) { SetVehicleCurrentGear(veh, 1); SetVehicleNextGear(veh, 1); }
    }

    private void Unlock(int veh)
    {
        if (_boxOff) { _boxOff = false; if (!_engineCut) SetVehicleEngineOn(veh, true, true, false); }
        Hold(veh, false);
        if (_ratios.Length == 0) return;
        SetVehicleGearRatio(veh, 1, _ratios[0]);
        if (GetVehicleHighGear(veh) != _ratios.Length) SetVehicleHighGear(veh, _ratios.Length);
        SetVehicleCheatPowerIncrease(veh, _overcharged ? (float)IpowerTuning.OverchargePowerMultiplier : IpowerTuning.NormalPowerMultiplier);
    }

    private void Drive(int veh, float dt)
    {
        Lock(veh);
        // Ferma sulla griglia, spenta da un EMP o eliminata: il motore non spinge.
        bool cut = _engineCut || _duel is { Alive: false }, still = cut || _duelFrozen;
        float ahead = Ahead(veh), side = Math.Abs(GetEntitySpeedVector(veh, true).X), kmh = WheelKmh(veh), gas = cut ? 0 : _gas;
        bool reverse = _box.Gear < 0, ground = IsVehicleOnAllWheels(veh) || !IsEntityInAir(veh), brake = _stop > 0.1f;
        if (reverse) kmh = Math.Max(0, -ahead) * 3.6f;
        else if (ahead < -0.5f && side < 3 && gas < 0.3f) kmh = 0; // scivola indietro in salita: la ruota non trascina il motore
        float clutch = _noClutch ? Math.Max(_lever, _auto.Step(dt, _box.Engine, _box.Gear == 0 ? 0 : kmh / _set.Speeds[Math.Max(1, _box.Gear) - 1], still)) : cut ? 1 : _clutch;
        _box.Step(dt, kmh, gas, clutch, brake, GetEntityPitch(veh), ground);
        if (!cut) Engine(veh, !_box.Stalled || _box.Cranking);
        if (_box.Power <= 0 || still) SetVehicleClutch(veh, 0f);
        SetVehicleCurrentRpm(veh, cut ? 0 : _box.Rpm);
        float over = _overcharged ? (float)IpowerTuning.OverchargePowerMultiplier : 1f;
        SetVehicleCheatPowerIncrease(veh, still ? 0 : _box.Power * over);

        float push = _box.Push > 0 ? _box.Push * over : _box.Push;
        if (still) push = 0;
        if (reverse)
        {
            // Per il gioco il gas a marcia indietro e' un freno, e il freno la retromarcia: qui decidono solo i pedali veri.
            DisableControlAction(0, 71, true);
            DisableControlAction(0, 72, true);
            push = -push;
        }
        float stick = _right.Pedals.Brake; // il freno sulla levetta non passa dal gioco
        if ((reverse || stick > 0.1f) && brake && ground)
        {
            if (Math.Abs(ahead) > 0.5f) push -= Math.Sign(ahead) * _set.Stop * (reverse ? _stop : stick);
            SetVehicleBrakeLights(veh, true);
        }
        if (push != 0) Thrust.Along(veh, push, dt, ahead);
        // Da fermi il freno tiene ferma l'auto: senno' il gioco partirebbe in retromarcia.
        bool stopped = brake && (reverse ? ahead > -0.8f : ahead < 0.8f);
        if (stopped) DisableControlAction(0, 72, true);
        Hold(veh, stopped || _hand > 0.45f);
    }

    /// <summary>Motore spento o riacceso dal cambio (frizione lasciata male). Gli EMP hanno il loro spegnimento.</summary>
    private void Engine(int veh, bool on)
    {
        if (on != _boxOff) { if (!on && GetIsVehicleEngineRunning(veh)) SetVehicleEngineOn(veh, false, true, true); return; }
        _boxOff = !on;
        SetVehicleEngineOn(veh, on, !on, !on);
        if (!on) Say(L.T("Motore spento: tira la frizione e dai gas per riaccenderlo"));
    }

    private void Hold(int veh, bool on)
    {
        if (on == _held) return;
        _held = on;
        SetVehicleHandbrake(veh, on);
    }

    /// <summary>Overcharge: in automatico moltiplica la coppia del gioco, in manuale ci pensa Drive a ogni fotogramma.</summary>
    private void Boost(int veh, double by)
    {
        if (Manual && veh == _geared) return;
        SetVehicleCheatPowerIncrease(veh, (float)by);
    }
}
