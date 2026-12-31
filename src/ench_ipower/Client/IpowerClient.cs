using System.Globalization;
using System.Text.Json;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo;

/// <summary>
/// IPower, "Cyber Overcharge":
/// - energia 0..100: si carica guidando sopra i 110 km/h o derapando (x1,5);
/// - Overcharge a 100: +45% coppia motore, si consuma in circa 10 s;
/// - EMP: con E in auto ed energia almeno a 50 si chiede l'impulso al server, che spegne per 3 s il motore di chi e' entro 25 m.
/// E (38) e' letto, mai disabilitato; il clacson (86) si disabilita solo in auto e solo in questa modalita'.
/// </summary>
public sealed partial class IpowerClient : BaseScript
{
    private readonly string _bagName;
    private bool _on;

    private int _lastSampleAt;
    private bool _wasActive;
    private double _energy;
    private bool _overcharged;
    private int _boostedVeh; // veicolo su cui e' attivo SetVehicleCheatPowerIncrease (da ripristinare anche uscendo)
    private int _empStunnedUntil;
    private bool _engineCut;
    private bool _prevEmpDown;
    private string _lastJson = string.Empty;

    public IpowerClient()
    {
        _bagName = "player:" + GetPlayerServerId(PlayerId()).ToString(CultureInfo.InvariantCulture);
        _on = GetStateBagValue(_bagName, Ev.BagMode) as object as string == IpowerNames.Mode;
        On.Event(EventHandlers, Ev.CMode, a => { _on = a.Str(0) == IpowerNames.Mode; if (!_on) Deactivate(); }); // subito: chi rientra riparte pulito
        On.Event(EventHandlers, IpowerNames.ClientHitByEmp, a => OnHitByEmp(a.Int(0)));
        On.Event(EventHandlers, "ench_nui:client:ready", a => _lastJson = string.Empty);
        // Stop della risorsa: motore, potenza del veicolo e stordimento tornano normali.
        On.Event(EventHandlers, "onClientResourceStop", a => { if (a.Str(0) == GetCurrentResourceName()) { LeaveGears(); Deactivate(); } });
        RegisterDuels();
        RegisterGears();
        RegisterRing();
        Tick += OnTick;
    }

    private static void Log(string message) => Debug.WriteLine("[" + IpowerNames.Resource + "] " + message);

    private bool IsActiveMode => _on;

    // =====================================================================
    //  Tick: disabilita il clacson nativo (86) solo in veicolo + IPower, poi campiona a 20 Hz
    // =====================================================================
    private Task OnTick()
    {
        int now = GetGameTimer();
        if (!IsActiveMode)
        {
            if (_wasActive || _duel != null || _energy > 0.0 || _overcharged || _engineCut || _empStunnedUntil != 0) Deactivate();
            _prevEmpDown = false;
            return Delay(100);
        }
        int pedNow = PlayerPedId();
        int vehNow = pedNow != 0 ? GetVehiclePedIsIn(pedNow, false) : 0;
        if (vehNow != 0) DisableControlAction(0, IpowerTuning.HornControl, true); // E e' anche INPUT_VEH_HORN (86)

        if (_lastSampleAt == 0) _lastSampleAt = now - IpowerTuning.SampleMs;
        int elapsed = now - _lastSampleAt;
        if (elapsed < 0) { _lastSampleAt = now; return Task.CompletedTask; }
        if (elapsed < IpowerTuning.SampleMs) return Task.CompletedTask;
        _lastSampleAt = now;
        double dt = Math.Min(0.15, Math.Max(0.01, elapsed / 1000.0));
        try { Sample(now, dt); }
        catch (Exception ex) { Log("sample: " + ex.Message); }
        return Task.CompletedTask;
    }

    private void Sample(int now, double dt)
    {
        int ped = PlayerPedId();
        int veh = ped != 0 ? GetVehiclePedIsIn(ped, false) : 0;
        bool stunned = now < _empStunnedUntil;

        if (veh == 0 || !DoesEntityExist(veh))
        {
            if (_overcharged) EndOvercharge(0);
            _engineCut = false;
            _prevEmpDown = false;
            _wasActive = false;
            Send(new IpowerTelemetry(false, Math.Round(_energy, 1), false, false, false));
            return;
        }
        _wasActive = true;

        if (stunned)
        {
            // EMP: motore spento per tutta la durata dello stun (riacceso alla fine).
            try { SetVehicleEngineOn(veh, false, true, true); _engineCut = true; }
            catch { /* ignora */ }
        }
        else if (_engineCut)
        {
            _engineCut = false;
            try { SetVehicleEngineOn(veh, true, true, false); }
            catch { /* ignora */ }
        }

        double speedMs = GetEntitySpeed(veh);
        double kmh = speedMs * 3.6;

        // Angolo di derapata (stessa formula di fever_racing): serve per la ricarica in drift.
        Vector3 fwd = GetEntityForwardVector(veh);
        Vector3 vel = GetEntityVelocity(veh);
        double vm = Math.Sqrt(vel.X * (double)vel.X + vel.Y * (double)vel.Y);
        double fm = Math.Sqrt(fwd.X * (double)fwd.X + fwd.Y * (double)fwd.Y);
        double angle = 0.0;
        if (vm > 2.5 && fm > 0.01)
        {
            double cos = (vel.X * (double)fwd.X + vel.Y * (double)fwd.Y) / (vm * fm);
            angle = Math.Acos(Math.Max(-1.0, Math.Min(1.0, cos))) * 180.0 / Math.PI;
        }
        int gear = GetVehicleCurrentGear(veh);
        bool onGround = IsVehicleOnAllWheels(veh) && !IsEntityInAir(veh);
        bool drifting = onGround && gear > 0 && kmh >= IpowerTuning.DriftMinKmh
            && angle >= IpowerTuning.DriftMinAngleDeg && angle <= IpowerTuning.DriftMaxAngleDeg;

        if (!stunned)
        {
            double tickScale = dt / (IpowerTuning.SampleMs / 1000.0);
            if (_overcharged)
            {
                _energy = Math.Max(0.0, _energy - IpowerTuning.OverchargeDrainPerTick * tickScale);
                if (_energy <= 0.0) EndOvercharge(veh);
                else
                {
                    // Se il giocatore e' passato a un altro veicolo, ripristina prima quello precedente.
                    if (_boostedVeh != 0 && _boostedVeh != veh)
                    {
                        try { if (DoesEntityExist(_boostedVeh)) Boost(_boostedVeh, IpowerTuning.NormalPowerMultiplier); }
                        catch { /* ignora */ }
                    }
                    _boostedVeh = veh;
                    try { Boost(veh, IpowerTuning.OverchargePowerMultiplier); }
                    catch { /* ignora */ }
                }
            }
            else if ((!InDuel || DuelRunning) && (kmh > IpowerTuning.MinChargeKmh || drifting))
            {
                double gain = (kmh / IpowerTuning.ChargePerTickSpeedDivisor) * tickScale * (drifting ? IpowerTuning.DriftChargeMultiplier : 1.0)
                    * DuelTuning.EnergyGain; // anche girando liberi: a 150 km/h la barra si riempie in circa 20 secondi
                _energy = Math.Min(IpowerTuning.MaxEnergy, _energy + gain);
                if (_energy >= IpowerTuning.MaxEnergy)
                {
                    _overcharged = true;
                    _boostedVeh = veh;
                    try { Boost(veh, IpowerTuning.OverchargePowerMultiplier); }
                    catch { /* ignora */ }
                }
            }

            // EMP con E (controllo 38): edge detection a 20 Hz (IsControlPressed + stato precedente).
            bool empDown = false;
            try { empDown = EmpDown(); }
            catch { /* ignora */ }
            bool empPressed = empDown && !_prevEmpDown;
            _prevEmpDown = empDown;
            if (empPressed && (!InDuel || DuelRunning) && !_overcharged && _energy >= IpowerTuning.EmpCost)
            {
                _energy -= IpowerTuning.EmpCost;
                try { PlaySoundFrontend(-1, "Hack_Success", "DLC_HEIST_BIOLAB_PREP_HACKING_SOUNDS", true); }
                catch { /* ignora */ }
                try { TriggerServerEvent(IpowerNames.ServerEmp); }
                catch (Exception ex) { Log("emp: " + ex.Message); }
            }
        }
        else
        {
            _prevEmpDown = true; // durante lo stun ignora E finche' non viene rilasciato
        }

        Send(new IpowerTelemetry(
            Active: true,
            Energy: Math.Round(_energy, 1),
            Overcharged: _overcharged,
            CanEmp: _energy >= IpowerTuning.EmpCost && !_overcharged && !stunned && (!InDuel || DuelRunning),
            EmpStunned: stunned));
    }

    private void EndOvercharge(int veh)
    {
        if (!_overcharged) return;
        _overcharged = false;
        // Ripristina la coppia motore anche se il giocatore e' gia' sceso dal veicolo (-&gt; _boostedVeh).
        int target = veh != 0 ? veh : _boostedVeh;
        _boostedVeh = 0;
        if (target != 0)
        {
            try { if (DoesEntityExist(target)) Boost(target, IpowerTuning.NormalPowerMultiplier); }
            catch { /* ignora */ }
        }
    }

    private void OnHitByEmp(int durationMs)
    {
        int ms = Math.Clamp(durationMs, 0, 10000);
        _empStunnedUntil = GetGameTimer() + ms;
        try { PlaySoundFrontend(-1, "Hack_Failed", "DLC_HEIST_BIOLAB_PREP_HACKING_SOUNDS", true); }
        catch { /* ignora */ }
        if (_overcharged)
        {
            int ped = PlayerPedId();
            int veh = ped != 0 ? GetVehiclePedIsIn(ped, false) : 0;
            EndOvercharge(veh);
        }
        _lastJson = string.Empty;
    }

    /// <summary>Energia di partenza di una manche: Overcharge e stordimento non passano da una manche all'altra.</summary>
    private void ResetEnergy(double energy)
    {
        if (_overcharged) EndOvercharge(0);
        _energy = energy;
        _empStunnedUntil = 0;
        _lastJson = string.Empty;
    }

    private void Deactivate()
    {
        if (_duel != null) EndDuel();
        _return = null;
        int ped = PlayerPedId();
        int veh = ped != 0 ? GetVehiclePedIsIn(ped, false) : 0;
        if (_overcharged) EndOvercharge(veh);
        if (_engineCut)
        {
            _engineCut = false;
            if (veh != 0)
            {
                try { SetVehicleEngineOn(veh, true, true, false); }
                catch { /* ignora */ }
            }
        }
        if (_empStunnedUntil != 0)
        {
            _empStunnedUntil = 0;
        }
        _energy = 0.0;
        _boostedVeh = 0;
        _prevEmpDown = false;
        _lastSampleAt = 0;
        _wasActive = false;
        Send(new IpowerTelemetry(false, 0, false, false, false), force: true);
    }

    private void Send(IpowerTelemetry telemetry, bool force = false)
    {
        string json = IpowerJson.Serialize(telemetry);
        if (!force && json == _lastJson) return;
        _lastJson = json;
        try { TriggerEvent(Ev.CPush, Json.Obj("action", "ipower", "data", new Json.Raw(json))); }
        catch (Exception ex) { Log("telemetry: " + ex.Message); }
    }
}
