using System;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    public sealed class GungameMode : FfaMode
    {
        private static readonly string[] Ladder =
        {
            "WEAPON_COMBATPISTOL", "WEAPON_HEAVYPISTOL", "WEAPON_PISTOL50", "WEAPON_REVOLVER", "WEAPON_APPISTOL",
            "WEAPON_MICROSMG", "WEAPON_SMG", "WEAPON_ASSAULTSMG", "WEAPON_PUMPSHOTGUN", "WEAPON_ASSAULTRIFLE",
            "WEAPON_CARBINERIFLE", "WEAPON_ADVANCEDRIFLE", "WEAPON_MARKSMANRIFLE", "WEAPON_SNIPERRIFLE", "WEAPON_KNIFE",
        };
        private static readonly int Knife = GetHashKey("WEAPON_KNIFE");

        public GungameMode() : base("gungame", "Gungame", L.T("Ogni eliminazione ti dà l'arma successiva. Col coltello rubi un livello."), 200, 24, true, 900, 60) { }

        // Tag = livello raggiunto
        internal override void ResetMember(Member m) => m.Tag = 0;
        internal override int Rank(Member m) => m.Tag;
        internal override string ValueOf(Member m) => (m.Tag >= Ladder.Length ? Ladder.Length : m.Tag + 1) + "/" + Ladder.Length;
        internal override int Armor => 0;

        internal override string Panel(Member m)
        {
            int at = Math.Min(m.Tag, Ladder.Length - 1);
            return Json.Obj("kind", "gungame", "level", at + 1, "max", Ladder.Length, "weapon", Weapons.Label(GetHashKey(Ladder[at])),
                "next", at + 1 < Ladder.Length ? Weapons.Label(GetHashKey(Ladder[at + 1])) : "");
        }

        internal override string Arms(Member m)
        {
            string w = Ladder[m.Tag < Ladder.Length ? m.Tag : Ladder.Length - 1];
            return w == "WEAPON_KNIFE" ? "WEAPON_KNIFE:1" : w + ":200,WEAPON_KNIFE:1";
        }

        internal override bool Score(Member victim, Member killer, int weapon)
        {
            if (killer == null) { if (victim.Tag > 0) victim.Tag--; return false; }
            bool last = killer.Tag == Ladder.Length - 1;
            if (weapon == Knife)
            {
                if (victim.Tag > 0) { victim.Tag--; Ui.Notify(P(victim), "warn", L.T("{0} ti ha rubato un livello", killer.Name)); }
            }
            else if (last) return false; // l'ultimo livello si chiude solo col coltello
            killer.Tag++;
            if (killer.Tag >= Ladder.Length) return true;
            if (killer.Alive) Loadout(killer, Arms(killer), Armor);
            return false;
        }
    }
}
