using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Un modello in vendita dal concessionario (data/veicoli.txt).</summary>
    internal sealed class VehicleModel
    {
        public string Model, Name, Brand, Category, Type;
        public int Price, Color1, Color2;
    }

    /// <summary>Catalogo del concessionario: modello|nome|marca|prezzo|categoria|tipo|colore1|colore2 (tipo e colori facoltativi).</summary>
    internal sealed class VehicleCatalog
    {
        public readonly Dictionary<string, VehicleModel> Models = new Dictionary<string, VehicleModel>();
        public readonly List<string> Errors = new List<string>();

        public VehicleModel Get(string model) => model != null && Models.TryGetValue(model, out var m) ? m : null;

        public static bool ValidModel(string model)
            => !string.IsNullOrEmpty(model) && model.Length <= 32 && model.All(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_');

        public static VehicleCatalog Parse(string text)
        {
            var catalog = new VehicleCatalog();
            var types = new HashSet<string> { "automobile", "bike", "boat", "heli", "plane", "trailer", "submarine", "train" };
            int lineNo = 0;
            foreach (string raw in (text ?? "").Split('\n'))
            {
                lineNo++;
                string line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                var p = line.Split('|').Select(x => x.Trim()).ToArray();
                if (p.Length < 5) { catalog.Errors.Add(L.T("riga {0}: servono modello|nome|marca|prezzo|categoria", lineNo)); continue; }
                if (!ValidModel(p[0])) { catalog.Errors.Add(L.T("riga {0}: modello non valido: {1}", lineNo, p[0])); continue; }
                if (catalog.Models.ContainsKey(p[0])) { catalog.Errors.Add(L.T("riga {0}: modello scritto due volte: {1}", lineNo, p[0])); continue; }
                if (p[1].Length < 1 || p[1].Length > 32) { catalog.Errors.Add(L.T("riga {0}: nome non valido", lineNo)); continue; }
                if (!int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int price) || price < 0 || price > 1000000000) { catalog.Errors.Add(L.T("riga {0}: prezzo non valido: {1}", lineNo, p[3])); continue; }
                string category = p[4].Length == 0 ? "altro" : new string(p[4].ToLowerInvariant().Where(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_').ToArray());
                if (category.Length == 0 || category.Length > 16) category = "altro";
                string type = p.Length > 5 && p[5].Length > 0 ? p[5].ToLowerInvariant() : "automobile";
                if (!types.Contains(type)) { catalog.Errors.Add(L.T("riga {0}: tipo sconosciuto: {1}", lineNo, p[5])); continue; }
                int c1 = 0, c2 = 0;
                if (p.Length > 6 && p[6].Length > 0 && (!int.TryParse(p[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out c1) || c1 < 0 || c1 > 159)) { catalog.Errors.Add(L.T("riga {0}: colore non valido: {1}", lineNo, p[6])); continue; }
                if (p.Length > 7 && p[7].Length > 0 && (!int.TryParse(p[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out c2) || c2 < 0 || c2 > 159)) { catalog.Errors.Add(L.T("riga {0}: colore non valido: {1}", lineNo, p[7])); continue; }
                catalog.Models[p[0]] = new VehicleModel
                {
                    Model = p[0], Name = p[1], Brand = p[2].Length == 0 ? p[1] : p[2], Category = category, Type = type, Price = price, Color1 = c1, Color2 = c2,
                };
            }
            return catalog;
        }
    }

    /// <summary>Un punto in mappa: garage (posti), sequestro (costo di uscita) o concessionario (solo punto).</summary>
    internal sealed class GarageSpot
    {
        public string Id, Label, Kind;
        public Place At;
        public int Slots, Fee;
    }

    /// <summary>Punti di garage, sequestro e concessionari (data/garage.txt): tipo|id|nome|x,y,z,dir|valore.</summary>
    internal sealed class GarageBook
    {
        public readonly List<GarageSpot> Garages = new List<GarageSpot>();
        public readonly List<GarageSpot> Impounds = new List<GarageSpot>();
        public readonly List<GarageSpot> Dealers = new List<GarageSpot>();
        public readonly List<string> Errors = new List<string>();

        public GarageSpot Garage(string id) => Garages.FirstOrDefault(g => g.Id == id);
        public GarageSpot Impound(string id) => Impounds.FirstOrDefault(g => g.Id == id);
        public GarageSpot Dealer(string id) => Dealers.FirstOrDefault(g => g.Id == id);

        public static bool ValidId(string id)
            => !string.IsNullOrEmpty(id) && id.Length <= 24 && id.All(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_');

        public static GarageBook Parse(string text)
        {
            var book = new GarageBook();
            var ids = new HashSet<string>();
            int lineNo = 0;
            foreach (string raw in (text ?? "").Split('\n'))
            {
                lineNo++;
                string line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                var p = line.Split('|').Select(x => x.Trim()).ToArray();
                if (p.Length < 5) { book.Errors.Add(L.T("riga {0}: servono tipo|id|nome|posizione|valore", lineNo)); continue; }
                string kind = L.Word(p[0].ToLowerInvariant()), id = p[1];
                if (kind != "garage" && kind != "sequestro" && kind != "concessionario") { book.Errors.Add(L.T("riga {0}: tipo sconosciuto: {1}", lineNo, p[0])); continue; }
                if (!ValidId(id)) { book.Errors.Add(L.T("riga {0}: id non valido: {1}", lineNo, id)); continue; }
                if (!ids.Add(id)) { book.Errors.Add(L.T("riga {0}: id scritto due volte: {1}", lineNo, id)); continue; }
                if (p[2].Length < 1 || p[2].Length > 40) { book.Errors.Add(L.T("riga {0}: nome non valido", lineNo)); continue; }
                if (!Place.TryParse(p[3], out var at)) { book.Errors.Add(L.T("riga {0}: posizione non valida: {1}", lineNo, p[3])); continue; }
                int value = 0;
                if (p[4].Length > 0 && !int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) { book.Errors.Add(L.T("riga {0}: valore non valido: {1}", lineNo, p[4])); continue; }
                var spot = new GarageSpot { Id = id, Label = L.T(p[2].Replace("|", " ").Replace(";", " ")), Kind = kind, At = at, Slots = value, Fee = value };
                if (kind == "garage")
                {
                    if (value < 1 || value > 50) { book.Errors.Add(L.T("riga {0}: posti del garage tra 1 e 50", lineNo)); continue; }
                    book.Garages.Add(spot);
                }
                else if (kind == "sequestro")
                {
                    if (value < 0 || value > 1000000) { book.Errors.Add(L.T("riga {0}: costo del sequestro tra 0 e 1.000.000", lineNo)); continue; }
                    book.Impounds.Add(spot);
                }
                else
                {
                    spot.Fee = 0;
                    book.Dealers.Add(spot);
                }
            }
            return book;
        }
    }

    /// <summary>Un veicolo di proprietà. Formato KVP: 1|targa|modello|proprietario|stato|garage|colore1|colore2|acquisto|motivo|prezzo|tariffa.</summary>
    internal sealed class OwnedVehicle
    {
        public const string Parked = "parked", Out = "out", Impounded = "impounded";
        public string Plate, Model, Owner, State = Parked, Garage = "", Reason = "";
        public int Color1, Color2, Price, Fee;
        public long Bought;

        public bool IsParked => State == Parked;
        public bool IsOut => State == Out;
        public bool IsImpounded => State == Impounded;

        public static bool ValidState(string s) => s == Parked || s == Out || s == Impounded;

        public string Pack() => string.Format(CultureInfo.InvariantCulture, "1|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}|{9}|{10}",
            Plate, Model, Owner, State, Garage, Color1, Color2, Bought, Reason, Price, Fee);

        public static OwnedVehicle Parse(string text)
        {
            var p = (text ?? "").Split('|');
            if (p.Length != 12 || p[0] != "1") return null;
            if (!VehicleRules.ValidPlate(p[1]) || !VehicleCatalog.ValidModel(p[2]) || !ValidOwner(p[3]) || !ValidState(p[4])) return null;
            if (p[5].Length > 0 && !GarageBook.ValidId(p[5])) return null;
            if (!int.TryParse(p[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int c1) || c1 < 0 || c1 > 159) return null;
            if (!int.TryParse(p[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out int c2) || c2 < 0 || c2 > 159) return null;
            if (!long.TryParse(p[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out long bought) || bought < 0) return null;
            if (!ValidReason(p[9])) return null;
            if (!int.TryParse(p[10], NumberStyles.Integer, CultureInfo.InvariantCulture, out int price) || price < 0) return null;
            if (!int.TryParse(p[11], NumberStyles.Integer, CultureInfo.InvariantCulture, out int fee) || fee < 0) return null;
            return new OwnedVehicle
            {
                Plate = p[1], Model = p[2], Owner = p[3], State = p[4], Garage = p[5], Color1 = c1, Color2 = c2, Bought = bought, Reason = p[9], Price = price, Fee = fee,
            };
        }

        private static bool ValidOwner(string s)
            => !string.IsNullOrEmpty(s) && s.Length <= 16 && s.All(c => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'));

        private static bool ValidReason(string s)
            => string.IsNullOrEmpty(s) || (s.Length <= 20 && s.All(c => c >= 'a' && c <= 'z'));
    }

    /// <summary>Regole pure dei veicoli: targhe, rivendita, indice per personaggio.</summary>
    internal static class VehicleRules
    {
        private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ0123456789";

        public static bool ValidPlate(string plate)
            => !string.IsNullOrEmpty(plate) && plate.Length >= 4 && plate.Length <= 8 && plate.All(c => (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'));

        /// <summary>Targa unica nel formato NX + 6 caratteri (8 in tutto, il massimo delle targhe GTA).</summary>
        public static string NewPlate(Func<string, bool> taken, Random rng)
        {
            for (int tryNo = 0; tryNo < 200; tryNo++)
            {
                var chars = new char[8];
                chars[0] = 'N'; chars[1] = 'X';
                for (int i = 2; i < chars.Length; i++) chars[i] = Alphabet[rng.Next(Alphabet.Length)];
                string plate = new string(chars);
                if (taken == null || !taken(plate)) return plate;
            }
            // Praticamente irraggiungibile: ripiego deterministico cercando un buco.
            for (int i = 0; i < 1000000; i++)
            {
                string plate = "NX" + i.ToString("000000", CultureInfo.InvariantCulture);
                if (taken == null || !taken(plate)) return plate;
            }
            return "NXNX0000";
        }

        /// <summary>Quanto si incassa rivendendo un veicolo: percentuale del prezzo d'acquisto, arrotondata per difetto.</summary>
        public static long ResalePrice(int paid, int percent)
        {
            if (paid <= 0) return 0;
            int p = Math.Max(0, Math.Min(100, percent));
            return (long)paid * p / 100;
        }

        public static int ClampFee(int fee) => Math.Max(0, Math.Min(1000000, fee));

        public static string IndexPack(IEnumerable<string> plates)
        {
            var list = (plates ?? Enumerable.Empty<string>()).Distinct().OrderBy(p => p, StringComparer.Ordinal).ToArray();
            return "1|" + string.Join(";", list);
        }

        public static List<string> IndexParse(string text)
        {
            var list = new List<string>();
            var p = (text ?? "").Split('|');
            if (p.Length < 2 || p[0] != "1") return list;
            foreach (string t in p[1].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                if (ValidPlate(t) && !list.Contains(t)) list.Add(t);
            return list;
        }
    }
}
