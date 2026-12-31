using System.Collections.Generic;
using System.Linq;

namespace Nexo
{
    /// <summary>
    /// Armi della Gang War, divise per tipo: tutte quelle di GTA e quelle libere di nexo_armi. Non ci va nessuna arma protetta (omex-wpn-*).
    /// I nomi servono anche alla ruota (TAB) e al riepilogo delle uccisioni. Un'arma che la versione del gioco non ha si salta da sola.
    /// </summary>
    internal static class GunBook
    {
        internal sealed class Gun { public string Name, Type, Label; public int Ammo; }

        public static readonly string[] Types = { "rifle", "smg", "shotgun", "sniper", "mg", "pistol", "heavy", "throw", "knife" };

        public static readonly List<Gun> All = Build();
        /// <summary>"WEAPON_X:colpi,..." per la comparsa: la prima finisce in mano.</summary>
        public static readonly string Kit = string.Join(",", All.Select(g => g.Name + ":" + g.Ammo));

        public static string TypeLabel(string type)
        {
            switch (type)
            {
                case "rifle": return L.T("Fucili d'assalto");
                case "smg": return L.T("Mitragliette");
                case "shotgun": return L.T("Fucili a pompa");
                case "sniper": return L.T("Precisione");
                case "mg": return L.T("Mitragliatrici");
                case "pistol": return L.T("Pistole");
                case "heavy": return L.T("Armi pesanti");
                case "throw": return L.T("Da lancio");
                case "knife": return L.T("Corpo a corpo");
                default: return type;
            }
        }

        private static List<Gun> Build()
        {
            var all = new List<Gun>();
            // Le armi dello stesso tipo hanno le munizioni in comune e si sommano: per questo ognuna ne porta poche.
            void Add(string type, int ammo, params string[] pairs)
            {
                for (int i = 0; i < pairs.Length; i += 2) all.Add(new Gun { Name = "WEAPON_" + pairs[i], Type = type, Label = pairs[i + 1], Ammo = ammo });
            }
            Add("rifle", 40, "CARBINERIFLE", "Carabina", "CARBINERIFLE_MK2", "Carabina Mk II", "AK47", "AK-47", "ASSAULTRIFLE", "Fucile d'assalto", "ASSAULTRIFLE_MK2", "Fucile d'assalto Mk II",
                "SPECIALCARBINE", "Carabina speciale", "SPECIALCARBINE_MK2", "Carabina speciale Mk II", "BULLPUPRIFLE", "Bullpup", "BULLPUPRIFLE_MK2", "Bullpup Mk II", "ADVANCEDRIFLE", "Fucile avanzato",
                "COMPACTRIFLE", "Fucile compatto", "MILITARYRIFLE", "Fucile militare", "HEAVYRIFLE", "Fucile d'assalto pesante", "TACTICALRIFLE", "Fucile tattico", "BATTLERIFLE", "Fucile da battaglia");
            Add("smg", 60, "SMG", "SMG", "SMG_MK2", "SMG Mk II", "MICROSMG", "Micro SMG", "MINISMG", "Mini SMG", "ASSAULTSMG", "SMG d'assalto", "COMBATPDW", "PDW", "MACHINEPISTOL", "Pistola mitragliatrice", "TECPISTOL", "SMG tattica");
            Add("shotgun", 10, "PUMPSHOTGUN", "Fucile a pompa", "PUMPSHOTGUN_MK2", "Fucile a pompa Mk II", "COMBATSHOTGUN", "Fucile a pompa da combattimento", "ASSAULTSHOTGUN", "Fucile a pompa automatico", "BULLPUPSHOTGUN", "Fucile a pompa bullpup",
                "HEAVYSHOTGUN", "Fucile a pompa pesante", "AUTOSHOTGUN", "Sweeper", "SAWNOFFSHOTGUN", "Canne mozze", "DBSHOTGUN", "Doppietta", "MUSKET", "Moschetto");
            Add("sniper", 10, "SNIPERRIFLE", "Fucile di precisione", "HEAVYSNIPER", "Fucile di precisione pesante", "HEAVYSNIPER_MK2", "Fucile di precisione pesante Mk II", "MARKSMANRIFLE", "Fucile da tiratore", "MARKSMANRIFLE_MK2", "Fucile da tiratore Mk II", "PRECISIONRIFLE", "Fucile a otturatore");
            Add("mg", 100, "MG", "Mitragliatrice", "COMBATMG", "Mitragliatrice pesante", "COMBATMG_MK2", "Mitragliatrice pesante Mk II", "GUSENBERG", "Gusenberg");
            Add("pistol", 24, "PISTOL", "Pistola", "PISTOL_MK2", "Pistola Mk II", "GLOCK20", "Glock 20", "COMBATPISTOL", "Pistola da combattimento", "PISTOL50", "Pistola .50", "APPISTOL", "Pistola AP", "HEAVYPISTOL", "Pistola pesante",
                "SNSPISTOL", "Pistola tascabile", "SNSPISTOL_MK2", "Pistola tascabile Mk II", "VINTAGEPISTOL", "Pistola d'epoca", "CERAMICPISTOL", "Pistola di ceramica", "PISTOLXM3", "Pistola WM 29", "MARKSMANPISTOL", "Pistola da tiratore",
                "REVOLVER", "Revolver", "REVOLVER_MK2", "Revolver Mk II", "DOUBLEACTION", "Revolver a doppia azione", "NAVYREVOLVER", "Revolver Navy", "GADGETPISTOL", "Pistola Perico", "STUNGUN", "Taser", "FLAREGUN", "Pistola lanciarazzi");
            Add("heavy", 3, "RPG", "RPG", "GRENADELAUNCHER", "Lanciagranate", "COMPACTLAUNCHER", "Lanciagranate compatto", "EMPLAUNCHER", "Lanciagranate EMP", "HOMINGLAUNCHER", "Lanciamissili a ricerca", "RAILGUN", "Railgun", "FIREWORK", "Lanciafuochi d'artificio");
            Add("heavy", 200, "MINIGUN", "Minigun");
            Add("throw", 2, "GRENADE", "Granata", "MOLOTOV", "Molotov", "STICKYBOMB", "Bomba adesiva", "PIPEBOMB", "Bomba tubo", "PROXMINE", "Mina di prossimità", "SMOKEGRENADE", "Fumogeno", "BZGAS", "Gas BZ", "FLARE", "Razzo di segnalazione", "SNOWBALL", "Palla di neve");
            Add("knife", 1, "KNIFE", "Coltello", "MACHETE", "Machete", "DAGGER", "Pugnale", "SWITCHBLADE", "Coltello a scatto", "BAT", "Mazza", "HATCHET", "Accetta", "BATTLEAXE", "Ascia da battaglia", "STONE_HATCHET", "Accetta di pietra", "HAMMER", "Martello",
                "CROWBAR", "Piede di porco", "WRENCH", "Chiave inglese", "GOLFCLUB", "Mazza da golf", "POOLCUE", "Stecca da biliardo", "NIGHTSTICK", "Manganello", "KNUCKLE", "Tirapugni", "BOTTLE", "Bottiglia rotta", "FLASHLIGHT", "Torcia");
            return all;
        }
    }
}
