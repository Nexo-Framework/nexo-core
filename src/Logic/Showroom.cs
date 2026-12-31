using System.Collections.Generic;
using System.Linq;

namespace Nexo
{
    /// <summary>Auto esposte e punto di consegna dei concessionari (data/concessionario.txt).</summary>
    internal sealed class Showroom
    {
        public sealed class Stand { public string Dealer, Model; public Place At; }

        public readonly List<Stand> Stands = new List<Stand>();
        /// <summary>Id del concessionario -> dove compare l'auto comprata sul posto.</summary>
        public readonly Dictionary<string, Place> Delivery = new Dictionary<string, Place>();
        public readonly List<string> Errors = new List<string>();

        public static Showroom Parse(string text, GarageBook book, VehicleCatalog catalog)
        {
            var room = new Showroom();
            int lineNo = 0;
            foreach (string raw in (text ?? "").Split('\n'))
            {
                lineNo++;
                string line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                var p = line.Split('|').Select(x => x.Trim()).ToArray();
                string kind = p[0].ToLowerInvariant();
                bool stand = kind == "posto" || kind == "stand";
                if (!stand && kind != "consegna" && kind != "delivery") { room.Errors.Add(L.T("riga {0}: tipo sconosciuto: {1}", lineNo, p[0])); continue; }
                if (p.Length < 2 || book.Dealer(p[1]) == null) { room.Errors.Add(L.T("riga {0}: concessionario che non c'è in garage.txt", lineNo)); continue; }
                string where = p[p.Length - 1];
                if (p.Length != (stand ? 4 : 3) || !Place.TryParse(where, out var at)) { room.Errors.Add(L.T("riga {0}: posizione non valida: {1}", lineNo, where)); continue; }
                if (!stand) { room.Delivery[p[1]] = at; continue; }
                var def = catalog.Get(p[2].ToLowerInvariant());
                if (def == null || def.Price <= 0) { room.Errors.Add(L.T("riga {0}: modello che non è in vendita: {1}", lineNo, p[2])); continue; }
                room.Stands.Add(new Stand { Dealer = p[1], Model = def.Model, At = at });
            }
            return room;
        }
    }

    /// <summary>Pezzi di mappa e arredi da caricare all'ingresso (data/interni.txt).</summary>
    internal sealed class InteriorList
    {
        public sealed class Props { public Place At; public string[] On, Off; }

        public readonly List<string> Ipls = new List<string>();
        public readonly List<Props> Rooms = new List<Props>();

        public static InteriorList Parse(string text)
        {
            var list = new InteriorList();
            foreach (string raw in (text ?? "").Split('\n'))
            {
                string line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                var p = line.Split('|').Select(x => x.Trim()).ToArray();
                string kind = p[0].ToLowerInvariant();
                if (kind == "ipl" && p.Length == 2 && p[1].Length > 0) list.Ipls.Add(p[1]);
                else if ((kind == "arredo" || kind == "props") && p.Length == 3 && Place.TryParse(p[1], out var at))
                {
                    var names = p[2].Split(',').Select(n => n.Trim()).Where(n => n.Length > 0).ToArray();
                    list.Rooms.Add(new Props { At = at, On = names.Where(n => n[0] != '-').ToArray(), Off = names.Where(n => n[0] == '-').Select(n => n.Substring(1)).ToArray() });
                }
            }
            return list;
        }
    }
}
