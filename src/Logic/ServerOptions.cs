using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Nexo
{
    /// <summary>Meteo del server scelto dal pannello admin (F10 > Server): solo i tipi di GTA V, con nome canonico.</summary>
    internal static class WeatherRules
    {
        public const string Default = "EXTRASUNNY";

        public static readonly string[] All =
        {
            "EXTRASUNNY", "CLEAR", "NEUTRAL", "SMOG", "FOGGY", "OVERCAST", "CLOUDS", "CLEARING",
            "RAIN", "THUNDER", "SNOW", "BLIZZARD", "SNOWLIGHT", "XMAS", "HALLOWEEN",
        };

        /// <summary>Nome canonico (maiuscolo) se valido, altrimenti null.</summary>
        public static string Normalize(string text)
        {
            string value = (text ?? "").Trim().ToUpperInvariant();
            return Array.IndexOf(All, value) >= 0 ? value : null;
        }
    }

    /// <summary>
    /// Orario del server scelto da F10 > Server. Si salva "f|secondi" (fermo) o "s|scarto" (scorre): lo scarto si somma all'ora vera,
    /// quindi l'orario va avanti anche a server spento e resta uguale per tutti. Un giorno di gioco dura 48 minuti, come in GTA.
    /// </summary>
    internal static class ClockRules
    {
        public const string Default = "f|43200"; // mezzogiorno
        public const int Day = 86400, Speed = 30; // secondi di gioco per ogni secondo vero

        /// <summary>"HH:MM|0" o "HH:MM|1" (1 = scorre) nel testo da salvare; null se non valido.</summary>
        public static string FromRequest(string text, long utcSeconds)
        {
            var p = (text ?? "").Split('|', ':');
            if (p.Length != 3 || !Int(p[0], 23, out int h) || !Int(p[1], 59, out int m) || !Int(p[2], 1, out int run)) return null;
            int at = h * 3600 + m * 60;
            return run == 1 ? "s|" + Wrap(at - utcSeconds * Speed) : "f|" + at;
        }

        /// <summary>Testo salvato, se buono; altrimenti l'orario di fabbrica.</summary>
        public static string Normalize(string saved)
        {
            var p = (saved ?? "").Split('|');
            return p.Length == 2 && (p[0] == "f" || p[0] == "s") && Int(p[1], Day - 1, out _) ? saved : Default;
        }

        public static bool Runs(string saved) => Normalize(saved)[0] == 's';

        /// <summary>Secondi di gioco dalla mezzanotte in questo momento.</summary>
        public static int Now(string saved, long utcSeconds)
        {
            string v = Normalize(saved);
            int n = int.Parse(v.Substring(2), CultureInfo.InvariantCulture);
            return v[0] == 's' ? Wrap(n + utcSeconds * Speed) : n;
        }

        public static int Wrap(long seconds) => (int)((seconds % Day + Day) % Day);
        private static bool Int(string t, int max, out int v) => int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out v) && v <= max;
    }

    /// <summary>Punto di comparsa "x,y,z,direzione" dei file data/*.txt, senza dipendenze da FiveM (per i test).</summary>
    internal sealed class SpawnPoint
    {
        public float X, Y, Z, H;

        public SpawnPoint(float x, float y, float z, float h) { X = x; Y = y; Z = z; H = h; }

        public static bool TryParse(string text, out SpawnPoint point)
        {
            point = null;
            if (string.IsNullOrEmpty(text)) return false;
            var p = text.Split(',');
            if (p.Length < 3) return false;
            var v = new float[4];
            for (int i = 0; i < p.Length && i < 4; i++)
                if (!float.TryParse(p[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v[i])) return false;
            point = new SpawnPoint(v[0], v[1], v[2], v[3]);
            return true;
        }

        public string Csv()
        {
            var c = CultureInfo.InvariantCulture;
            return X.ToString("0.0", c) + "," + Y.ToString("0.0", c) + "," + Z.ToString("0.0", c) + "," + H.ToString("0.0", c);
        }
    }

    /// <summary>
    /// Lettura e modifica dei punti di spawn nelle modalità (arene, campi, partenze, basi, città).
    /// Le righe di commento e le altre righe restano dove sono; le coordinate si aggiornano solo nelle righe toccate.
    /// Regole pure: niente FiveM, testabili in test/logic.
    /// </summary>
    internal static class SpawnFiles
    {
        internal sealed class ArenaData
        {
            public string Name;
            public SpawnPoint Center;
            public float Radius;
            public readonly List<SpawnPoint> Spawns = new List<SpawnPoint>();
        }

        internal sealed class FieldData
        {
            public string Name;
            public SpawnPoint A, B;
        }

        internal sealed class BaseData
        {
            public string Name;
            public SpawnPoint Spot;
        }

        private static List<string> Lines(string text) => (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').ToList();
        private static string Join(List<string> lines) => string.Join("\n", lines);
        private static string[] Fields(string line) => line.Trim().Split('|').Select(x => x.Trim()).ToArray();
        private static bool IsComment(string line) { string t = line.Trim(); return t.Length == 0 || t[0] == '#'; }

        /// <summary>Inserisce una riga prima dell'eventuale riga vuota finale (il file ha di solito il ritorno a capo in fondo).</summary>
        private static void InsertLine(List<string> lines, int at, string line)
        {
            if (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.Insert(Math.Max(0, Math.Min(at, lines.Count - 1)), line);
            else { if (at >= lines.Count) lines.Add(line); else lines.Insert(at, line); }
        }

        // ------------------------------------------------------------------ elenco semplice (Drift: data/partenze.txt, righe "spawn" o "checkpoint")
        public static List<SpawnPoint> ReadSpawnList(string text, string word = "spawn")
        {
            var list = new List<SpawnPoint>();
            foreach (string line in Lines(text))
            {
                if (IsComment(line)) continue;
                var p = Fields(line);
                if (p.Length >= 2 && string.Equals(p[0], word, StringComparison.OrdinalIgnoreCase) && SpawnPoint.TryParse(p[1], out var s)) list.Add(s);
            }
            return list;
        }

        public static string SetSpawnList(string text, int index, SpawnPoint point, out bool ok, string word = "spawn")
        {
            ok = false;
            if (point == null || index < 0) return null;
            var lines = Lines(text);
            int n = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                if (IsComment(lines[i])) continue;
                var p = Fields(lines[i]);
                if (p.Length < 2 || !string.Equals(p[0], word, StringComparison.OrdinalIgnoreCase) || !SpawnPoint.TryParse(p[1], out _)) continue;
                if (n++ == index) { lines[i] = p[0] + "|" + point.Csv(); ok = true; return Join(lines); }
            }
            return null;
        }

        public static string AddSpawnList(string text, SpawnPoint point, out bool ok, string word = "spawn")
        {
            ok = false;
            if (point == null) return null;
            var lines = Lines(text);
            InsertLine(lines, lines.Count, word + "|" + point.Csv());
            ok = true;
            return Join(lines);
        }

        /// <summary>Rimuove una partenza; rifiuta se ne resterebbero meno di min.</summary>
        public static string RemoveSpawnList(string text, int index, out bool ok, string word = "spawn", int min = 1)
        {
            ok = false;
            if (index < 0 || ReadSpawnList(text, word).Count <= min) return null;
            var lines = Lines(text);
            int n = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                if (IsComment(lines[i])) continue;
                var p = Fields(lines[i]);
                if (p.Length < 2 || !string.Equals(p[0], word, StringComparison.OrdinalIgnoreCase) || !SpawnPoint.TryParse(p[1], out _)) continue;
                if (n++ == index) { lines.RemoveAt(i); ok = true; return Join(lines); }
            }
            return null;
        }

        // ------------------------------------------------------------------ arene (Arena e Gungame: data/arene.txt)
        private static bool IsArenaLine(string line, out string name, out SpawnPoint center, out float radius)
        {
            name = null; center = null; radius = 0f;
            if (IsComment(line)) return false;
            var p = Fields(line);
            if (p.Length < 4 || !string.Equals(p[0], "arena", StringComparison.OrdinalIgnoreCase)) return false;
            if (!SpawnPoint.TryParse(p[2], out center) || !float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out radius)) return false;
            name = p[1];
            return true;
        }

        private static bool IsSpawnLine(string line, out string keyword, out SpawnPoint point)
        {
            keyword = null; point = null;
            if (IsComment(line)) return false;
            var p = Fields(line);
            if (p.Length < 2 || !string.Equals(p[0], "spawn", StringComparison.OrdinalIgnoreCase)) return false;
            if (!SpawnPoint.TryParse(p[1], out point)) return false;
            keyword = p[0];
            return true;
        }

        public static List<ArenaData> ReadArenas(string text)
        {
            var list = new List<ArenaData>();
            foreach (string line in Lines(text))
            {
                if (IsArenaLine(line, out string name, out var center, out float radius))
                    list.Add(new ArenaData { Name = name, Center = center, Radius = radius });
                else if (IsSpawnLine(line, out _, out var s) && list.Count > 0) list[list.Count - 1].Spawns.Add(s);
            }
            return list;
        }

        public static string SetArenaSpawn(string text, int arenaIndex, int spawnIndex, SpawnPoint point, out bool ok)
        {
            ok = false;
            if (point == null || arenaIndex < 0 || spawnIndex < 0) return null;
            var lines = Lines(text);
            int arena = -1, n = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                if (IsArenaLine(lines[i], out _, out _, out _)) { arena++; continue; }
                if (arena != arenaIndex || !IsSpawnLine(lines[i], out string keyword, out _)) continue;
                if (n++ == spawnIndex) { lines[i] = keyword + "|" + point.Csv(); ok = true; return Join(lines); }
            }
            return null;
        }

        public static string AddArenaSpawn(string text, int arenaIndex, SpawnPoint point, out bool ok)
        {
            ok = false;
            if (point == null || arenaIndex < 0) return null;
            var lines = Lines(text);
            int arena = -1, arenaLine = -1, lastSpawn = -1;
            for (int i = 0; i < lines.Count; i++)
            {
                if (IsArenaLine(lines[i], out _, out _, out _))
                {
                    if (arena == arenaIndex) break;
                    arena++;
                    arenaLine = i;
                    lastSpawn = -1;
                }
                else if (arena == arenaIndex && IsSpawnLine(lines[i], out _, out _)) lastSpawn = i;
            }
            if (arena != arenaIndex) return null;
            int at = lastSpawn >= 0 ? lastSpawn + 1 : arenaLine + 1;
            if (lines.Count > 0 && lines[lines.Count - 1].Length == 0 && at > lines.Count - 1) at = lines.Count - 1;
            lines.Insert(at, "spawn|" + point.Csv());
            ok = true;
            return Join(lines);
        }

        public static string RemoveArenaSpawn(string text, int arenaIndex, int spawnIndex, out bool ok)
        {
            ok = false;
            if (arenaIndex < 0 || spawnIndex < 0) return null;
            var arenas = ReadArenas(text);
            if (arenaIndex >= arenas.Count || arenas[arenaIndex].Spawns.Count <= 1) return null;
            var lines = Lines(text);
            int arena = -1, n = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                if (IsArenaLine(lines[i], out _, out _, out _)) { arena++; continue; }
                if (arena != arenaIndex || !IsSpawnLine(lines[i], out _, out _)) continue;
                if (n++ == spawnIndex) { lines.RemoveAt(i); ok = true; return Join(lines); }
            }
            return null;
        }

        // ------------------------------------------------------------------ campi Duello (data/campi.txt)
        private static bool IsFieldLine(string line, out string[] parts)
        {
            parts = null;
            if (IsComment(line)) return false;
            var p = Fields(line);
            if (p.Length < 4 || L.Word(p[0]) != "campo" || !SpawnPoint.TryParse(p[2], out _) || !SpawnPoint.TryParse(p[3], out _)) return false;
            parts = p;
            return true;
        }

        public static List<FieldData> ReadFields(string text)
        {
            var list = new List<FieldData>();
            foreach (string line in Lines(text))
                if (IsFieldLine(line, out var p)) list.Add(new FieldData { Name = p[1], A = Parse(p[2]), B = Parse(p[3]) });
            return list;
        }

        private static SpawnPoint Parse(string csv) { SpawnPoint.TryParse(csv, out var p); return p; }

        /// <param name="side">0 = primo spawn, 1 = secondo spawn</param>
        public static string SetFieldSpawn(string text, int fieldIndex, int side, SpawnPoint point, out bool ok)
        {
            ok = false;
            if (point == null || fieldIndex < 0 || (side != 0 && side != 1)) return null;
            var lines = Lines(text);
            int n = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                if (!IsFieldLine(lines[i], out var p)) continue;
                if (n++ == fieldIndex)
                {
                    string a = side == 0 ? point.Csv() : p[2];
                    string b = side == 1 ? point.Csv() : p[3];
                    lines[i] = p[0] + "|" + p[1] + "|" + a + "|" + b;
                    ok = true;
                    return Join(lines);
                }
            }
            return null;
        }

        // ------------------------------------------------------------------ Gang War (data/zone.txt): le due basi
        private static bool IsBaseLine(string line, out string[] parts)
        {
            parts = null;
            if (IsComment(line)) return false;
            var p = Fields(line);
            if (p.Length < 3 || !string.Equals(p[0], "base", StringComparison.OrdinalIgnoreCase) || !SpawnPoint.TryParse(p[2], out _)) return false;
            parts = p;
            return true;
        }

        public static List<BaseData> ReadBases(string text)
        {
            var list = new List<BaseData>();
            foreach (string line in Lines(text))
                if (IsBaseLine(line, out var p)) list.Add(new BaseData { Name = p[1], Spot = Parse(p[2]) });
            return list;
        }

        public static string SetBase(string text, int baseIndex, SpawnPoint point, out bool ok)
        {
            ok = false;
            if (point == null || baseIndex < 0) return null;
            var lines = Lines(text);
            int n = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                if (!IsBaseLine(lines[i], out var p)) continue;
                if (n++ == baseIndex) { lines[i] = p[0] + "|" + p[1] + "|" + point.Csv(); ok = true; return Join(lines); }
            }
            return null;
        }

        // ------------------------------------------------------------------ città RP (data/citta.txt): arrivo e ospedale
        private static bool IsCitySpot(string line, string keyword, out string[] parts)
        {
            parts = null;
            if (IsComment(line)) return false;
            var p = Fields(line);
            if (p.Length < 2 || L.Word(p[0]) != keyword || !SpawnPoint.TryParse(p[1], out _)) return false;
            parts = p;
            return true;
        }

        public static SpawnPoint ReadCitySpot(string text, string keyword)
        {
            foreach (string line in Lines(text))
                if (IsCitySpot(line, keyword, out var p)) return Parse(p[1]);
            return null;
        }

        public static string SetCitySpot(string text, string keyword, SpawnPoint point, out bool ok)
        {
            ok = false;
            if (point == null || string.IsNullOrEmpty(keyword)) return null;
            var lines = Lines(text);
            for (int i = 0; i < lines.Count; i++)
            {
                if (!IsCitySpot(lines[i], keyword, out var p)) continue;
                lines[i] = p[0] + "|" + point.Csv();
                ok = true;
                return Join(lines);
            }
            return null;
        }
    }
}
