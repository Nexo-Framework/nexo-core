using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Una voce nel telefono (M1.4): app esterna registrata da uno script con il suo nome RPC in whitelist.</summary>
    internal sealed class PhoneApp
    {
        public string Id, Label, Icon, Color, Rpc, Modes;
    }

    /// <summary>
    /// Regole pure delle app del telefono e formato KVP: 1|id|nome|icona|colore|rpc|modalità.
    /// Le modalità sono un elenco separato da virgole (vuoto = in tutte); i nomi di icona e colore sono token sicuri.
    /// </summary>
    internal static class PhoneApps
    {
        public const int MaxApps = 32;

        public static bool ValidId(string id)
            => !string.IsNullOrEmpty(id) && id.Length <= 24 && id.All(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_');

        /// <summary>Nome RPC nel formato "dominio:azione" (stessa convenzione di NuiServer).</summary>
        public static bool ValidRpc(string rpc)
            => !string.IsNullOrEmpty(rpc) && rpc.Length >= 3 && rpc.Length <= 64 && rpc.IndexOf(':') > 0
               && rpc.All(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == ':' || c == '_');

        public static string CleanModes(string modes)
        {
            var list = new List<string>();
            foreach (string raw in (modes ?? "").Split(','))
            {
                string m = Token(raw, 24);
                if (m.Length > 0 && !list.Contains(m)) list.Add(m);
            }
            return string.Join(",", list);
        }

        /// <summary>Solo lettere minuscole, numeri, _ e -; altrimenti il valore di riserva.</summary>
        public static string Token(string raw, int max)
        {
            string s = new string((raw ?? "").Trim().ToLowerInvariant().Where(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-').ToArray());
            return s.Length > max ? s.Substring(0, max) : s;
        }

        /// <summary>null se i dati non vanno bene: id, nome, rpc obbligatori; icona e colore hanno un valore di riserva.</summary>
        public static PhoneApp Create(string id, string label, string icon, string color, string rpc, string modes)
        {
            id = (id ?? "").Trim();
            label = (label ?? "").Trim();
            rpc = (rpc ?? "").Trim();
            if (!ValidId(id) || label.Length < 1 || label.Length > 32 || label.IndexOf('|') >= 0 || label.IndexOf(';') >= 0 || !ValidRpc(rpc)) return null;
            return new PhoneApp
            {
                Id = id, Label = label, Rpc = rpc,
                Icon = Fallback(Token(icon, 16), "phone"), Color = Fallback(Token(color, 16), "slate"), Modes = CleanModes(modes),
            };
        }

        private static string Fallback(string s, string def) => s.Length == 0 ? def : s;

        public static string Pack(PhoneApp a)
            => string.Format(CultureInfo.InvariantCulture, "1|{0}|{1}|{2}|{3}|{4}|{5}", a.Id, Items.Esc(a.Label), a.Icon, a.Color, a.Rpc, a.Modes);

        public static PhoneApp Unpack(string text)
        {
            var p = (text ?? "").Split('|');
            if (p.Length != 7 || p[0] != "1") return null;
            var a = Create(p[1], Items.Unesc(p[2]), p[3], p[4], p[5], p[6]);
            return a != null && a.Id == p[1] ? a : null;
        }
    }
}
