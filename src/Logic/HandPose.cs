using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>
    /// Come sta un oggetto in mano: metri e gradi rispetto alla mano, quale mano, e il modello di GTA ("" = quello di fabbrica).
    /// Viaggia come "x;y;z;rx;ry;rz;L|R;modello". Codici: "u:oggetto" = mentre lo si usa (cibo e bevande), "h:oggetto" = tenuto per darlo.
    /// </summary>
    internal sealed class HandPose
    {
        public const float MaxOffset = 0.5f, MaxTurn = 360f;
        public float[] N = new float[6];
        public bool Right;
        public string Model = "";

        public string Pack() => string.Join(";", N.Select((v, i) => v.ToString(i < 3 ? "0.###" : "0.#", CultureInfo.InvariantCulture)).Concat(new[] { Right ? "R" : "L", Model }).ToArray());

        public static HandPose Parse(string text)
        {
            var p = (text ?? "").Split(';');
            if (p.Length != 8 || p[6] != "R" && p[6] != "L" || p[7].Length > 60 || p[7].Any(c => !(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_' || c == '-'))) return null;
            var pose = new HandPose { Right = p[6] == "R", Model = p[7] };
            for (int i = 0; i < 6; i++)
            {
                float max = i < 3 ? MaxOffset : MaxTurn;
                if (!float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float v) || !(v >= -max && v <= max)) return null;
                pose.N[i] = v;
            }
            return pose;
        }

        /// <summary>"codice=posa|codice=posa": quello che lo staff ha cambiato. Le righe rovinate si saltano.</summary>
        public static Dictionary<string, HandPose> ParseAll(string text)
        {
            var all = new Dictionary<string, HandPose>();
            foreach (string t in (text ?? "").Split('|'))
            {
                int cut = t.IndexOf('=');
                var pose = cut < 3 ? null : Parse(t.Substring(cut + 1));
                if (pose != null) all[t.Substring(0, cut)] = pose;
            }
            return all;
        }

        public static string PackAll(Dictionary<string, HandPose> all) => string.Join("|", all.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + "=" + x.Value.Pack()).ToArray());

        // ------------------------------------------------------------------ mangiare e bere: gli stessi valori di resources/nexo_consumi/client.lua
        internal sealed class Use { public string Dict, Clip, Base; }
        private static readonly Use Eat = new Use { Dict = "mp_player_inteat@burger", Clip = "mp_player_int_eat_burger", Base = "0.02;0.02;-0.02;0;0;0;L;" };
        private static readonly Use Bottle = new Use { Dict = "mp_player_intdrink", Clip = "loop_bottle", Base = "0.03;0.03;0.02;0;0;-1.5;L;" };
        private static readonly Use Can = new Use { Dict = "mp_player_intdrink", Clip = "loop_bottle", Base = "0.01;0.01;0.06;5;5;-180.5;L;" };
        public static readonly Dictionary<string, Use> Uses = new Dictionary<string, Use>
        {
            { "bread", Eat }, { "snack", Eat }, { "cookie_classic", Eat }, { "cookie_choco", Eat }, { "cookie_butter", Eat }, { "cookie_burnt", Eat },
            { "water", Bottle }, { "coffee", Can }, { "soda", Can }, { "energy_drink", Can },
            { "nexo_lager", Bottle }, { "nexo_classic", Bottle }, { "nexo_ipa", Bottle }, { "nexo_sunrise", Bottle }, { "nexo_power", Bottle }, { "nexo_ice", Bottle },
            { "nexo_milk", Bottle }, { "nexo_energy", Bottle }, { "nexo_juice", Bottle },
        };
        private const string Held = "0;0;0;0;0;0;R;";

        public static string ItemOf(string code) => code != null && code.Length > 2 && (code[0] == 'u' || code[0] == 'h') && code[1] == ':' ? code.Substring(2) : null;

        /// <summary>Posa di fabbrica; null se quel codice non esiste.</summary>
        public static HandPose Default(string code)
        {
            string item = ItemOf(code);
            if (item == null) return null;
            if (code[0] == 'h') return Parse(Held);
            return Uses.TryGetValue(item, out var use) ? Parse(use.Base) : null;
        }

        public static HandPose Of(Dictionary<string, HandPose> changed, string code) => changed.TryGetValue(code, out var pose) ? pose : Default(code);

        public static string ModelOf(Dictionary<string, HandPose> changed, string code) { string m = Of(changed, code)?.Model; return string.IsNullOrEmpty(m) ? ItemProps.Of(ItemOf(code)) : m; }
    }
}
