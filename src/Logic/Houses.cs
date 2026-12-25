using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Una casa del catalogo (data/case.txt): porta in città, interno, prezzi e giorni di affitto.</summary>
    internal sealed class HouseDef
    {
        public string Id, Label;
        public Place Door, Inside;
        public int Rent, Buy, Days, Index;
    }

    /// <summary>
    /// Catalogo delle case: id|nome|ingresso x,y,z,dir|interno x,y,z,dir|affitto|acquisto|giorni
    /// (giorni facoltativo: 0 = predefinito da convar; affitto o acquisto a 0 = non disponibile).
    /// </summary>
    internal sealed class HouseBook
    {
        public readonly List<HouseDef> Houses = new List<HouseDef>();
        public readonly List<string> Errors = new List<string>();

        public HouseDef Get(string id) => id != null ? Houses.FirstOrDefault(h => h.Id == id) : null;

        public static bool ValidId(string id)
            => !string.IsNullOrEmpty(id) && id.Length <= 24 && id.All(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_');

        public static HouseBook Parse(string text)
        {
            var book = new HouseBook();
            var ids = new HashSet<string>();
            int lineNo = 0;
            foreach (string raw in (text ?? "").Split('\n'))
            {
                lineNo++;
                string line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                var p = line.Split('|').Select(x => x.Trim()).ToArray();
                if (p.Length < 6) { book.Errors.Add(L.T("riga {0}: servono id|nome|ingresso|interno|affitto|acquisto", lineNo)); continue; }
                string id = p[0];
                if (!ValidId(id)) { book.Errors.Add(L.T("riga {0}: id non valido: {1}", lineNo, id)); continue; }
                if (!ids.Add(id)) { book.Errors.Add(L.T("riga {0}: id scritto due volte: {1}", lineNo, id)); continue; }
                string label = p[1].Replace("|", " ").Replace(";", " ");
                if (label.Length < 1 || label.Length > 40) { book.Errors.Add(L.T("riga {0}: nome non valido", lineNo)); continue; }
                if (!Place.TryParse(p[2], out var door)) { book.Errors.Add(L.T("riga {0}: ingresso non valido: {1}", lineNo, p[2])); continue; }
                if (!Place.TryParse(p[3], out var inside)) { book.Errors.Add(L.T("riga {0}: interno non valido: {1}", lineNo, p[3])); continue; }
                if (!int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int rent) || rent < 0 || rent > 1000000000) { book.Errors.Add(L.T("riga {0}: affitto non valido: {1}", lineNo, p[4])); continue; }
                if (!int.TryParse(p[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int buy) || buy < 0 || buy > 1000000000) { book.Errors.Add(L.T("riga {0}: acquisto non valido: {1}", lineNo, p[5])); continue; }
                if (rent <= 0 && buy <= 0) { book.Errors.Add(L.T("riga {0}: la casa non si può né affittare né comprare", lineNo)); continue; }
                int days = 0;
                if (p.Length > 6 && p[6].Length > 0 && (!int.TryParse(p[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out days) || days < 1 || days > HouseRules.MaxRentDays))
                { book.Errors.Add(L.T("riga {0}: giorni tra 1 e {1}", lineNo, HouseRules.MaxRentDays)); continue; }
                book.Houses.Add(new HouseDef { Id = id, Label = L.T(label), Door = door, Inside = inside, Rent = rent, Buy = buy, Days = days, Index = book.Houses.Count });
            }
            return book;
        }

        /// <summary>Giorni di un periodo di affitto: quelli della casa, altrimenti il predefinito (convar).</summary>
        public int DaysOf(HouseDef house, int fallback) => HouseRules.ClampDays(house != null && house.Days > 0 ? house.Days : fallback);
    }

    /// <summary>Contratto di una casa per un personaggio. Formato KVP house:&lt;cid&gt;: 1|codice|idCasa|stato|dal|fino.</summary>
    internal sealed class HouseContract
    {
        public const string Rented = "rented", Owned = "owned";
        public string Cid = "", HouseId = "", State = Rented;
        public long Since, Until;

        public bool IsOwned => State == Owned;

        public string Pack() => string.Format(CultureInfo.InvariantCulture, "1|{0}|{1}|{2}|{3}|{4}", Cid, HouseId, State, Since, Until);

        public static HouseContract Parse(string text)
        {
            var p = (text ?? "").Split('|');
            if (p.Length != 6 || p[0] != "1") return null;
            if (!ValidCid(p[1]) || !HouseBook.ValidId(p[2]) || (p[3] != Rented && p[3] != Owned)) return null;
            if (!long.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out long since) || since < 0) return null;
            if (!long.TryParse(p[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out long until) || until < 0) return null;
            if (p[3] == Rented && until <= since) return null;
            if (p[3] == Owned && until != 0) return null;
            return new HouseContract { Cid = p[1], HouseId = p[2], State = p[3], Since = since, Until = until };
        }

        public static bool ValidCid(string cid)
            => !string.IsNullOrEmpty(cid) && cid.Length <= 16 && cid.All(c => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'));
    }

    /// <summary>Regole pure delle case: scadenza dell'affitto, rinnovo, giorni, accesso.</summary>
    internal static class HouseRules
    {
        public const int DefaultRentDays = 7, MaxRentDays = 365;
        public const long Day = 86400;

        public static int ClampDays(int days) => Math.Max(1, Math.Min(MaxRentDays, days));

        /// <summary>Nuova scadenza dell'affitto: se lo stesso affitto è ancora attivo si aggiunge in coda, altrimenti parte da adesso.</summary>
        public static long RentUntil(bool renewingActive, long currentUntil, long now, int days)
        {
            long from = renewingActive && currentUntil > now ? currentUntil : now;
            return from + (long)ClampDays(days) * Day;
        }

        public static bool Expired(HouseContract c, long now) => c != null && c.State == HouseContract.Rented && now >= c.Until;

        public static bool Active(HouseContract c, long now) => c != null && !Expired(c, now);

        public static bool CanEnter(HouseContract c, string houseId, long now) => Active(c, now) && c.HouseId == houseId;

        /// <summary>Secondi che mancano alla scadenza dell'affitto (0 se di proprietà o senza contratto).</summary>
        public static long Left(HouseContract c, long now) => c == null || c.IsOwned ? 0 : Math.Max(0, c.Until - now);

        /// <summary>Durata leggibile: "3 g 4 h", "5 h 10 min", "9 min".</summary>
        public static string Remaining(long seconds)
        {
            if (seconds <= 0) return L.T("scaduto");
            long d = seconds / Day, h = seconds % Day / 3600, m = seconds % 3600 / 60;
            if (d > 0) return d.ToString(CultureInfo.InvariantCulture) + " g " + h.ToString(CultureInfo.InvariantCulture) + " h";
            if (h > 0) return L.T("{0} h {1} min", h.ToString(CultureInfo.InvariantCulture), m.ToString(CultureInfo.InvariantCulture));
            return L.T("{0} min", Math.Max(1, m).ToString(CultureInfo.InvariantCulture));
        }
    }
}
