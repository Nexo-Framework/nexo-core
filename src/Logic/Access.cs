using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    internal enum Entry { Open, Denied, Unavailable }

    /// <summary>
    /// Chi puo' entrare (sicurezza.cfg): regole pure. La licenza Rockstar serve sempre; il resto lo sceglie il proprietario
    /// e le condizioni accese valgono tutte insieme.
    /// </summary>
    internal sealed class AccessRules
    {
        public bool Steam, Discord, List;
        /// <summary>Entra solo chi gioca sul computer che ospita il server: per provarlo senza aprirlo a nessuno.</summary>
        public bool Local;
        public string Guild = "", Help = "";
        public readonly List<string> Roles = new List<string>();
        /// <summary>Voci scritte male in sicurezza.cfg: si mostrano in console, mai ai giocatori.</summary>
        public readonly List<string> Errors = new List<string>();

        public bool NeedsGuild => Guild.Length > 0;
        /// <summary>Il proprietario ha chiesto un controllo che cosi' non si puo' fare: meglio chiuso che aperto a tutti.</summary>
        public bool Broken => Errors.Count > 0;
        /// <summary>Basta la licenza Rockstar.</summary>
        public bool Free => !Steam && !Discord && !List && !NeedsGuild && !Local && !Broken;

        /// <summary>L'unica condizione accesa e' "solo questo computer".</summary>
        public bool OnlyLocal => Local && !Steam && !Discord && !List && !NeedsGuild && !Broken;

        public static AccessRules Read(Func<string, string> get)
        {
            var r = new AccessRules();
            r.Steam = r.Switch(get, "ench_access_steam");
            r.Discord = r.Switch(get, "ench_access_discord");
            r.List = r.Switch(get, "ench_access_list");
            r.Local = r.Switch(get, "ench_local_only");
            if (ModerationRules.CleanText(get("ench_access_help"), 200, out string clean)) r.Help = clean;
            string guild = (get("ench_access_guild") ?? "").Trim();
            if (guild.Length == 0 || Snowflake(guild)) r.Guild = guild;
            else r.Errors.Add(L.T("ench_access_guild deve essere l'ID del server Discord (solo cifre)"));
            foreach (string raw in (get("ench_access_roles") ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!Snowflake(raw)) r.Errors.Add(L.T("ench_access_roles: \"{0}\" non e' l'ID di un ruolo (solo cifre)", raw));
                else if (!r.Roles.Contains(raw)) r.Roles.Add(raw);
            }
            if (r.Roles.Count > 0 && guild.Length == 0) r.Errors.Add(L.T("ench_access_roles richiede anche ench_access_guild"));
            return r;
        }

        /// <summary>Indirizzo del computer stesso, con o senza porta.</summary>
        public static bool ThisComputer(string address)
        {
            string s = (address ?? "").Trim().TrimStart('[').ToLowerInvariant();
            if (s.StartsWith("::ffff:", StringComparison.Ordinal)) s = s.Substring(7);
            if (s == "::1" || s.StartsWith("::1]", StringComparison.Ordinal)) return true;
            var p = s.Split(':', ']')[0].Split('.');
            return p.Length == 4 && p[0] == "127" && p.All(x => byte.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out _));
        }

        private bool Switch(Func<string, string> get, string key)
        {
            string v = (get(key) ?? "").Trim().ToLowerInvariant();
            if (Yes(v)) return true;
            if (v != "" && v != "0" && v != "no" && v != "false") Errors.Add(L.T("{0}: scrivi 1 (acceso) o 0 (spento), non \"{1}\"", key, v));
            return false;
        }

        public static bool Yes(string v)
        {
            v = (v ?? "").Trim().ToLowerInvariant();
            return v == "1" || v == "si" || v == "sì" || v == "true";
        }

        /// <summary>Gli ID di Discord sono numeri di 17-20 cifre.</summary>
        public static bool Snowflake(string s) => s != null && s.Length >= 17 && s.Length <= 20 && s.All(c => c >= '0' && c <= '9');

        /// <summary>Solo caratteri ammessi in un token: cosi' una riga storta non puo' alterare la richiesta.</summary>
        public static bool ValidToken(string s) => s != null && s.Length >= 20 && s.Length <= 200 && s.All(c => AsciiWord(c) || c == '.' || c == '_' || c == '-');

        private static bool AsciiWord(char c) => c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9';

        /// <summary>Cosa manca tra le condizioni che si controllano senza chiedere a Discord; null = niente.</summary>
        /// <param name="note">la stessa cosa in breve, per lo storico accessi</param>
        public string Missing(ICollection<string> ids, bool approved, out string note)
        {
            if (Broken) { note = L.T("sicurezza.cfg da correggere"); return Message(L.T("Il controllo degli accessi di questo server non è configurato bene. Avvisa lo staff.")); }
            if (Steam && !Has(ids, "steam")) { note = L.T("Steam mancante"); return Message(L.T("Per entrare serve un account Steam collegato al tuo account Cfx.re. Collegalo e riprova.")); }
            if ((Discord || NeedsGuild) && !Has(ids, "discord"))
            {
                note = L.T("Discord mancante");
                return Message(L.T("Per entrare serve Discord collegato: apri l'app di Discord sul PC, riavvia FiveM, autorizzalo se lo chiede e riprova."));
            }
            if (List && !approved)
            {
                note = L.T("non approvato");
                return Message(L.T("Questo server fa entrare solo chi è stato approvato. Chiedi allo staff e comunica questo codice: {0}.", ShortCode(ids)));
            }
            note = "";
            return null;
        }

        /// <summary>Controlla appartenenza al server Discord e ruolo (ne basta uno); null = a posto.</summary>
        public string MissingRole(DiscordMember m, out string note)
        {
            if (!m.Member) { note = L.T("non è nel Discord"); return Message(L.T("Per entrare devi far parte del Discord di questo server.")); }
            if (Roles.Count > 0 && !m.Roles.Any(Roles.Contains)) { note = L.T("ruolo Discord mancante"); return Message(L.T("Sei nel Discord del server, ma non hai ancora il ruolo che serve per entrare.")); }
            note = "";
            return null;
        }

        public string Message(string text) => Help.Length > 0 ? text + " " + Help : text;

        public string Describe()
        {
            var on = new List<string> { L.T("licenza Rockstar") };
            if (Steam) on.Add("Steam");
            if (NeedsGuild) on.Add(Roles.Count > 0 ? L.T("ruolo Discord") : L.T("membro del Discord"));
            else if (Discord) on.Add(L.T("Discord collegato"));
            if (List) on.Add(L.T("lista approvati"));
            if (Local) on.Add(L.T("solo questo computer"));
            return string.Join(" + ", on);
        }

        public static bool Has(ICollection<string> ids, string type) => Find(ids, type).Length > 0;

        /// <summary>Identificativo completo di un tipo ("discord:123"), "" se manca.</summary>
        public static string Find(ICollection<string> ids, string type) => ids.FirstOrDefault(i => i.StartsWith(type + ":", StringComparison.Ordinal)) ?? "";

        /// <summary>Prime 8 lettere della licenza: bastano per ritrovare la riga nel pannello.</summary>
        public static string ShortCode(ICollection<string> ids)
        {
            string lic = Find(ids, "license");
            if (lic.Length <= 8) return L.T("sconosciuto");
            return lic.Substring(8, Math.Min(8, lic.Length - 8));
        }

        /// <summary>
        /// Da cio' che scrive un admin a un identificativo completo: "license:...", "steam:...", "discord:...", "fivem:...",
        /// oppure la sola licenza (40 caratteri) o il solo ID Discord. null = non valido.
        /// </summary>
        public static string NormalId(string raw)
        {
            string s = (raw ?? "").Trim();
            int colon = s.IndexOf(':');
            if (colon < 0)
            {
                if (Snowflake(s)) return "discord:" + s;
                return s.Length == 40 && s.All(Uri.IsHexDigit) ? "license:" + s.ToLowerInvariant() : null;
            }
            string type = s.Substring(0, colon).ToLowerInvariant(), value = s.Substring(colon + 1);
            if (type != "license" && type != "license2" && type != "steam" && type != "discord" && type != "fivem") return null;
            return value.Length >= 1 && value.Length <= 80 && value.All(AsciiWord) ? type + ":" + value : null;
        }
    }

    /// <summary>Risposta di Discord su un membro: ci servono solo appartenenza e ruoli.</summary>
    internal sealed class DiscordMember
    {
        public bool Member;
        public readonly List<string> Roles = new List<string>();

        /// <summary>
        /// Legge "roles":["1","2"]. Un soprannome non puo' fingere un ruolo: dentro un testo JSON le virgolette sono sempre \".
        /// null = risposta che non descrive un membro.
        /// </summary>
        public static DiscordMember Parse(string json)
        {
            string list = After(json, "\"roles\"");
            if (list == null || list.Length == 0 || list[0] != '[') return null;
            int end = list.IndexOf(']');
            if (end < 0) return null;
            var m = new DiscordMember { Member = true };
            foreach (string part in list.Substring(1, end - 1).Split(','))
            {
                string id = part.Trim().Trim('"');
                if (AccessRules.Snowflake(id)) m.Roles.Add(id);
            }
            return m;
        }

        /// <summary>Attesa dopo un 429 ("retry_after": secondi con decimali), tra 1 e 10 secondi.</summary>
        public static int RetryMs(string json)
        {
            string num = new string((After(json, "\"retry_after\"") ?? "").TakeWhile(c => c >= '0' && c <= '9' || c == '.').ToArray());
            if (!double.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out double s)) return 2000;
            return (int)Math.Max(1000, Math.Min(10000, s * 1000 + 250));
        }

        private static string After(string json, string key)
        {
            int at = (json ?? "").IndexOf(key, StringComparison.Ordinal);
            return at < 0 ? null : json.Substring(at + key.Length).TrimStart(' ', ':', '\r', '\n', '\t');
        }
    }

    /// <summary>Persona approvata a entrare. Formato KVP allow:&lt;id&gt;: 1|id|nome|creato|da.</summary>
    internal sealed class AllowEntry
    {
        public string Id = "", Name = "", By = "";
        public long Created;

        public string Pack() => string.Format(CultureInfo.InvariantCulture, "1|{0}|{1}|{2}|{3}", Items.Esc(Id), Items.Esc(Name), Created, Items.Esc(By));

        public static AllowEntry Parse(string text)
        {
            var p = (text ?? "").Split('|');
            if (p.Length != 5 || p[0] != "1") return null;
            var e = new AllowEntry { Id = Items.Unesc(p[1]), Name = Items.Unesc(p[2]), By = Items.Unesc(p[4]) };
            if (AccessRules.NormalId(e.Id) != e.Id) return null;
            return long.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out e.Created) && e.Created >= 0 ? e : null;
        }
    }
}
