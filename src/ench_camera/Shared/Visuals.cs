using System.Text.Json;

namespace Nexo;

/// <summary>Nomi delle visuali, uguali per server e client.</summary>
internal static class CameraNames
{
    /// <summary>server -> client: json di Visuals, all'ingresso e a ogni salvataggio</summary>
    public const string CVisuals = "ench_camera:client:visuals";
    /// <summary>server -> client: riuscito, messaggio</summary>
    public const string CSaved = "ench_camera:client:saved";
    /// <summary>client -> server: vuole i valori salvati</summary>
    public const string SHello = "ench_camera:server:hello";
    /// <summary>client -> server: "sezione|arma|json" da salvare (permesso "server"), vedi Visuals.With</summary>
    public const string SSave = "ench_camera:server:save";

    // Eventi locali fra risorse sullo stesso client.
    /// <summary>motivo, "1"|"0": un altro script chiede o restituisce la visuale</summary>
    public const string Hold = "ench_camera:client:hold";
    /// <summary>motivo, vero|falso: come Hold, usato dalla fotocamera del telefono e dai moduli esterni</summary>
    public const string View = "ench_nui:client:view";
    public const string Zoom = "ench_nui:client:zoom";
    /// <summary>vero|falso: prima persona di Nexo a piedi, accesa o spenta</summary>
    public const string First = "ench_camera:client:first";
    public const string Hand = "ench_nui:client:hand";
}

public sealed class SightSet
{
    public double Back { get; set; } = -0.25;
    public double Side { get; set; }
    public double Up { get; set; } = 0.05;
    public double Fov { get; set; } = 50;
    internal Sight ToSight() => new Sight((float)Back, (float)Side, (float)Up, (float)Fov).Limited();
}

public sealed class CarView
{
    /// <summary>Spenta = in auto resta la telecamera di GTA.</summary>
    public bool Enabled { get; set; }
    public double Distance { get; set; } = 2.0;
    public double Height { get; set; } = 0.1;
    public double Fov { get; set; } = 55;
    public double LengthFactor { get; set; } = 0.9;
    public double PivotHeight { get; set; } = 1.0;
    public double Elevation { get; set; } = 3.0;
    public double LookAhead { get; set; } = 14.0;
    public double LookUp { get; set; } = -0.3;
}

public sealed class TopView
{
    public double Height { get; set; } = 35;
    public double Fov { get; set; } = 50;
    public double Tilt { get; set; } = -89.5;
}

/// <summary>Tutti i valori dell'editor (F10 > Visuali). Quelli fuori misura si riportano nei limiti.</summary>
public sealed class Visuals
{
    public Dictionary<string, SightSet> Weapons { get; set; } = new();
    public CarView Vehicle { get; set; } = new();
    public TopView Topdown { get; set; } = new();

    private const int MaxWeapons = 150;

    internal static Visuals Read(string? json)
    {
        Visuals? v = null;
        if (!string.IsNullOrWhiteSpace(json)) try { v = JsonSerializer.Deserialize<Visuals>(json); } catch (Exception) { v = null; }
        return Clean(v ?? new Visuals());
    }

    internal string Write() => JsonSerializer.Serialize(this, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

    /// <summary>
    /// Copia con una sola parte cambiata: "weapon|WEAPON_X|{json}", "weapon|WEAPON_X|" (toglie l'arma), "car||{json}", "top||{json}".
    /// null se la richiesta non e' valida. Una parte alla volta: la pagina puo' mandare al massimo 4096 caratteri.
    /// </summary>
    internal Visuals? With(string change)
    {
        string[] p = (change ?? "").Split(new[] { '|' }, 3);
        if (p.Length != 3) return null;
        Visuals copy = Read(Write());
        try
        {
            if (p[0] == "weapon" && WeaponName(p[1]))
            {
                if (p[2].Length == 0) copy.Weapons.Remove(p[1]);
                else copy.Weapons[p[1]] = JsonSerializer.Deserialize<SightSet>(p[2]) ?? new SightSet();
                if (copy.Weapons.Count > MaxWeapons) return null;
            }
            else if (p[0] == "car") copy.Vehicle = JsonSerializer.Deserialize<CarView>(p[2]) ?? new CarView();
            else if (p[0] == "top") copy.Topdown = JsonSerializer.Deserialize<TopView>(p[2]) ?? new TopView();
            else return null;
        }
        catch (Exception) { return null; }
        return Clean(copy);
    }

    private static double Fit(double v, double min, double max, double fallback) => double.IsNaN(v) || double.IsInfinity(v) ? fallback : Math.Round(Math.Clamp(v, min, max), 3);

    internal static bool WeaponName(string name)
        => name.Length is > 7 and <= 64 && name.StartsWith("WEAPON_", StringComparison.Ordinal) && name.All(c => c is >= 'A' and <= 'Z' or >= '0' and <= '9' or '_');

    private static Visuals Clean(Visuals v)
    {
        var clean = new Visuals();
        foreach (var w in (v.Weapons ?? new()).Take(MaxWeapons))
        {
            string name = (w.Key ?? "").Trim().ToUpperInvariant();
            if (w.Value == null || !WeaponName(name)) continue;
            clean.Weapons[name] = new SightSet { Back = Fit(w.Value.Back, -0.8, 0.3, -0.25), Side = Fit(w.Value.Side, -0.2, 0.2, 0), Up = Fit(w.Value.Up, -0.1, 0.3, 0.05), Fov = Fit(w.Value.Fov, 20, 75, 50) };
        }
        CarView c = v.Vehicle ?? new CarView();
        clean.Vehicle = new CarView
        {
            Enabled = c.Enabled, Distance = Fit(c.Distance, 0.5, 10, 2), Height = Fit(c.Height, -1, 5, 0.1), Fov = Fit(c.Fov, 30, 100, 55), LengthFactor = Fit(c.LengthFactor, 0, 3, 0.9),
            PivotHeight = Fit(c.PivotHeight, 0, 3, 1), Elevation = Fit(c.Elevation, -20, 30, 3), LookAhead = Fit(c.LookAhead, 0, 40, 14), LookUp = Fit(c.LookUp, -3, 3, -0.3),
        };
        TopView t = v.Topdown ?? new TopView();
        clean.Topdown = new TopView { Height = Fit(t.Height, 10, 120, 35), Fov = Fit(t.Fov, 20, 90, 50), Tilt = Fit(t.Tilt, -89.9, -25, -89.5) };
        return clean;
    }
}

/// <summary>In quali modalita' vale ogni visuale.</summary>
internal static class CameraModes
{
    /// <summary>GTA alle origini si gioca solo dall'alto.</summary>
    public static bool TopDown(string mode) => mode == "gta1";
    /// <summary>Calcio, Aim Lab e GTA alle origini hanno una visuale loro.</summary>
    public static bool FirstPerson(string mode) => mode.Length > 0 && mode is not ("sport" or "aimlab" or "gta1");
}
