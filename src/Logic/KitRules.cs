using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>
    /// Divise Nexo 6 di PvP Mappe e PvP Squadre (raccolta nexo_pvp, risorsa nexo_divise): maglietta, pantaloncini, scarpe e cappellino,
    /// ognuno in quattro stili (Campo, Notte, Bianca, Legacy verde smeraldo). Le otto texture di ogni pezzo sono quattro per la squadra 1 e quattro per la squadra 2.
    /// </summary>
    public static class KitRules
    {
        public const int Pieces = 4, Styles = 4, Shoes = 2, Cap = 3;
        public const string Default = "0,0,0,0";

        /// <summary>Numero della texture; -1 = il giocatore tiene il suo.</summary>
        public static int Texture(int team, int style) => style < 0 ? -1 : (team == 1 ? Styles : 0) + style;

        /// <summary>Legge "0,1,2,-1". Maglietta e pantaloncini sono sempre della squadra, scarpe e cappellino possono restare i propri (-1). Null se non valida.</summary>
        public static int[] Parse(string text)
        {
            string[] p = (text ?? "").Split(',');
            if (p.Length != Pieces) return null;
            var v = new int[Pieces];
            for (int i = 0; i < Pieces; i++)
                if (!int.TryParse(p[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v[i]) || v[i] >= Styles || v[i] < (i >= Shoes ? -1 : 0)) return null;
            return v;
        }

        public static string Pack(int[] kit) => string.Join(",", kit.Select(x => x.ToString(CultureInfo.InvariantCulture)));
    }
}
