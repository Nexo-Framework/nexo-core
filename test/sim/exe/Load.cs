// Prova di carico (M10.5): molti giocatori finti in Full RP, RPC miste e tick del server;
// misura tempi reali (ingresso, tick, RPC), dimensione del KVP, scansione e salvataggio.
// Uso: Sim.exe <cartella [nexo]> load [giocatori=40] [secondi=60]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using CitizenFX.Core;

static class LoadTest
{
    public static int Run(string res, int players, int seconds)
    {
        World.ResRoot = res;
        World.Echo = false;
        foreach (var r in new[] { "ench_core", "ench_nui", "ench_arena", "ench_danno", "ench_gungame", "ench_duel", "ench_pvp", "ench_pvpsquadre", "ench_drift", "ench_gangwar", "ench_moto", "ench_aimlab", "ench_rush", "ench_ipower", "ench_extraction", "ench_royale", "ench_zombie", "ench_radio", "ench_camera", "ench_sport", "ench_gta1", "ench_rp", "ench_jobs" }) Sim.Load(r);
        World.Run(2500);
        Console.WriteLine("== prova di carico: " + players + " giocatori finti, " + seconds + " secondi simulati ==");
        GC.Collect();
        long memBefore = GC.GetTotalMemory(true);

        // --- ingresso
        var sw = Stopwatch.StartNew();
        for (int i = 1; i <= players; i++)
        {
            World.Join(i, "Carico" + i);
            if (i % 5 == 0) World.Run(400);
        }
        World.Run(3500);
        // personaggio per ognuno (come fa la NUI: char:list + char:create con l'aspetto di serie)
        var looks = new Dictionary<int, string>();
        foreach (var c in World.Clients.Values.ToList())
        {
            string l = c.Rpc("char:list") ?? "";
            int at = l.IndexOf("\"maleLook\":\"", StringComparison.Ordinal);
            looks[c.Id] = at >= 0 ? l.Substring(at + 12).Split('"')[0] : "";
        }
        World.Run(1100);
        int created = 0;
        foreach (var c in World.Clients.Values.ToList())
        {
            string nome = "Carico" + (char)('A' + c.Id / 26) + (char)('A' + c.Id % 26);
            if ((c.Rpc("char:create", nome + "|Prova|" + looks[c.Id]) ?? "").StartsWith("RPC True")) created++;
        }
        World.Run(4000);
        long joinMs = sw.ElapsedMilliseconds;

        // --- tutti in Full RP
        foreach (var c in World.Clients.Values.ToList()) c.Rpc("modes:set", "rpfull");
        World.Run(2500);
        int inRp = World.Clients.Values.Count(c => c.Mode == "rpfull");
        int inLobby = World.Clients.Values.Count(c => c.Mode == "lobby");
        int alive = World.Clients.Values.Count(c => !c.Dead);

        // --- export di ench_core e dati dei personaggi
        Func<string, Fn> ex = n =>
        {
            Delegate got = null;
            World.Fire("__cfx_export_ench_core_" + n, null, new object[] { new CallbackDelegate(x => { got = (Delegate)x[0]; return null; }) });
            return new Fn { D = got };
        };
        var addItem = ex("AddItem");
        var cids = new Dictionary<int, string>();
        foreach (int id in World.Clients.Keys.ToList())
        {
            var info = ex("GetPlayer").DynamicInvoke(id) as IDictionary<string, object>;
            if (info != null && info.ContainsKey("cid")) cids[id] = info["cid"] as string ?? "";
            addItem.DynamicInvoke(id, "water", 2);
            addItem.DynamicInvoke(id, "bread", 2);
        }
        World.Run(1000);

        // --- RPC miste per qualche minuto simulato
        string[] reads = { "inv:get", "shop:list", "char:list", "msg:inbox", "crim:list", "phone:notices", "police:info", "garage:list" };
        var lat = new Dictionary<string, List<double>>();
        var tickMs = new List<double>();
        int calls = 0, okCalls = 0;
        int steps = Math.Max(1, seconds * 2);
        var ids = World.Clients.Keys.ToList();
        int toIndex = 0;
        for (int step = 0; step < steps; step++)
        {
            sw.Restart();
            World.Run(500);
            tickMs.Add(sw.Elapsed.TotalMilliseconds);
            for (int k = 0; k < ids.Count; k++)
            {
                int id = ids[k];
                var c = World.Clients[id];
                string name;
                string text = "";
                long num = 0;
                if (step > 0 && step % 8 == 0 && k == (step / 8) % ids.Count) { name = "chat:send"; text = "// carico " + step + " da " + id; }
                else if (step > 0 && step % 6 == 0) { name = "msg:send"; int other = ids[(k + 1) % ids.Count]; cids.TryGetValue(other, out string oc); text = (oc ?? "") + "|prova carico " + step; }
                else if (step > 0 && step % 10 == 0) { name = "bank:move"; num = (step / 10) % 2 == 0 ? 1 : -1; }
                else name = reads[(step + id) % reads.Length];
                sw.Restart();
                string reply = c.Rpc(name, text, num);
                double ms = sw.Elapsed.TotalMilliseconds;
                calls++;
                if (reply != null && reply.StartsWith("RPC True")) okCalls++;
                if (!lat.TryGetValue(name, out var list)) lat[name] = list = new List<double>();
                list.Add(ms);
            }
            toIndex++;
        }
        World.Run(1000);

        // --- KVP: contenuto, scansione e salvataggio
        sw.Restart();
        var stats = ex("GetStorageStats").DynamicInvoke() as IDictionary<string, object> ?? new Dictionary<string, object>();
        double scanMs = sw.Elapsed.TotalMilliseconds;
        sw.Restart();
        if (World.Commands.TryGetValue("salva", out var saveCmd)) saveCmd.DynamicInvoke(0, new List<object>(), "");
        double saveMs = sw.Elapsed.TotalMilliseconds;
        GC.Collect();
        long memAfter = GC.GetTotalMemory(true);

        // --- riepilogo
        Console.WriteLine("giocatori: " + ids.Count + " (personaggi creati " + created + ", in RP " + inRp + "/32, in lobby " + inLobby + ", vivi " + alive + ")");
        Console.WriteLine("ingresso: " + joinMs + " ms totali (" + (joinMs / (double)Math.Max(1, players)).ToString("0.0") + " ms a giocatore)");
        double avgTick = tickMs.Average(), maxTick = tickMs.Max();
        Console.WriteLine("tick: " + steps + " passi da 500 ms (" + seconds + " s simulati) in " + tickMs.Sum().ToString("0") + " ms reali; medio " + avgTick.ToString("0.00") + " ms, massimo " + maxTick.ToString("0.00") + " ms");
        var all = lat.Values.SelectMany(x => x).OrderBy(x => x).ToList();
        double P(List<double> sorted, double q) => sorted.Count == 0 ? 0 : sorted[Math.Min(sorted.Count - 1, (int)Math.Ceiling(q * sorted.Count) - 1)];
        Console.WriteLine("RPC: " + calls + " chiamate, " + okCalls + " riuscite, " + (calls - okCalls) + " rifiutate/errate; media " + all.Average().ToString("0.000") + " ms, p95 " + P(all, 0.95).ToString("0.000") + " ms, massimo " + all.Max().ToString("0.000") + " ms");
        foreach (var kv in lat.OrderBy(x => x.Key))
        {
            var s = kv.Value.OrderBy(x => x).ToList();
            Console.WriteLine("  " + kv.Key.PadRight(14) + " " + s.Count.ToString().PadLeft(4) + " chiamate  media " + s.Average().ToString("0.000") + " ms  p95 " + P(s, 0.95).ToString("0.000") + " ms  max " + s.Max().ToString("0.000") + " ms");
        }
        Console.WriteLine("KVP: " + stats["keys"] + " chiavi, " + stats["chars"] + " caratteri, piu' grande " + stats["biggestKey"] + " (" + stats["biggestChars"] + ")");
        Console.WriteLine("KVP: scansione completa (GetStorageStats) " + scanMs.ToString("0.00") + " ms; salva+backup " + saveMs.ToString("0.00") + " ms");
        Console.WriteLine("memoria gestita: " + (memBefore / 1048576.0).ToString("0.0") + " MB -> " + (memAfter / 1048576.0).ToString("0.0") + " MB");
        int logErrors = World.Logs.Count(l => l.Contains("errore in"));
        // il Full RP tiene 32 giocatori (RpMode): oltre quel numero si resta in lobby, ed e' giusto cosi'
        bool good = World.Failures == 0 && logErrors == 0 && created == ids.Count && inRp == Math.Min(ids.Count, 32) && inRp + inLobby == ids.Count && alive == ids.Count && okCalls > calls / 2;
        Console.WriteLine("ESITO: " + (good ? "ok" : "FALLITO") + " (eccezioni " + World.Failures + ", errori nei gestori " + logErrors + ")");
        return good ? 0 : 1;
    }
}
