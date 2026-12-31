using System.Collections.Generic;

namespace Nexo
{
    /// <summary>Armi aggiunte da un modulo: "WEAPON_X|icona|Nome;WEAPON_Y|icona|Nome". Le leggono la ruota (TAB) e il riepilogo delle uccisioni.</summary>
    public static class WeaponList
    {
        public const string Convar = "ench_armi_modulo";

        public static List<string[]> Parse(string text)
        {
            var list = new List<string[]>();
            foreach (string item in (text ?? "").Split(';'))
            {
                string[] p = item.Split('|');
                if (p.Length == 3 && p[0].Trim().Length > 0 && p[2].Trim().Length > 0) list.Add(new[] { p[0].Trim(), p[1].Trim(), p[2].Trim() });
            }
            return list;
        }
    }
}
