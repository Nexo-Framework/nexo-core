using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>
    /// Permessi dello staff (F10 > Permessi): regole pure. Il proprietario (ACE ench.admin in secrets.cfg) ha sempre tutto;
    /// gli altri ricevono solo i permessi scelti, salvati per licenza in staff:&lt;licenza&gt;. "*" = tutti i permessi.
    /// </summary>
    internal static class AdminPerms
    {
        public const string Players = "giocatori";
        public const string Economy = "economia";
        public const string Teleport = "teletrasporto";
        public const string Noclip = "noclip";
        public const string Moderation = "moderazione";
        public const string Reports = "segnalazioni";
        public const string Access = "accessi";
        public const string Notes = "note";
        public const string Commands = "comandi";
        public const string Resources = "risorse";
        public const string Server = "server";
        public const string Permissions = "permessi";
        public const string All = "*";

        /// <summary>Tutti i permessi, nell'ordine in cui compaiono nel pannello.</summary>
        public static readonly string[] AllIds = { Players, Economy, Teleport, Noclip, Moderation, Reports, Access, Notes, Commands, Resources, Server, Permissions };

        /// <summary>Scorciatoie del pannello: "Tutto" = "*", poi moderatore e supporto.</summary>
        public static readonly string[] ModeratorPreset = { Players, Teleport, Noclip, Reports, Moderation, Access, Notes };
        public static readonly string[] SupportPreset = { Players, Teleport, Noclip, Reports, Notes };

        public static bool Valid(string id) => id != null && AllIds.Contains(id);

        /// <summary>Elenco di permessi (separati da virgola, o "*") nel formato salvato: solo id validi, senza doppioni; tutti = "*".</summary>
        public static string Normalize(string raw)
        {
            string t = (raw ?? "").Trim();
            if (t == All) return All;
            var set = new HashSet<string>(StringComparer.Ordinal);
            foreach (string part in t.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string id = part.Trim().ToLowerInvariant();
                if (id == All) return All;
                if (Valid(id)) set.Add(id);
            }
            if (set.Count == 0) return "";
            var ordered = AllIds.Where(set.Contains).ToArray();
            return ordered.Length == AllIds.Length ? All : string.Join(",", ordered);
        }

        public static string Pack(IEnumerable<string> ids) => Normalize(ids == null ? "" : string.Join(",", ids));

        /// <summary>Permessi come elenco: "*" diventa tutti gli id.</summary>
        public static List<string> Expand(string packed)
        {
            string norm = Normalize(packed);
            if (norm.Length == 0) return new List<string>();
            if (norm == All) return AllIds.ToList();
            return norm.Split(',').ToList();
        }

        public static bool IsAll(string packed) => Normalize(packed) == All;
        public static bool Any(string packed) => Normalize(packed).Length > 0;

        public static bool Has(string packed, string perm)
        {
            if (!Valid(perm)) return false;
            string norm = Normalize(packed);
            return norm == All || (norm.Length > 0 && norm.Split(',').Contains(perm));
        }

        public static bool HasAny(string packed, IEnumerable<string> perms)
        {
            string norm = Normalize(packed);
            if (norm.Length == 0) return false;
            if (norm == All) return true;
            return perms != null && perms.Any(p => Valid(p) && norm.Split(',').Contains(p));
        }

        /// <summary>Permesso richiesto per un comando (server, console o chat); null se il comando non è in elenco.</summary>
        public static string CommandPerm(string head)
        {
            switch ((head ?? "").Trim().TrimStart('/').ToLowerInvariant())
            {
                case "soldi": case "money": case "dai": case "give": case "xp": case "lavoro": case "setjob":
                    return Economy;
                case "ban": case "unban": case "bans": case "scarcera": case "release":
                    return Moderation;
                case "approva": case "approve": case "disapprova": case "unapprove": case "approvati": case "approved": case "accessi": case "access":
                    return Access;
                case "note": case "feedback":
                    return Notes;
                case "start": case "stop": case "restart": case "ensure":
                    return Resources;
                case "back": case "torna":
                    return Teleport;
                case "noclip": case "nc":
                    return Noclip;
                case "salva": case "save": case "stato": case "serverstate": case "movimenti": case "transactions":
                case "azioni": case "actions": case "kvp": case "refresh": case "esempio":
                case "schermo": case "screen": case "skin": case "report": case "soccorso": case "sos": case "auto": case "car":
                    return Commands;
                default:
                    return null;
            }
        }

        /// <summary>Coordinate "x,y,z" di un teletrasporto: numeri finiti dentro i limiti della mappa.</summary>
        public static bool TryParsePoint(string text, out float x, out float y, out float z)
        {
            x = y = z = 0f;
            string s = (text ?? "").Trim();
            if (s.Length == 0 || s.Length > 80) return false;
            string[] p = s.Split(',');
            if (p.Length != 3) return false;
            if (!float.TryParse(p[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out x)
                || !float.TryParse(p[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                || !float.TryParse(p[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out z)) return false;
            if (float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z) || float.IsInfinity(x) || float.IsInfinity(y) || float.IsInfinity(z)) return false;
            return Math.Abs(x) <= 15000f && Math.Abs(y) <= 15000f && z >= -3000f && z <= 8000f;
        }
    }

    /// <summary>Un membro dello staff salvato in KVP staff:&lt;licenza&gt;: 1|licenza|nome|permessi|dal|da.</summary>
    internal sealed class StaffEntry
    {
        public string License = "", Name = "", Packed = "", By = "";
        public long Since;

        public string Pack() => string.Format(CultureInfo.InvariantCulture, "1|{0}|{1}|{2}|{3}|{4}", Items.Esc(License), Items.Esc(Name), Items.Esc(Packed), Since, Items.Esc(By));

        public static bool ValidLicense(string license)
        {
            if (string.IsNullOrEmpty(license) || !ModerationRules.ValidLicense(license)) return false;
            if (!license.StartsWith("license:", StringComparison.Ordinal) && !license.StartsWith("license2:", StringComparison.Ordinal)) return false;
            return AccessRules.NormalId(license) == license;
        }

        public static StaffEntry Parse(string text)
        {
            var p = (text ?? "").Split('|');
            if (p.Length != 6 || p[0] != "1") return null;
            var e = new StaffEntry
            {
                License = Items.Unesc(p[1]), Name = Items.Unesc(p[2]), Packed = AdminPerms.Normalize(Items.Unesc(p[3])),
                By = Items.Unesc(p[5]),
            };
            if (!ValidLicense(e.License) || !AdminPerms.Any(e.Packed) || e.Name.Length > 60 || e.By.Length > 64) return null;
            return long.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out e.Since) && e.Since >= 0 ? e : null;
        }
    }
}
