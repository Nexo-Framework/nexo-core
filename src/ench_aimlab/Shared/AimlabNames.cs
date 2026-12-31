namespace Nexo;

/// <summary>Postazione di tiro ed eventi di Aim Lab.</summary>
public static class AimlabNames
{
    public const string Mode = "aimlab";
    /// <summary>Un'istanza a testa (40001 e oltre): chi si allena non vede gli altri e non puo' colpirli.</summary>
    public const int BucketBase = 40000;
    /// <summary>Evento locale dal menu F6: "start:grid|flick|track:1..3", "stop", "sync".</summary>
    public const string ActionEvent = "ench_nui:client:mod:aimlab";
    public const string Weapon = "WEAPON_PISTOL";

    // Pista dell'aeroporto. La quota si corregge sul terreno.
    public const float RangeX = -1336.0f, RangeY = -3044.0f, RangeZ = 13.94f, RangeHeading = 330.0f;
}
