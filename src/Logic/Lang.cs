using System.Collections.Generic;
using System.Globalization;

namespace Nexo
{
    /// <summary>
    /// Lingua dei testi. Nel codice si scrive in italiano: L.T("Ti serve {0}", nome). Con "setr ench_lang en" si usa
    /// la traduzione di Lang.En.cs; un testo senza traduzione resta in italiano, non sparisce mai.
    /// </summary>
    internal static partial class L
    {
        private static string _lang;
        private static CultureInfo _culture;

        /// <summary>Legge la lingua dal server (Shared/LangConvar.cs). Nelle prove della logica non c'e' e resta l'italiano.</summary>
        static partial void Detect(ref string lang);

        /// <summary>"it" oppure "en".</summary>
        public static string Lang
        {
            get
            {
                if (_lang == null) { string found = null; Detect(ref found); Use(found); }
                return _lang;
            }
        }

        /// <summary>Per le prove: tutte le coppie italiano/inglese.</summary>
        public static IEnumerable<KeyValuePair<string, string>> Catalogue => En;

        public static bool English => Lang == "en";

        /// <summary>Per scrivere numeri e date: 1.250 in italiano, 1,250 in inglese.</summary>
        public static CultureInfo Culture => _culture ?? (_culture = CultureInfo.GetCultureInfo(English ? "en-US" : "it-IT"));

        /// <summary>Tutto cio' che comincia per "en" (en, en-US, english) e' inglese, il resto italiano.</summary>
        public static void Use(string lang)
        {
            _lang = (lang ?? "").Trim().ToLowerInvariant().StartsWith("en", System.StringComparison.Ordinal) ? "en" : "it";
            _culture = null;
        }

        public static string T(string italian, params object[] args)
        {
            string text = italian;
            if (text != null && English && En.TryGetValue(text, out var english)) text = english;
            return args == null || args.Length == 0 || text == null ? text : string.Format(CultureInfo.CurrentCulture, text, args);
        }

        /// <summary>
        /// Parole inglesi ammesse nei file di configurazione, qualunque sia la lingua scelta: "station|..." vale "stazione|...".
        /// Il resto del codice conosce solo la parola italiana.
        /// </summary>
        public static string Word(string word) => word != null && Words.TryGetValue(word.Trim().ToLowerInvariant(), out var italian) ? italian : word;

        private static readonly Dictionary<string, string> Words = new Dictionary<string, string>
        {
            // data/*.txt, prima colonna
            { "gather", "raccolta" }, { "station", "stazione" }, { "recipe", "ricetta" }, { "market", "mercato" }, { "price", "prezzo" },
            { "impound", "sequestro" }, { "dealer", "concessionario" }, { "field", "campo" }, { "zone", "zona" },
            { "arrival", "arrivo" }, { "hospital", "ospedale" }, { "shop", "negozio" }, { "storage", "deposito" }, { "clothing", "abbigliamento" }, { "armory", "armeria" },
            { "top", "maglia" }, { "undershirt", "sotto" }, { "arms", "braccia" }, { "pants", "pantaloni" }, { "shoes", "scarpe" }, { "neck", "collane" }, { "hat", "cappello" }, { "glasses", "occhiali" }, { "earrings", "orecchini" }, { "watch", "orologio" }, { "bracelet", "bracciale" },
            // lavori.cfg, valori
            { "deliveries", "consegne" }, { "rides", "corse" }, { "callouts", "interventi" }, { "free", "libero" }, { "open", "libera" }, { "invite", "invito" },
            { "appointment", "nomina" }, { "police", "polizia" }, { "yes", "si" }, { "none", "no" }, { "car", "auto" }, { "injured", "ferito" },
        };

        /// <summary>Nomi inglesi delle chiavi e delle sezioni di lavori.cfg.</summary>
        public static string Key(string key) => key != null && Keys.TryGetValue(key, out var italian) ? italian : key;

        private static readonly Dictionary<string, string> Keys = new Dictionary<string, string>
        {
            { "general", "generale" }, { "job_center", "centro_impiego" }, { "pay_rpfull", "paghe_rpfull" }, { "pay_rpsemi", "paghe_rpsemi" }, { "salary_every", "stipendi_ogni" },
            { "name", "nome" }, { "description", "descrizione" }, { "type", "tipo" }, { "hiring", "assunzione" }, { "grade", "grado" }, { "storage", "deposito" },
            { "funds", "cassa" }, { "funds_grade", "grado_cassa" }, { "salary", "stipendio" }, { "powers", "poteri" }, { "service_weapons", "armi_servizio" }, { "service_armor", "armatura_servizio" },
            { "points", "punti" }, { "point", "punto" }, { "base", "sede" }, { "car_spot", "posto_auto" }, { "car", "auto" }, { "icon", "icona" }, { "color", "colore" },
            { "stops", "tappe" }, { "duration", "durata" }, { "task", "compito" }, { "scenario", "gesto" }, { "scene", "scena" }, { "revives", "rianima" },
            { "task_pay", "paga_compito" }, { "round_pay", "paga_fine_giro" }, { "km_pay", "paga_km" },
        };
    }
}
