using System;
using System.Collections.Generic;
using System.Text;

namespace Nexo
{
    /// <summary>
    /// Regole della chat per modalità, dai profili di ENCH 2: quanto lontano si sente, ogni quanto si scrive,
    /// comandi di ruolo e parole nascoste. L'aspetto sta in web/src/modules/chat/looks.ts.
    /// </summary>
    internal static class ChatRules
    {
        /// <summary>Metri entro cui si legge un messaggio "vicino". 0 = nella modalità non si parla da vicino.</summary>
        public static float Range(string mode, string kind)
        {
            switch (mode)
            {
                case Ev.RpFull: return kind == "me" || kind == "try" || kind == "dice" ? 18 : kind == "do" ? 20 : 24;
                case Ev.RpSemi: return 25;
                case "extraction": return kind == "do" ? 16 : kind == "near" || kind == "ooc" ? 18 : 15;
                case "rush": return kind == "do" ? 15 : kind == "near" || kind == "ooc" ? 16 : 14;
                default: return 0;
            }
        }

        /// <summary>Millisecondi da aspettare fra un messaggio e l'altro.</summary>
        public static int SlowMs(string mode)
        {
            switch (mode)
            {
                case Ev.RpFull: return 1000;
                case "gangwar": return 2500;
                case "arena": case "gungame": case "duello": return 1500;
                default: return 0;
            }
        }

        /// <summary>Divide "/do testo" in tipo e testo. null = non è un comando di ruolo.</summary>
        public static string Command(ref string text)
        {
            int cut = text.IndexOf(' ');
            string first = (cut < 0 ? text : text.Substring(0, cut)).ToLowerInvariant(), kind;
            switch (first)
            {
                case "/me": kind = "me"; break;
                case "/do": kind = "do"; break;
                case "/try": case "/prova": kind = "try"; break;
                case "/dices": case "/dadi": kind = "dice"; break;
                case "/ooc": kind = "ooc"; break;
                case "/v": case "/vicino": kind = "near"; break;
                default: return null;
            }
            text = cut < 0 ? "" : text.Substring(cut + 1).Trim();
            return kind;
        }

        /// <summary>Le parole dell'elenco diventano asterischi. Solo parole intere: "classe" non diventa "cl****".</summary>
        public static string Clean(string text, HashSet<string> words)
        {
            if (words == null || words.Count == 0) return text;
            var o = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length;)
            {
                int end = i;
                while (end < text.Length && char.IsLetter(text[end])) end++;
                if (end == i) { o.Append(text[i++]); continue; }
                string word = text.Substring(i, end - i);
                o.Append(words.Contains(word) ? new string('*', word.Length) : word);
                i = end;
            }
            return o.ToString();
        }

        /// <summary>Una parola per riga, # = commento.</summary>
        public static HashSet<string> ReadWords(string file)
        {
            var words = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in (file ?? "").TrimStart('\uFEFF').Split('\n'))
            {
                string word = raw.Trim();
                if (word.Length > 0 && word[0] != '#') words.Add(word);
            }
            return words;
        }
    }
}
