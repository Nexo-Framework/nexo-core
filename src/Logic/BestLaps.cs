using System.Collections.Generic;
using System.Linq;

namespace Nexo
{
    /// <summary>Giri migliori di una pista: un tempo solo per pilota, dal piu' veloce. Righe salvate "millisecondi|pilota|nome".</summary>
    internal sealed class BestLaps
    {
        public const int Max = 10;
        private sealed class Row { public long Ms; public string Who, Name; }
        private readonly List<Row> _rows = new List<Row>();

        public BestLaps(string saved)
        {
            foreach (string line in (saved ?? "").Split('\n'))
            {
                var p = line.Split(new[] { '|' }, 3);
                if (p.Length == 3 && long.TryParse(p[0], out long ms)) Add(p[1], p[2], ms);
            }
        }

        public int Count => _rows.Count;

        /// <summary>Vero se la classifica e' cambiata. Who vuoto = tempo salvato prima della classifica: passa a chi ha lo stesso nome.</summary>
        public bool Add(string who, string name, long ms)
        {
            if (ms <= 0) return false;
            who = Clean(who);
            name = Clean(name);
            var old = _rows.FirstOrDefault(r => who.Length > 0 && r.Who == who) ?? _rows.FirstOrDefault(r => r.Who.Length == 0 && r.Name == name);
            if (old != null)
            {
                bool same = old.Who == who && old.Name == name;
                if (who.Length > 0) { old.Who = who; old.Name = name; }
                if (ms >= old.Ms) return !same;
                _rows.Remove(old);
            }
            int at = _rows.FindIndex(r => ms < r.Ms);
            _rows.Insert(at < 0 ? _rows.Count : at, new Row { Ms = ms, Who = who, Name = name });
            if (_rows.Count > Max) _rows.RemoveAt(Max);
            return true;
        }

        public string Save() => string.Join("\n", _rows.Select(r => r.Ms + "|" + r.Who + "|" + r.Name));

        /// <summary>Per i giocatori: solo nome e tempo, mai chi e'.</summary>
        public string Public(int top) => "[" + string.Join(",", _rows.Take(top).Select(r => Json.Obj("nome", r.Name, "ms", r.Ms))) + "]";

        private static string Clean(string s) => (s ?? "").Replace("|", " ").Replace("\n", " ").Replace("\r", " ").Trim();
    }
}
