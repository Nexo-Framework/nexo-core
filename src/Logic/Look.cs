using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>
    /// Aspetto del personaggio: un elenco fisso di numeri interi, salvato come "0,21,0,50,...".
    /// Lo stesso ordine sta in web/src/lib/look.ts: se cambi qui, cambia anche lì.
    /// </summary>
    internal static class Look
    {
        public const int Sex = 0, ParentA = 1, ParentB = 2, ShapeMix = 3, SkinMix = 4;
        public const int Face = 5, FaceCount = 20;
        public const int Hair = 25, HairColor = 26, HairLight = 27, Eyes = 28;
        /// <summary>Per ogni voce: tipo (-1 = niente), intensità 0..100, colore.</summary>
        public const int Overlay = 29;
        public static readonly int[] OverlayIds = { 0, 1, 2, 3, 4, 5, 8, 9 };
        /// <summary>1 = colori dei capelli, 2 = colori del trucco, 0 = senza colore.</summary>
        public static readonly int[] OverlayColorType = { 0, 1, 1, 0, 0, 2, 2, 0 };
        /// <summary>Per ogni voce: modello, variante. Braccia, pantaloni, scarpe, collane, sotto, sopra.</summary>
        public const int Cloth = 53;
        public static readonly int[] ClothIds = { 3, 4, 6, 7, 8, 11 };
        /// <summary>Per ogni voce: modello (-1 = niente), variante. Cappello, occhiali.</summary>
        public const int Prop = 65;
        public static readonly int[] PropIds = { 0, 1 };
        public const int Length = 69;

        public static readonly string DefaultMale = Default(0, 21, 0, 2, new[] { 0, 1, 1, 0, 15, 0 });
        public static readonly string DefaultFemale = Default(1, 21, 0, 4, new[] { 0, 1, 1, 0, 15, 0 });

        private static string Default(int sex, int a, int b, int hair, int[] cloth)
        {
            var v = new int[Length];
            v[Sex] = sex; v[ParentA] = a; v[ParentB] = b; v[ShapeMix] = 50; v[SkinMix] = 50; v[Hair] = hair;
            for (int i = 0; i < OverlayIds.Length; i++) { v[Overlay + i * 3] = -1; v[Overlay + i * 3 + 1] = 100; }
            v[Overlay + 6] = 0; // sopracciglia
            for (int i = 0; i < ClothIds.Length; i++) v[Cloth + i * 2] = cloth[i];
            for (int i = 0; i < PropIds.Length; i++) v[Prop + i * 2] = -1;
            return string.Join(",", v.Select(x => x.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>Legge e controlla. null se la lunghezza o un valore non va bene.</summary>
        public static int[] Parse(string csv)
        {
            var p = (csv ?? "").Split(',');
            if (p.Length != Length) return null;
            var v = new int[Length];
            for (int i = 0; i < Length; i++)
                if (!int.TryParse(p[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v[i]) || !InRange(i, v[i])) return null;
            return v;
        }

        public static string Pack(int[] v) => string.Join(",", v.Select(x => x.ToString(CultureInfo.InvariantCulture)));

        /// <summary>true se il valore va bene per quella voce di Look (stessi limiti di Parse).</summary>
        public static bool Valid(int index, int value) => index >= 0 && index < Length && InRange(index, value);

        private static bool InRange(int i, int x)
        {
            if (i == Sex) return x == 0 || x == 1;
            if (i <= ParentB) return x >= 0 && x <= 45;
            if (i <= SkinMix) return x >= 0 && x <= 100;
            if (i < Hair) return x >= -100 && x <= 100;
            if (i == Hair) return x >= 0 && x <= 1000;
            if (i <= HairLight) return x >= 0 && x <= 63;
            if (i == Eyes) return x >= 0 && x <= 31;
            if (i < Cloth)
            {
                int f = (i - Overlay) % 3;
                return f == 0 ? x >= -1 && x <= 254 : f == 1 ? x >= 0 && x <= 100 : x >= 0 && x <= 63;
            }
            bool model = (i - Cloth) % 2 == 0;
            return x >= (model && i >= Prop ? -1 : 0) && x <= (model ? 2000 : 63);
        }
    }
}
