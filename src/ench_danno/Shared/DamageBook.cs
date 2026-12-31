using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    internal static class DamageNames
    {
        public const string SHit = "ench_danno:server:hit", SBase = "ench_danno:server:base";
        public const string CNumber = "ench_danno:client:number";
        /// <summary>GlobalState: "modalita,modalita|ARMA:danno:testa:originale;..." (testa 1 = colpo in testa mortale).</summary>
        public const string Bag = "ench_danno";
        /// <summary>GlobalState: "modalita,modalita" dove il colpo in testa uccide con ogni arma da fuoco; danno e numeri restano quelli del gioco.</summary>
        public const string HeadBag = "ench_danno_testa";
        public const int Head = 1, Kill = 2;
    }

    internal sealed class DamageWeapon
    {
        public string Name, Label, Kind;
        public double Base, Damage;
        public bool BaseHead, Head, Gta;
        public bool Changed => Head != BaseHead || Math.Abs(Damage - Base) > 0.001;
    }

    /// <summary>Danno delle armi del PvP: valori originali da data/armi.txt, modifiche dell'admin salvate a parte. Regole pure.</summary>
    internal sealed class DamageBook
    {
        public const double Min = 1, Max = 500;
        public readonly List<DamageWeapon> All = new List<DamageWeapon>();
        public readonly List<string> Errors = new List<string>();

        public DamageWeapon Get(string name) => All.FirstOrDefault(w => w.Name == name);

        public static bool Number(string text, out double value)
        {
            bool ok = double.TryParse((text ?? "").Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
            value = Math.Round(value, 1);
            return ok && value >= Min && value <= Max;
        }

        public static DamageBook Parse(string text)
        {
            var book = new DamageBook();
            foreach (string raw in (text ?? "").TrimStart('\uFEFF').Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] p = line.Split('|').Select(x => x.Trim()).ToArray();
                if (p.Length < 5 || !p[0].StartsWith("WEAPON_", StringComparison.Ordinal) || p[0].IndexOfAny(new[] { ':', ';' }) >= 0 || !Number(p[3], out double dmg) || book.Get(p[0]) != null) { book.Errors.Add(line); continue; }
                bool head = p[4] == "si" || p[4] == "yes";
                book.All.Add(new DamageWeapon { Name = p[0], Label = p[1], Kind = p[2], Base = dmg, Damage = dmg, BaseHead = head, Head = head, Gta = p.Length > 5 && p[5] == "gta" });
            }
            return book;
        }

        /// <summary>Modifica salvata: "danno|1". Un valore rovinato si ignora.</summary>
        public static bool Load(DamageWeapon w, string saved)
        {
            string[] p = (saved ?? "").Split('|');
            if (p.Length != 2 || !Number(p[0], out double dmg) || (p[1] != "0" && p[1] != "1")) return false;
            w.Damage = dmg;
            w.Head = p[1] == "1";
            return true;
        }

        public static string Save(DamageWeapon w) => Text(w.Damage) + "|" + (w.Head ? "1" : "0");
        public static string Text(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);

        public static string Pack(IEnumerable<string> modes, IEnumerable<DamageWeapon> weapons)
            => string.Join(",", modes) + "|" + string.Join(";", weapons.Select(w => w.Name + ":" + Text(w.Damage) + ":" + (w.Head ? "1" : "0") + ":" + Text(w.Base) + (w.Gta ? ":gta" : "")));

        public static List<DamageWeapon> Unpack(string text, out string[] modes)
        {
            var list = new List<DamageWeapon>();
            string[] parts = (text ?? "").Split('|');
            modes = parts[0].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) return list;
            foreach (string item in parts[1].Split(';'))
            {
                string[] p = item.Split(':');
                if (p.Length >= 4 && Number(p[1], out double dmg) && Number(p[3], out double basis))
                    list.Add(new DamageWeapon { Name = p[0], Damage = dmg, Head = p[2] == "1", Base = basis, Gta = p.Length > 4 });
            }
            return list;
        }

        /// <summary>Moltiplicatore da dare al gioco. 1 = danno originale, lasciato com'e'.</summary>
        public static float Modifier(DamageWeapon w, double gameDamage)
            => Math.Abs(w.Damage - w.Base) <= 0.001 ? 1f : (float)(w.Damage / (gameDamage > 0 ? gameDamage : w.Base));
    }

    /// <summary>
    /// Vita e giubbotto persi davvero da chi viene colpito. Il calo si vede a ogni fotogramma, chi l'ha causato lo dice l'evento del gioco,
    /// che puo' arrivare un attimo dopo: il calo resta in attesa per poco e poi si perde (cadute, fame).
    /// </summary>
    internal sealed class LossMeter
    {
        public const int KeepMs = 250;
        private int _health = -1, _armour, _lost;
        private long _at = -10000;

        public void Reset() { _health = -1; _lost = 0; _at = -10000; }

        /// <param name="health">vita sopra lo zero vero: 0..100</param>
        public void Sample(int health, int armour, long now)
        {
            if (_health >= 0)
            {
                int drop = Math.Max(0, _health - health) + Math.Max(0, _armour - armour);
                if (drop > 0) { if (now - _at > KeepMs) _lost = 0; _lost += drop; _at = now; }
            }
            _health = health;
            _armour = armour;
        }

        public bool Recent(long now) => now - _at <= KeepMs;

        public int Take(long now)
        {
            int n = Recent(now) ? _lost : 0;
            _lost = 0;
            return n;
        }
    }
}
