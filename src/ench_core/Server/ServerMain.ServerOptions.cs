using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    /// <summary>
    /// Personalizzazione del server dal pannello admin (F10 > Server): meteo, orario e punti di spawn delle modalità.
    /// Lobby e stanza personaggi si salvano in KVP e valgono subito; gli altri punti stanno nei data/*.txt delle
    /// risorse, si riscrivono con SaveResourceFile e la risorsa viene riavviata per rileggerli.
    /// </summary>
    public sealed partial class ServerMain
    {
        private const string WeatherKey = "server_weather", ClockKey = "server_clock", LobbySpawnKey = "server_spawn_lobby", StudioSpawnKey = "server_spawn_studio";
        private const string ArenaFile = "data/arene.txt", DriftFile = "data/partenze.txt", DuelFile = "data/campi.txt", GangWarFile = "data/zone.txt", CityFile = "data/citta.txt";
        private const string ResRp = "ench_rp", ResArena = "ench_arena", ResGungame = "ench_gungame", ResDuel = "ench_duel", ResDrift = "ench_drift", ResGangwar = "ench_gangwar";

        private static Spot ParseSpotConvar(string name, string fallbackText, Spot fallback)
            => Spot.TryParse(GetConvar(name, fallbackText), out var s) ? s : fallback;

        private static Spot ReadSpotKvp(string key)
        {
            string text = GetResourceKvpString(key);
            return SpawnPoint.TryParse(text, out var p) ? new Spot(p.X, p.Y, p.Z, p.H) : null;
        }

        private static SpawnPoint PointOf(Spot s) => new SpawnPoint(s.X, s.Y, s.Z, s.H);

        /// <summary>Carica meteo e punti live (se manca un KVP si usano i valori di server.cfg).</summary>
        private void LoadServerOptions()
        {
            _weather = WeatherRules.Normalize(GetResourceKvpString(WeatherKey)) ?? WeatherRules.Default;
            _clock = ClockRules.Normalize(GetResourceKvpString(ClockKey));
            _lobby = ReadSpotKvp(LobbySpawnKey) ?? ParseSpotConvar("ench_lobby_spawn", "-1037.7,-2737.8,20.2,327", new Spot(-1037.7f, -2737.8f, 20.2f, 327f));
            _studio = ReadSpotKvp(StudioSpawnKey) ?? ParseSpotConvar("ench_studio", "402.9,-996.8,-99.0,180", new Spot(402.9f, -996.8f, -99f, 180f));
        }

        private static long UtcSeconds => DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond;
        private void SendClock(Player player) => player.TriggerEvent(Ev.CClock, ClockRules.Now(_clock, UtcSeconds), ClockRules.Runs(_clock));

        private void AddServerOptions()
        {
            _rpc["admin:server"] = (s, text, n) => ServerStateJson();
            _rpc["admin:weather"] = (s, text, n) =>
            {
                string kind = WeatherRules.Normalize(text);
                if (kind == null) throw new UserError(L.T("Meteo non valido"));
                _weather = kind;
                SetResourceKvp(WeatherKey, _weather);
                foreach (var player in Players) player.TriggerEvent(Ev.CWeather, _weather);
                AddAction(s.Cid, "admin:meteo", _weather);
                return ServerStateJson();
            };
            _rpc["admin:clock"] = (s, text, n) =>
            {
                _clock = ClockRules.FromRequest(text, UtcSeconds) ?? throw new UserError(L.T("Orario non valido"));
                SetResourceKvp(ClockKey, _clock);
                foreach (var player in Players) SendClock(player);
                AddAction(s.Cid, "admin:orario", text);
                return ServerStateJson();
            };
            _rpc["admin:run"] = (s, text, n) => AdminRun(s, text);
            _rpc["admin:spawn"] = (s, text, n) => AdminSpawn(s, text ?? "", (int)Math.Max(0, Math.Min(int.MaxValue, n)));
        }

        /// <summary>
        /// Comando di ench_core scritto nel pannello (F10 > Comandi): ench_nui ha già controllato che sia un admin e che il comando sia in elenco.
        /// Gira come se l'admin lo scrivesse in gioco e torna le righe che finirebbero in console.
        /// </summary>
        private string AdminRun(Session admin, string text)
        {
            var parts = (text ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) throw new UserError(L.T("Comando non consentito"));
            string perm = AdminPerms.CommandPerm(parts[0]);
            if (perm == null || !Perms.Has(admin.Id, perm)) throw new UserError(L.T("Non hai i permessi"));
            if (!Cmd.All.TryGetValue(parts[0], out var run)) throw new UserError(L.T("Comando non consentito"));
            var lines = new List<string>();
            _output = lines;
            _failed = false;
            try { run(admin.Id, parts.Skip(1).Cast<object>().ToList(), text); }
            finally { _output = null; }
            if (lines.Count == 0) throw new UserError(L.T("Errore del server"));
            string all = string.Join("\n", lines.Take(200));
            if (_failed) throw new UserError(all);
            string line = string.Join(" ", parts);
            Audit.Log(admin.Id, "admin:comando", line.Length > 200 ? line.Substring(0, 200) : line);
            return Json.Obj("output", all);
        }

        /// <summary>Ultime modifiche ai punti di spawn, da annullare una alla volta. Si perdono al riavvio di ench_core.</summary>
        private sealed class SpawnChange { public string Mode, Resource, File, Key, Before, After; }
        private readonly List<SpawnChange> _spawnChanges = new List<SpawnChange>();
        private const int SpawnChangesKept = 20;

        private void Remember(SpawnChange c)
        {
            _spawnChanges.Add(c);
            if (_spawnChanges.Count > SpawnChangesKept) _spawnChanges.RemoveAt(0);
        }

        private string UndoSpawn(Session admin)
        {
            if (_spawnChanges.Count == 0) throw new UserError(L.T("Niente da annullare"));
            var c = _spawnChanges[_spawnChanges.Count - 1];
            string now = c.Key != null ? GetResourceKvpString(c.Key) : LoadDataFile(c.Resource, c.File);
            if (now != c.After)
            {
                _spawnChanges.Remove(c);
                throw new UserError(L.T("Il punto è stato cambiato anche a mano: non lo annullo"));
            }
            if (c.Key == null) WriteDataFile(c.Resource, c.File, c.Before);
            else
            {
                if (c.Before == null) DeleteResourceKvp(c.Key); else SetResourceKvp(c.Key, c.Before);
                LoadServerOptions();
            }
            _spawnChanges.Remove(c);
            AddAction(admin.Cid, "admin:spawn", c.Mode + " undo");
            return ServerStateJson();
        }

        private void SetSpotKvp(string mode, string key, SpawnPoint point)
        {
            string before = GetResourceKvpString(key);
            SetResourceKvp(key, point.Csv());
            LoadServerOptions();
            Remember(new SpawnChange { Mode = mode, Key = key, Before = before, After = point.Csv() });
        }

        private string AdminSpawn(Session admin, string text, int index)
        {
            var parts = text.Split('|');
            if (parts.Length != 3) throw new UserError(L.T("Richiesta non valida"));
            string op = parts[0].Trim().ToLowerInvariant(), mode = parts[1].Trim(), group = parts[2].Trim();
            if (op == "undo") return UndoSpawn(admin);
            if (op != "set" && op != "add" && op != "remove") throw new UserError(L.T("Azione non valida"));
            Vector3 here = Srv.Position(admin.Id);
            var point = new SpawnPoint(here.X, here.Y, here.Z, GetEntityHeading(GetPlayerPed(admin.Id.ToString())));
            bool ok = false;
            switch (mode)
            {
                case "lobby":
                case "studio":
                {
                    if (op != "set") throw new UserError(L.T("Qui si può solo impostare il punto"));
                    SetSpotKvp(mode, mode == "lobby" ? LobbySpawnKey : StudioSpawnKey, point);
                    ok = true;
                    break;
                }
                case "rp":
                {
                    if (op != "set" || (group != "arrivo" && group != "ospedale")) throw new UserError(L.T("Punto non valido"));
                    string changed = SpawnFiles.SetCitySpot(LoadDataFile(ResRp, CityFile), group, point, out ok);
                    SaveDataFile(mode, ResRp, CityFile, changed, ok);
                    break;
                }
                case "arena":
                case "gungame":
                {
                    int arena;
                    if (!int.TryParse(group, out arena)) throw new UserError(L.T("Punto non valido"));
                    string res = mode == "arena" ? ResArena : ResGungame;
                    string old = LoadDataFile(res, ArenaFile), changed;
                    if (op == "set") changed = SpawnFiles.SetArenaSpawn(old, arena, index, point, out ok);
                    else if (op == "add") changed = SpawnFiles.AddArenaSpawn(old, arena, point, out ok);
                    else changed = SpawnFiles.RemoveArenaSpawn(old, arena, index, out ok);
                    SaveDataFile(mode, res, ArenaFile, changed, ok);
                    break;
                }
                case "duello":
                {
                    int field;
                    if (op != "set" || !int.TryParse(group, out field) || (index != 0 && index != 1)) throw new UserError(L.T("Punto non valido"));
                    string changed = SpawnFiles.SetFieldSpawn(LoadDataFile(ResDuel, DuelFile), field, index, point, out ok);
                    SaveDataFile(mode, ResDuel, DuelFile, changed, ok);
                    break;
                }
                case "drift":
                {
                    if (group != "spawn" && group != "checkpoint") throw new UserError(L.T("Punto non valido"));
                    string old = LoadDataFile(ResDrift, DriftFile), changed;
                    if (op == "set") changed = SpawnFiles.SetSpawnList(old, index, point, out ok, group);
                    else if (op == "add") changed = SpawnFiles.AddSpawnList(old, point, out ok, group);
                    else changed = SpawnFiles.RemoveSpawnList(old, index, out ok, group, group == "spawn" ? 1 : 0);
                    SaveDataFile(mode, ResDrift, DriftFile, changed, ok);
                    break;
                }
                case "gangwar":
                {
                    int team;
                    if (op != "set" || !int.TryParse(group, out team)) throw new UserError(L.T("Punto non valido"));
                    string changed = SpawnFiles.SetBase(LoadDataFile(ResGangwar, GangWarFile), team, point, out ok);
                    SaveDataFile(mode, ResGangwar, GangWarFile, changed, ok);
                    break;
                }
                default: throw new UserError(L.T("Modalità non valida"));
            }
            if (!ok) throw new UserError(L.T("Punto non valido"));
            AddAction(admin.Cid, "admin:spawn", mode + " " + group + " " + op + " " + point.Csv());
            return ServerStateJson();
        }

        private static string LoadDataFile(string resource, string file)
        {
            string text = LoadResourceFile(resource, file);
            if (text == null) throw new UserError(L.T("File dati non trovato"));
            return text;
        }

        /// <summary>Se la modifica e' andata a buon fine riscrive il file e riavvia la risorsa (che lo rilegge all'avvio).</summary>
        private void SaveDataFile(string mode, string resource, string file, string content, bool ok)
        {
            if (!ok || content == null) return;
            string before = LoadDataFile(resource, file);
            WriteDataFile(resource, file, content);
            Remember(new SpawnChange { Mode = mode, Resource = resource, File = file, Before = before, After = content });
        }

        /// <summary>Prima il permesso di riavviare, poi il file: altrimenti resterebbe un file cambiato e una modalità ferma ai punti vecchi.</summary>
        private static void WriteDataFile(string resource, string file, string content)
        {
            bool running = GetResourceState(resource) == "started";
            string missing = running ? Perms.MissingCommand("restart", "stop", "start") : null;
            if (missing != null) throw new UserError(missing);
            if (!SaveResourceFile(resource, file, content, Encoding.UTF8.GetByteCount(content)))
                throw new UserError(L.T("Impossibile scrivere il file della risorsa"));
            if (running) ExecuteCommand("restart " + resource);
        }

        // ------------------------------------------------------------------ JSON per il pannello (F10 > Server)
        private static Json.Raw Quoted(IEnumerable<string> values) => Json.Arr(values.Select(v => "\"" + (v ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""));

        private static Json.Raw PointsJson(IEnumerable<SpawnPoint> points)
            => Json.Arr(points.Select(p => Json.Obj("x", p.X, "y", p.Y, "z", p.Z, "h", p.H)));

        private static string GroupJson(string id, string name, string kind, IEnumerable<SpawnPoint> points, int min = 0)
            => Json.Obj("id", id, "name", name, "kind", kind, "min", min, "points", PointsJson(points));

        private static Json.Raw ArenaGroups(string resource)
        {
            var arenas = SpawnFiles.ReadArenas(LoadResourceFile(resource, ArenaFile) ?? "");
            return Json.Arr(arenas.Select((a, i) => GroupJson(i.ToString(), a.Name, "list", a.Spawns, 1)));
        }

        private string ServerStateJson()
        {
            var modes = new List<string>
            {
                Json.Obj("id", "lobby", "label", "Lobby", "resource", "", "live", true,
                    "groups", Json.Arr(new[] { GroupJson("spawn", "Punto di partenza", "single", new[] { PointOf(_lobby) }) })),
                Json.Obj("id", "studio", "label", "Stanza personaggi", "resource", "", "live", true,
                    "groups", Json.Arr(new[] { GroupJson("spawn", "Stanza personaggi", "single", new[] { PointOf(_studio) }) })),
            };

            string city = LoadResourceFile(ResRp, CityFile) ?? "";
            var arrivo = SpawnFiles.ReadCitySpot(city, "arrivo");
            var ospedale = SpawnFiles.ReadCitySpot(city, "ospedale");
            modes.Add(Json.Obj("id", "rp", "label", "Full RP / Semi RP", "resource", ResRp, "live", false,
                "groups", Json.Arr(new[]
                {
                    GroupJson("arrivo", "Arrivo", "single", arrivo == null ? new SpawnPoint[0] : new[] { arrivo }),
                    GroupJson("ospedale", "Ospedale", "single", ospedale == null ? new SpawnPoint[0] : new[] { ospedale }),
                })));

            modes.Add(Json.Obj("id", "arena", "label", "Arena", "resource", ResArena, "live", false, "groups", ArenaGroups(ResArena)));
            modes.Add(Json.Obj("id", "gungame", "label", "Gungame", "resource", ResGungame, "live", false, "groups", ArenaGroups(ResGungame)));

            var fields = SpawnFiles.ReadFields(LoadResourceFile(ResDuel, DuelFile) ?? "");
            modes.Add(Json.Obj("id", "duello", "label", "Duello", "resource", ResDuel, "live", false,
                "groups", Json.Arr(fields.Select((f, i) => GroupJson(i.ToString(), f.Name, "fixed", new[] { f.A, f.B })))));

            string driftText = LoadResourceFile(ResDrift, DriftFile) ?? "";
            modes.Add(Json.Obj("id", "drift", "label", "Drift", "resource", ResDrift, "live", false,
                "groups", Json.Arr(new[] { GroupJson("spawn", "Partenze", "list", SpawnFiles.ReadSpawnList(driftText), 1), GroupJson("checkpoint", "Checkpoint della gara", "list", SpawnFiles.ReadSpawnList(driftText, "checkpoint")) })));

            var bases = SpawnFiles.ReadBases(LoadResourceFile(ResGangwar, GangWarFile) ?? "");
            modes.Add(Json.Obj("id", "gangwar", "label", "Gang War", "resource", ResGangwar, "live", false,
                "groups", Json.Arr(bases.Select((b, i) => GroupJson(i.ToString(), "Base " + b.Name, "single", new[] { b.Spot })))));

            return Json.Obj("undo", _spawnChanges.Count > 0 ? _spawnChanges[_spawnChanges.Count - 1].Mode : "", "weather", _weather, "weathers", Quoted(WeatherRules.All), "clock", ClockRules.Now(_clock, UtcSeconds), "clockRuns", ClockRules.Runs(_clock), "modes", Json.Arr(modes));
        }
    }
}
