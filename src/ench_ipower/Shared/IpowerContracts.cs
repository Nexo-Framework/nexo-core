using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nexo;

/// <summary>Nomi condivisi di ench_ipower (GameMode 900, Cyber Overcharge).</summary>
public static class IpowerNames
{
    public const string Resource = "ench_ipower";

    /// <summary>Client -> server: richiesta Impulso EMP (nessun argomento; il server valida modalita', cooldown e raggio).</summary>
    public const string ServerEmp = "ench_ipower:server:emp";
    /// <summary>Server -> client: (int durationMs) colpito da un EMP avversario.</summary>
    public const string ClientHitByEmp = "ench_ipower:client:hitByEmp";

    public const string Mode = "ipower";
    /// <summary>Istanza di chi gira libero.</summary>
    public const int Bucket = 900;
}

/// <summary>Tarature di IPower: carica, Overcharge, EMP e controlli.</summary>
public static class IpowerTuning
{
    public const int SampleMs = 50; // 20 Hz
    public const double MinChargeKmh = 110.0;
    public const double DriftMinKmh = 50.0;
    public const double DriftMinAngleDeg = 12.0;
    public const double DriftMaxAngleDeg = 100.0;
    /// <summary>A 150 km/h: +0,1 per tick da 50 ms = +2/s; in drift x1,5.</summary>
    public const double ChargePerTickSpeedDivisor = 1500.0;
    public const double DriftChargeMultiplier = 1.5;
    public const double MaxEnergy = 100.0;
    public const double OverchargeDrainPerTick = 0.5;     // 20 Hz -> ~10 s di Overcharge
    public const double OverchargePowerMultiplier = 1.45; // +45% coppia motore (SetVehicleCheatPowerIncrease)
    public const float NormalPowerMultiplier = 1.0f;
    public const double EmpCost = 50.0;
    public const double EmpRadius = 25.0;
    public const int EmpDurationMs = 3000;
    public const int EmpServerCooldownMs = 1500;

    /// <summary>INPUT_PICKUP (E): letto per l'EMP, mai disabilitato (regola progetto).</summary>
    public const int EmpControl = 38;
    /// <summary>INPUT_VEH_HORN (E): disabilitato solo in veicolo e in modalita' IPower per non far suonare il clacson con l'EMP.</summary>
    public const int HornControl = 86;
}

/// <summary>Telemetria IPower inviata alla NUI. Specchio di IpowerTelemetry in web/src/lib/types.ts.</summary>
public sealed record IpowerTelemetry(bool Active, double Energy, bool Overcharged, bool CanEmp, bool EmpStunned);

public static class IpowerJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Serialize(IpowerTelemetry telemetry) => JsonSerializer.Serialize(telemetry, Options);
}
