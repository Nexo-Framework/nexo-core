using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>
    /// Aspetto del personaggio: un elenco fisso di numeri interi, salvato come "0,21,0,50,...".
    /// Lo stesso ordine sta in web/src/lib/look.ts: se cambi qui, cambia anche lì.
    /// Le voci dopo la 69 sono arrivate dopo: un aspetto salvato con 69 numeri resta valido e le riceve vuote.
    /// In fondo, dopo Length, ci sono i tatuaggi: un numero ciascuno (Tattoos), da nessuno a MaxTattoos.
    /// </summary>
    internal static class Look
    {
        public const int Sex = 0, ParentA = 1, ParentB = 2, ShapeMix = 3, SkinMix = 4;
        public const int Face = 5, FaceCount = 20;
        public const int Hair = 25, HairColor = 26, HairLight = 27, Eyes = 28;
        /// <summary>Per ogni voce: tipo (-1 = niente), intensità 0..100, colore. Le prime 8 da qui, le altre da MoreOverlay: usa OverlayAt.</summary>
        public const int Overlay = 29, MoreOverlay = 69;
        private const int FirstOverlays = 8;
        public static readonly int[] OverlayIds = { 0, 1, 2, 3, 4, 5, 8, 9, 6, 7, 10, 11, 12 };
        /// <summary>1 = colori dei capelli, 2 = colori del trucco, 0 = senza colore.</summary>
        public static readonly int[] OverlayColorType = { 0, 1, 1, 0, 0, 2, 2, 0, 0, 0, 1, 0, 0 };
        /// <summary>Per ogni voce: modello, variante. Braccia, pantaloni, scarpe, collane, sotto, sopra.</summary>
        public const int Cloth = 53;
        public static readonly int[] ClothIds = { 3, 4, 6, 7, 8, 11 };
        /// <summary>Per ogni voce: modello (-1 = niente), variante. Cappello e occhiali da qui; orecchini, orologio e bracciale da MoreProp: usa PropAt.</summary>
        public const int Prop = 65, MoreProp = 84;
        public static readonly int[] PropIds = { 0, 1, 2, 6, 7 };
        private const int FirstProps = 2;
        /// <summary>Numeri fissi; quelli in piu' sono tatuaggi.</summary>
        public const int Length = 90, OldLength = 69, MaxTattoos = 64;

        /// <summary>Dove comincia la voce i di OverlayIds.</summary>
        public static int OverlayAt(int i) => i < FirstOverlays ? Overlay + i * 3 : MoreOverlay + (i - FirstOverlays) * 3;
        /// <summary>Dove comincia la voce i di PropIds.</summary>
        public static int PropAt(int i) => i < FirstProps ? Prop + i * 2 : MoreProp + (i - FirstProps) * 2;

        public static readonly string DefaultMale = Default(0, 21, 0, 2, new[] { 0, 1, 1, 0, 15, 0 });
        public static readonly string DefaultFemale = Default(1, 21, 0, 4, new[] { 0, 1, 1, 0, 15, 0 });

        private static string Default(int sex, int a, int b, int hair, int[] cloth)
        {
            var v = new int[Length];
            v[Sex] = sex; v[ParentA] = a; v[ParentB] = b; v[ShapeMix] = 50; v[SkinMix] = 50; v[Hair] = hair;
            for (int i = 0; i < OverlayIds.Length; i++) { v[OverlayAt(i)] = -1; v[OverlayAt(i) + 1] = 100; }
            v[Overlay + 6] = 0; // sopracciglia
            for (int i = 0; i < ClothIds.Length; i++) v[Cloth + i * 2] = cloth[i];
            for (int i = 0; i < PropIds.Length; i++) v[PropAt(i)] = -1;
            return string.Join(",", v.Select(x => x.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>Legge e controlla. null se la lunghezza o un valore non va bene.</summary>
        public static int[] Parse(string csv)
        {
            var p = (csv ?? "").Split(',');
            bool old = p.Length == OldLength;
            if (!old && (p.Length < Length || p.Length > Length + MaxTattoos)) return null;
            var v = new int[old ? Length : p.Length];
            for (int i = 0; i < p.Length; i++)
                if (!int.TryParse(p[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v[i]) || !InRange(i, v[i])) return null;
            if (old)
            {
                for (int i = FirstOverlays; i < OverlayIds.Length; i++) { v[OverlayAt(i)] = -1; v[OverlayAt(i) + 1] = 100; }
                for (int i = FirstProps; i < PropIds.Length; i++) v[PropAt(i)] = -1;
            }
            var seen = new HashSet<int>();
            for (int i = Length; i < v.Length; i++) if (!seen.Add(v[i])) return null; // stesso tatuaggio due volte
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
            if (i >= Length) return x >= 0 && x < Tattoos.Count;
            if (i < Cloth || (i >= MoreOverlay && i < MoreProp))
            {
                int f = (i < Cloth ? i - Overlay : i - MoreOverlay) % 3;
                return f == 0 ? x >= -1 && x <= 254 : f == 1 ? x >= 0 && x <= 100 : x >= 0 && x <= 63;
            }
            bool model = (i < MoreProp ? i - Cloth : i - MoreProp) % 2 == 0;
            return x >= (model && i >= Prop ? -1 : 0) && x <= (model ? 2000 : 63);
        }
    }
}
