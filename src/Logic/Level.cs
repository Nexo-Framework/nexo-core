namespace Nexo
{
    /// <summary>
    /// Livelli: per salire dal livello L al successivo servono 500 + 250 x (L - 1) punti esperienza.
    /// Livello 2 = 500, livello 10 = 13.500, livello 50 = 318.500 in tutto. Stessa formula in web/src/lib/level.ts.
    /// </summary>
    internal static class Level
    {
        public const int Max = 100;
        public static int Need(int level) => 500 + 250 * (level - 1);

        public static int Of(long xp)
        {
            int level = 1;
            while (level < Max && xp >= Need(level)) { xp -= Need(level); level++; }
            return level;
        }
    }
}
