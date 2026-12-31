using System;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Aspetto del NOS nel Drift scelto da F1: grandezza in percento e colore. Testo: "grandezza|colore".</summary>
    internal sealed class NosLook
    {
        public static readonly string[] Styles = { "fiamma", "plasma", "scintille" };
        private static readonly string[] Colors = { "azzurro", "viola", "magenta", "rosso", "arancio", "verde", "bianco" };
        private static readonly int[] Rgb = { 0x20A8FF, 0x8038FF, 0xFF2888, 0xFF2A20, 0xFF7A18, 0x28FF60, 0xFFFFFF };
        public const int MinSize = 50, MaxSize = 200;

        public readonly int Size;
        public readonly string Color;
        private NosLook(int size, string color) { Size = size; Color = color; }

        public static NosLook Default(string style) => new NosLook(100, style == "plasma" ? "viola" : style == "scintille" ? "arancio" : "azzurro");

        /// <summary>null se il testo non e' valido.</summary>
        public static NosLook Parse(string text)
        {
            var p = (text ?? "").Split('|');
            if (p.Length != 2 || !Colors.Contains(p[1]) || !int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int size)) return null;
            return new NosLook(Math.Max(MinSize, Math.Min(MaxSize, size)), p[1]);
        }

        public float R => (Hex >> 16 & 255) / 255f;
        public float G => (Hex >> 8 & 255) / 255f;
        public float B => (Hex & 255) / 255f;
        private int Hex => Rgb[Array.IndexOf(Colors, Color)];
        public override string ToString() => Size.ToString(CultureInfo.InvariantCulture) + "|" + Color;
        public Json.Raw ToJson() => new Json.Raw(Json.Obj("size", Size, "color", Color));
    }
}
