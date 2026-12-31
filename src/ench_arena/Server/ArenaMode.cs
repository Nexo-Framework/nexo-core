using static CitizenFX.Core.Native.API;

namespace Nexo
{
    public sealed class ArenaMode : FfaMode
    {
        private const int KillsToWin = 25;

        // Tutti con le stesse armi; cambiano a ogni partita. Solo armi normali di GTA.
        private static readonly string[] Kits =
        {
            "WEAPON_CARBINERIFLE:240,WEAPON_COMBATPISTOL:90,WEAPON_KNIFE:1",
            "WEAPON_SMG:300,WEAPON_PISTOL50:60,WEAPON_KNIFE:1",
            "WEAPON_PUMPSHOTGUN:60,WEAPON_HEAVYPISTOL:90,WEAPON_BAT:1",
            "WEAPON_SPECIALCARBINE:240,WEAPON_REVOLVER:40,WEAPON_MACHETE:1",
            "WEAPON_MARKSMANRIFLE:80,WEAPON_APPISTOL:150,WEAPON_KNIFE:1",
        };
        private int _kit = Rng.Next(Kits.Length);

        public ArenaMode() : base("arena", "Arena PvP", L.T("Tutti contro tutti. Vince chi arriva a 25 eliminazioni."), 100, 24, true, 600, 50) { }

        /// <summary>Un modulo di armi (nexo_armi) mette qui le sue: si hanno tutte, si scelgono con TAB. Vuoto = i kit qui sopra.</summary>
        internal override string Arms(Member m)
        {
            string own = GetConvar("ench_arena_armi", "");
            return own.Length > 0 ? own : Kits[_kit];
        }
        protected override void OnNewMatch() => _kit = (_kit + 1) % Kits.Length;

        internal override bool Score(Member victim, Member killer, int weapon)
        {
            if (killer == null) return false;
            killer.Score++;
            return killer.Score >= KillsToWin;
        }
    }
}
