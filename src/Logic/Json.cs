using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Nexo
{
    /// <summary>
    /// Scrittore JSON minimo per i messaggi verso la NUI. Evita di distribuire una libreria JSON
    /// (System.Text.Json non gira sul Mono di Legacy) e non usa reflection.
    /// </summary>
    internal static class Json
    {
        /// <summary>JSON già pronto da inserire senza virgolette.</summary>
        public sealed class Raw
        {
            public readonly string Text;
            public Raw(string text) { Text = text; }
        }

        /// <summary>Json.Obj("action", "notify", "text", "ciao") -> {"action":"notify","text":"ciao"}</summary>
        public static string Obj(params object[] pairs)
        {
            var sb = new StringBuilder("{", 128);
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                if (i > 0) sb.Append(',');
                Str(sb, (string)pairs[i]);
                sb.Append(':');
                Value(sb, pairs[i + 1]);
            }
            return sb.Append('}').ToString();
        }

        public static Raw Arr(IEnumerable<string> items) => new Raw("[" + string.Join(",", items) + "]");

        private static void Value(StringBuilder sb, object v)
        {
            if (v == null) sb.Append("null");
            else if (v is string s) Str(sb, s);
            else if (v is Raw r) sb.Append(r.Text);
            else if (v is bool b) sb.Append(b ? "true" : "false");
            else if (v is IFormattable f) sb.Append(f.ToString(null, CultureInfo.InvariantCulture));
            else Str(sb, v.ToString());
        }

        private static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c < ' ' || c == '\u2028' || c == '\u2029') sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            sb.Append('"');
        }
    }
}
