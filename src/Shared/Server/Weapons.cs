using System.Collections.Generic;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>Nomi per il riepilogo delle uccisioni.</summary>
    internal static class Weapons
    {
        private static readonly Dictionary<int, string> Names = Build(
            "WEAPON_UNARMED", "Pugni", "WEAPON_KNIFE", "Coltello", "WEAPON_MACHETE", "Machete", "WEAPON_BAT", "Mazza",
            "WEAPON_TAIKO_HAMMER", "Martello Taiko",
            "WEAPON_PISTOL", "Pistola", "WEAPON_COMBATPISTOL", "Pistola da combattimento", "WEAPON_PISTOL50", "Pistola .50",
            "WEAPON_APPISTOL", "Pistola AP", "WEAPON_HEAVYPISTOL", "Pistola pesante", "WEAPON_REVOLVER", "Revolver",
            "WEAPON_MICROSMG", "Micro SMG", "WEAPON_SMG", "SMG", "WEAPON_ASSAULTSMG", "SMG d'assalto", "WEAPON_COMBATPDW", "PDW",
            "WEAPON_PUMPSHOTGUN", "Fucile a pompa", "WEAPON_SAWNOFFSHOTGUN", "Death Eater", "WEAPON_ASSAULTSHOTGUN", "Fucile a pompa automatico",
            "WEAPON_ASSAULTRIFLE", "Fucile d'assalto", "WEAPON_CARBINERIFLE", "Carabina", "WEAPON_ADVANCEDRIFLE", "Fucile avanzato",
            "WEAPON_SPECIALCARBINE", "Carabina speciale", "WEAPON_BULLPUPRIFLE", "Bullpup",
            "WEAPON_MG", "Mitragliatrice", "WEAPON_COMBATMG", "Mitragliatrice pesante",
            "WEAPON_SNIPERRIFLE", "Fucile di precisione", "WEAPON_MARKSMANRIFLE", "Fucile da tiratore",
            "WEAPON_RUN_OVER_BY_CAR", "Investimento", "WEAPON_RAMMED_BY_CAR", "Investimento", "WEAPON_FALL", "Caduta", "WEAPON_EXPLOSION", "Esplosione", "WEAPON_FIRE", "Fuoco");

        private static Dictionary<int, string> Build(params string[] pairs)
        {
            var d = new Dictionary<int, string>();
            for (int i = 0; i < pairs.Length; i += 2) d[GetHashKey(pairs[i])] = pairs[i + 1];
            return d;
        }

        /// <summary>Prima i nomi dei moduli di armi (convar, vedi WeaponList), poi quelli di GTA qui sopra e in GunBook.</summary>
        public static string Label(int hash)
        {
            foreach (string[] w in WeaponList.Parse(GetConvar(WeaponList.Convar, "")))
                if (GetHashKey(w[0]) == hash) return w[2];
            if (Names.TryGetValue(hash, out var n)) return L.T(n);
            foreach (GunBook.Gun g in GunBook.All) if (GetHashKey(g.Name) == hash) return L.T(g.Label);
            return "";
        }
    }
}
