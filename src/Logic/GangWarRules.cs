using System;
using System.Linq;

namespace Nexo
{
    /// <summary>Regole della Gang War che non dipendono dal gioco: auto dal telefono ed effetti delle uccisioni.</summary>
    internal static class GangWarRules
    {
        /// <summary>modello, nome. La stessa lista e' nell'app Auto del telefono (web/src/modules/phone/RaidCarApp.tsx).</summary>
        public static readonly string[] Cars = { "baller", "granger", "kuruma", "sultan", "buffalo", "bison", "sandking", "speedo" };
        public const int CarWaitMs = 30000, SpotWaitMs = 8000;
        public const float SpotMax = 90f;

        /// <summary>Effetti di Catalyst: nel file si chiamano uccisione_nome.</summary>
        public static readonly string[] Effects = { "cenere", "fulmine", "anima", "cristalli" };
        public const string NoEffect = "nessuno";

        /// <summary>Colore delle bande nell'ordine di zone.txt: viola, verde, rosso. Gli effetti sono grigi nel file, il colore lo mette il gioco.</summary>
        private static readonly float[][] Tints = { new[] { 0.62f, 0.16f, 1f }, new[] { 0.10f, 1f, 0.28f }, new[] { 1f, 0.07f, 0.05f } };
        private static readonly float[] NoTint = { 1f, 1f, 1f };
        public static float[] Tint(int gang) => gang >= 0 && gang < Tints.Length ? Tints[gang] : NoTint;

        public static bool CarOk(string model) => Cars.Contains(model);
        public static bool EffectOk(string name) => name == NoEffect || Effects.Contains(name);

        /// <summary>Il punto strada lo trova il gioco di chi chiama: vale solo se e' un numero vero e vicino a lui.</summary>
        public static bool SpotOk(float x, float y, float z, float h, float meX, float meY, float meZ)
        {
            if (new[] { x, y, z, h }.Any(v => float.IsNaN(v) || float.IsInfinity(v))) return false;
            float dx = x - meX, dy = y - meY;
            return Math.Sqrt(dx * dx + dy * dy) <= SpotMax && Math.Abs(z - meZ) <= 40f;
        }
    }
}
