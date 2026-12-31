namespace Nexo;

/// <summary>Nomi ed equilibrio di Extraction, uguali per server e client.</summary>
internal static class RaidNames
{
    public const string Mode = "extraction";
    /// <summary>server -> client: spawn|estrazione|raggio|casse (x,y,z separati da ;)</summary>
    public const string CPlaces = "ench_extraction:client:places";
    /// <summary>server -> client: oggetti nello zaino, oggetti al sicuro, ms rimasti all'estrazione (-1 = non in zona)</summary>
    public const string CState = "ench_extraction:client:state";
    /// <summary>client -> server: indice della cassa</summary>
    public const string SLoot = "ench_extraction:server:loot";
    /// <summary>client -> server: il client e' pronto e vuole i luoghi</summary>
    public const string SHello = "ench_extraction:server:hello";

    public const int MaxItems = 12;
    public const double ItemKg = 2.5;
    public const double OpenDistance = 2.0, ServerDistance = 3.5;
}
