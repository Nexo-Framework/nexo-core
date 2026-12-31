using System;

namespace Nexo;

internal static class ZombieNames
{
    public const string Mode = "survival";
    /// <summary>State Bag dell'entita': questo personaggio e' uno zombie dell'ondata n.</summary>
    public const string Bag = "zombie";
    /// <summary>State Bag dell'entita': vita con cui comparire, decisa dal server (categoria, ondata, danni gia' presi).</summary>
    public const string Life = "zombieVita";
    /// <summary>GlobalState: le impostazioni di F1 (ZombieBook.Pack).</summary>
    public const string Rules = "ench_zombie";
    /// <summary>server -> client: servono n punti attorno a te</summary>
    public const string CSpots = "ench_zombie:client:spots";
    /// <summary>client -> server: punti "x,y,z;x,y,z;..."</summary>
    public const string SSpots = "ench_zombie:server:spots";
    public const float MinDistance = 25f, MaxDistance = 110f;
}

/// <summary>Le ondate: quanti, quanto resistenti e con quali armi si difendono i giocatori.</summary>
internal static class Waves
{
    /// <summary>Insieme vivi: oltre, il gioco dei client rallenta.</summary>
    public const int MaxAlive = 22;

    public static int Count(int wave, int players) => Math.Min(90, (6 + wave * 3) * (2 + Math.Max(1, players)) / 3);

    /// <summary>Vita di uno zombie comune, prima della percentuale della categoria (ZombieBook).</summary>
    public static int Health(int wave) => Math.Min(420, 130 + wave * 15);
    /// <summary>Vita del boss: piu' degli zombie normali, cresce con l'ondata.</summary>
    public static int BossHealth(int wave) => Math.Min(3500, 700 + wave * 150);

    /// <summary>Armi dell'ondata. La mischia e' il Taiko Hammer (risorsa gog_taiko_hammer), al posto di mazza e machete.
    /// Il fucile a pompa e' il Death Eater: modello, suono ed effetti di nexo_deatheater sulle canne mozze.</summary>
    public static string Arms(int wave)
        => wave >= 12 ? "WEAPON_CARBINERIFLE:240,WEAPON_SAWNOFFSHOTGUN:48,WEAPON_COMBATPISTOL:120,WEAPON_TAIKO_HAMMER:1"
         : wave >= 8 ? "WEAPON_ASSAULTRIFLE:210,WEAPON_SAWNOFFSHOTGUN:40,WEAPON_PISTOL:120,WEAPON_TAIKO_HAMMER:1"
         : wave >= 5 ? "WEAPON_SMG:210,WEAPON_SAWNOFFSHOTGUN:32,WEAPON_PISTOL:120,WEAPON_TAIKO_HAMMER:1"
         : wave >= 3 ? "WEAPON_SAWNOFFSHOTGUN:40,WEAPON_PISTOL:120,WEAPON_TAIKO_HAMMER:1"
         : "WEAPON_SAWNOFFSHOTGUN:32,WEAPON_PISTOL:150,WEAPON_TAIKO_HAMMER:1";
}
