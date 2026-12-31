// Prove della logica del server: ingresso, soldi, tutte le modalita', abusi. Uso: mono Sim.exe <cartella [nexo]>
using System; using System.IO; using System.Linq; using System.Reflection; using CitizenFX.Core;
// Una funzione ricevuta da un'altra risorsa: argomenti in meno diventano null, quelli in piu' si perdono (FunctionReference.cs).
class Fn { public Delegate D; public object DynamicInvoke(params object[] a) => D.DynamicInvoke(World.Pass(D.Method, null, a)); }
static class Sim
{
    static int _bad, _n;
    static void Ok(bool c, string what) { _n++; if (!c) _bad++; Console.WriteLine((c ? "ok   " : "NO   ") + what); }
    internal static void Load(string r) { foreach (var t in Assembly.LoadFrom(Path.Combine(World.ResRoot, r, "dist", r + ".Server.net.dll")).GetTypes().Where(t => t.IsSubclassOf(typeof(BaseScript)) && !t.IsAbstract)) Activator.CreateInstance(t); }
    static long Cash(Client c) => Convert.ToInt64(World.Bag("player:" + c.Id, "cash"));
    static string Mode(Client c) => (string)World.Bag("player:" + c.Id, "gamemode");
    static int N(Client c, string bag) => Convert.ToInt32(World.Bag("player:" + c.Id, bag));
    static int _req;
    static string Rpc(Client c, string name, string s = "", long n = 0) { World.Net(c, "ench_nui:server:rpc", ++_req, name, s, n.ToString()); return c.Ui.Last(u => u.StartsWith("RPC")); }
    static void Go(string m, params Client[] cs) { World.Run(4000); foreach (var c in cs) Rpc(c, "modes:set", m); World.Run(1500); }
    static void Kill(Client v, Client k, string w = "WEAPON_CARBINERIFLE") { v.Die(k, w); World.Run(4500); }

    static int Main(string[] a)
    {
        if (a.Length > 1 && a[1] == "load")
        {
            int loadPlayers = a.Length > 2 && int.TryParse(a[2], out int loadP) ? loadP : 40;
            int loadSeconds = a.Length > 3 && int.TryParse(a[3], out int loadS) ? loadS : 60;
            return LoadTest.Run(a[0], loadPlayers, loadSeconds);
        }
        World.ResRoot = a[0]; World.Echo = a.Length > 1 && a[1] == "echo";
        foreach (var r in new[] { "ench_core", "ench_nui", "ench_arena", "ench_danno", "ench_gungame", "ench_duel", "ench_pvp", "ench_pvpsquadre", "ench_drift", "ench_gangwar", "ench_moto", "ench_mirage", "ench_aimlab", "ench_rush", "ench_ipower", "ench_extraction", "ench_royale", "ench_zombie", "ench_radio", "ench_camera", "ench_sport", "ench_gta1", "ench_rp", "ench_jobs" }) Load(r);
        World.Run(2500);
        var z = World.Join(1, "Nico"); var b = World.Join(2, "Bea"); var c = World.Join(3, "Carlo"); World.Run(2000);
        Ok(!z.Dead && z.Mode == "lobby" && Cash(z) == 500, "ingresso: compare nella lobby con 500 $");
        string list = Rpc(z, "modes:list");
        Ok(new[] { "arena", "gungame", "duello", "drift", "gangwar" }.All(m => list.Contains("\"" + m + "\"")), "F5 elenca le 5 modalità");

        // --- abusi
        World.Net(z, "ench_core:l:money", "", 1, 999999); World.Net(z, "ench_core:l:money", "x", 1, 999999); World.Net(z, "ench_core:l:pay", null, 1, 999, "x");
        Ok(Cash(z) == 500, "un client non puo' darsi soldi con gli eventi interni");
        Ok(Rpc(z, "admin:cash", "5000", 1).Contains("False") && Cash(z) == 500, "admin negato senza permesso");
        World.Admins.Add("1"); World.Run(1000); Ok(Rpc(z, "admin:cash", "5000", 1).Contains("True") && Cash(z) == 5500, "admin: dai soldi"); World.Admins.Clear();
        Rpc(z, "bank:move", "", 1500); Ok(Cash(z) == 4000, "banca: versa"); World.Run(1000); Rpc(z, "bank:move", "", 99999); Ok(Cash(z) == 4000, "banca: non versa piu' di quanto hai"); World.Run(1000); Rpc(z, "bank:move", "", -500); Ok(Cash(z) == 4500, "banca: preleva");
        var twin = new Client { Id = 9, Name = "Nico", License = "license:Nico" }; World.Clients[9] = twin; World.Net(twin, "ench_core:server:ready"); Ok(!World.Clients.ContainsKey(9), "stesso account due volte: rifiutato");

        foreach (var sc in World.Scripts.ToArray()) foreach (var ev in ((EventHandlerDictionary)typeof(BaseScript).GetProperty("EventHandlers", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sc)).Keys.Where(k => k != "playerDropped" && k != "ench_nui:server:quit").ToArray())
            foreach (var junk in new object[][] { new object[0], new object[] { new object[] { 1 } }, new object[] { null, new object(), "x", 1e300 }, new object[] { "x", new System.Collections.Generic.Dictionary<string, object>(), -5, true, 9.9 } }) World.Net(z, ev, junk);
        World.Run(3000); Ok(World.Failures == 0 && !World.Logs.Any(l => l.Contains("errore in")) && World.Clients.Count == 3 && !z.Dead, "messaggi con dati storti su ogni evento: nessun gestore perso");

        // --- personaggi
        Ok(z.Bucket == 500 && z.Look.Split(',').Length == 90 && (string)World.Bag("player:1", "charname") == "Prova Nico", "personaggio: creato, vestito e portato in lobby");
        var d = new Client { Id = 4, Name = "Dino", License = "license:Dino", AutoChar = false }; World.Clients[4] = d; World.Net(d, "ench_core:server:ready"); World.Run(20000);
        Ok(d.Studio && d.Dead && d.Spawns == 0 && d.Bucket == 10004, "personaggio: chi non ha scelto resta da solo nella sua stanza");
        string look = z.Look; Func<string, string, long, string> R = (n, s, k) => { World.Run(1100); return d.Rpc(n, s, k); };
        Ok(R("modes:set", "arena", 0) != null && d.Mode == "?" && R("inv:get", "", 0).Contains("False") && R("bank:move", "", 100).Contains("True") && World.Bag("player:4", "cash") == null, "personaggio: prima di scegliere niente modalita', borsa o soldi");
        Ok(new[] { "A|B|" + look, "Tony|M4rini|" + look, "Tony|Ma;rini|" + look, "Tony|Marini|1,2,3", "Tony|Marini|" + look.Replace("50,50", "50,999"), "Tony|Mar|ini|" + look, "" }.All(x => R("char:create", x, 0).Contains("False")), "personaggio: nomi e aspetti non validi rifiutati");
        Ok(R("char:create", "Tony|Marini|" + look, 7).Contains("False") && R("char:play", "", 1).Contains("False"), "personaggio: posti inesistenti o vuoti rifiutati");
        Ok(R("char:create", " tony |De Luca|" + look, 1).Contains("True") && (string)World.Bag("player:4", "charname") == "Tony De Luca", "personaggio: creato nel secondo posto"); World.Run(1500);
        Ok(!d.Dead && R("char:create", "Altro|Marini|" + look, 2).Contains("False") && R("char:delete", "", 1).Contains("False"), "personaggio: durante il gioco non si creano ne' eliminano");
        R("bank:move", "", 300); Ok(Cash(d) == 200 && R("char:switch", "", 0).Contains("True") && d.Studio, "personaggio: cambio dalla lobby");
        R("char:create", "Ugo|Bassi|" + look, 0); World.Run(1500); Ok(Cash(d) == 500 && d.Rpc("inv:get").Contains("water"), "personaggio: il secondo ha soldi e borsa suoi");
        R("char:switch", "", 0); R("char:play", "", 1); World.Run(1500); Ok(Cash(d) == 200, "personaggio: tornando al primo ritrovo i suoi soldi");
        Ok(R("char:edit", "", 0).Contains("True") && d.Studio && R("char:look", "9", 0).Contains("False") && R("char:look", "1" + look.Substring(1), 0).Contains("True") && d.Look.StartsWith("1,"), "aspetto: modificato e salvato"); World.Run(1500);
        R("char:edit", "", 0); R("char:look", "", 0); World.Run(1500); Ok(!d.Dead && d.Look.StartsWith("1,"), "aspetto: annulla non cambia niente");
        R("char:switch", "", 0); Ok(R("char:delete", "", 0).Contains("True") && !R("char:list", "", 0).Contains("Ugo") && World.Kvp.ContainsKey("deleted:char:license:Dino:0"), "personaggio: eliminato, resta la copia di sicurezza"); R("char:play", "", 1); World.Run(1500);

        // --- inventario (posti di partenza: telefono 0, acqua 1, panino 2, kit 3)
        Ok(R("inv:get", "", 0).Contains("\"slots\":[{\"name\":\"phone\",\"count\":1},{\"name\":\"water\",\"count\":3}"), "borsa: dotazione iniziale");
        Ok(R("inv:use", "", 1).Contains("False") && R("inv:use", "", 3).Contains("False"), "borsa: senza sete e a salute piena non si spreca"); World.Run(1000 * 60 * 20); int w1 = N(d, "water"); Ok(w1 < 75 && w1 > 55 && N(d, "food") > w1, "fame e sete: calano col tempo (" + N(d, "food") + "/" + w1 + ")"); Ok(R("inv:use", "", 1).Contains("\"count\":2") && N(d, "water") > w1 + 25, "borsa: l'acqua toglie la sete"); d.Health = 130; R("inv:use", "", 3); Ok(d.Health == 200 && !d.Rpc("inv:get").Contains("medkit"), "borsa: il kit cura tutto e finisce");
        Ok(new long[] { -1, 40, 4099, 99999, 101 }.All(k => R("inv:move", "", k).Contains("False")) && new long[] { -1, 40, 39 }.All(k => R("inv:use", "", k).Contains("False") && R("inv:drop", "", k).Contains("False")), "borsa: posti inesistenti o vuoti rifiutati");
        Ok(R("inv:drop", "", 0).Contains("False"), "borsa: il telefono non si butta"); Ok(R("inv:move", "", 105).Contains("null,{\"name\":\"bread\""), "borsa: spostamento");
        var dai = (Delegate)World.Commands["dai"]; Action<string, string> give = (n, k) => dai.DynamicInvoke(0, new System.Collections.Generic.List<object> { "4", n, k }, "");
        give("water", "4"); Ok(R("inv:get", "", 0).Contains("\"count\":6"), "borsa: gli oggetti uguali si uniscono"); string b0 = R("inv:get", "", 0); give("medkit", "40"); give("oro", "1"); give("water", "-5"); Ok(R("inv:get", "", 0) == b0, "borsa: oltre il peso, sconosciuti e negativi rifiutati");
        give("backpack", "1"); give("medkit", "22"); Ok(R("inv:get", "", 0).Contains("\"maxGrams\":45000"), "borsa: lo zaino aggiunge 15 kg"); Ok(Enumerable.Range(0, 5).Where(k => R("inv:drop", "", k).Contains("troppo peso")).Count() == 1, "borsa: non si butta lo zaino se poi pesi troppo");
        World.Net(d, "ench_core:l:rpc", "", 4, 1, "inv:get", "", 0); World.Net(d, "ench_core:l:give", "", 4, "water", 5, 0); Ok(R("inv:get", "", 0).Contains("45000"), "borsa: eventi interni chiusi ai client");
        World.Drop(4, "x"); World.Run(1000); d = new Client { Id = 4, Name = "Dino", License = "license:Dino", AutoChar = false }; World.Clients[4] = d; World.Net(d, "ench_core:server:ready"); World.Run(1500); Ok(R("char:list", "", 0).Contains("Tony De Luca") && R("char:play", "", 1).Contains("True") && R("inv:get", "", 0).Contains("backpack"), "rientro: personaggio e borsa salvati"); World.Run(1000);

        // --- comando /skin: rifai il personaggio dalla creazione (nome, cognome, corpo e aspetto) tenendo soldi, oggetti e progressi
        long skinCash = Cash(d); string skinBag = R("inv:get", "", 0); string skinLook = "0" + d.Look.Substring(1);
        R("char:edit", "", 0); Ok(R("char:skin", "Gina|Verdi|" + skinLook, 0).Contains("False") && R("char:look", "", 0).Contains("True"), "skin: dalla modifica aspetto non si salva il personaggio"); World.Run(1500);
        Ok(R("chat:send", "/skin", 0).Contains("True") && d.Studio && d.StudioSkin && d.StudioEdit && d.Bucket == 10004, "skin: /skin apre il creatore completo nella stanza");
        Ok(new[] { "Gina|V|" + skinLook, "G1na|Verdi|" + skinLook, "Gina|Verdi|1,2,3", "Gina|Verdi|" + skinLook.Replace("50,50", "50,999"), "Gina|Verdi|" + skinLook + "|x" }.All(x => R("char:skin", x, 0).Contains("False")), "skin: nome o aspetto non validi rifiutati");
        string skinSave = R("char:skin", "Gina|Verdi|" + skinLook, 0); World.Run(1500);
        Ok(skinSave.Contains("True") && !d.Dead && !d.Studio && d.Bucket == 500 && d.Look == skinLook && (string)World.Bag("player:4", "charname") == "Gina Verdi" && Cash(d) == skinCash && R("inv:get", "", 0) == skinBag && World.Kvp["char:license:Dino:1"].StartsWith("4|Gina Verdi|") && World.Kvp["actions"].Contains("personaggio:skin"), "skin: salva nome, corpo e aspetto e tiene soldi, oggetti e progressi");
        Ok(R("char:list", "", 0).Contains("\"first\":\"Gina\",\"last\":\"Verdi\"") && R("char:skin", "Gina|Verdi|" + skinLook, 0).Contains("False"), "skin: il personaggio salvato si rilegge e fuori dalla stanza non si risalva");
        World.Run(600); // i test seguenti usano attese da 10,5 s: si riallinea la fase dei tick da 1 s

        // --- chat
        R("chat:send", "  ciao <b>a</b> \n tutti ", 0); Ok(b.Last("chat").Contains("ciao <b>a</b>  tutti") && b.Last("chat").Contains("\"from\":\"Dino\""), "chat: arriva a tutti"); int cn = b.Ui.Count; d.Rpc("chat:send", "spam"); R("chat:send", new string('x', 201), 0); R("chat:send", "   ", 0); Ok(!b.Ui.Skip(cn).Any(u => u.Contains("\"chat\"")), "chat: raffica, troppo lungo e vuoto non passano"); World.Drop(4, "x"); World.Run(1000);

        // --- arena
        Go("arena", z); Ok(z.Mode == "arena" && !z.Dead && z.Arms != "" && z.Bucket == 100, "arena: da solo riscaldamento con armi");
        Go("arena", b); World.Run(1500); Ok(z.Last("match").Contains("\"seconds\":5") || z.Last("match").Contains("\"seconds\":6"), "arena: in due parte il timer");
        long m0 = Cash(z); Kill(b, z); Ok(Cash(z) == m0 + 10 && !b.Dead && b.Arms != "", "arena: uccisione pagata 10 $, vittima ricompare armata");
        Kill(b, z); Ok(Cash(z) == m0 + 10, "arena: stessa vittima non paga di nuovo entro 5 minuti");
        // --- danno delle armi (ench_danno)
        World.Run(6000); Func<Client, string, string, string> dn = (who, n, s) => { World.Run(1100); return Rpc(who, n, s); }; Func<string> pack = () => (string)World.Bag("global", "ench_danno");
        Ok(dn(b, "danno:list", "").Contains("\"id\":\"WEAPON_GLOCK20\"") && pack().StartsWith("arena|") && pack().Contains("WEAPON_GLOCK20:26:1:26") && pack().Contains("WEAPON_AK47:30:0:30"), "danno: elenco per tutti, valori originali");
        Ok((string)World.Bag("global", "ench_danno_testa") == "pvp,pvpsquadre", "danno: colpo in testa mortale anche in PvP Mappe e PvP Squadre");
        Ok(dn(z, "danno:set", "WEAPON_AK47|60|1").Contains("False") && dn(z, "danno:reset", "*").Contains("False") && pack().Contains("WEAPON_AK47:30:0"), "danno: senza permesso non si cambia");
        World.Admins.Add("1"); World.Run(1000);
        Ok(new[] { "WEAPON_AK47|0|1", "WEAPON_AK47|501|1", "WEAPON_AK47|NaN|1", "WEAPON_AK47|-5|1", "WEAPON_AK47|1e2|1", "WEAPON_AK47|30|2", "WEAPON_X|30|1", "WEAPON_AK47|30", "" }.All(s => dn(z, "danno:set", s).Contains("False")), "danno: valori e armi non validi rifiutati");
        int dnSeen = b.Ui.Count(u => u.Contains("pvpDamage"));
        Ok(dn(z, "danno:set", "WEAPON_AK47|42,5|1").Contains("True") && pack().Contains("WEAPON_AK47:42.5:1:30") && World.Kvp["danno:WEAPON_AK47"] == "42.5|1" && b.Ui.Count(u => u.Contains("pvpDamage") && u.Contains("42.5")) == 1 && dnSeen == 0, "danno: cambiato, salvato e mandato a chi guarda la guida");
        Ok(dn(z, "danno:reset", "WEAPON_AK47").Contains("True") && pack().Contains("WEAPON_AK47:30:0:30") && !World.Kvp.ContainsKey("danno:WEAPON_AK47"), "danno: torna originale");
        World.Net(b, "ench_danno:server:base", "WEAPON_PISTOL50", "55"); Ok(pack().Contains("WEAPON_PISTOL50:51:1:51"), "danno: il valore del gioco e' creduto solo dal proprietario");
        World.Net(z, "ench_danno:server:base", "WEAPON_PISTOL50", "55"); World.Net(z, "ench_danno:server:base", "WEAPON_AK47", "55"); Ok(pack().Contains("WEAPON_PISTOL50:55:1:55") && pack().Contains("WEAPON_AK47:30:0:30"), "danno: valore vero delle armi del gioco base"); World.Admins.Clear();
        int nz = z.Numbers.Count, nc = c.Numbers.Count; World.Net(b, "ench_danno:server:hit", 1, 26, 31086, 7); World.Net(b, "ench_danno:server:hit", 3, 26, 0, 0); World.Net(b, "ench_danno:server:hit", 2, 26, 0, 0); World.Net(b, "ench_danno:server:hit", 1, 5000, 0, 0);
        Ok(z.Numbers.Count == nz + 1 && z.Numbers.Last() == "2,26,31086,3" && c.Numbers.Count == nc && b.Numbers.Count == 0, "danno: il numero arriva solo a chi ha colpito, nella stessa partita");
        b.Die(c, "WEAPON_SMG"); World.Run(4500); Ok(Convert.ToInt32(World.Bag("player:3", "kills")) == 0, "uccisore di un'altra modalita' ignorato");
        for (int i = 0; i < 23; i++) Kill(b, z);
        Ok(z.Ui.Any(u => u.Contains("Nico vince") && u.Contains("\"kind\":\"win\"")) && b.Ui.Any(u => u.Contains("Nico vince") && u.Contains("\"kind\":\"lose\"")) && Cash(z) >= m0 + 60, "arena: 25 eliminazioni = vittoria e premio");
        Ok(N(z, "wins") == 1 && N(z, "xp") >= 900 && N(z, "xp") <= 1200 && z.Ui.Any(u => u.Contains("Livello 2") && u.Contains("\"level\"")), "esperienza: uccisioni e vittoria contate, vittima ripetuta vale poco (" + N(z, "xp") + ")"); World.Run(11000); Ok(((string)World.Bag("global", "ench_boards")).Contains("\"kills\":[{\"name\":\"Prova Nico\""), "classifiche: aggiornate");
        World.Run(12000); Ok(!z.Dead && !b.Dead && z.Arms != "" && z.Last("match").Contains("\"value\":\"0\""), "arena: nuova partita con punteggi azzerati");
        z.Pos = new Vector3(5000, 5000, 0); World.Run(14000); Ok(Math.Abs(z.Pos.X) < 3000, "arena: chi esce dalla zona viene riportato dentro");

        // --- gungame
        Go("gungame", z, b); World.Run(2000); string w0 = z.Arms; Kill(b, z, "WEAPON_COMBATPISTOL"); Ok(z.Arms != w0, "gungame: arma successiva dopo l'uccisione");
        Kill(z, b, "WEAPON_KNIFE"); Ok(z.Arms == w0, "gungame: il coltello ruba un livello");
        for (int i = 0; i < 14; i++) Kill(b, z, "WEAPON_SMG"); Ok(z.Arms == "WEAPON_KNIFE:1", "gungame: ultimo livello col coltello");
        Kill(b, z, "WEAPON_KNIFE"); Ok(z.Ui.Count(u => u.Contains("Nico vince")) == 2, "gungame: vittoria"); World.Run(12000); Ok(z.Arms == w0, "gungame: si riparte dalla prima arma");

        // --- duello
        Go("duello", z); World.Run(3000); Ok(z.Bucket == 700 && z.Last("match").Contains("In coda"), "duello: in coda");
        Go("duello", b, c); World.Run(4000); Ok(z.Bucket == 701 && b.Bucket == 701 && c.Bucket == 700, "duello: coppia in istanza sua, il terzo aspetta");
        for (int i = 0; i < 3; i++) { b.Die(z, "WEAPON_REVOLVER"); World.Run(8000); }
        Ok(z.Ui.Any(u => u.Contains("Hai vinto")) && b.Ui.Any(u => u.Contains("Hai perso")), "duello: 3 round = vittoria"); World.Run(8000);
        Ok(World.Clients.Values.Count(x => x.Bucket == 701) == 2 && World.Clients.Values.All(x => !x.Dead), "duello: riparte dalla coda");
        var inside = World.Clients.Values.Where(x => x.Bucket == 701).ToArray(); World.Drop(inside[0].Id, "x"); World.Run(6000); Ok(World.Clients.Values.All(x => !x.Dead), "duello: se uno esce l'altro torna in coda");
        if (!World.Clients.ContainsKey(1)) z = World.Join(1, "Nico"); if (!World.Clients.ContainsKey(2)) b = World.Join(2, "Bea"); if (!World.Clients.ContainsKey(3)) c = World.Join(3, "Carlo"); World.Run(2000);
        Ok(Cash(z) > 500, "rientro: i soldi sono salvati (" + Cash(z) + ")");

        // --- PvP Mappe (mappe IC: mappa, una sola arma, 1v1/2v2/3v3)
        Ok(Rpc(z, "modes:list").Contains("\"id\":\"pvp\""), "F5 elenca PvP Mappe");
        Go("pvp", z);
        Ok(z.Mode == "pvp" && !z.Dead && z.Bucket == 1600 && z.Menu == "pvp" && z.Ui.Any(u => u.Contains("PvP Mappe") && u.Contains("\"kind\":\"enter\"")), "pvp: attesa nella propria istanza con il menu aperto");
        World.Net(z, "ench_pvp:server:action", "join|arena01|9|pistol");
        Ok(z.Last("notify").Contains("Mappa o arma non valida"), "pvp: formato non valido rifiutato");
        World.Net(z, "ench_pvp:server:action", "join|arena01|1|nonarma");
        Ok(z.Last("notify").Contains("Mappa o arma non valida"), "pvp: arma non valida rifiutata");
        Go("pvp", c); World.Run(300);
        World.Net(c, "ench_pvp:server:action", "join|arena14|1|pistol"); World.Run(200);
        World.Net(c, "ench_pvp:server:action", "leave");
        Ok(c.Last("notify").Contains("Uscito dalla coda"), "pvp: si esce dalla coda");
        World.Net(c, "ench_pvp:server:action", "join|arena15|1|pistol");
        Ok(z.Last("notify").Contains("ti aspetta in"), "pvp: chi e' in attesa sa su quale mappa raggiungere l'altro");
        World.Run(300);
        World.Net(c, "ench_pvp:server:action", "select|arena01|1|knife");
        World.Run(300);
        World.Net(z, "ench_pvp:server:action", "join|arena01|1|knife");
        World.Run(1200);
        Ok(c.Bucket == 1600 && z.Bucket == 1600 && z.Menu == "pvp", "pvp: code separate per mappa, select ignorato in coda");
        World.Net(z, "ench_pvp:server:action", "join|arena15|1|knife");
        World.Run(1100);
        Ok(z.Bucket == c.Bucket && z.Bucket >= 50000 && z.Bucket < 50100, "pvp: 1v1 parte quando la coda e' piena, in un'istanza sua");
        Ok(z.Menu == null && c.Menu == null, "pvp: il menu si chiude quando parte la partita");
        Ok(z.Arms == "WEAPON_KNIFE:1" && c.Arms == "WEAPON_PISTOL:72", "pvp: ognuno gioca con l'arma scelta");
        Ok(Math.Abs(z.Pos.Z - 2001f) < 2f && Math.Abs(c.Pos.Z - 2001f) < 2f, "pvp: si compare nell'arena sospesa");
        World.Net(z, "ench_pvp:server:action", "select|arena01|2|carbinerifle");
        World.Net(z, "ench_pvp:server:action", "join|arena01|2|carbinerifle");
        World.Run(600);
        Ok(z.Bucket == c.Bucket && z.Menu == null && z.Last("notify").Contains("Sei già in partita"), "pvp: in partita non si cambia mappa, formato o arma");
        World.Run(3900);
        c.Die(z, "WEAPON_KNIFE");
        World.Run(500);
        Ok(z.Ui.Any(u => u.Contains("Round vinto")) && c.Ui.Any(u => u.Contains("Round perso")), "pvp: eliminato l'avversario si vince il round");
        World.Run(10200);
        Ok(!z.Dead && !c.Dead && z.Arms == "WEAPON_KNIFE:1" && c.Arms == "WEAPON_PISTOL:72", "pvp: il round dopo riparte con la stessa arma");
        c.Die(z, "WEAPON_KNIFE"); World.Run(10200);
        c.Die(z, "WEAPON_KNIFE"); World.Run(8500);
        Ok(z.Bucket == 1600 && c.Bucket == 1600 && z.Menu == "pvp" && c.Menu == "pvp", "pvp: tre round vinti, si torna in attesa col menu");
        Ok(!z.Dead && !c.Dead && z.Arms == "" && c.Arms == "", "pvp: finita la partita si torna senza armi");
        Ok(z.Ui.Any(u => u.Contains("Hai vinto")) && c.Ui.Any(u => u.Contains("Hai perso")), "pvp: vittoria e sconfitta annunciate");

        World.Net(z, "ench_pvp:server:action", "join|arena15|1|pistol|4"); Ok(z.Last("notify").Contains("Mappa o arma non valida"), "pvp: numero di round non previsto rifiutato");
        World.Net(c, "ench_pvp:server:action", "join|arena15|1|pistol|1"); World.Net(z, "ench_pvp:server:action", "join|arena15|1|pistol|5"); World.Run(5500);
        long cashRound = Cash(z); c.Die(z, "WEAPON_PISTOL"); World.Run(500);
        Ok(z.Ui.Last(u => u.Contains("\"action\":\"announce\"")).Contains("Hai vinto") && Cash(z) - cashRound >= 26 && Cash(z) - cashRound < 80, "pvp: i round li decide chi e' entrato per primo (a 1), premio in proporzione (" + (Cash(z) - cashRound) + ")");
        World.Run(8000); Ok(z.Bucket == 1600 && c.Bucket == 1600, "pvp: partita da un round finita");
        Func<Client, int> teamOf = who => who.Ui.Last(u => u.Contains("\"action\":\"announce\"") && (u.Contains("Squadra 1") || u.Contains("Squadra 2"))).Contains("Squadra 1") ? 1 : 2;
        var p4 = World.Join(20, "Piero"); World.Run(4000);
        Go("pvp", b, c, p4);
        Client[] four = { z, b, c, p4 };
        string[] wp2 = { "pistol", "combatpistol", "revolver", "smg" };
        string[] a2 = { "WEAPON_PISTOL:72", "WEAPON_COMBATPISTOL:72", "WEAPON_REVOLVER:24", "WEAPON_SMG:120" };
        for (int i = 0; i < 4; i++) World.Net(four[i], "ench_pvp:server:action", "join|arena16|2|" + wp2[i]);
        World.Run(1300);
        Ok(four.All(x => x.Bucket == four[0].Bucket && x.Bucket >= 50000 && x.Bucket < 50100), "pvp: 2v2 in un'istanza da quattro");
        var w2 = four.Select(teamOf).ToArray();
        Ok(w2.Count(t => t == 1) == 2 && w2.Count(t => t == 2) == 2, "pvp: 2v2 con squadre bilanciate");
        bool okArms2 = true; for (int i = 0; i < 4; i++) okArms2 &= four[i].Arms == a2[i];
        Ok(okArms2, "pvp: 2v2 ognuno con la propria arma");
        var t1 = four.Where(x => teamOf(x) == 1).ToArray(); var t2 = four.Where(x => teamOf(x) == 2).ToArray();
        World.Run(4000);
        Func<Client, Client, bool> stopped = (from, to) => { World.Canceled = false; World.Fire("weaponDamageEvent", null, new object[] { from.Id.ToString(), new System.Collections.Generic.Dictionary<string, object> { { "weaponType", 1L }, { "hitGlobalId", (long)CitizenFX.Core.Native.API.NetworkGetNetworkIdFromEntity(CitizenFX.Core.Native.API.GetPlayerPed(to.Id.ToString())) } } }); return World.Canceled; };
        Ok(!stopped(t1[0], t2[0]) && !stopped(t2[1], t1[1]), "pvp: i colpi agli avversari passano");
        Ok(stopped(t1[0], t1[1]) && stopped(t2[0], t2[1]), "pvp: i colpi ai compagni li ferma il server");
        t2[0].Die(t1[0], "WEAPON_PISTOL");
        World.Run(17500);
        Ok(!t2[0].Dead && t2[0].Arms == "" && t2[0].Pos.Z < 100f, "pvp: eliminato resta fuori dal round anche dopo 15 secondi");
        t2[1].Die(t1[0], "WEAPON_PISTOL");
        World.Run(500);
        Ok(t1[0].Ui.Any(u => u.Contains("Round vinto")) && t2[0].Ui.Any(u => u.Contains("Round perso")), "pvp: 2v2 vinto eliminando tutta la squadra avversaria");
        Go("lobby", t1[0]);
        Ok(new[] { t1[1], t2[0], t2[1] }.All(x => x.Bucket == 1600 && x.Menu == "pvp") && t1[1].Last("notify").Contains("Partita annullata"), "pvp: se uno se ne va la partita si annulla e gli altri tornano in attesa");

        var p5 = World.Join(21, "Paolo"); var p6 = World.Join(22, "Pino"); World.Run(4000);
        Client[] six = { z, b, c, p4, p5, p6 };
        Go("pvp", z, b, c, p4, p5, p6);
        string[] wp3 = { "pistol", "smg", "pumpshotgun", "carbine", "marksman", "knife" };
        string[] a3 = { "WEAPON_PISTOL:72", "WEAPON_SMG:120", "WEAPON_PUMPSHOTGUN:40", "WEAPON_CARBINERIFLE:120", "WEAPON_MARKSMANRIFLE:40", "WEAPON_KNIFE:1" };
        for (int i = 0; i < 6; i++) World.Net(six[i], "ench_pvp:server:action", "join|arena02|3|" + wp3[i]);
        World.Run(1300);
        Ok(six.All(x => x.Bucket == six[0].Bucket && x.Bucket >= 50000 && x.Bucket < 50100), "pvp: 3v3 in un'istanza da sei");
        var w3 = six.Select(teamOf).ToArray();
        Ok(w3.Count(t => t == 1) == 3 && w3.Count(t => t == 2) == 3, "pvp: 3v3 con tre giocatori per squadra");
        bool okArms3 = true; for (int i = 0; i < 6; i++) okArms3 &= six[i].Arms == a3[i];
        Ok(okArms3, "pvp: 3v3 ognuno con la propria arma");
        Ok(six.All(x => Math.Abs(x.Pos.Z - 2001f) < 2f), "pvp: 3v3 tutti nell'arena scelta");
        Go("lobby", six[0]);
        Ok(six.Skip(1).All(x => x.Bucket == 1600 && x.Menu == "pvp"), "pvp: 3v3 annullato se uno esce");
        World.Drop(20, "x"); World.Drop(21, "x"); World.Drop(22, "x"); World.Run(1000);
        Go("lobby", z, b, c);

        // --- PvP Squadre (3v3/4v4/5v5, squadre A/B, mappe in rotazione o votate)
        Ok(Rpc(z, "modes:list").Contains("\"id\":\"pvpsquadre\""), "F5 elenca PvP Squadre");
        var psEx = new Client[7]; string[] psNomi = { "Dante", "Enzo", "Fabio", "Gino", "Ivan", "Luca", "Marco" };
        for (int i = 0; i < 7; i++) psEx[i] = World.Join(30 + i, psNomi[i]);
        World.Run(4500);
        Go("pvpsquadre", z, b, c, psEx[0], psEx[1], psEx[2], psEx[3], psEx[4], psEx[5], psEx[6]);
        Ok(z.Mode == "pvpsquadre" && z.Bucket == 1700 && z.Menu == "pvpsquadre" && z.Ui.Any(u => u.Contains("PvP Squadre") && u.Contains("\"kind\":\"enter\"")), "pvsquadre: si entra con il menu aperto");
        World.Net(z, "ench_pvpsquadre:server:action", "join|2|0|pistol|");
        Ok(z.Last("notify").Contains("Formato, squadra o arma non validi"), "pvsquadre: formato sotto il 3v3 rifiutato");
        Func<Client, string> psTeam = who => who.Ui.Last(u => u.Contains("\"action\":\"announce\"") && (u.Contains("Squadra A") || u.Contains("Squadra B"))).Contains("Squadra A") ? "A" : "B";
        // 1) 3v3 in rotazione automatica: Arena X5
        World.Net(z, "ench_pvpsquadre:server:action", "join|3|0|pistol|");
        World.Net(b, "ench_pvpsquadre:server:action", "join|3|0|smg|");
        World.Net(c, "ench_pvpsquadre:server:action", "join|3|0|knife|");
        World.Run(600);
        Ok(z.Bucket == 1700 && b.Bucket == 1700 && c.Bucket == 1700, "pvsquadre: la squadra A aspetta la B");
        World.Net(psEx[0], "ench_pvpsquadre:server:action", "join|3|1|revolver|");
        World.Net(psEx[1], "ench_pvpsquadre:server:action", "join|3|1|carbine|");
        World.Run(600);
        Ok(psEx[0].Bucket == 1700 && psEx[1].Bucket == 1700, "pvsquadre: con la squadra B incompleta non parte");
        World.Net(psEx[2], "ench_pvpsquadre:server:action", "join|3|1|marksman|");
        World.Run(1200);
        Client[] ps1 = { z, b, c, psEx[0], psEx[1], psEx[2] };
        Ok(ps1.All(x => x.Bucket == ps1[0].Bucket && x.Bucket >= 51000 && x.Bucket < 51100), "pvsquadre: 3v3 parte quando entrambe le squadre sono complete");
        Ok(ps1.All(x => x.Menu == null) && new[] { z, b, c }.All(x => psTeam(x) == "A") && new[] { psEx[0], psEx[1], psEx[2] }.All(x => psTeam(x) == "B"), "pvsquadre: ognuno resta nella squadra scelta (A o B)");
        Ok(z.Arms == "WEAPON_PISTOL:72" && b.Arms == "WEAPON_SMG:120" && c.Arms == "WEAPON_KNIFE:1" && psEx[0].Arms == "WEAPON_REVOLVER:24" && psEx[1].Arms == "WEAPON_CARBINERIFLE:120" && psEx[2].Arms == "WEAPON_MARKSMANRIFLE:40", "pvsquadre: ognuno con la propria arma scelta");
        Ok(Math.Abs(z.Pos.Z - 1310.7f) < 2f && Math.Abs(z.Pos.X + 4029.5f) < 5f && Math.Abs(psEx[0].Pos.X + 3977.5f) < 5f, "pvsquadre: prima mappa in rotazione Arena X5, squadre ai lati opposti");
        Go("lobby", z); Go("pvpsquadre", z);
        // 2) 3v3 in rotazione automatica: Atoll
        World.Net(z, "ench_pvpsquadre:server:action", "join|3|0|pistol|");
        World.Net(b, "ench_pvpsquadre:server:action", "join|3|0|smg|");
        World.Net(c, "ench_pvpsquadre:server:action", "join|3|0|knife|");
        World.Net(psEx[0], "ench_pvpsquadre:server:action", "join|3|1|revolver|");
        World.Net(psEx[1], "ench_pvpsquadre:server:action", "join|3|1|carbine|");
        World.Net(psEx[2], "ench_pvpsquadre:server:action", "join|3|1|marksman|");
        World.Run(1200);
        Ok(ps1.All(x => x.Bucket == ps1[0].Bucket && x.Bucket >= 51000 && x.Bucket < 51100) && Math.Abs(z.Pos.Z - 1260.25f) < 2f && Math.Abs(z.Pos.X + 7271.42f) < 5f, "pvsquadre: seconda mappa in rotazione Atoll");
        Go("lobby", z); Go("pvpsquadre", z);
        // 3) 3v3 con voto: Bazaar
        World.Net(z, "ench_pvpsquadre:server:action", "join|3|0|pistol|v3_bazaar");
        World.Net(b, "ench_pvpsquadre:server:action", "join|3|0|smg|");
        World.Net(c, "ench_pvpsquadre:server:action", "join|3|0|knife|");
        World.Net(psEx[0], "ench_pvpsquadre:server:action", "join|3|1|revolver|");
        World.Net(psEx[1], "ench_pvpsquadre:server:action", "join|3|1|carbine|");
        World.Net(psEx[2], "ench_pvpsquadre:server:action", "join|3|1|marksman|");
        World.Run(1200);
        Ok(ps1.All(x => x.Bucket == ps1[0].Bucket && x.Bucket >= 51000 && x.Bucket < 51100) && Math.Abs(z.Pos.Z - 1260.3f) < 2f && Math.Abs(z.Pos.X + 8972.09f) < 5f, "pvsquadre: la mappa votata Bazaar parte al posto della rotazione");
        Go("lobby", z); Go("pvpsquadre", z);
        // 4) 4v4 con voto: Topside
        Client[] ps4A = { z, b, c, psEx[0] }; Client[] ps4B = { psEx[1], psEx[2], psEx[3], psEx[4] };
        World.Net(z, "ench_pvpsquadre:server:action", "join|4|0|pistol|v3_topside");
        World.Net(b, "ench_pvpsquadre:server:action", "join|4|0|pistol|");
        World.Net(c, "ench_pvpsquadre:server:action", "join|4|0|pistol|");
        World.Net(psEx[0], "ench_pvpsquadre:server:action", "join|4|0|pistol|");
        World.Net(psEx[1], "ench_pvpsquadre:server:action", "join|4|1|pistol|");
        World.Net(psEx[2], "ench_pvpsquadre:server:action", "join|4|1|pistol|");
        World.Net(psEx[3], "ench_pvpsquadre:server:action", "join|4|1|pistol|");
        World.Net(psEx[4], "ench_pvpsquadre:server:action", "join|4|1|pistol|");
        World.Run(1200);
        Client[] ps4All = { z, b, c, psEx[0], psEx[1], psEx[2], psEx[3], psEx[4] };
        Ok(ps4All.All(x => x.Bucket == ps4All[0].Bucket && x.Bucket >= 51000 && x.Bucket < 51100), "pvsquadre: 4v4 in un'istanza da otto");
        Ok(ps4A.All(x => psTeam(x) == "A") && ps4B.All(x => psTeam(x) == "B") && Math.Abs(z.Pos.X + 8912.5f) < 5f && Math.Abs(z.Pos.Z - 1260.3f) < 2f, "pvsquadre: 4v4 ognuno nella sua squadra, mappa Topside");
        Go("lobby", z); Go("pvpsquadre", z);
        // 5) 5v5 in rotazione automatica: dopo Topside si torna ad Arena X5
        Client[] ps5A = { z, b, c, psEx[3], psEx[0] }; Client[] ps5B = { psEx[1], psEx[2], psEx[4], psEx[5], psEx[6] };
        for (int i = 0; i < 5; i++) { World.Net(ps5A[i], "ench_pvpsquadre:server:action", "join|5|0|pistol|"); World.Net(ps5B[i], "ench_pvpsquadre:server:action", "join|5|1|pistol|"); }
        World.Run(1300);
        Client[] ps5All = { z, b, c, psEx[3], psEx[0], psEx[1], psEx[2], psEx[4], psEx[5], psEx[6] };
        Ok(ps5All.All(x => x.Bucket == ps5All[0].Bucket && x.Bucket >= 51000 && x.Bucket < 51100), "pvsquadre: 5v5 in un'istanza da dieci");
        Ok(ps5A.All(x => psTeam(x) == "A") && ps5B.All(x => psTeam(x) == "B"), "pvsquadre: 5v5 cinque per squadra");
        Ok(Math.Abs(z.Pos.Z - 1310.7f) < 2f && Math.Abs(z.Pos.X + 4029.5f) < 5f, "pvsquadre: completata la rotazione si riparte da Arena X5");
        Go("lobby", z);
        Ok(new[] { b, c }.All(x => x.Bucket == 1700 && x.Menu == "pvpsquadre"), "pvsquadre: uscendo la partita si annulla e gli altri tornano in attesa");
        Go("lobby", b, c);
        for (int i = 0; i < 7; i++) World.Drop(30 + i, "x");
        World.Run(1500);

        // --- drift
        int Model(string n) => CitizenFX.Core.Native.API.GetHashKey(n); int Last() => World.Cars[World.Vehicles.Keys.Max()].Model;
        World.Stopped.Add("nexo_auto_m2"); Go("drift", z); World.Run(2000); bool gta = Last() == Model("massacro2"); World.Stopped.Remove("nexo_auto_m2"); Go("lobby", z); World.Run(1000);
        Go("drift", z); World.Run(2000); Ok(gta && Last() == Model("vbmwg87"), "drift: si parte con la Nexo N2, con la Massacro da gara se la risorsa e' spenta");
        Ok(World.Vehicles.Count == 1, "drift: auto creata"); z.Vehicle = 1; World.Run(5000); m0 = Cash(z);
        World.Net(z, "ench_drift:server:chain", 99999999); Ok(Cash(z) - m0 <= 10, "drift: punteggio impossibile limitato"); World.Net(z, "ench_drift:server:chain", 5000); Ok(Cash(z) - m0 <= 10, "drift: invii ravvicinati ignorati");
        ((Delegate)World.Commands["auto"]).DynamicInvoke(1, new System.Collections.Generic.List<object> { "elegy2" }, ""); World.Run(3000); Ok(World.Vehicles.Count == 1 && !z.Dead, "drift: cambio auto, la vecchia sparisce");

        // --- gara nel Drift
        Go("drift", b); World.Run(3000); b.Vehicle = 1; z.Vehicle = 1;
        Rpc(z, "chat:send", "/gara 1"); World.Run(1000); Rpc(b, "chat:send", "/race"); World.Run(1000);
        Ok(z.Last("race").Contains("\"phase\":\"open\"") && b.Last("race").Contains("\"racers\":2"), "gara: aperta e in due");
        World.Run(21000); World.Run(12000); Ok(z.Last("race").Contains("\"phase\":\"run\"") && z.Ui.Any(u => u.Contains("Via!")), "gara: griglia e partenza");
        foreach (var gate in File.ReadAllLines(Path.Combine(World.ResRoot, "ench_drift", "data", "partenze.txt")).Where(l => l.StartsWith("checkpoint|")))
        {
            var g = gate.Split('|')[1].Split(',').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            z.Pos = new Vector3(g[0], g[1], g[2]); World.Run(300);
        }
        Ok(z.Last("race").Contains("\"phase\":\"done\"") && z.Ui.Any(u => u.Contains("Hai vinto")) && b.Last("race").Contains("\"phase\":\"run\""), "gara: il primo arriva e vince, l'altro continua");
        Rpc(b, "chat:send", "/gara esci"); World.Run(2500); Ok(z.Last("race").Contains("\"race\":null") && b.Last("race").Contains("\"race\":null"), "gara: finita, i pannelli spariscono");

        // --- Moto Sprint e Moto Cross
        Func<Client, int> own = who => World.Vehicles.Keys.OrderBy(k => Math.Pow(World.Cars[k].Pos.X - who.Pos.X, 2) + Math.Pow(World.Cars[k].Pos.Y - who.Pos.Y, 2)).First(); // la moto creata dove il pilota e' comparso
        Func<int> bikes = () => World.Vehicles.Keys.Count(k => World.Cars[k].Type == "bike"); // l'auto della prova sopra sparisce quando esce anche l'altro
        Go("moto", z); World.Run(3500);
        Ok(z.Mode == "moto" && bikes() == 1, "moto: ingresso e moto creata come moto"); z.Vehicle = own(z);
        Ok(z.Menu == "motopick" && z.Last("race").Contains("\"phase\":\"choose\"") && z.Ui.Any(u => u.Contains("\"action\":\"motoPick\"") && u.Contains("\"id\":\"moto_ponte\"") && u.Contains("\"id\":\"moto_calafia\"") && u.Contains("\"id\":\"moto_rbring\"") && u.Contains("\"id\":\"moto\"")), "moto sprint: all'ingresso si sceglie tra Osservatorio e Ponte");
        var motos = File.ReadAllLines(Path.Combine(World.ResRoot, "ench_mirage", "data", "mirage.txt")); string[] ids = motos.Where(l => l.StartsWith("[")).Select(l => l.Trim().Trim('[', ']')).ToArray(), models = motos.Where(l => l.StartsWith("modello = ")).Select(l => l.Substring(10).Trim()).ToArray();
        Func<Client, string> model = who => models.FirstOrDefault(x => World.Cars[own(who)].Model == CitizenFX.Core.Native.API.GetHashKey(x));
        Ok(z.Last("motoPick").Contains("\"bike\":\"" + ids[0] + "\"") && ids.Length == 5 && z.Last("motoPick").Contains("\"id\":\"" + ids[4] + "\"") && model(z) == models[0], "moto sprint: cinque moto nel menu, si parte con la prima");
        World.Net(z, "ench_moto:server:bike", models[4]); World.Net(z, "ench_moto:server:bike", "adder"); World.Net(z, "ench_moto:server:bike", (object)null); World.Run(1500);
        Ok(model(z) == models[0], "moto sprint: un modello o un nome inventato non danno niente");
        World.Net(z, "ench_moto:server:bike", ids[1]); World.Run(3500); z.Vehicle = own(z);
        Ok(model(z) == models[1] && bikes() == 1 && z.Menu == "motopick" && z.Last("motoPick").Contains("\"bike\":\"" + ids[1] + "\"") && World.Kvp.Any(k => k.Key.StartsWith("moto_scelta:") && k.Value == ids[1]), "moto sprint: scelta la seconda, una moto sola, menu ancora aperto per la pista");
        World.Net(z, "ench_moto:server:pick", "sconosciuta"); World.Run(500);
        Ok(z.Last("race").Contains("\"phase\":\"choose\"") && z.Menu == "motopick", "moto sprint: pista sconosciuta ignorata");
        World.Net(z, "ench_moto:server:pick", "moto"); World.Run(1500);
        Ok(z.Menu == null && z.Last("race").Contains("\"phase\":\"open\"") && z.Last("race").Contains("\"track\":\"Osservatorio\""), "moto sprint: scelto l'Osservatorio, attesa di 20 secondi");
        Go("moto", b); World.Run(3000); b.Vehicle = own(b);
        Ok(z.Last("race").Contains("\"phase\":\"open\"") && b.Last("race").Contains("\"racers\":2"), "moto: attesa con due piloti, senza comandi");
        World.Run(20000); z.Vehicle = own(z); b.Vehicle = own(b); World.Run(10000);
        Ok(z.Last("race").Contains("\"phase\":\"run\"") && bikes() == 2 && World.Vehicles.Count == 2, "moto: griglia e partenza, una moto a testa");
        World.Net(z, "ench_moto:server:bike", ids[3]); World.Run(1500);
        Ok(model(z) == models[1] && z.Ui.Any(u => u.Contains("prima della partenza")), "moto sprint: in gara la moto non si cambia, e in griglia resta quella scelta");
        Func<string, float[][]> gates = f => File.ReadAllLines(Path.Combine(World.ResRoot, "ench_moto", "data", f)).Where(l => l.StartsWith("checkpoint|")).Select(l => l.Split('|')[1].Split(',').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).ToArray();
        int mine = z.Vehicle; z.Vehicle = 0; var g0 = gates("strada.txt")[0]; z.Pos = new Vector3(g0[0], g0[1], g0[2]); World.Run(500);
        Ok(z.Last("race").Contains("\"checkpoint\":0"), "moto: a piedi il checkpoint non vale"); z.Vehicle = mine; m0 = Cash(z);
        int pickUi = z.Ui.Count; World.Net(z, "ench_moto:server:pick", "moto_ponte"); World.Run(500);
        Ok(z.Last("race").Contains("\"track\":\"Osservatorio\"") && z.Ui.Skip(pickUi).Any(u => u.Contains("già partita")), "moto sprint: in corsa non si cambia pista");
        for (int lap = 0; lap < 3; lap++) foreach (var g in gates("strada.txt")) { z.Pos = new Vector3(g[0], g[1], g[2]); World.Run(300); }
        Ok(z.Last("race").Contains("\"phase\":\"done\"") && z.Ui.Any(u => u.Contains("Hai vinto")) && z.Ui.Any(u => u.Contains("Nuovo record della pista")) && World.Kvp.ContainsKey("record:moto") && Cash(z) >= m0 && b.Last("race").Contains("\"phase\":\"run\""), "moto: tre giri, vittoria e record salvato");
        Ok((World.Bag("global", "nexo_tempi_moto") as string ?? "").Contains("\"nome\":\"" + z.Name + "\"") && World.Kvp.ContainsKey("giri:moto") && !(World.Bag("global", "nexo_tempi_moto") as string).Contains("license"), "moto: il giro migliore va sul cartellone, senza identificativi");
        Go("motocross", b); World.Run(2000); Ok(b.Mode == "motocross" && b.Last("race").Contains("\"racers\":1"), "moto cross: si cambia gara, l'attesa riparte da sola"); World.Run(12000);
        Ok(z.Last("race").Contains("\"phase\":\"choose\"") && z.Menu == "motopick" && z.Ui.Any(u => u.Contains("\"action\":\"motoPick\"") && u.Contains("\"current\":\"\"")), "moto sprint: finita la gara si torna a scegliere la pista");
        World.Net(z, "ench_moto:server:pick", "moto_ponte"); World.Run(1500);
        Ok(z.Menu == null && z.Last("race").Contains("\"phase\":\"open\"") && z.Last("race").Contains("\"track\":\"Ponte\""), "moto sprint: scelto il Ponte, attesa di 20 secondi");
        World.Run(30000); z.Vehicle = own(z); b.Vehicle = own(b);
        Ok(z.Last("race").Contains("\"phase\":\"run\"") && z.Last("race").Contains("\"laps\":1") && z.Last("race").Contains("\"checkpoints\":27") && b.Last("race").Contains("\"phase\":\"run\""), "moto sprint: griglia sul ponte (un giro) mentre il cross è in corsa");
        foreach (var g in gates("ponte.txt")) { z.Pos = new Vector3(g[0], g[1], g[2]); World.Run(300); }
        Ok(z.Last("race").Contains("\"phase\":\"done\"") && World.Kvp.ContainsKey("record:moto_ponte:2") && !World.Kvp.ContainsKey("record:moto_ponte") && ((World.Bag("global", "nexo_tempi_moto_ponte") as string) ?? "").Contains("\"nome\":\"" + z.Name + "\"") && World.Kvp.ContainsKey("record:moto"), "moto sprint: ponte da solo, record e cartellone separati dall'Osservatorio");
        World.Run(12000); World.Net(z, "ench_moto:server:pick", "moto_calafia"); World.Run(31000); z.Vehicle = own(z);
        Ok(z.Last("race").Contains("\"track\":\"Calafia\"") && z.Last("race").Contains("\"phase\":\"run\"") && z.Last("race").Contains("\"checkpoints\":21"), "moto sprint: griglia su Calafia");
        foreach (var g in gates("calafia.txt")) { z.Pos = new Vector3(g[0], g[1], g[2]); World.Run(300); }
        Ok(z.Last("race").Contains("\"phase\":\"done\"") && World.Kvp.ContainsKey("record:moto_calafia") && World.Kvp.ContainsKey("record:moto_ponte:2"), "moto sprint: Calafia finita, record a parte");
        World.Run(12000); World.Net(z, "ench_moto:server:pick", "moto_rbring"); World.Run(31000); z.Vehicle = own(z);
        Ok(z.Last("race").Contains("\"track\":\"RB Ring\"") && z.Last("race").Contains("\"phase\":\"run\"") && z.Last("race").Contains("\"laps\":2") && z.Last("race").Contains("\"checkpoints\":30"), "moto sprint: griglia su RB Ring (due giri)");
        for (int lap = 0; lap < 2; lap++) foreach (var g in gates("rbring.txt")) { z.Pos = new Vector3(g[0], g[1], g[2]); World.Run(300); }
        Ok(z.Last("race").Contains("\"phase\":\"done\"") && World.Kvp.ContainsKey("record:moto_rbring") && !World.Kvp.ContainsKey("record:moto_rbring:1") && ((World.Bag("global", "nexo_tempi_moto_rbring") as string) ?? "").Contains("\"nome\":\"" + z.Name + "\""), "moto sprint: RB Ring finito, record e cartellone a parte");
        World.Net(z, "ench_mirage:server:gear", z.Vehicle, 3); bool gearOk = World.Bags.TryGetValue("entity:" + z.Vehicle + "/nexo_marcia", out var g3) && (int)g3 == 3;
        World.Net(b, "ench_mirage:server:gear", z.Vehicle, 5); World.Net(z, "ench_mirage:server:gear", z.Vehicle, 99); World.Net(z, "ench_mirage:server:gear", "x", null);
        Ok(gearOk && (int)World.Bags["entity:" + z.Vehicle + "/nexo_marcia"] == 3, "mirage: la marcia la cambia solo chi guida, valori strani ignorati");
        World.Net(b, "ench_moto:server:reset"); World.Run(2000); b.Vehicle = own(b);
        for (int lap = 0; lap < 3; lap++) foreach (var g in gates("cross.txt")) { b.Pos = new Vector3(g[0], g[1], g[2]); World.Run(300); }
        Ok(b.Last("race").Contains("\"phase\":\"done\"") && World.Kvp.ContainsKey("record:motocross") && World.Vehicles.Count == 2, "moto cross: da soli si finisce contro il record, il reset non lascia moto in giro");
        z.Vehicle = own(z); b.Vehicle = own(b); World.Net(b, "ench_mirage:server:gear", b.Vehicle, 4);
        Ok(!World.Bags.ContainsKey("entity:" + b.Vehicle + "/nexo_marcia"), "mirage: sulla moto da cross le marce non valgono");
        Go("lobby", z, b); World.Run(1500); Ok(World.Vehicles.Count == 0 && z.Last("race").Contains("\"race\":null"), "moto: uscendo spariscono moto e pannello");
        Go("drift", z, b); World.Run(2500);

        // --- gang war
        Func<string, int[]> cars = t => World.Cars.Where(x => x.Value.Type == t && World.Vehicles.ContainsKey(x.Key) && x.Value.Health > 0).Select(x => x.Key).ToArray();
        Func<Vector3, float, int[]> peds = (at, r) => cars("ped").Where(x => { var q = World.Cars[x].Pos; return Math.Sqrt((q.X - at.X) * (q.X - at.X) + (q.Y - at.Y) * (q.Y - at.Y)) < r; }).ToArray();
        Vector3 viola = new Vector3(105, -1941, 21), verdi = new Vector3(-143, -1640, 32), rossi = new Vector3(490, -1760, 28), via = new Vector3(105, -3500, 21);
        Go("gangwar", z, b); z.Vehicle = b.Vehicle = 0; World.Run(3000);
        Ok(z.Pos.X == 93f && b.Pos.X == -153f && z.Last("gangPick").Contains("\"mine\":0") && z.Last("gangPick").Contains("Chamberlain Hills"), "gang war: ognuno nella banda con meno gente, menu della scelta pronto");
        Ok(cars("automobile").Length == 6 && cars("automobile").Count(x => World.Cars[x].Color1 == 145) == 3 && cars("automobile").Count(x => World.Cars[x].Color1 == 53) == 3 && cars("automobile").All(x => World.Cars[x].Bucket == z.Bucket), "gang war: tre auto del colore della banda in ogni base abitata");
        World.Run(4000); Ok(peds(z.Pos, 4f).Length >= 3 && peds(viola, 60f).Length == 13 && peds(verdi, 60f).Length == 13 && peds(rossi, 60f).Length == 0, "gang war: tre uomini a testa, dieci di guardia in ogni zona con qualcuno vicino");
        World.Net(b, "ench_gangwar:server:pick", 9); World.Net(b, "ench_gangwar:server:pick", 2); World.Run(3000); Ok(b.Pos.X == 489.5f && z.Last("gangPick").Contains("Rancho"), "gang war: scelta la banda si riparte dalla sua zona");
        World.Run(5000); Ok(peds(rossi, 60f).Length == 13 && cars("automobile").Count(x => World.Cars[x].Color1 == 27) == 3 && cars("automobile").Count(x => World.Cars[x].Color1 == 53) == 0, "gang war: con la banda cambiano uomini e auto");
        World.Net(b, "ench_gangwar:server:pick", 1); World.Run(9000); Ok(b.Pos.X == -153f && peds(verdi, 60f).Length == 13, "gang war: si puo' cambiare ancora");
        int first = cars("automobile").First(x => World.Cars[x].Color1 == 145); World.Cars[first].Pos = new Vector3(300, -1700, 29); World.Run(10000); int few = cars("automobile").Count(x => World.Cars[x].Color1 == 145); World.Run(25000);
        Ok(few == 3 && cars("automobile").Count(x => World.Cars[x].Color1 == 145) == 4, "gang war: presa un'auto, dopo mezzo minuto ce n'e' un'altra"); World.Run(120000); Ok(!World.Vehicles.ContainsKey(first), "gang war: l'auto abbandonata si toglie");
        int man = peds(z.Pos, 4f).First(x => x > 0 && World.Cars[x].Model != 0 && Math.Abs(World.Cars[x].Pos.Z - 20.1f) < 0.01f); World.Cars[man].Health = 0; World.Cars[man].Killer = b.Id; World.Run(2000);
        Ok(z.Last("match").Contains("Verdi 1") && !World.Vehicles.Keys.Where(x => World.Cars[x].Type == "ped" && World.Cars[x].Health > 0).Contains(man), "gang war: ucciso uno dei miei uomini, punto a chi e' stato"); World.Run(70000); Ok(peds(z.Pos, 4f).Length >= 3, "gang war: alla base i miei uomini tornano al completo");
        Ok(Rpc(z, "gangwar:car", "rhino").Contains("False"), "gang war: solo le auto in elenco"); World.Run(600); int had = cars("automobile").Length;
        Ok(Rpc(z, "gangwar:car", "baller").Contains("True") && cars("automobile").Length == had, "gang war: l'auto aspetta il punto strada"); World.Net(z, "ench_gangwar:server:carSpot", 5000f, 5000f, 30f, 0f);
        Ok(cars("automobile").Length == had, "gang war: punto strada lontano rifiutato"); World.Run(600); Rpc(z, "gangwar:car", "baller"); World.Net(z, "ench_gangwar:server:carSpot", z.Pos.X + 10f, z.Pos.Y, z.Pos.Z, 90f);
        Ok(cars("automobile").Length == had + 1, "gang war: auto dal telefono"); World.Net(z, "ench_gangwar:server:carSpot", z.Pos.X + 10f, z.Pos.Y, z.Pos.Z, 90f); Ok(cars("automobile").Length == had + 1, "gang war: senza richiesta niente auto"); World.Run(600);
        Ok(Rpc(z, "gangwar:car", "sultan").Contains("False"), "gang war: una ogni 30 secondi"); z.Vehicle = 0;
        // assalto a Rancho, difesa solo dai suoi NPC
        Func<int[]> gang = () => peds(rossi, 60f); b.Pos = via; z.Pos = new Vector3(490, -1900, 28); World.Run(6000); Ok(gang().Length == 10, "bande: dieci NPC quando ci si avvicina a Rancho");
        z.Pos = rossi; World.Run(25000); Ok(!z.Ui.Any(u => u.Contains("conquistano Rancho")) && z.Last("match").Contains("\"state\":\"gang\"") && z.Last("match").Contains("\"gang\":\"Rossi\"") && z.Last("match").Contains("\"total\":10,\"killed\":0"), "bande: finche' sono vivi la zona non si prende");
        World.Net(b, "ench_gangwar:server:seen", "1,x,99999999999,1:2:3,5:7"); World.Net(b, "ench_gangwar:server:shot", "x");
        foreach (int one in gang().Take(4)) { World.Cars[one].Health = 0; World.Cars[one].Killer = z.Id; } World.Run(2000);
        Ok(z.Last("match").Contains("\"killed\":4,\"mine\":4") && z.Last("match").Contains("Viola 4"), "bande: uccisi e punti contati");
        World.Run(8000); Ok(gang().Length == 6, "bande: i corpi si tolgono, i morti non tornano");
        z.Pos = via; World.Run(20000); Ok(gang().Length == 0, "bande: lontano da tutti spariscono"); z.Pos = rossi; World.Run(6000); Ok(gang().Length == 6, "bande: chi torna subito ritrova solo quelli rimasti");
        int before = gang().Max(); World.Run(95000); Ok(gang().Length == 6 && gang().Min() > before, "bande: se nessuno li trova scendono vicino al centro"); World.Run(5000);
        foreach (int one in gang()) World.Cars[one].Health = 0; World.Run(2000); Ok(z.Ui.Any(u => u.Contains("Rossi eliminati")), "bande: avviso quando sono tutti a terra");
        m0 = Cash(z); World.Run(23000); Ok(z.Ui.Any(u => u.Contains("Viola conquistano Rancho")) && Cash(z) >= m0, "gang war: zona conquistata"); int pts = z.Ui.Count; World.Run(30000); Ok(!z.Last("match").Contains("Viola 4 "), "gang war: la zona presa da' punti");
        World.Run(180000); Ok(gang().Length == 0 && z.Last("match").Contains("\"state\":\"held\""), "bande: non tornano con un nemico in zona"); z.Pos = via; World.Run(3000); Ok(z.Ui.Any(u => u.Contains("i Rossi si sono ripresi la zona")), "bande: dopo tre minuti si riprendono la zona vuota");
        // la zona di casa: presa dagli altri, ripresa dai suoi, e i difensori tornano
        b.Pos = verdi; World.Run(6000); var home = peds(verdi, 60f).Length; z.Pos = verdi; b.Pos = via; World.Run(6000); foreach (int one in peds(verdi, 60f)) { World.Cars[one].Health = 0; World.Cars[one].Killer = z.Id; } World.Run(25000);
        Ok(home >= 10 && z.Ui.Any(u => u.Contains("Viola conquistano Chamberlain Hills")), "gang war: si prende anche la zona di un'altra banda con giocatori"); z.Pos = via; b.Pos = verdi; World.Run(12000); Ok(b.Last("match").Contains("\"state\":\"take\""), "gang war: i suoi la riprendono"); World.Run(12000);
        Ok(b.Ui.Any(u => u.Contains("Verdi conquistano Chamberlain Hills")), "gang war: zona ripresa"); World.Run(40000); Ok(peds(verdi, 60f).Length >= 10, "gang war: ripresa la zona, i difensori tornano");
        z.Pos = rossi; World.Run(6000); foreach (int one in gang()) { World.Cars[one].Health = 0; World.Cars[one].Killer = z.Id; }
        World.Run(1000 * 60 * 25); Ok(z.Ui.Any(u => u.Contains("Vincono i")), "gang war: si arriva a fine partita");
        Go("lobby", z, b); World.Run(3000); Ok(cars("ped").Length == 0 && cars("automobile").Length == 0, "gang war: usciti tutti, niente NPC e auto in giro"); Go("drift", z, b); World.Run(1500); z.Vehicle = b.Vehicle = 0;

        // --- RP e negozio
        World.Admins.Clear(); int k0 = N(z, "kills"), x0 = N(b, "deaths"); Go("rpfull", z, b); World.Run(1000); Ok(z.Mode == "rpfull" && z.Bucket == 0 && z.Pos.X == 195.2f, "RP: si compare all'arrivo");
        int skinUi = z.Ui.Count; Rpc(z, "chat:send", "/skin", 0); Ok(!z.Studio && z.Ui.Skip(skinUi).Any(u => u.Contains("solo nella lobby")), "skin: /skin fuori dalla lobby rifiutato");
        Ok(z.Rpc("shop:buy", "water", 1).Contains("Vai in un negozio"), "RP: lontano dal negozio non si compra"); z.Pos = new Vector3(26, -1346, 29.5f); World.Run(1000); m0 = Cash(z) + Convert.ToInt64(World.Bag("player:1", "bank"));
        Ok(z.Rpc("shop:buy", "water", 2).Contains("True") && Cash(z) + Convert.ToInt64(World.Bag("player:1", "bank")) == m0 - 2, "RP: comprato in negozio al prezzo del Full"); World.Run(1000);
        Ok(new[] { "phone", "x", "" }.All(i => { World.Run(400); return z.Rpc("shop:buy", i, 1).Contains("False"); }) && new long[] { 0, -5, 21 }.All(n => { World.Run(400); return z.Rpc("shop:buy", "water", n).Contains("False"); }), "negozio: articoli e quantità non validi rifiutati");
        World.Run(1000); ((Delegate)World.Commands["soldi"]).DynamicInvoke(0, new System.Collections.Generic.List<object> { "1", "10000" }, ""); z.Pos = new Vector3(-662.0f, -935.3f, 21.8f); World.Run(1100); Ok(z.Rpc("armory:buy", "knife", 1).Contains("True"), "RP: coltello comprato in armeria");
        World.Run(500); string bagz = z.Rpc("inv:get"); int ks = -1; for (int i = 0; i < 12 && ks < 0; i++) { World.Run(300); var r = z.Rpc("inv:use", "", i); if (z.Arms.StartsWith("WEAPON_KNIFE")) ks = i; } Ok(ks >= 0 && bagz.Contains("knife"), "RP: arma impugnata dall'inventario");
        World.Run(2500); z.Vehicle = 0; Ok(z.Rpc("rp:rent").Contains("True"), "RP: noleggio auto"); World.Run(1000); z.Vehicle = 0; m0 = Cash(z); z.Die(b, "WEAPON_KNIFE"); World.Run(23000); Ok(z.Dead && Cash(z) == m0, "Full RP: 30 secondi a terra, conto ancora da pagare"); World.Run(12000); Ok(!z.Dead && z.Pos.X == 298.6f && Cash(z) == m0 - m0 / 2 && !z.Rpc("inv:get").Contains("knife"), "Full RP: ospedale = meta' dei contanti e armi perse");
        z.Pos = new Vector3(500, 600, 70); Go("rpsemi", z); Ok(z.Bucket == 610 && z.Pos.X == 195.2f, "Semi RP: città separata"); Go("rpfull", z); Ok(z.Pos.X == 500f, "RP: si torna dove si era rimasti"); World.Drop(1, "x"); World.Run(1000); z = World.Join(1, "Nico"); World.Run(2000); Go("rpfull", z); Ok(z.Pos.X == 500f, "RP: posizione salvata anche dopo l'uscita");
        z.Pos = new Vector3(0, 10, 70); b.Pos = new Vector3(5, 10, 70); int bn = b.Ui.Count; World.Run(1000); z.Rpc("chat:send", "ciao vicino"); Ok(b.Ui.Skip(bn).Any(u => u.Contains("ciao vicino") && u.Contains("Prova Nico")), "RP: chat vicina col nome del personaggio"); b.Pos = new Vector3(200, 10, 70); bn = b.Ui.Count; World.Run(1000); z.Rpc("chat:send", "sottovoce"); World.Run(1000); z.Rpc("chat:send", "//a tutti"); Ok(!b.Ui.Skip(bn).Any(u => u.Contains("sottovoce")) && b.Ui.Skip(bn).Any(u => u.Contains("a tutti")), "RP: da lontano si sente solo //");
        World.Run(1000 * 60 * 100); Ok(N(z, "water") == 0 && World.Clients.Values.All(x => x.Mode.StartsWith("rp") || !x.Dead), "RP: dopo cento minuti senza bere la sete e' a zero"); z.Health = 200; b.Health = 200; Go("lobby", z, b); World.Run(1000 * 60 * 20); Ok(z.Health == 130, "lobby: fame e sete non uccidono");
        World.Admins.Add("1"); World.Run(4000); Go("lobby", z); ((Delegate)World.Commands["schermo"]).DynamicInvoke(1, new System.Collections.Generic.List<object> { "12" }, ""); Ok(((string)World.Bag("global", "ench_screens")).Contains("|12|2.5"), "maxischermo: piazzato dall'admin"); World.Admins.Clear();
        World.Net(z, "ench_core:l:xp", "", 1, 99999, "x", true, 0); World.Net(z, "ench_core:l:deathCost", "", 2, 100, 100, true); Ok(N(z, "xp") < 9999, "esperienza: eventi interni chiusi ai client");

        // --- lavori
        Func<Client, string, string, long, string> J = (x, n, s, k) => { World.Run(1600); return x.Rpc(n, s, k); };
        Func<Client, string> last = x => x.Ui.LastOrDefault(u => u.Contains("\"match\"") ) ?? ""; Action<string, string, string> hire = (i, n, g) => ((Delegate)World.Commands["lavoro"]).DynamicInvoke(0, new System.Collections.Generic.List<object> { i, n, g }, "");
        Ok(J(z, "jobs:take", "corriere", 0).Contains("solo nel Full RP"), "lavori: solo nell'RP"); Go("rpfull", z, b); World.Run(1000);
        World.Convars["ench_food_minutes"] = World.Convars["ench_water_minutes"] = "100000"; z.Die(null, "WEAPON_KNIFE"); b.Die(null, "WEAPON_KNIFE"); World.Run(40000); // fame e sete ferme: qui si provano i lavori
        string jl = J(z, "jobs:list", "", 0); Ok(new[] { "corriere", "netturbino", "taxi", "meccanico", "medico", "police" }.All(i => jl.Contains("\"id\":\"" + i + "\"")) && !World.Logs.Any(l => l.Contains("lavori.cfg:")), "lavori: i 6 lavori letti dal file senza errori");
        z.Pos = new Vector3(500, 600, 70); Ok(J(z, "jobs:take", "corriere", 0).Contains("centro impiego") , "lavori: lontano dal centro non si viene assunti"); z.Pos = new Vector3(-265, -963, 31);
        Ok(J(z, "jobs:take", "medico", 0).Contains("Primario") && J(z, "jobs:take", "xx", 0).Contains("False") && J(z, "jobs:take", "corriere", 0).Contains("True") && (string)World.Bag("player:1", "job") == "corriere", "lavori: assunto corriere, il medico solo su invito");
        Ok(J(z, "jobs:duty", "", 0).Contains("in sede"), "lavori: il turno parte solo in sede"); z.Pos = new Vector3(79, 112, 81); int veh0 = World.Vehicles.Count; World.Run(4000); Ok(J(z, "jobs:duty", "", 0).Contains("True") && World.Vehicles.Count == veh0 + 1 && (bool)World.Bag("player:1", "duty"), "lavori: turno iniziato con il furgone");
        m0 = Cash(z); World.Net(z, "ench_jobs:server:done", z.StepId); World.Net(z, "ench_jobs:server:done", 99999); Ok(Cash(z) == m0, "lavori: compito da lontano rifiutato"); z.Pos = z.Step; World.Net(z, "ench_jobs:server:done", z.StepId); Ok(Cash(z) == m0, "lavori: arrivo impossibile (troppo veloce) rifiutato");
        int uiJob = z.Ui.Count; for (int i = 0; i < 5; i++) { z.Pos = z.Step; World.Run(120000); int st = z.StepId; World.Net(z, "ench_jobs:server:done", st); World.Net(z, "ench_jobs:server:done", st); } long prize = z.Ui.Skip(uiJob).Sum(u => { var p = System.Text.RegularExpressions.Regex.Match(u, "\"sub\":\"Premio \\$(\\d+)\""); return p.Success ? long.Parse(p.Groups[1].Value) : 0; }); // se intanto sale di livello arriva anche quel premio
        Ok(Cash(z) == m0 + 5 * 12 + 30 + prize && N(z, "jobdone") == 5 && last(z).Contains("Torna in sede"), "lavori: 5 consegne pagate una volta sola, piu' uno stipendio");
        z.Pos = z.Step; World.Run(120000); World.Net(z, "ench_jobs:server:done", z.StepId); Ok(Cash(z) >= m0 + 5 * 12 + 30 + 20 && last(z).Contains("1 di 5"), "lavori: giro chiuso con premio, riparte il prossimo");
        for (int i = 0; i < 26; i++) { z.Pos = z.Step; World.Run(120000); World.Net(z, "ench_jobs:server:done", z.StepId); } Ok(N(z, "jobgrade") == 1 && z.Ui.Any(u => u.Contains("Promozione: Corriere")), "lavori: promosso dopo 25 consegne");
        J(z, "jobs:duty", "", 0); Ok(!(bool)World.Bag("player:1", "duty") && World.Vehicles.Count == veh0, "lavori: fine turno, furgone ritirato"); World.Drop(1, "x"); World.Run(1000); z = World.Join(1, "Nico"); World.Run(2000); Ok((string)World.Bag("player:1", "job") == "corriere" && N(z, "jobgrade") == 1, "lavori: lavoro e grado salvati");
        World.Net(z, "ench_core:l:job", "", 1, "medico", 2, 0); World.Net(z, "ench_core:l:wage", "", 1, 5000, "x"); World.Net(z, "ench_rp:l:revive", "", 1); World.Net(z, "nexo:jobChanged", 1, "medico", 2); Ok((string)World.Bag("player:1", "job") == "corriere", "lavori: eventi interni chiusi ai client");
        // taxi, e poi medico che rialza un giocatore
        Go("rpfull", z, b); World.Run(1000); hire("1", "taxi", "0"); z.Pos = new Vector3(903, -170, 74); World.Run(6000); J(z, "jobs:duty", "", 0); m0 = Cash(z); z.Vehicle = 0; z.Pos = z.Step; World.Run(120000); World.Net(z, "ench_jobs:server:done", z.StepId); Ok(last(z).Contains("prendere il cliente"), "taxi: senza l'auto di servizio il cliente non sale"); z.Vehicle = World.Vehicles.Keys.Max(); World.Net(z, "ench_jobs:server:done", z.StepId); Ok(last(z).Contains("destinazione") && Cash(z) == m0, "taxi: cliente a bordo"); z.Pos = z.Step; World.Run(120000); World.Net(z, "ench_jobs:server:done", z.StepId); Ok(Cash(z) > m0 + 12 && last(z).Contains("prendere il cliente"), "taxi: corsa pagata a chilometri (" + (Cash(z) - m0) + ")"); z.Vehicle = 0;
        hire("1", "medico", "2"); Ok(!(bool)World.Bag("player:1", "duty"), "lavori: cambiando lavoro il turno finisce"); z.Pos = new Vector3(298, -584, 43); World.Run(6000); J(z, "jobs:duty", "", 0); b.Pos = new Vector3(300, -580, 43); m0 = Cash(b); b.Die(null, "WEAPON_KNIFE"); World.Run(3000); Ok(z.Ui.Any(u => u.Contains("Giocatore a terra")), "medico: avvisato"); World.Net(z, "ench_jobs:server:revive", 2); World.Run(2000); Ok(!b.Dead && b.Pos.X == 300 && Cash(b) == m0, "medico: paziente in piedi sul posto e senza conto"); b.Die(null, "WEAPON_KNIFE"); World.Run(29000); Ok(b.Dead && Cash(b) == m0, "medico: il vecchio timer non vale per la caduta dopo"); World.Run(4000); Ok(!b.Dead && Cash(b) == m0 - m0 / 2, "medico: se non arriva nessuno, ospedale");
        World.Run(2000); b.Pos = z.Pos; hire("2", "nessuno", "0"); Ok(J(z, "jobs:staff", "hire", 2).Contains("True") && (string)World.Bag("player:2", "job") == "medico" && J(z, "jobs:staff", "up", 2).Contains("True") && N(b, "jobgrade") == 1 && J(b, "jobs:staff", "fire", 1).Contains("False") && J(z, "jobs:staff", "fire", 2).Contains("True") && (string)World.Bag("player:2", "job") == "", "capo: assume, promuove e licenzia");
        World.Run(1000); int nn = b.Ui.Count; z.Rpc("chat:send", "/l turno alle 21"); Ok(!b.Ui.Skip(nn).Any(u => u.Contains("turno alle 21")) && z.Last("chat").Contains("\"kind\":\"job\""), "chat: /l arriva solo ai colleghi");
        // --- exports per script di altri
        Func<string, Fn> ex = n => { Delegate got = null; World.Fire("__cfx_export_ench_core_" + n, null, new object[] { new CallbackDelegate(x => { got = (Delegate)x[0]; return null; }) }); return new Fn { D = got }; };
        m0 = Cash(z); Ok((bool)ex("AddMoney").DynamicInvoke(1, "cash", 250) && Cash(z) == m0 + 250 && !(bool)ex("RemoveMoney").DynamicInvoke(1, "cash", 99999999) && !(bool)ex("AddMoney").DynamicInvoke(77, "cash", 5) && !(bool)ex("AddMoney").DynamicInvoke(1, "oro", 5), "exports: soldi");
        Ok((bool)ex("AddItem").DynamicInvoke(1, "snack", 2L) && (int)ex("GetItemCount").DynamicInvoke(1, "snack") >= 2 && (bool)ex("RemoveItem").DynamicInvoke(1, "snack", 2) && !(bool)ex("RemoveItem").DynamicInvoke(1, "snack", 500) && ((System.Collections.Generic.IDictionary<string, object>)ex("GetPlayer").DynamicInvoke(1))["job"] as string == "medico", "exports: oggetti e dati del giocatore");
        bool leak = false; World.Net(z, "__cfx_export_ench_core_AddMoney", new CallbackDelegate(x => { leak = true; return null; })); Ok(!leak, "exports: chiusi ai client"); 
        // --- porta per gli altri script (ench_bridge finto)
        Go("lobby", z, b); World.Heard.Clear(); Go("rpfull", z, b); World.Run(1500); Func<int, System.Collections.Generic.IDictionary<string, object>> info = i => (System.Collections.Generic.IDictionary<string, object>)ex("GetPlayer").DynamicInvoke(i);
        string cz = (string)info(1)["cid"]; Ok(System.Text.RegularExpressions.Regex.IsMatch(cz, "^[A-Z]{3}[0-9]{5}$") && cz != (string)info(2)["cid"] && (string)info(1)["first"] == "Prova" && (string)info(1)["last"] == "Nico" && World.Heard.Contains("nexo:playerLoaded 1") && (bool)info(1)["city"], "api: codice personaggio, nome e cognome, ingresso in città annunciato");
        World.Heard.Clear(); m0 = Cash(z); Ok((bool)ex("SetMoney").DynamicInvoke(1, "cash", 777, "prova") && Cash(z) == 777 && World.Heard.Contains("nexo:moneyChanged 1 cash " + (777 - m0) + " 777 prova") && !(bool)ex("SetMoney").DynamicInvoke(1, "cash", -1) && !(bool)ex("SetMoney").DynamicInvoke(1, "x", 5), "api: soldi impostati e annunciati una volta");
        Ok((bool)ex("RegisterItem").DynamicInvoke("grimaldello", "Grimaldello", 160, 0, true, "Apre le serrature") && (bool)ex("SetUsable").DynamicInvoke("grimaldello") && (bool)ex("AddItem").DynamicInvoke(1, "grimaldello", 2) && (bool)ex("AddItem").DynamicInvoke(1, "grimaldello", 1, "{\"serial\":\"A.1;|%\"}") && (int)ex("GetItemCount").DynamicInvoke(1, "grimaldello") == 3 && World.Heard.Contains("nexo:itemChanged 1 grimaldello 3 1"), "api: oggetto nuovo registrato, con dati propri");
        string bj = z.Rpc("inv:get"); Ok(bj.Contains("\"label\":\"Grimaldello\"") , "borsa: gli oggetti degli altri script hanno il loro nome"); int lp = Convert.ToInt32(((System.Collections.Generic.List<object>)ex("GetItems").DynamicInvoke(1)).Cast<System.Collections.Generic.IDictionary<string, object>>().First(i => (string)i["name"] == "grimaldello" && i["meta"] != null)["slot"]);
        World.Heard.Clear(); World.Run(1000); z.Rpc("inv:use", "", lp - 1); Ok(World.Heard.Any(h => h.StartsWith("nexo:useItem 1 grimaldello " + lp + " {\"serial\"")) && (int)ex("GetItemCount").DynamicInvoke(1, "grimaldello") == 3, "borsa: l'uso passa allo script che ha registrato l'oggetto");
        Ok((bool)ex("AddItem").DynamicInvoke(1, "WEAPON_SMG", 1) && (int)ex("GetItemCount").DynamicInvoke(1, "weapon_smg") == 1 && !(bool)ex("AddItem").DynamicInvoke(1, "nonesiste", 1) && !(bool)ex("AddItem").DynamicInvoke(1, "water", -3) && !(bool)ex("RemoveItem").DynamicInvoke(1, "lockpick", 1, null, 39), "api: armi di altri script, quantità e posti sbagliati rifiutati");
        ex("SetExtra").DynamicInvoke(1, "{\"a\":\"x|y;z.%\\n\"}"); ex("SetJob").DynamicInvoke(1, "esterno", 3); Ok((bool)ex("SetDuty").DynamicInvoke(1, true) && (bool)World.Bag("player:1", "duty") && J(z, "jobs:list", "", 0).Contains("\"job\":null"), "api: lavoro di un altro script, turno compreso");
        World.Run(1000); ((Delegate)World.Commands["salva"]).DynamicInvoke(0, new System.Collections.Generic.List<object>(), ""); World.Heard.Clear(); World.Drop(1, "x"); Ok(World.Heard.Contains("nexo:playerUnloaded 1 True"), "api: uscita annunciata"); Ok((bool)ex("AddMoneyOffline").DynamicInvoke(cz, "bank", 100) && !(bool)ex("AddMoneyOffline").DynamicInvoke("XXX00000", "bank", 100) && !(bool)ex("AddMoneyOffline").DynamicInvoke(cz, "bank", -999999999), "api: soldi a chi non è collegato");
        World.Run(1000); z = World.Join(1, "Nico"); World.Run(2000); Ok((string)info(1)["cid"] == cz && (string)info(1)["extra"] == "{\"a\":\"x|y;z.%\\n\"}" && (string)info(1)["job"] == "esterno" && !(bool)info(1)["duty"] && (int)ex("GetItemCount").DynamicInvoke(1, "grimaldello") == 3 && z.Rpc("inv:get").Contains("Grimaldello"), "api: codice, dati extra, lavoro e oggetti ritrovati al rientro");
        World.Convars["ench_rp_death"] = "0"; Go("rpfull", z); World.Run(1500); World.Heard.Clear(); z.Die(null, "WEAPON_KNIFE"); World.Run(60000); Ok(z.Dead && !(bool)info(1)["alive"] && World.Heard.Any(h => h.StartsWith("nexo:playerDown 1")), "morte gestita da altri: nessun ospedale nostro"); z.Dead = false; z.Health = 200; World.Run(3000); Ok((bool)info(1)["alive"] && World.Heard.Contains("nexo:playerUp 1"), "morte gestita da altri: rialzato, il server se ne accorge"); World.Convars.Remove("ench_rp_death");
        World.Convars["ench_inventory_active"] = "qs-inventory"; World.Run(1000); Ok(z.Rpc("inv:get").Contains("False") && (bool)ex("AddItem").DynamicInvoke(1, "water", 2) && World.Heard.Last().StartsWith("bridge AddItem 1 water 2") && !(bool)ex("AddItem").DynamicInvoke(1, "nonesiste", 1), "inventario di altri: le aggiunte passano dal ponte"); World.Convars.Remove("ench_inventory_active"); ex("SetJob").DynamicInvoke(1, "", 0);
        Go("lobby", z, b); World.Run(3000); World.Convars.Remove("ench_food_minutes"); World.Convars.Remove("ench_water_minutes");

        // --- depositi, bauli, cruscotti
        b.Pos = z.Pos = new Vector3(0, 0, 30); Go("lobby", z, b); Go("rpfull", z, b); World.Run(1000); b.Pos = z.Pos = new Vector3(0, 0, 30); z.Vehicle = b.Vehicle = 0;
        Func<Client, string, string> P = (x, s) => { World.Run(400); return x.Rpc("inv:put", s); }; Action<Client, string, object[]> E = (x, e, v) => { World.Run(400); x.Menu = null; World.Net(x, e, v); };
        Func<int, string, int> have = (i, n) => (int)ex("GetItemCount").DynamicInvoke(i, n); Func<string, string, int> inBox = (k, n) => ((System.Collections.Generic.List<object>)ex("GetStash").DynamicInvoke(k) ?? new System.Collections.Generic.List<object>()).Cast<System.Collections.Generic.IDictionary<string, object>>().Where(i => (string)i["name"] == n).Sum(i => Convert.ToInt32(i["count"]));
        Func<Client, string, int> slot = (x, n) => { var l = ((System.Collections.Generic.List<object>)ex("GetItems").DynamicInvoke(x.Id)).Cast<System.Collections.Generic.IDictionary<string, object>>().FirstOrDefault(i => (string)i["name"] == n); return l == null ? -1 : Convert.ToInt32(l["slot"]) - 1; };
        ex("ClearItems").DynamicInvoke(1, "phone"); ex("ClearItems").DynamicInvoke(2, "phone"); ex("AddItem").DynamicInvoke(1, "water", 10); ex("AddItem").DynamicInvoke(1, "knife", 1); World.Heard.Clear();
        E(z, "ench_core:server:deposit", new object[0]); Ok(z.Menu == null && z.Last("notify").Contains("Vai a un deposito") && P(z, "b|" + slot(z, "water") + "|s|0|1|water").Contains("False"), "deposito: da lontano non si apre e non si sposta niente");
        z.Pos = new Vector3(150, -1040, 29); E(z, "ench_core:server:deposit", new object[0]); Ok(z.Menu == "inventory" && z.Rpc("inv:get").Contains("\"box\":{\"label\":\"Deposito personale\""), "deposito: aperto accanto alla borsa");
        Ok(P(z, "b|" + slot(z, "water") + "|s|3|4|water").Contains("True") && have(1, "water") == 6 && inBox("cid:" + cz, "water") == 4 && World.Heard.Contains("nexo:stashMoved 1 cid:" + cz + " water 4") && World.Heard.Contains("nexo:itemChanged 1 water 6 -4"), "deposito: spostati 4 pezzi su 10, avvisi agli script");
        Ok(new[] { "b|0|s|0|0|phone", "b|0|s|0|0|knife", "x|0|s|0|0|phone", "b|-1|s|0|0|phone", "b|99|s|0|0|phone", "s|3|b|77|0|water", "s|-4|b|0|0|water", "s|3|s|3|0|water", "s|3|b|-2|0|water", "s|200|b|0|0|water", "", "||||||", "s|3|b|1|99999999999|water" }.All(q => P(z, q).Contains("False")) && have(1, "water") == 6 && have(1, "phone") == 1 && inBox("cid:" + cz, "water") == 4, "deposito: telefono, posti e richieste storte rifiutati");
        Ok(P(z, "s|3|b|-1|-5|water").Contains("True") && have(1, "water") == 10 && inBox("cid:" + cz, "water") == 0 && !World.Kvp.ContainsKey("stash:cid:" + cz), "deposito: ripreso tutto, vuoto non occupa posto nell'archivio");
        ex("AddToStash").DynamicInvoke("cid:" + cz, "medkit", 60); Ok(P(z, "s|0|b|-1|0|medkit").Contains("True") && P(z, "s|1|b|-1|0|medkit").Contains("True") && Enumerable.Range(2, 5).Count(i => P(z, "s|" + i + "|b|-1|0|medkit").Contains("False")) >= 1, "deposito: non si porta via più del peso consentito"); int mk = have(1, "medkit"); Ok(mk + inBox("cid:" + cz, "medkit") == 60 && mk <= 20, "deposito: nessun oggetto creato o perso (" + mk + " in borsa)");
        ex("ClearItems").DynamicInvoke(1, "phone,knife"); ex("ClearStash").DynamicInvoke("cid:" + cz); ex("AddItem").DynamicInvoke(1, "backpack", 1); ex("AddItem").DynamicInvoke(1, "medkit", 30); Ok(P(z, "b|" + slot(z, "backpack") + "|s|-1|0|backpack").Contains("zaino") && have(1, "backpack") == 1, "deposito: lo zaino pieno non si lascia"); ex("ClearItems").DynamicInvoke(1, "phone,knife"); ex("AddItem").DynamicInvoke(1, "water", 10);
        P(z, "b|" + slot(z, "knife") + "|s|5|0|knife"); Ok(P(z, "b|" + slot(z, "phone") + "|s|5|0|phone").Contains("False") && P(z, "s|5|b|" + slot(z, "phone") + "|0|knife").Contains("resta con te") && have(1, "phone") == 1, "deposito: il telefono non entra neanche scambiandolo"); Ok(P(z, "s|5|b|" + slot(z, "water") + "|0|knife").Contains("True") && have(1, "knife") == 1 && inBox("cid:" + cz, "water") == 10, "deposito: scambio tra borsa e deposito");
        z.Pos = new Vector3(170, -1040, 29); World.Run(1500); Ok(z.Rpc("inv:get").Contains("\"box\":null") && P(z, "s|5|b|-1|0|water").Contains("troppo lontano"), "deposito: allontanandosi si chiude"); z.Pos = new Vector3(150, -1040, 29); E(z, "ench_core:server:deposit", new object[0]); z.Pos = new Vector3(400, -1040, 29); Ok(z.Rpc("inv:put", "s|5|b|-1|0|water").Contains("troppo lontano") && inBox("cid:" + cz, "water") == 10, "deposito: distanza controllata a ogni spostamento");
        World.Drop(1, "x"); World.Run(1000); z = World.Join(1, "Nico"); World.Run(2000); Go("rpfull", z); World.Run(1000); b.Pos = z.Pos = new Vector3(150, -1040, 29); E(z, "ench_core:server:deposit", new object[0]); Ok(World.Kvp["stash:cid:" + cz].Contains("5.water.10") && z.Rpc("inv:get").Contains("\"name\":\"water\",\"count\":10") && have(1, "water") == 0 && have(1, "knife") == 1, "deposito: salvato, ritrovato al rientro");
        E(b, "ench_core:server:deposit", new object[0]); Ok(b.Menu == "inventory" && !b.Rpc("inv:get").Contains("\"count\":10"), "deposito: ognuno vede il suo"); World.Net(z, "ench_core:l:stash", "", 1, "cid:altro", "x", 10, 1000); World.Net(z, "ench_core:server:stashClose"); Ok(P(z, "s|5|b|-1|0|water").Contains("False"), "deposito: chiuso dal client, evento interno rifiutato");
        // baule: salvato con la targa, condiviso da chi ci sta davanti
        int k1 = World.AddCar(9001, " nexo 01 ", "sultan", 0, 0), bike = World.AddCar(9002, "MOTO", "bati", 0, 40), traf = World.AddCar(9003, "TRAFFICO", "sultan", 0, 80, 0, 5); World.Cars[bike].Type = "bike"; b.Pos = z.Pos = new Vector3(0, -3, 30);
        World.Cars[k1].Lock = 2; E(z, "ench_core:server:trunk", new object[] { k1 }); Ok(z.Menu == null && z.Last("notify").Contains("chiusa a chiave"), "baule: auto chiusa a chiave"); World.Cars[k1].Lock = 1; z.Pos = new Vector3(0, -30, 30); E(z, "ench_core:server:trunk", new object[] { k1 }); Ok(z.Menu == null, "baule: da lontano no"); z.Pos = new Vector3(0, -3, 30);
        World.Cars[k1].Bucket = 610; E(z, "ench_core:server:trunk", new object[] { k1 }); Ok(z.Menu == null, "baule: auto di un'altra istanza no"); World.Cars[k1].Bucket = 0; E(z, "ench_core:server:trunk", new object[] { 1 }); E(z, "ench_core:server:trunk", new object[] { 123456 }); E(z, "ench_core:server:trunk", new object[] { -1 }); Ok(z.Menu == null, "baule: persone ed entità inesistenti no");
        E(z, "ench_core:server:trunk", new object[] { k1 }); E(b, "ench_core:server:trunk", new object[] { k1 }); Ok(z.Menu == "inventory" && z.Lid && b.Menu == "inventory", "baule: aperto in due"); ex("AddItem").DynamicInvoke(1, "bread", 5); int up = b.Ui.Count; P(z, "b|" + slot(z, "bread") + "|s|0|0|bread"); Ok(b.Ui.Skip(up).Any(u => u.Contains("\"action\":\"bag\"") && u.Contains("bread")), "baule: l'altro vede subito il cambiamento");
        World.Run(400); string r1 = z.Rpc("inv:put", "s|0|b|-1|0|bread"), r2 = b.Rpc("inv:put", "s|0|b|-1|0|bread"); Ok(r1.Contains("True") && r2.Contains("non è più lì") && have(1, "bread") == 5 && have(2, "bread") == 0, "baule: in due sullo stesso oggetto lo prende uno solo"); P(z, "b|" + slot(z, "bread") + "|s|0|0|bread");
        ex("RegisterItem").DynamicInvoke("cassa", "Cassa", 20000, 0, false, "", null); ex("AddToStash").DynamicInvoke("veh:NEXO 01", "cassa", 3); Ok(inBox("veh:NEXO 01", "cassa") == 3 && !(bool)ex("AddToStash").DynamicInvoke("veh:NEXO 01", "cassa", 5) && P(z, "s|1|b|-1|2|cassa").Contains("True") && have(1, "cassa") == 1, "baule: peso massimo dell'auto e della borsa, prende quanti ne riesce");
        World.Cars[k1].Plate = "ALTRA"; World.Net(z, "ench_core:server:stashClose"); Ok(!z.Lid, "baule: portellone chiuso"); E(z, "ench_core:server:trunk", new object[] { k1 }); Ok(z.Rpc("inv:get").Contains("bread"), "baule: cambiare targa non cambia baule"); int k2 = World.AddCar(9004, "NEXO 01", "sultan", 0, -6); E(b, "ench_core:server:trunk", new object[] { k2 }); Ok(b.Menu == null && b.Last("notify").Contains("questa targa"), "baule: targa doppia rifiutata");
        World.Vehicles.Remove(k1); World.Run(1500); Ok(z.Rpc("inv:get").Contains("\"box\":null"), "baule: auto sparita, si chiude"); E(b, "ench_core:server:trunk", new object[] { k2 }); Ok(b.Rpc("inv:get").Contains("bread"), "baule: stessa targa uscita dal garage, contenuto ritrovato");
        z.Pos = new Vector3(0, 40, 30); E(z, "ench_core:server:trunk", new object[] { bike }); Ok(z.Menu == null && z.Last("notify").Contains("non ha un baule"), "baule: le moto non ce l'hanno"); z.Pos = new Vector3(0, 78, 30); E(z, "ench_core:server:trunk", new object[] { traf }); ex("AddItem").DynamicInvoke(1, "water", 1); P(z, "b|" + slot(z, "water") + "|s|0|0|water"); Ok(z.Rpc("inv:get").Contains("\"temporary\":true") && !World.Kvp.Keys.Any(k => k.StartsWith("stash:veh:#")), "baule: auto del traffico, provvisorio"); World.Vehicles.Remove(traf); World.Run(1500); World.AddCar(traf, "NUOVA", "sultan", 0, 80); E(z, "ench_core:server:trunk", new object[] { traf }); Ok(z.Menu == "inventory" && z.Rpc("inv:get").Contains("\"temporary\":false"), "baule: auto nuova con lo stesso numero, baule vuoto");
        z.Vehicle = k2; E(z, "ench_core:server:trunk", new object[] { 0 }); Ok(z.Menu == "inventory" && z.Rpc("inv:get").Contains("Cruscotto") && !z.Lid, "cruscotto: si apre da seduti"); z.Vehicle = 0; World.Run(1500); Ok(z.Rpc("inv:get").Contains("\"box\":null"), "cruscotto: scendendo si chiude"); E(z, "ench_core:server:trunk", new object[] { 0 }); Ok(z.Menu == "inventory", "cruscotto: a piedi TAB apre solo la borsa");
        World.Run(3000); Ok(z.Rpc("rp:rent").Contains("True"), "noleggio per la prova"); int rent = World.Vehicles.Keys.Max(k => k < 9000 ? k : 0); World.Run(1000); z.Vehicle = 0; World.Cars[rent].Pos = z.Pos; E(z, "ench_core:server:trunk", new object[] { rent }); Ok(z.Rpc("inv:get").Contains("\"temporary\":true"), "baule: auto a noleggio, provvisorio");
        // lavoro, script, morte
        hire("1", "medico", "0"); hire("2", "corriere", "0"); World.Run(1500); Ok(z.Rpc("jobs:stash").Contains("in sede"), "deposito di lavoro: solo in sede"); z.Pos = b.Pos = new Vector3(298, -584, 43); World.Run(1500); Ok(z.Rpc("jobs:stash").Contains("True") && z.Rpc("inv:get").Contains("Deposito Medico") && b.Rpc("jobs:stash").Contains("False") && z.Rpc("jobs:list").Contains("\"stash\":true"), "deposito di lavoro: solo per chi ci lavora");
        World.Run(1000); Ok((bool)ex("OpenStash").DynamicInvoke(1, "casa_7", "Casa", 12, 9000) && z.Rpc("inv:get").Contains("\"maxGrams\":9000") && !(bool)ex("OpenStash").DynamicInvoke(1, "a|b", "x", 5, 5) && !(bool)ex("OpenStash").DynamicInvoke(77, "casa_7") && (bool)ex("AddToStash").DynamicInvoke("casa_7", "water", 3) && z.Last("bag").Contains("\"count\":3") && !(bool)ex("RemoveFromStash").DynamicInvoke("casa_7", "water", 4) && ex("GetStash").DynamicInvoke("maivisto") == null, "depositi degli script: aprire, aggiungere, togliere");
        ex("OpenStash").DynamicInvoke(1, "casa_7", "Casa", 1, 9000); ex("AddToStash").DynamicInvoke("casa_7", "bread", 1); Ok(inBox("casa_7", "water") == 3, "depositi: rimpiccioliti non perdono niente"); ((Delegate)World.Commands["salva"]).DynamicInvoke(0, new System.Collections.Generic.List<object>(), ""); Ok(CitizenFX.Core.Native.API.Saved.Contains("stash:veh:NEXO 01=1|"), "depositi: nella copia di sicurezza");
        z.Die(null, "WEAPON_KNIFE"); World.Run(500); Ok(P(z, "s|0|b|-1|0|water").Contains("False") && !(bool)ex("OpenStash").DynamicInvoke(1, "casa_7"), "depositi: a terra non si aprono"); World.Run(40000); hire("1", "nessuno", "0"); hire("2", "nessuno", "0"); ex("OpenStash").DynamicInvoke(1, "casa_7"); Go("arena", z); Ok(z.Rpc("inv:get").Contains("\"box\":null") && P(z, "s|0|b|-1|0|water").Contains("False"), "depositi: cambiando modalità si chiudono");
        { // mille spostamenti a caso in due: il totale degli oggetti non cambia mai
            Go("lobby", z); Go("rpfull", z); World.Run(1000); b.Pos = z.Pos = new Vector3(0, 0, 30); ex("ClearItems").DynamicInvoke(1, "phone"); ex("ClearItems").DynamicInvoke(2, "phone"); foreach (var i in new[] { 1, 2 }) { ex("AddItem").DynamicInvoke(i, "water", 25); ex("AddItem").DynamicInvoke(i, "backpack", 1); ex("AddItem").DynamicInvoke(i, "snack", 30); ex("OpenStash").DynamicInvoke(i, "comune", "Comune", 8, 20000); }
            var dice = new Random(11); int done = 0; var names = new[] { "water", "snack", "backpack", "phone" }; Func<string, int> all = n => have(1, n) + have(2, n) + inBox("comune", n); var sums = names.Select(all).ToArray(); bool safe = true;
            for (int i = 0; i < 1000 && safe; i++) { var x = dice.Next(2) == 0 ? z : b; World.Run(200); if (x.Rpc("inv:put", (dice.Next(2) == 0 ? "b|" : "s|") + dice.Next(9) + "|" + (dice.Next(2) == 0 ? "b|" : "s|") + (dice.Next(10) - 1) + "|" + dice.Next(12) + "|" + names[dice.Next(4)]).Contains("True")) done++; safe = names.Select(all).SequenceEqual(sums); }
            Ok(safe && done > 60, "1000 spostamenti a caso in due: niente duplicato né perso (" + done + " riusciti)");
        }
        { // --- dare a mano (Full RP), piu' oggetti insieme (Semi RP), oggetti a terra
            Action both = () => { b.Pos = z.Pos = new Vector3(0, 0, 30); z.Vehicle = b.Vehicle = 0; };
            Action<string> kit = m => { World.Run(4000); Go(m, z); Go(m, b); World.Run(1500); both(); foreach (var i in new[] { 1, 2 }) { ex("ClearItems").DynamicInvoke(i, "phone"); } ex("AddItem").DynamicInvoke(1, "water", 6); ex("AddItem").DynamicInvoke(1, "bread", 3); ex("AddItem").DynamicInvoke(1, "medkit", 2); ex("AddItem").DynamicInvoke(1, "wallet", 1); World.Run(600); };
            Func<Client, string, object> stateOf = (x, k) => World.Bag("player:" + x.Id, k);
            Func<Client, string, string, string> A = (x, r, t) => { World.Run(700); return x.Rpc(r, t); }; Action<Client, string, int> N1 = (x, e, v) => { World.Run(700); World.Net(x, e, v); };
            kit("lobby"); kit("rpfull");
            Ok(A(z, "inv:hand", slot(z, "wallet") + "|1|wallet").Contains("False") && A(z, "inv:hand", slot(z, "water") + "|2|bread").Contains("False") && A(z, "inv:hand", "99|1|water").Contains("False") && A(z, "inv:give", "2|" + slot(z, "water") + ":1:water").Contains("False"), "in mano: portafoglio, oggetto sbagliato e posto inesistente rifiutati, niente invio diretto nel Full RP");
            string h1 = A(z, "inv:hand", slot(z, "water") + "|2|water");
            Ok(h1.Contains("\"hand\":[{\"name\":\"water\",\"count\":2") && have(1, "water") == 4 && (string)stateOf(z, "inmano") == "water" && A(z, "inv:hand", slot(z, "bread") + "|1|bread").Contains("False"), "in mano: due acque fuori dalla borsa, una cosa alla volta");
            b.Pos = new Vector3(20, 0, 30); N1(z, "ench_core:server:handGive", 2); bool farNo = (string)stateOf(z, "inmano") == "water"; both(); N1(b, "ench_core:server:handTake", 1); bool noOffer = have(2, "water") == 0 && (string)stateOf(z, "inmano") == "water";
            N1(z, "ench_core:server:handGive", 2); bool offered = (string)stateOf(z, "inmano") == "water|1"; b.Pos = new Vector3(20, 0, 30); World.Run(2500); Ok(farNo && noOffer && offered && (string)stateOf(z, "inmano") == "water", "passaggio: da lontano no, senza offerta no, se l'altro se ne va resta in mano a chi lo porge");
            both(); N1(z, "ench_core:server:handGive", 2); N1(b, "ench_core:server:handTake", 1); World.Run(1500);
            Ok((string)stateOf(z, "inmano") == "" && (string)stateOf(b, "inmano") == "water" && have(2, "water") == 0 && have(1, "water") == 4, "passaggio: adesso ce l'ha in mano il secondo");
            N1(b, "ench_core:server:hand", 0); World.Run(200); Ok(have(2, "water") == 2 && (string)stateOf(b, "inmano") == "", "passaggio: il secondo lo mette nell'inventario");
            N1(b, "ench_core:server:handTake", 1); N1(b, "ench_core:server:hand", 0); Ok(have(2, "water") == 2 && have(1, "water") == 4, "passaggio: ripetere non duplica");
            A(z, "inv:hand", slot(z, "bread") + "|0|bread"); N1(z, "ench_core:server:handGive", 2); z.Die(null, "WEAPON_KNIFE"); World.Run(300); Ok(have(1, "bread") == 3 && (string)stateOf(z, "inmano") == "", "in mano: chi muore non lo perde"); World.Run(50000); both();
            A(z, "inv:hand", slot(z, "bread") + "|0|bread"); World.Run(4000); Go("lobby", z); World.Run(1500); Ok(have(1, "bread") == 3, "in mano: uscendo dal Full RP torna nella borsa");
            kit("rpsemi");
            Ok(A(z, "inv:near", "").Contains("\"id\":2") && A(z, "inv:hand", slot(z, "water") + "|1|water").Contains("False"), "semi rp: vede chi e' vicino, niente mano");
            string wa = slot(z, "water") + "", br = slot(z, "bread") + "", me = slot(z, "medkit") + "";
            Ok(A(z, "inv:give", "2|" + wa + ":5:water," + br + ":9:bread").Contains("False") && A(z, "inv:give", "2|" + wa + ":1:water," + wa + ":1:water").Contains("False") && A(z, "inv:give", "2|" + slot(z, "wallet") + ":1:wallet").Contains("False") && A(z, "inv:give", "1|" + wa + ":1:water").Contains("False") && A(z, "inv:give", "2|" + wa + ":-3:water").Contains("False") && have(1, "water") == 6 && have(2, "water") == 0, "semi rp: troppi, doppi, negativi, portafoglio e se stessi rifiutati, tutto o niente");
            Ok(A(z, "inv:give", "2|" + wa + ":4:water," + br + ":3:bread," + me + ":1:medkit").Contains("True") && have(1, "water") == 2 && have(2, "water") == 4 && have(2, "bread") == 3 && have(1, "bread") == 0 && have(1, "medkit") == 1 && have(2, "medkit") == 1, "semi rp: tre oggetti diversi in un colpo solo");
            b.Pos = new Vector3(30, 0, 30); Ok(A(z, "inv:give", "2|" + wa + ":1:water").Contains("False") && !A(z, "inv:near", "").Contains("\"id\":2"), "semi rp: da lontano no"); both();
            World.Run(700); z.Rpc("inv:drop", "1", slot(z, "water")); World.Run(1200); N1(b, "ench_core:server:pick", 999); b.Pos = new Vector3(30, 0, 30); int gid = 0; for (int i = 1; i < 60 && gid == 0; i++) { b.Pos = i % 2 == 0 ? b.Pos : new Vector3(30, 0, 30); N1(b, "ench_core:server:pick", i); if (have(2, "water") != 4) gid = i; }
            Ok(gid == 0 && have(1, "water") == 1, "a terra: da lontano non si raccoglie"); both(); for (int i = 1; i < 60 && gid == 0; i++) { N1(b, "ench_core:server:pick", i); if (have(2, "water") == 5) gid = i; }
            N1(b, "ench_core:server:pick", gid); N1(z, "ench_core:server:pick", gid); Ok(gid > 0 && have(2, "water") == 5 && have(1, "water") == 1, "a terra: lo raccoglie il secondo, una volta sola");
            World.Run(700); z.Rpc("inv:sort", "", 0); Ok(have(1, "medkit") == 1 && have(1, "wallet") == 1 && have(1, "water") == 1, "ordina: non perde niente");
            World.Run(400); int wl = slot(z, "water"); Ok(z.Rpc("inv:put", "b|" + wl + "|b|36|0|water").Contains("False") && z.Rpc("inv:move", "", wl * 100 + 37).Contains("False"), "equipaggiamento: ogni posto prende solo il suo oggetto"); World.Run(400); Ok(z.Rpc("inv:put", "b|" + slot(z, "wallet") + "|b|39|0|wallet").Contains("True"), "equipaggiamento: il portafoglio va al suo posto");
            World.Run(4000); Go("lobby", z); Go("lobby", b); World.Run(1000); Go("rpfull", z); Go("rpfull", b); World.Run(1000); both();
        }
        { // --- laboratorio della lobby, regole per modalita', oggetti in mano
            Func<Client, string, string, long, string> A = (x, r, t, k) => { World.Run(700); return x.Rpc(r, t, k); }; Func<string, int> dark = j => System.Text.RegularExpressions.Regex.Matches(j, "\"hidden\":").Count;
            var fakes = new[] { "water", "bread", "bandage", "radio", "gold_bar", "money_case", "diamond" }; Func<string> real = () => string.Join(",", fakes.Select(i => have(1, i)));
            Ok(A(z, "lab:get", "", 0).Contains("dalla lobby") && A(z, "lab:put", "b|0|s|0|0|water", 0).Contains("False"), "laboratorio: fuori dalla lobby no");
            World.Run(4000); Go("lobby", z); World.Run(1500); string mineNow = real(), l0 = A(z, "lab:get", "", 0);
            Ok(l0.Contains("\"pocketGrams\":1500") && l0.Contains("Cassa di prova") && dark(l0) == 10 && !l0.Contains("gold_bar") && !l0.Contains("money_case") && !l0.Contains("diamond"), "laboratorio: cassa coperta, i nomi non arrivano al client (" + dark(l0) + ")");
            World.Run(1500); var labSlots = System.Text.RegularExpressions.Regex.Match(l0, "\"box\":.*").Value; string l1 = l0; for (int i = 0; i < 20; i++) { World.Run(1300); l1 = z.Rpc("lab:exam", "", i); }
            Ok(dark(l1) == 0 && A(z, "lab:exam", "", 99).Contains("True") && A(z, "lab:exam", "", -1).Contains("True"), "laboratorio: guardati tutti, uno alla volta");
            A(z, "lab:set", "scoperta", 0); A(z, "lab:set", "scoperta", 1); World.Run(1300); string f1 = z.Rpc("lab:exam", "", 0); int d1 = dark(f1); for (int i = 1; i < 20; i++) z.Rpc("lab:exam", "", i); Ok(dark(z.Rpc("lab:get")) >= 9, "laboratorio: chi chiede tutto insieme non scopre niente");
            Ok(A(z, "lab:sort", "", 1).Contains("Prima guarda") && A(z, "lab:set", "scoperta", 0).Contains("\"discover\":false") && A(z, "lab:sort", "", 1).Contains("True") && A(z, "lab:put", "s|0|b|-1|0|telefono", 0).Contains("False") && A(z, "lab:put", "s|999|b|-1|0|water", 0).Contains("False") && A(z, "lab:put", "", 0).Contains("False"), "laboratorio: interruttori e richieste storte");
            string l2 = A(z, "lab:get", "", 0); var topSlot = System.Text.RegularExpressions.Regex.Match(l2, "\"box\":.*?\"slots\":\\[\\{\"name\":\"(\\w+)\""); string took = A(z, "lab:put", "s|0|b|-1|0|" + topSlot.Groups[1].Value, 0);
            Ok(topSlot.Success && took.Contains("True") && real() == mineNow, "laboratorio: preso dalla cassa finta, borsa vera intatta (" + topSlot.Groups[1].Value + ")");
            Ok(A(z, "admin:handList", "", 0).Contains("False") && A(z, "admin:handSave", "u:water|0.1;0;0;0;0;0;R;", 0).Contains("False") && !A(z, "lab:get", "", 0).Contains("\"editor\":true"), "mano: chi non ha il permesso non cambia niente");
            World.Admins.Add("1");
            Ok(A(z, "admin:handList", "", 0).Contains("\"id\":\"u:water\"") && A(z, "admin:handSave", "u:water|0.1;0;0;0;0;0;R;prop_x", 0).Contains("True") && (string)World.Bag("global", "nexo_mano") == "u:water=0.1;0;0;0;0;0;R;prop_x" && World.Kvp["handposes"].Contains("prop_x"), "mano: salvata per tutti");
            Ok(new[] { "u:niente|0;0;0;0;0;0;R;", "u:radio|0;0;0;0;0;0;R;", "u:water|9;0;0;0;0;0;R;", "u:water|0;0;0;0;0;0;R;a|b", "u:water", "" }.All(q => A(z, "admin:handSave", q, 0).Contains("False")) && A(z, "admin:handSave", "u:water|0.03;0.03;0.02;0;0;-1.5;L;", 0).Contains("True") && (string)World.Bag("global", "nexo_mano") == "", "mano: valori storti rifiutati, tornando di fabbrica non resta niente"); World.Admins.Remove("1");
            // regole accese in una modalita' vera, con piu' oggetti di quelli che reggono le Tasche
            var core = World.Scripts.First(x => x.GetType().Name == "ServerMain" && x.GetType().GetField("_bagRules", BindingFlags.NonPublic | BindingFlags.Instance) != null); var rulesNow = (System.Collections.IDictionary)core.GetType().GetField("_bagRules", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(core);
            var one = Activator.CreateInstance(core.GetType().Assembly.GetType("Nexo.BagRules")); one.GetType().GetField("Discover").SetValue(one, true); one.GetType().GetField("PocketGrams").SetValue(one, 1500); object wasRule = rulesNow["rpfull"]; rulesNow["rpfull"] = one;
            Go("rpfull", z); World.Run(1500); z.Vehicle = 0; ex("ClearItems").DynamicInvoke(1, "phone"); ex("AddItem").DynamicInvoke(1, "water", 10); ex("ClearStash").DynamicInvoke("scoperta"); ex("AddToStash").DynamicInvoke("scoperta", "bread", 2); ex("OpenStash").DynamicInvoke(1, "scoperta", "Cassa", 5, 9000); string h0 = A(z, "inv:get", "", 0);
            Ok(have(1, "water") == 10 && slot(z, "water") >= 6 && dark(h0) == 1 && !h0.Contains("\"bread\"") && A(z, "inv:put", "s|0|b|-1|0|bread", 0).Contains("False") && A(z, "inv:exam", "", 0).Contains("\"bread\"") && A(z, "inv:put", "s|0|b|-1|0|bread", 0).Contains("True") && have(1, "bread") == 2, "regole accese: l'acqua di troppo va nello zaino, il pane si prende solo dopo averlo guardato");
            Ok(A(z, "inv:put", "b|" + slot(z, "water") + "|b|2|0|water", 0).Contains("Tasche") && have(1, "water") == 10, "regole accese: le Tasche rifiutano il peso di troppo"); rulesNow["rpfull"] = wasRule; Ok(dark(A(z, "inv:get", "", 0)) == 0 && have(1, "water") == 10, "regole spente: tutto come prima");
            ex("ClearItems").DynamicInvoke(1, "phone"); World.Run(1000);
        }
        // --- usura
        ex("ClearItems").DynamicInvoke(1, "phone"); ex("AddItem").DynamicInvoke(1, "knife", 1); World.Run(1000); z.Rpc("inv:use", "", slot(z, "knife")); Ok(z.Arms == "WEAPON_KNIFE:0" && z.Rpc("inv:get") != null, "usura: coltello impugnato");
        Func<string> cond = () => { World.Run(400); var m = System.Text.RegularExpressions.Regex.Match(z.Rpc("inv:get"), "\"(knife|pistol)\",\"count\":1,\"wear\":([0-9.]+)"); return m.Groups[2].Value; }; Action<object> hit = who => World.Fire("weaponDamageEvent", null, new object[] { who, new System.Collections.Generic.Dictionary<string, object> { { "weaponType", (long)(uint)CitizenFX.Core.Native.API.GetHashKey("WEAPON_KNIFE") } } });
        Ok(cond() == "100", "usura: nuovo = 100%"); for (int i = 0; i < 30; i++) hit("1"); World.Net(b, "weaponDamageEvent", 1, new System.Collections.Generic.Dictionary<string, object> { { "weaponType", (long)(uint)CitizenFX.Core.Native.API.GetHashKey("WEAPON_KNIFE") } }); hit(2); Ok(cond() == "70", "usura: un colpo a segno, un punto; colpi falsi di un client ignorati (" + cond() + ")");
        ex("OpenStash").DynamicInvoke(1, "usura", "Usura", 5, 9000); P(z, "b|" + slot(z, "knife") + "|s|0|0|knife"); Ok(z.Arms == "WEAPON_KNIFE:-1" && ((System.Collections.Generic.IDictionary<string, object>)((System.Collections.Generic.List<object>)ex("GetStash").DynamicInvoke("usura"))[0])["meta"] as string == "{\"durability\":70}", "usura: resta nel deposito, e l'arma messa via non resta in mano"); hit(1); P(z, "s|0|b|-1|0|knife"); Ok(cond() == "70", "usura: ripreso com'era");
        World.Run(400); z.Rpc("inv:use", "", slot(z, "knife")); for (int i = 0; i < 90; i++) hit(1); World.Run(400); Ok(cond() == "0" && z.Arms == "WEAPON_KNIFE:-1" && z.Last("notify").Contains("si è rotta") && z.Rpc("inv:use", "", slot(z, "knife")).Contains("rotta"), "usura: a zero si rompe e non si impugna");
        ex("AddItem").DynamicInvoke(1, "repairkit", 2); World.Run(400); z.Rpc("inv:use", "", slot(z, "repairkit")); Ok(cond() == "100" && have(1, "repairkit") == 1, "usura: riparata"); World.Run(400); Ok(z.Rpc("inv:use", "", slot(z, "repairkit")).Contains("Non hai armi") && have(1, "repairkit") == 1, "usura: il kit non si spreca");
        ex("ClearItems").DynamicInvoke(1, "phone"); ex("AddItem").DynamicInvoke(1, "pistol", 1); ex("AddItem").DynamicInvoke(1, "ammo", 3); World.Run(400); z.Rpc("inv:use", "", slot(z, "pistol")); World.Run(400); z.Rpc("inv:use", "", slot(z, "ammo")); Ok(cond() == "98" && have(1, "ammo") == 2 && z.Arms == "WEAPON_PISTOL:24", "usura: ogni caricatore consuma la pistola"); World.Convars["ench_wear"] = "0"; World.Run(400); z.Rpc("inv:use", "", slot(z, "ammo")); Ok(cond() == "98", "usura: si spegne da server.cfg"); World.Convars.Remove("ench_wear");
        Go("lobby", z, b);

        // --- M1: strumenti comuni (conti società, registri, permessi, app telefono, notifiche, KVP)
        long zc = Cash(z);
        Ok(Convert.ToInt64(ex("GetMoney").DynamicInvoke(1, "cash")) == zc && Convert.ToInt64(ex("GetMoney").DynamicInvoke(1, "oro")) == -1 && Convert.ToInt64(ex("GetMoney").DynamicInvoke(77, "cash")) == -1 && Convert.ToInt64(ex("GetMoney").DynamicInvoke(1, "society:corriere")) == 0, "conti: GetMoney legge contanti e società, -1 se non valido");
        Ok(Convert.ToInt64(ex("GetMoneyOffline").DynamicInvoke(cz, "cash")) == zc && Convert.ToInt64(ex("GetMoneyOffline").DynamicInvoke("XXX00000", "cash")) == -1 && Convert.ToInt64(ex("GetMoneyOffline").DynamicInvoke(cz, "society:corriere")) == 0, "conti: GetMoneyOffline per personaggio e società");
        World.Heard.Clear();
        Ok((bool)ex("AddMoney").DynamicInvoke(1, "society:corriere", 1500, "Prova") && (bool)ex("RemoveMoney").DynamicInvoke(1, "society:corriere", 500) && !(bool)ex("RemoveMoney").DynamicInvoke(1, "society:corriere", 5000) && Convert.ToInt64(ex("GetMoney").DynamicInvoke(0, "society:corriere")) == 1000
           && World.Heard.Contains("nexo:moneyChanged 1 society:corriere 1500 1500 Prova") && World.Kvp["account:society:corriere"] == "1|1000", "conti: conto società condiviso, saldo salvato e avviso pubblicato");
        Ok((bool)ex("SetMoney").DynamicInvoke(1, "society:corriere", 250, "Fondo") && Convert.ToInt64(ex("GetMoney").DynamicInvoke(1, "society:corriere")) == 250 && !(bool)ex("SetMoney").DynamicInvoke(1, "society:corriere", -1) && !(bool)ex("AddMoney").DynamicInvoke(1, "society:Bad", 10) && !(bool)ex("AddMoney").DynamicInvoke(1, "society:", 10) && Convert.ToInt64(ex("GetMoney").DynamicInvoke(1, "society:corriere")) == 250, "conti: SetMoney società e nomi dei conti storti rifiutati");
        World.Heard.Clear();
        Ok((bool)ex("AddMoney").DynamicInvoke(1, "society:corriere", 50, "Bonus") && zc == Cash(z) && World.Heard.Contains("nexo:moneyChanged 1 society:corriere 50 300 Bonus") && World.Kvp["account:society:corriere"] == "1|300", "conti: i soldi della società non toccano quelli del personaggio");
        // permessi
        Ok(!(bool)ex("IsAdmin").DynamicInvoke(1) && !(bool)ex("HasJob").DynamicInvoke(1, "corriere"), "permessi: nessun lavoro e nessun permesso all'inizio");
        ex("SetJob").DynamicInvoke(1, "corriere", 1);
        Ok((bool)ex("HasJob").DynamicInvoke(1, "corriere") && !(bool)ex("HasJob").DynamicInvoke(1, "medico") && (bool)ex("HasGrade").DynamicInvoke(1, "corriere", 1) && !(bool)ex("HasGrade").DynamicInvoke(1, "corriere", 2) && !(bool)ex("HasGrade").DynamicInvoke(1, "medico", 0) && !(bool)ex("IsBoss").DynamicInvoke(1), "permessi: HasJob, HasGrade e capo assente nei lavori aperti");
        ex("SetJob").DynamicInvoke(1, "medico", 2);
        Ok((bool)ex("IsBoss").DynamicInvoke(1) && (bool)ex("HasGrade").DynamicInvoke(1, "medico", 2) && !(bool)ex("HasGrade").DynamicInvoke(1, "medico", 3), "permessi: capo del lavoro su invito all'ultimo grado");
        ex("SetJob").DynamicInvoke(1, "medico", 1);
        Ok(!(bool)ex("IsBoss").DynamicInvoke(1), "permessi: grado inferiore non è capo");
        Ok(!(bool)ex("OnDuty").DynamicInvoke(1) && !(bool)ex("SetDuty").DynamicInvoke(1, true) && !(bool)ex("OnDuty").DynamicInvoke(1), "permessi: turno negato per i lavori di casa");
        ex("SetJob").DynamicInvoke(1, "esterno", 0);
        Ok((bool)ex("SetDuty").DynamicInvoke(1, true) && (bool)ex("OnDuty").DynamicInvoke(1) && !(bool)ex("IsBoss").DynamicInvoke(1), "permessi: OnDuty per un lavoro esterno");
        World.Admins.Add("1");
        Ok((bool)ex("IsAdmin").DynamicInvoke(1) && !(bool)ex("IsAdmin").DynamicInvoke(2), "permessi: IsAdmin segue l'ACE ench.admin");
        World.Admins.Clear();
        ex("SetJob").DynamicInvoke(1, "", 0); World.Run(1000);
        // registri movimenti e azioni
        Ok(!Rpc(z, "admin:ledger", "", 20).Contains("True") && !Rpc(z, "admin:log", "", 20).Contains("True"), "registri: RPC admin negate senza ACE");
        World.Admins.Add("1"); World.Run(1000);
        string ledRpc = Rpc(z, "admin:ledger", "society", 20);
        Ok(ledRpc.Contains("True") && ledRpc.Contains("\"account\":\"society:corriere\"") && ledRpc.Contains("\"why\":\"Bonus\"") && ledRpc.Contains("\"amount\":50"), "registri: admin:ledger legge i movimenti della società");
        string logRpc = Rpc(z, "admin:log", "admin:cash", 20);
        Ok(logRpc.Contains("True") && logRpc.Contains("\"action\":\"admin:cash\"") && logRpc.Contains("\"who\":\"player:Nico#1\""), "registri: admin:log legge le azioni admin (scritte da ench_nui)");
        World.Run(600); string logRpc2 = Rpc(z, "admin:log", "lavoro", 20);
        Ok(logRpc2.Contains("True") && logRpc2.Contains("\"action\":\"lavoro\"") && logRpc2.Contains("\"action\":\"comando:lavoro\""), "registri: admin:log legge le azioni dei lavori");
        World.Admins.Clear();
        int logs0 = World.Logs.Count;
        ((Delegate)World.Commands["movimenti"]).DynamicInvoke(0, new System.Collections.Generic.List<object> { "society", "5" }, "");
        ((Delegate)World.Commands["azioni"]).DynamicInvoke(0, new System.Collections.Generic.List<object> { "admin:cash", "5" }, "");
        ((Delegate)World.Commands["kvp"]).DynamicInvoke(0, new System.Collections.Generic.List<object>(), "");
        var newLogs = World.Logs.Skip(logs0).ToList();
        Ok(newLogs.Any(l => l.Contains("movimento #") && l.Contains("society:corriere") && l.Contains("Bonus")) && newLogs.Any(l => l.Contains("azione #") && l.Contains("admin:cash")) && newLogs.Any(l => l.Contains("kvp:") && l.Contains("chiavi")), "registri: comandi admin movimenti, azioni e kvp");
        var ledList = (System.Collections.Generic.List<object>)ex("GetLedger").DynamicInvoke("society:corriere", 5);
        var firstLed = (System.Collections.Generic.IDictionary<string, object>)ledList[0];
        Ok(ledList.Count >= 3 && (string)firstLed["account"] == "society:corriere" && Convert.ToInt64(firstLed["amount"]) == 50 && (string)firstLed["why"] == "Bonus" && Convert.ToInt64(firstLed["after"]) == 300, "registri: export GetLedger (dal più recente)");
        var actList = (System.Collections.Generic.List<object>)ex("GetActions").DynamicInvoke("admin:cash", 5);
        Ok(actList.Count >= 1 && ((System.Collections.Generic.IDictionary<string, object>)actList[0])["action"] as string == "admin:cash", "registri: export GetActions");
        Ok((bool)ex("LogAction").DynamicInvoke("script:test", "prova", "dettaglio") && !(bool)ex("LogAction").DynamicInvoke("x", "", "y") && World.Kvp["actions"].Contains("|prova|dettaglio"), "registri: export LogAction");
        // notifiche
        Ok((bool)ex("Notify").DynamicInvoke(1, "warn", "Messaggio di prova") && !(bool)ex("Notify").DynamicInvoke(77, "warn", "x") && !(bool)ex("Notify").DynamicInvoke(1, "info", "") && z.Last("notify").Contains("\"kind\":\"warn\"") && z.Last("notify").Contains("Messaggio di prova"), "notifiche: export Notify verso la NUI");
        // app del telefono
        Ok((bool)ex("RegisterPhoneApp").DynamicInvoke("garage", "Garage", "car", "rose", "garage:list", "rpfull,rpsemi") && !(bool)ex("RegisterPhoneApp").DynamicInvoke("Garage!", "X", "car", "rose", "garage:list", "") && !(bool)ex("RegisterPhoneApp").DynamicInvoke("casa", "", "car", "rose", "casa:list", "") && !(bool)ex("RegisterPhoneApp").DynamicInvoke("casa", "Casa", "car", "rose", "senza_due_punti", "")
           && World.Kvp["phone:garage"] == "1|garage|Garage|car|rose|garage:list|rpfull,rpsemi" && ((string)World.Bag("global", "ench_phone_apps")).Contains("\"id\":\"garage\""), "telefono: RegisterPhoneApp salva e pubblica l'app");
        string appsRpc = Rpc(z, "phone:apps");
        Ok(appsRpc.Contains("True") && appsRpc.Contains("\"label\":\"Garage\"") && appsRpc.Contains("\"rpc\":\"garage:list\""), "telefono: RPC phone:apps elenca le app");
        Ok((bool)ex("UnregisterPhoneApp").DynamicInvoke("garage") && !(bool)ex("UnregisterPhoneApp").DynamicInvoke("garage") && !World.Kvp.ContainsKey("phone:garage") && !((string)World.Bag("global", "ench_phone_apps")).Contains("garage"), "telefono: UnregisterPhoneApp toglie app e chiave");
        // guida in gioco (F1)
        World.Run(1000); Ok(Rpc(z, "guide:mark", "negozio|no|il pannello\nnon si apre").Contains("True") && World.Kvp.Values.Any(v => v.Contains("|no|negozio|il pannello non si apre|")), "guida: esito e nota salvati");
        World.Run(1000); bool badMark = Rpc(z, "guide:mark", "../x|ok|").Contains("non valida"); World.Run(1000); Ok(badMark && Rpc(z, "guide:mark", "negozio|forse|").Contains("non valida"), "guida: prova con nome o esito storto rifiutata");
        World.Run(1000); Ok(Rpc(z, "guide:info").Contains("\"admin\":false") && Rpc(z, "guide:go", "negozio").Contains("permessi"), "guida: chi non e' admin non viene spostato");
        string guideMode = z.Mode; World.Admins.Add("1"); Go("lobby", z); Ok(Rpc(z, "guide:go", "negozio").Contains("entra in città"), "guida: dalla lobby non si va in città");
        Go("rpfull", z); World.Run(1000);
        bool allPlaces = true;
        foreach (string place in new[] { "negozio", "vestiti", "armeria", "deposito", "casa", "garage", "sequestro", "raccolta", "laboratorio", "mercato", "centro", "corriere", "taxi", "police", "medico" })
        { World.Run(1100); string r = Rpc(z, "guide:go", place); if (!r.Contains("True")) { allPlaces = false; Console.WriteLine("  guida, posto mancante: " + place + " " + r); } }
        Ok(allPlaces, "guida: ogni posto della guida esiste sulla mappa del server");
        World.Run(1100); Ok(Rpc(z, "guide:go", "luna").Contains("sconosciuto"), "guida: posto inventato rifiutato");
        // note dei giocatori: chiunque scrive, solo gli admin leggono, tutto finisce nel file
        World.Run(1000); Ok(Rpc(b, "guide:mark", "negozio|ok|").Contains("True") && Rpc(b, "guide:idea", "=Più taxi; \"subito\"").Contains("True") && Rpc(b, "guide:idea", "subito dopo").Contains("veloce"), "note: anche chi non e' admin scrive esiti e idee, con un limite di frequenza");
        int notes0 = World.Kvp.Keys.Count(k => k.StartsWith("feedback:")); World.Run(1000); Rpc(b, "guide:mark", "negozio|ok|"); World.Run(6000);
        Ok(World.Kvp.Keys.Count(k => k.StartsWith("feedback:")) == notes0 && Rpc(b, "guide:idea", " ").Contains("qualche parola") && Rpc(b, "admin:feedback").Contains("permessi"), "note: esito ripetuto non si duplica, testo vuoto rifiutato, elenco solo per gli admin");
        string noteList = Rpc(z, "admin:feedback", "", 50); Ok(noteList.Contains("{\"id\":\"negozio\",\"ok\":1,\"no\":1}") && noteList.Contains("Più taxi"), "note: elenco con il conto per funzionalita'");
        int ideaId = int.Parse(World.Kvp.Keys.First(k => k.StartsWith("feedback:") && World.Kvp[k].Contains("|idea|")).Substring(9)); World.Run(1000);
        Ok(Rpc(z, "admin:feedbackDone", "", ideaId).Contains("True") && World.Kvp["feedback:" + ideaId].Contains("|done|"), "note: segnata come fatta");
        CitizenFX.Core.Native.API.Saved = ""; World.Run(12000); string csv = CitizenFX.Core.Native.API.Saved;
        Ok(csv.StartsWith("data/note_giocatori.csv") && csv.Contains("il pannello non si apre") && csv.Contains("\"'=Più taxi; \"\"subito\"\"\""), "note: file per Excel aggiornato, senza formule");
        ((Delegate)World.Commands["note"]).DynamicInvoke(0, new System.Collections.Generic.List<object> { "elimina", ideaId.ToString() }, ""); Ok(!World.Kvp.ContainsKey("feedback:" + ideaId), "note: comando note elimina");
        World.Admins.Clear(); Go(guideMode, z);
        // misura KVP
        var stats = (System.Collections.Generic.IDictionary<string, object>)ex("GetStorageStats").DynamicInvoke();
        Ok(Convert.ToInt32(stats["keys"]) > 5 && Convert.ToInt64(stats["chars"]) > 100 && Convert.ToInt32(stats["probeChars"]) == 4096 && stats.ContainsKey("writeMs") && stats.ContainsKey("flushMs") && stats.ContainsKey("readMs") && !World.Kvp.ContainsKey("probe:kvp"), "kvp: GetStorageStats misura chiavi, caratteri e prova da 4 KB");

        // --- M2: veicoli di proprietà, garage e sequestro
        Go("rpfull", z, b); World.Run(1500);
        Func<string, System.Collections.Generic.List<object>> carsOf = cid => (System.Collections.Generic.List<object>)ex("GetVehicles").DynamicInvoke(cid);
        string zcid = (string)((System.Collections.Generic.IDictionary<string, object>)ex("GetPlayer").DynamicInvoke(1))["cid"];
        z.Pos = new Vector3(215.9f, -810.0f, 30.7f); World.Run(1200);
        string gl = J(z, "garage:list", "", 0);
        Ok(z.Mode == "rpfull" && gl.Contains("True") && gl.Contains("\"open\":true") && gl.Contains("\"nearGarage\":\"centro\"") && gl.Contains("\"cars\":[]") && gl.Contains("\"used\":0") && gl.Contains("\"max\":4") && gl.Contains("Deposito Comunale"), "garage: elenco vuoto, garage vicino e posti auto");
        string dl = J(z, "dealer:list", "", 0);
        Ok(dl.Contains("True") && dl.Contains("\"open\":true") && dl.Contains("\"model\":\"asea\"") && dl.Contains("\"price\":7500") && dl.Contains("\"model\":\"sultan\""), "concessionario: catalogo letto da veicoli.txt");
        string gp = (string)World.Bag("global", "ench_garages");
        Ok(gp.Contains("garage|centro|Garage Centro|") && gp.Contains("|6;garage|aeroporto|") && gp.Contains("sequestro|comunale|Deposito Comunale|") && gp.Contains("sequestro|deposito_aeroporto|Deposito Aeroporto|") && gp.Contains("concessionario|pdm|"), "garage: punti pubblicati in ench_garages per la mappa");
        ex("SetMoney").DynamicInvoke(1, "cash", 1000, "prova auto");
        ex("SetMoney").DynamicInvoke(1, "bank", 10000, "prova auto");
        World.Heard.Clear();
        string buyResp = J(z, "dealer:buy", "asea", 0);
        var myCars = carsOf(zcid);
        Ok(buyResp.Contains("True") && Cash(z) == 0 && Convert.ToInt64(World.Bag("player:1", "bank")) == 3500 && myCars.Count == 1 && (string)((System.Collections.Generic.IDictionary<string, object>)myCars[0])["model"] == "asea" && (string)((System.Collections.Generic.IDictionary<string, object>)myCars[0])["state"] == "parked" && (string)((System.Collections.Generic.IDictionary<string, object>)myCars[0])["garage"] == "centro" && World.Heard.Any(h => h.StartsWith("nexo:vehicleBought 1 ") && h.EndsWith(" asea 7500")), "concessionario: acquisto, soldi scalati (prima contanti poi banca) e auto in garage");
        string plate1 = (string)((System.Collections.Generic.IDictionary<string, object>)myCars[0])["plate"];
        Ok(plate1.Length == 8 && plate1.StartsWith("NX") && World.Kvp["veh:" + plate1].StartsWith("1|" + plate1 + "|asea|" + zcid + "|parked|centro|") && World.Kvp["vehicles:" + zcid] == "1|" + plate1, "veicoli: KVP veh:<targa> e indice vehicles:<cid> scritti");
        Ok(!J(z, "dealer:buy", "modello_che_non_esiste", 0).Contains("True") && !J(z, "dealer:buy", "zentorno", 0).Contains("True") && carsOf(zcid).Count == 1, "concessionario: modello sconosciuto e soldi insufficienti rifiutati");
        ex("AddMoney").DynamicInvoke(1, "bank", 20000, "prova auto");
        bool okBuys = true; for (int i = 0; i < 3; i++) okBuys &= J(z, "dealer:buy", "asea", 0).Contains("True");
        myCars = carsOf(zcid);
        Ok(okBuys && myCars.Count == 4 && myCars.Select(c => (string)((System.Collections.Generic.IDictionary<string, object>)c)["plate"]).Distinct().Count() == 4, "concessionario: 4 auto con targhe uniche (posti pieni)");
        Ok(!J(z, "dealer:buy", "asea", 0).Contains("True") && carsOf(zcid).Count == 4, "concessionario: quinto veicolo rifiutato (posti auto finiti)");
        // Sul posto: serve essere al concessionario e avere un posto libero; l'auto esce alla consegna.
        string room = (string)World.Bag("global", "ench_showroom");
        Ok(room.Split(';').Length == 5 && room.StartsWith("zentorno|Pegassi Zentorno  $90000|-45.7,-1093.7,25.4,69.5|0|0"), "concessionario: auto esposte pubblicate");
        ex("AddMoney").DynamicInvoke(1, "bank", 20000, "prova auto"); long bankHere = Convert.ToInt64(World.Bag("player:1", "bank"));
        Ok(!J(z, "dealer:buyHere", "asea", 0).Contains("True") && Convert.ToInt64(World.Bag("player:1", "bank")) == bankHere, "concessionario: da lontano non si compra sul posto");
        z.Pos = new Vector3(-48f, -1100f, 26.4f); World.Run(1200);
        Ok(!J(z, "dealer:buyHere", "asea", 0).Contains("True") && Convert.ToInt64(World.Bag("player:1", "bank")) == bankHere, "concessionario: sul posto con i posti pieni rifiutato, soldi intatti");
        string freed = carsOf(zcid).Cast<System.Collections.Generic.IDictionary<string, object>>().Select(c => (string)c["plate"]).First(p => p != plate1);
        J(z, "garage:sell", freed, 0); bankHere = Convert.ToInt64(World.Bag("player:1", "bank"));
        bool here = J(z, "dealer:buyHere", "asea", 0).Contains("True"); World.Run(1000);
        var hereCar = carsOf(zcid).Cast<System.Collections.Generic.IDictionary<string, object>>().First(c => (string)c["state"] == "out");
        int hereEnt = World.Vehicles.Keys.Where(k => World.Cars.ContainsKey(k) && World.Cars[k].Plate == (string)hereCar["plate"]).Last();
        Ok(here && Convert.ToInt64(World.Bag("player:1", "bank")) == bankHere - 7500 && Math.Abs(World.Cars[hereEnt].Pos.X - (-56.8f)) < 0.1f, "concessionario: comprata sul posto, pagata una volta e pronta alla consegna");
        z.Vehicle = 0; World.Cars[hereEnt].Pos = new Vector3(215.9f, -810.0f, 30.7f); z.Pos = new Vector3(215.9f, -810.0f, 30.7f); World.Run(1200);
        Ok(J(z, "garage:park", (string)hereCar["plate"], 0).Contains("True"), "concessionario: l'auto comprata sul posto si parcheggia come le altre");
        ex("SetMoney").DynamicInvoke(1, "bank", 3500, "prova auto");
        string plateSell = carsOf(zcid).Cast<System.Collections.Generic.IDictionary<string, object>>().Select(c => (string)c["plate"]).First(p => p != plate1);
        long bankBefore = Convert.ToInt64(World.Bag("player:1", "bank"));
        Ok(J(z, "garage:sell", plateSell, 0).Contains("True") && carsOf(zcid).Count == 3 && !World.Kvp.ContainsKey("veh:" + plateSell) && !World.Kvp["vehicles:" + zcid].Contains(plateSell) && Convert.ToInt64(World.Bag("player:1", "bank")) == bankBefore + 4500 && World.Kvp["ledger"].Contains("Vendita auto"), "garage: rivendita al 60% in banca, KVP e indice aggiornati, registro movimenti");
        Func<string, System.Collections.Generic.IDictionary<string, object>> carInfo = plate => carsOf(zcid).Cast<System.Collections.Generic.IDictionary<string, object>>().First(c => (string)c["plate"] == plate);
        z.Pos = new Vector3(215.9f, -810.0f, 30.7f); World.Run(1200);
        int vehBefore = World.Vehicles.Count; World.Heard.Clear();
        string sumResp = J(z, "garage:summon", plate1, 0); World.Run(1000);
        int carEnt = World.Vehicles.Keys.Where(k => World.Cars.ContainsKey(k) && World.Cars[k].Plate == plate1).LastOrDefault();
        Ok(sumResp.Contains("True") && World.Vehicles.Count == vehBefore + 1 && carEnt != 0 && (carInfo(plate1)["state"] as string) == "out" && World.Heard.Any(h => h.StartsWith("nexo:vehicleSummoned 1 " + plate1)), "garage: richiamo al garage vicino, veicolo creato con la sua targa e stato fuori");
        Ok(World.Cars[carEnt].Plate == plate1 && World.Cars[carEnt].Color1 == 0 && World.Cars[carEnt].Type == "automobile", "garage: targa, colore e tipo del veicolo di proprietà impostati");
        string platePark = carsOf(zcid).Cast<System.Collections.Generic.IDictionary<string, object>>().Select(c => (string)c["plate"]).First(p => p != plate1);
        Ok(!J(z, "garage:summon", platePark, 0).Contains("True"), "garage: non si richiama una seconda auto mentre una è fuori");
        z.Pos = new Vector3(0, 0, 30); World.Run(1200);
        Ok(!J(z, "garage:park", plate1, 0).Contains("True") && (carInfo(plate1)["state"] as string) == "out", "garage: lontano dal garage non si parcheggia");
        z.Pos = new Vector3(215.9f, -810.0f, 30.7f); World.Run(1200);
        string parkResp = J(z, "garage:park", plate1, 0);
        Ok(parkResp.Contains("True") && !World.Vehicles.ContainsKey(carEnt) && (carInfo(plate1)["state"] as string) == "parked" && (string)carInfo(plate1)["garage"] == "centro", "garage: parcheggio al garage vicino, entità tolta e stato in garage");
        J(z, "garage:summon", plate1, 0); World.Run(1000);
        int carEnt2 = World.Vehicles.Keys.Where(k => World.Cars.ContainsKey(k) && World.Cars[k].Plate == plate1).Last();
        z.Vehicle = 0; z.Pos = new Vector3(215.9f, -810.0f, 30.7f); E(z, "ench_core:server:trunk", new object[] { carEnt2 });
        World.Run(400); string ownedBag = z.Rpc("inv:get");
        Ok(z.Menu == "inventory" && ownedBag.Contains("\"label\":\"Baule\"") && ownedBag.Contains("\"temporary\":false"), "garage: il baule dell'auto di proprietà si apre e non è provvisorio");
        World.Net(z, "ench_core:server:stashClose"); World.Run(5500);
        World.Vehicles.Remove(carEnt2); World.Heard.Clear(); World.Run(2500);
        Ok((carInfo(plate1)["state"] as string) == "impounded" && (string)carInfo(plate1)["reason"] == "distrutta" && Convert.ToInt32(carInfo(plate1)["fee"]) == 50 && World.Heard.Any(h => h.StartsWith("nexo:vehicleImpounded 1 " + plate1 + " asea distrutta 50")), "sequestro: auto distrutta va al sequestro con la tariffa del punto più vicino");
        World.Heard.Clear(); long bankImp = Convert.ToInt64(World.Bag("player:1", "bank"));
        Ok(J(z, "garage:release", plate1, 0).Contains("True") && (carInfo(plate1)["state"] as string) == "parked" && Convert.ToInt64(World.Bag("player:1", "bank")) == bankImp - 50 && World.Heard.Any(h => h.StartsWith("nexo:vehicleReleased 1 " + plate1 + " asea 50")), "sequestro: pagando la tariffa l'auto torna in garage");
        J(z, "garage:summon", platePark, 0); World.Run(5500);
        int carEnt3 = World.Vehicles.Keys.Where(k => World.Cars.ContainsKey(k) && World.Cars[k].Plate == platePark).Last();
        World.Vehicles.Remove(carEnt3); World.Run(2500);
        ex("SetMoney").DynamicInvoke(1, "cash", 0, "x"); ex("SetMoney").DynamicInvoke(1, "bank", 0, "x");
        Ok((carInfo(platePark)["state"] as string) == "impounded" && !J(z, "garage:release", platePark, 0).Contains("True") && (carInfo(platePark)["state"] as string) == "impounded", "sequestro: senza soldi l'auto non si libera");
        ex("SetMoney").DynamicInvoke(1, "bank", 50, "x"); World.Heard.Clear();
        Ok(J(z, "garage:release", platePark, 0).Contains("True") && (carInfo(platePark)["state"] as string) == "parked" && Convert.ToInt64(World.Bag("player:1", "bank")) == 0 && World.Heard.Any(h => h.StartsWith("nexo:vehicleReleased 1 " + platePark)), "sequestro: pagando esattamente la tariffa resta con 0 in banca");
        J(z, "garage:summon", platePark, 0); World.Run(1000);
        int farCar = World.Vehicles.Keys.Where(k => World.Cars.ContainsKey(k) && World.Cars[k].Plate == platePark).Last();
        var carHome = World.Cars[farCar].Pos; World.Cars[farCar].Pos = new Vector3(900, 900, 30);
        string farPark = J(z, "garage:park", platePark, 0);
        Ok(!farPark.Contains("True") && farPark.Contains("Porta l'auto") && World.Vehicles.ContainsKey(farCar) && (carInfo(platePark)["state"] as string) == "out", "garage: con l'auto lontana non si parcheggia, anche stando al garage");
        World.Cars[farCar].Pos = carHome;
        World.Drop(1, "linea caduta"); World.Run(2000);
        Ok((carInfo(platePark)["state"] as string) == "parked" && Convert.ToInt32(carInfo(platePark)["fee"]) == 0 && !World.Vehicles.ContainsKey(farCar), "garage: chi si disconnette ritrova l'auto in garage senza sequestro");
        z = World.Join(1, "Nico"); World.Run(3000); Go("rpfull", z); World.Run(1500);
        z.Pos = new Vector3(215.9f, -810.0f, 30.7f); World.Run(1200);
        Ok(J(z, "garage:summon", platePark, 0).Contains("True") && (carInfo(platePark)["state"] as string) == "out", "garage: al rientro l'auto si ritira gratis"); World.Run(500);
        Go("lobby", z, b); World.Run(1000);
        string lobbyDealer = J(z, "dealer:list", "", 0);
        Ok((carInfo(platePark)["state"] as string) == "impounded" && (string)carInfo(platePark)["reason"] == "abbandonata" && lobbyDealer.Contains("\"open\":false") && !J(z, "garage:summon", platePark, 0).Contains("True"), "garage: uscendo dall'RP l'auto fuori va al sequestro e in lobby le RPC restano chiuse");

        // --- M3: società, cassa del lavoro, stipendi automatici e fatture
        Go("rpfull", z, b); World.Run(1500);
        ex("SetMoney").DynamicInvoke(0, "society:corriere", 0, "pulizia test M3");
        hire("1", "corriere", "1"); hire("2", "corriere", "0");
        z.Pos = new Vector3(78.9f, 111.6f, 81.2f); World.Run(1200);
        Ok(J(z, "jobs:duty", "", 0).Contains("True") && (bool)World.Bag("player:1", "duty"), "società: dipendente in turno al lavoro di casa");
        string si = J(z, "society:info", "", 0);
        Ok(si.Contains("True") && si.Contains("\"cassa\":true") && si.Contains("\"job\":\"corriere\"") && si.Contains("\"gradeName\":\"Corriere\"") && si.Contains("\"canManage\":false") && si.Contains("\"canDeposit\":true") && si.Contains("\"duty\":true") && si.Contains("\"cashGrade\":2") && si.Contains("\"cashGradeName\":\"Capo corriere\"") && si.Contains("\"balance\":null") && si.Contains("\"ledger\":[]"), "società: il dipendente non autorizzato non vede saldo né movimenti della cassa");
        Ok(!J(z, "society:withdraw", "", 100).Contains("True"), "società: il dipendente non può prelevare dalla cassa");
        ex("SetMoney").DynamicInvoke(1, "cash", 1000, "prova cassa");
        string dep = J(z, "society:deposit", "", 1000);
        Ok(dep.Contains("True") && Cash(z) == 0 && Convert.ToInt64(ex("GetSocietyMoney").DynamicInvoke("corriere")) == 1000 && World.Kvp["account:society:corriere"] == "1|1000" && World.Kvp["ledger"].Contains("Versamento cassa") && !dep.Contains("\"balance\":1"), "società: versamento del dipendente in turno nella cassa, saldo ancora nascosto a chi non gestisce");
        J(z, "jobs:duty", "", 0);
        ex("SetMoney").DynamicInvoke(1, "cash", 100, "prova cassa");
        Ok(!J(z, "society:deposit", "", 100).Contains("True") && Convert.ToInt64(ex("GetSocietyMoney").DynamicInvoke("corriere")) == 1000 && Cash(z) == 100, "società: fuori turno non si versa nella cassa");
        hire("1", "corriere", "2"); World.Run(500);
        string sm = J(z, "society:info", "", 0);
        Ok(sm.Contains("True") && sm.Contains("\"canManage\":true") && sm.Contains("\"balance\":1000") && sm.Contains("\"ledger\":[{") && sm.Contains("Versamento cassa") && sm.Contains("\"members\":[{") && sm.Contains("\"id\":2") && sm.Contains("Prova Bea"), "società: il grado autorizzato vede saldo, movimenti e colleghi online");
        long bank0 = Convert.ToInt64(World.Bag("player:1", "bank"));
        World.Heard.Clear();
        string wd = J(z, "society:withdraw", "", 400);
        Ok(wd.Contains("True") && Convert.ToInt64(ex("GetSocietyMoney").DynamicInvoke("corriere")) == 600 && Convert.ToInt64(World.Bag("player:1", "bank")) == bank0 + 400 && World.Kvp["ledger"].Contains("Prelievo cassa") && World.Heard.Contains("nexo:moneyChanged 1 society:corriere -400 600 Prelievo cassa"), "società: il grado autorizzato preleva dalla cassa in banca, con registro e avviso");
        Ok(!J(z, "society:withdraw", "", 99999).Contains("True") && Convert.ToInt64(ex("GetSocietyMoney").DynamicInvoke("corriere")) == 600 && Convert.ToInt64(World.Bag("player:1", "bank")) == bank0 + 400, "società: non si preleva più di quanto c'è in cassa");
        // stipendio automatico: ogni 10 minuti (stipendi_ogni = 600 in lavori.cfg), solo in turno
        hire("1", "meccanico", "0"); World.Run(500);
        z.Pos = new Vector3(-337.4f, -136.9f, 39.0f); World.Run(1200);
        long cashMecc = Cash(z);
        Ok(J(z, "jobs:duty", "", 0).Contains("True") && (bool)World.Bag("player:1", "duty"), "stipendi: turno iniziato come meccanico");
        World.Run(602000);
        Ok(Cash(z) == cashMecc + 30 && World.Kvp["ledger"].Contains("Stipendio") && World.Kvp["actions"].Contains("|stipendio|") && z.Last("notify").Contains("Stipendio"), "stipendi: dopo 10 minuti in turno arriva lo stipendio del grado, con registro movimenti, azioni e avviso");
        J(z, "jobs:duty", "", 0);
        int uiOff = z.Ui.Count;
        World.Run(602000);
        // venti minuti simulati fanno venire fame e sete: si riparte sazi, per non falsare le prove sulla salute piu' avanti
        ex("SetNeeds").DynamicInvoke(1, 100, 100); ex("SetNeeds").DynamicInvoke(2, 100, 100);
        Ok(!z.Ui.Skip(uiOff).Any(u => u.Contains("Stipendio")) && !(bool)World.Bag("player:1", "duty"), "stipendi: fuori turno non arriva nessuno stipendio");
        // fatture: il responsabile del taxi ne emette una a Bea; Bea la paga una volta sola
        hire("1", "taxi", "2"); hire("2", "taxi", "0"); World.Run(500);
        z.Pos = new Vector3(120, 210, 30); b.Pos = new Vector3(122, 211, 30); World.Run(1200);
        ex("SetMoney").DynamicInvoke(2, "cash", 1000, "prova fatture"); ex("SetMoney").DynamicInvoke(2, "bank", 0, "prova fatture");
        string bcid = (string)((System.Collections.Generic.IDictionary<string, object>)ex("GetPlayer").DynamicInvoke(2))["cid"];
        World.Heard.Clear();
        string invRpc = J(z, "invoice:create", "2|250|Multa divise", 7);
        Ok(invRpc.Contains("True") && invRpc.Contains("\"id\":1") && World.Kvp["invoice:1"].StartsWith("1|1|" + bcid + "|taxi|") && World.Kvp["invoices:" + bcid] == "1|1" && b.Last("notify").Contains("Nuova fattura #1: $250") && World.Heard.Any(h => h.StartsWith("nexo:invoiceCreated 2 1 " + bcid + " taxi 250 Multa divise ")), "fatture: emessa dal responsabile, salvata in KVP con indice, notificata al debitore e annunciata");
        Ok(!J(b, "invoice:create", "1|50|Non sono il capo", 0).Contains("True") && !J(z, "invoice:pay", "", 1).Contains("True"), "fatture: solo chi gestisce la cassa emette, e solo il debitore paga la propria fattura");
        z.Pos = new Vector3(500, 500, 30); World.Run(1200);
        string farInv = J(z, "invoice:create", "2|250|Lontano", 7);
        z.Pos = new Vector3(120, 210, 30); World.Run(1200);
        Ok(!farInv.Contains("True") && J(b, "invoice:list", "", 0).Contains("\"openTotal\":250") && J(b, "invoice:list", "", 0).Contains("\"issuerLabel\":\"Tassista\"") && J(b, "invoice:list", "", 0).Contains("\"reason\":\"Multa divise\""), "fatture: l'emittente deve essere vicino; il debitore vede la fattura con importo, motivo e stato");
        World.Heard.Clear();
        string paidRpc = J(b, "invoice:pay", "", 1);
        Ok(paidRpc.Contains("True") && Cash(b) == 750 && Convert.ToInt64(World.Bag("player:2", "bank")) == 0 && Convert.ToInt64(ex("GetSocietyMoney").DynamicInvoke("taxi")) == 250 && World.Kvp["account:society:taxi"] == "1|250" && World.Kvp["invoice:1"].Contains("|paid|") && World.Kvp["ledger"].Contains("Pagamento fattura") && World.Heard.Any(h => h.StartsWith("nexo:invoicePaid 2 1 " + bcid + " taxi 250")) && z.Ui.Any(u => u.Contains("Fattura #1 pagata")), "fatture: pagata dai contanti, accredito alla cassa del lavoro, stato pagata, avvisi e registro");
        Ok(!J(b, "invoice:pay", "", 1).Contains("True") && Cash(b) == 750 && Convert.ToInt64(ex("GetSocietyMoney").DynamicInvoke("taxi")) == 250, "fatture: il secondo pagamento della stessa fattura è rifiutato e non muove soldi");
        int inv2 = (int)ex("CreateInvoice").DynamicInvoke(bcid, "corriere", 100L, "Pedaggio", 0);
        var invInfo = (System.Collections.Generic.IDictionary<string, object>)ex("GetInvoice").DynamicInvoke(inv2);
        Ok(inv2 == 2 && invInfo != null && (string)invInfo["state"] == "open" && (string)invInfo["reason"] == "Pedaggio" && ((System.Collections.Generic.List<object>)ex("GetInvoices").DynamicInvoke(bcid)).Count == 2, "fatture: create e lette dagli export per gli altri script");
        ex("SetMoney").DynamicInvoke(2, "cash", 50, "prova fatture"); ex("SetMoney").DynamicInvoke(2, "bank", 500, "prova fatture");
        Ok((bool)ex("PayInvoice").DynamicInvoke(bcid, inv2) && Cash(b) == 0 && Convert.ToInt64(World.Bag("player:2", "bank")) == 450 && Convert.ToInt64(ex("GetSocietyMoney").DynamicInvoke("corriere")) == 700 && !(bool)ex("PayInvoice").DynamicInvoke(bcid, inv2), "fatture: pagamento con export, prima contanti poi banca; idempotente");
        string inv3 = J(z, "invoice:create", "2|5000|Riparazione", 3);
        int inv3id = inv3.Contains("\"id\":3") ? 3 : 0;
        Ok(inv3id == 3 && !J(b, "invoice:pay", "", inv3id).Contains("True") && ((System.Collections.Generic.IDictionary<string, object>)ex("GetInvoice").DynamicInvoke(inv3id))["state"] as string == "open", "fatture: senza soldi la fattura resta aperta");
        Go("lobby", z, b); World.Run(1000);

        // --- M9: moderazione (ban, storico accessi, ultimi personaggi, segnalazioni)
        Ok(!J(z, "admin:bans", "", 0).Contains("True") && !J(z, "admin:ban", "7|Non sono admin", 2).Contains("True"), "moderazione: RPC admin negate senza ACE");
        World.Admins.Add("1"); World.Run(1000);
        string bans0 = J(z, "admin:bans", "", 0);
        string hist0 = J(z, "admin:history", "Nico", 20);
        string chars0 = J(z, "admin:characters", "Nico", 20);
        Ok(bans0.Contains("True") && bans0.Contains("\"bans\":[]") && hist0.Contains("True") && hist0.Contains("\"result\":\"ok\"") && hist0.Contains("license:Nico") && chars0.Contains("True") && chars0.Contains("\"name\":\"Prova Nico\""), "moderazione: storico accessi e ultimi personaggi consultabili dall'admin");
        int zn = z.Ui.Count;
        Ok(J(b, "chat:send", "/report Un giocatore molesta in piazza", 0).Contains("True") && World.Kvp.ContainsKey("report:1") && World.Kvp["report:1"].StartsWith("1|1|") && World.Kvp["report:1"].Contains("|open|") && b.Last("notify").Contains("Segnalazione #1 inviata") && z.Ui.Skip(zn).Any(u => u.Contains("Segnalazione #1 da Prova Bea")), "segnalazioni: /report crea la segnalazione, avvisa chi scrive e gli admin online");
        string reports = J(z, "admin:reports", "", 20);
        Ok(reports.Contains("True") && reports.Contains("\"open\":1") && reports.Contains("\"reporterName\":\"Prova Bea\"") && reports.Contains("Un giocatore molesta in piazza") && reports.Contains("\"state\":\"open\""), "segnalazioni: elenco admin con stato aperto");
        int chatUiStart = b.Ui.Count;
        J(b, "chat:send", "/report", 0);
        Ok(!World.Kvp.ContainsKey("report:2") && b.Last("notify").Contains("Scrivi il motivo") && !b.Ui.Skip(chatUiStart).Any(u => u.Contains("\"action\":\"chat\"")), "segnalazioni: /report vuoto non passa e non finisce in chat");
        string closed = J(z, "admin:reportClose", "Risolto", 1);
        Ok(closed.Contains("True") && closed.Contains("\"open\":0") && closed.Contains("\"state\":\"closed\"") && closed.Contains("\"note\":\"Risolto\"") && World.Kvp["report:1"].Contains("|closed|") && World.Kvp["actions"].Contains("report:chiuso") && b.Ui.Any(u => u.Contains("La tua segnalazione #1") && u.Contains("chiusa")), "segnalazioni: l'admin la chiude con nota, resta nel registro azioni e il giocatore viene avvisato");
        Ok(!J(z, "admin:reportClose", "", 1).Contains("True"), "segnalazioni: una segnalazione già chiusa non si richiude");
        World.Heard.Clear();
        string banResp = J(z, "admin:ban", "7|Comportamento scorretto", 2);
        Ok(banResp.Contains("True") && !World.Clients.ContainsKey(2) && World.Kvp.ContainsKey("ban:license:Bea") && World.Kvp["ban:license:Bea"].StartsWith("1|license:Bea|Comportamento scorretto|") && banResp.Contains("\"license\":\"license:Bea\"") && banResp.Contains("\"permanent\":false") && World.Kvp["actions"].Contains("admin:ban"), "ban: l'admin con ACE banna, il giocatore viene espulso, KVP e registro azioni scritti");
        Ok(!J(z, "admin:ban", "7|", 1).Contains("True") && !J(z, "admin:ban", "7|x", 1).Contains("True"), "ban: motivo troppo corto o ban di se stesso rifiutati");
        World.Clients[2] = new Client { Id = 2, Name = "Bea", License = "license:Bea", AutoChar = false };
        World.Net(World.Clients[2], "ench_core:server:ready"); World.Run(800);
        Ok(!World.Clients.ContainsKey(2) && World.Logs.Any(l => l.Contains("accesso negato (ban): license:Bea")) && World.Kvp["access"].Contains("license:Bea") && World.Kvp["access"].Contains("banned"), "ban: al nuovo ingresso il giocatore bannato viene rifiutato e resta nello storico accessi");
        Ok(J(z, "admin:unban", "license:Bea", 0).Contains("True") && !World.Kvp.ContainsKey("ban:license:Bea") && World.Kvp["actions"].Contains("admin:unban"), "ban: revoca da parte dell'admin con registro azioni");
        Ok(!J(z, "admin:unban", "license:Bea", 0).Contains("True"), "ban: revoca di un ban inesistente rifiutata");
        World.Kvp["ban:license:Elena"] = "1|license:Elena|Vecchio ban|1000|2000|console";
        var e6 = World.Join(6, "Elena"); World.Run(3000);
        Ok(World.Clients.ContainsKey(6) && !World.Kvp.ContainsKey("ban:license:Elena") && World.Kvp["access"].Contains("license:Elena") && World.Kvp["actions"].Contains("ban:scaduto"), "ban: un ban scaduto si rimuove da solo e lascia entrare il giocatore");
        World.Drop(6, "x"); World.Run(500);
        ((Delegate)World.Commands["ban"]).DynamicInvoke(0, new System.Collections.Generic.List<object> { "license:TestBan", "0", "Ban", "da console" }, "");
        Ok(World.Kvp.ContainsKey("ban:license:TestBan") && World.Kvp["ban:license:TestBan"].Contains("|0|console") && World.Kvp["actions"].Contains("admin:ban"), "ban: comando console con durata permanente (0)");
        int logsBan = World.Logs.Count;
        ((Delegate)World.Commands["bans"]).DynamicInvoke(0, new System.Collections.Generic.List<object>(), "");
        var banLogs = World.Logs.Skip(logsBan).ToList();
        Ok(banLogs.Any(l => l.Contains("ban attivi: 1")) && banLogs.Any(l => l.Contains("license:TestBan") && l.Contains("permanente")), "ban: comando console bans elenca i ban attivi");
        ((Delegate)World.Commands["unban"]).DynamicInvoke(0, new System.Collections.Generic.List<object> { "license:TestBan" }, "");
        Ok(!World.Kvp.ContainsKey("ban:license:TestBan"), "ban: comando console unban rimuove il ban");
        b = World.Join(2, "Bea"); World.Run(3000);
        Ok(World.Clients.ContainsKey(2), "ban: dopo la revoca il giocatore rientra normalmente");
        World.Admins.Clear();

        // --- accessi e sicurezza (sicurezza.cfg)
        const string G = "111111111111111111", R1 = "222222222222222222", R2 = "333333333333333333", DU = "discord:444444444444444444";
        Action<string, System.Collections.Generic.List<object>> cmd = (n, l) => ((Delegate)World.Commands[n]).DynamicInvoke(0, l, "");
        Action<string, string> set = (k, v) => World.Convars[k] = v;
        Ok(World.Knock("Ospite", "license:Ospite") == "OK" && World.Knock("Senza", "steam:1") == "Licenza Rockstar non trovata.", "porta: di fabbrica basta la licenza Rockstar, che serve sempre");
        set("ench_local_only", "1"); World.Endpoint = "192.168.1.20";
        string fromLan = World.Knock("Vicino", "license:Vicino"); World.Admins.Add((65600 + World.Doors.Count).ToString()); string adminLan = World.Knock("Capo", "license:Capo"); World.Admins.Clear();
        World.Endpoint = "127.0.0.1"; string fromHere = World.Knock("Io", "license:Io"); World.Convars.Remove("ench_local_only"); World.Endpoint = "192.168.1.20"; string openLan = World.Knock("Vicino", "license:Vicino"); World.Endpoint = "127.0.0.1";
        Ok(fromLan.Contains("in prova") && adminLan.Contains("in prova") && fromHere == "OK" && openLan == "OK", "porta: con ench_local_only entra solo il computer che ospita il server, admin compresi");
        set("ench_local_only", "1"); World.Endpoint = "192.168.1.20"; World.Join(9, "Tunnel"); World.Run(2000); bool tunnelOut = !World.Clients.ContainsKey(9);
        World.Endpoint = "127.0.0.1"; World.Join(9, "Tunnel"); World.Run(2000); bool hereIn = World.Clients.ContainsKey(9); World.Drop(9, "x"); World.Run(500); World.Convars.Remove("ench_local_only");
        Ok(tunnelOut && hereIn, "porta: con ench_local_only l'indirizzo si ricontrolla anche dopo l'ingresso");
        set("ench_access_steam", "1"); set("ench_access_help", "Info: discord.gg/prova");
        string noSteam = World.Knock("Ospite", "license:Ospite");
        Ok(noSteam.Contains("Steam") && noSteam.EndsWith("discord.gg/prova") && World.Knock("Ospite", "license:Ospite", "steam:1100001") == "OK" && World.Kvp["access"].Contains("Steam mancante"), "porta: Steam obbligatorio, il rifiuto spiega cosa manca e resta nello storico");
        set("ench_access_steam", "0"); set("ench_access_discord", "1");
        Ok(World.Knock("Ospite", "license:Ospite").Contains("Discord") && World.Knock("Ospite", "license:Ospite", DU) == "OK" && World.Requests.Count == 0, "porta: Discord collegato obbligatorio, senza bot e senza chiamate a Discord");
        set("ench_access_discord", "0"); set("ench_access_list", "1");
        string noList = World.Knock("Ospite", "license:Ospite1234");
        Ok(noList.Contains("approvato") && noList.Contains("codice: Ospite12."), "porta: lista approvati, chi non c'e' riceve il codice da dare allo staff");
        Ok(!J(z, "admin:allow", "license:Ospite1234|Ospite", 0).Contains("True"), "lista approvati: un giocatore normale non approva nessuno");
        World.Admins.Add("1"); World.Run(1000);
        string al = J(z, "admin:allow", "license:Ospite1234|Ospite", 0);
        Ok(al.Contains("True") && al.Contains("\"enabled\":true") && al.Contains("license:Ospite1234") && World.Kvp.ContainsKey("allow:license:Ospite1234") && World.Knock("Ospite", "license:Ospite1234") == "OK", "lista approvati: l'admin approva dal pannello e la persona entra");
        Ok(!J(z, "admin:allow", "ciao|x", 0).Contains("True") && J(z, "admin:disallow", "license:Ospite1234", 0).Contains("True") && World.Knock("Ospite", "license:Ospite1234").Contains("approvato"), "lista approvati: codice storto rifiutato, chi viene tolto non entra piu'");
        cmd("approva", new System.Collections.Generic.List<object> { "444444444444444444", "Amico", "di", "Nico" });
        Ok(World.Kvp["allow:" + DU].Contains("|Amico di Nico|") && World.Knock("Altro", "license:Altro", DU) == "OK", "lista approvati: comando approva con un ID Discord");
        cmd("disapprova", new System.Collections.Generic.List<object> { DU }); World.Admins.Clear();
        World.Admins.Add((65600 + World.Doors.Count).ToString()); Ok(World.Knock("Capo", "license:Capo") == "OK", "porta: un admin entra anche se non e' in lista"); World.Admins.Clear();
        set("ench_access_list", "0"); set("ench_access_guild", G); set("ench_access_roles", R1 + "," + R2);
        Ok(World.Knock("Ospite", "license:Ospite", DU).Contains("Riprova") && World.Requests.Count == 0, "Discord: senza token non si chiama nessuno e non si entra");
        set("ench_discord_token", "finto.token-di_prova.1234567890");
        World.Web = q => Tuple.Create(200, "{\"nick\":\"\\\"roles\\\":[\\\"" + R1 + "\\\"]\",\"roles\":[\"555555555555555555\"]}");
        string noRole = World.Knock("Furbo", "license:Furbo", DU);
        World.Web = q => Tuple.Create(200, "{\"roles\":[\"555555555555555555\",\"" + R2 + "\"],\"user\":{}}");
        Ok(noRole.Contains("ruolo") && World.Knock("Ospite", "license:Ospite", DU) == "OK" && World.Requests.Last().Contains("/guilds/" + G + "/members/444444444444444444") && World.Requests.Last().Contains("Bot finto.token"), "Discord: serve un ruolo vero (un soprannome non lo finge), chi lo riceve entra subito");
        World.Web = q => Tuple.Create(500, ""); int asked = World.Requests.Count;
        Ok(World.Knock("Ospite", "license:Ospite", DU) == "OK" && World.Requests.Count == asked && World.Knock("Nuovo", "license:Nuovo", "discord:666666666666666666").Contains("Riprova"), "Discord fermo: chi e' gia' stato visto entra, gli altri aspettano");
        World.Web = q => Tuple.Create(404, "{\"message\":\"Unknown Member\",\"code\":10007}");
        Ok(World.Knock("Nuovo", "license:Nuovo", "discord:666666666666666666").Contains("far parte"), "Discord: chi non e' nel server viene invitato a entrarci");
        World.Web = q => Tuple.Create(404, "{\"message\":\"Unknown Guild\",\"code\":10004}"); World.Run(61000); int logG = World.Logs.Count;
        Ok(World.Knock("Nuovo", "license:Nuovo", "discord:666666666666666666").Contains("Riprova") && World.Logs.Skip(logG).Any(l => l.Contains("ench_access_guild")), "Discord: server sbagliato, il motivo va in console e non al giocatore");
        int tries = 0; World.Web = q => ++tries == 1 ? Tuple.Create(429, "{\"retry_after\": 1.5}") : Tuple.Create(200, "{\"roles\":[\"" + R1 + "\"]}");
        Ok(World.Knock("Nuovo", "license:Nuovo", "discord:777777777777777777") == "OK" && tries == 2, "Discord: se chiede di rallentare si aspetta e si riprova");
        World.Web = q => null; Ok(World.Knock("Muto", "license:Muto", "discord:888888888888888888").Contains("Riprova"), "Discord: nessuna risposta, il giocatore non resta appeso");
        Ok(!World.Logs.Any(l => l.Contains("finto.token")), "il token del bot non finisce mai nei registri");
        // Chi salta la porta (ench_core riavviato) si ricontrolla all'ingresso.
        World.Web = q => Tuple.Create(404, "{\"code\":10007}");
        var w = new Client { Id = 7, Name = "Salta", License = "license:Salta", Ids = { "discord:999999999999999999" } }; World.Clients[7] = w; World.Net(w, "ench_core:server:ready"); World.Run(500);
        Ok(!World.Clients.ContainsKey(7), "chi non e' passato dalla porta viene ricontrollato e mandato via");
        World.Web = q => Tuple.Create(500, ""); w = new Client { Id = 7, Name = "Salta", License = "license:Salta", Ids = { "discord:999999999999999999" } }; World.Clients[7] = w; World.Net(w, "ench_core:server:ready"); World.Run(3000);
        Ok(World.Clients.ContainsKey(7) && w.Mode == "lobby", "un guasto di Discord non butta fuori chi e' gia' in gioco"); World.Drop(7, "x"); World.Run(500);
        set("ench_access_guild", "il mio server"); int logB = World.Logs.Count; cmd("accessi", new System.Collections.Generic.List<object>());
        Ok(World.Knock("Ospite", "license:Ospite", DU).Contains("Avvisa lo staff") && World.Logs.Skip(logB).Any(l => l.Contains("solo cifre")), "sicurezza.cfg scritto male: chiuso ai giocatori, spiegato in console");
        foreach (string k in new[] { "ench_access_guild", "ench_access_roles", "ench_access_help", "ench_discord_token" }) World.Convars.Remove(k);
        // Ban su tutti gli account collegati.
        World.Clients[7] = w = new Client { Id = 7, Name = "Baro", License = "license:Baro", Ids = { "steam:110000999", "discord:123456789012345678" } }; World.Net(w, "ench_core:server:ready"); World.Run(3000);
        cmd("ban", new System.Collections.Generic.List<object> { "7", "0", "Trucchi" });
        Ok(!World.Clients.ContainsKey(7) && World.Kvp["ban:license:Baro"].StartsWith("2|license:Baro|Trucchi|") && World.Knock("Baro2", "license:Nuova", "steam:110000999").Contains("Sei bannato: Trucchi"), "ban: vale anche con un'altra licenza se lo Steam e' lo stesso");
        World.Knock("Baro", "license:Baro", "discord:123456789012345679");
        Ok(World.Knock("Baro3", "license:Altra", "discord:123456789012345679").Contains("Sei bannato") && World.Knock("Onesto", "license:Onesto", "steam:110000998") == "OK", "ban: gli account nuovi di un bannato si aggiungono, gli altri entrano");
        cmd("unban", new System.Collections.Generic.List<object> { "license:Baro" }); Ok(World.Knock("Baro2", "license:Nuova", "steam:110000999") == "OK", "ban: la revoca libera tutti gli account");
        // Guardia: avvisa, poi blocca.
        set("ench_guard_models", "rhino, hydra"); World.Admins.Add("1"); World.Heard.Clear();
        Ok(World.Spawn(2, "rhino") && World.Kvp["actions"].Contains("guardia:creazione") && z.Last("notify").Contains("rhino") && World.Heard.Any(h => h.StartsWith("nexo:guard 2 creazione")), "guardia: di fabbrica avvisa gli admin e non blocca");
        set("ench_guard", "2");
        Ok(!World.Spawn(2, "rhino") && World.Spawn(2, "blista") && World.Spawn(2, "rhino", 5) && World.Spawn(0, "rhino") && World.Spawn(1, "rhino"), "guardia: blocca solo il modello vietato creato da un giocatore, non traffico, server o admin");
        int made = 0; for (int i = 0; i < 100; i++) if (World.Spawn(2, "prop_box")) made++;
        Ok(made >= 38 && made <= 40, "guardia: raffica di oggetti fermata al limite (" + made + ")"); World.Run(11000); Ok(World.Spawn(2, "prop_box"), "guardia: dopo una pausa si puo' creare di nuovo");
        World.Run(6000); World.Heard.Clear(); int uiB = b.Ui.Count; for (int i = 0; i < 400; i++) World.Net(b, "ench_nui:server:rpc", 5, "ping", "", "0");
        Ok(b.Ui.Count - uiB == 120 && World.Heard.Count(h => h.StartsWith("nexo:guard 2 messaggi")) == 1, "guardia: raffica di messaggi scartata oltre il limite, un solo avviso (" + (b.Ui.Count - uiB) + ")");
        World.Run(5000); Ok(Rpc(b, "ping").Contains("True"), "guardia: passata la raffica il giocatore torna a posto");
        set("ench_guard", "0"); Ok(World.Spawn(2, "rhino"), "guardia: spenta non tocca nulla");
        World.Convars.Remove("ench_guard"); World.Admins.Clear(); World.Run(6000);
        World.Net(z, "playerConnecting", "Finto", null, new System.Dynamic.ExpandoObject()); World.Net(z, "__cfx_internal:httpResponse", 1, 200, "{}", null, null);
        Ok(World.Failures == 0, "un client non puo' fingere un ingresso ne' una risposta di Discord");

        // --- M4: polizia, carcere, multe ed EMS
        Go("rpfull", z, b); World.Run(1500);
        hire("1", "police", "0"); World.Run(500);
        z.Pos = new Vector3(441.2f, -982.0f, 30.7f); World.Run(1200);
        Ok(J(z, "jobs:duty", "", 0).Contains("True") && (bool)World.Bag("player:1", "duty") && z.Arms == "WEAPON_PISTOL:48,WEAPON_NIGHTSTICK:1" && ((string)World.Bag("player:1", "job")) == "police", "polizia: turno in sede con armi di servizio dal lavori.cfg");
        z.Pos = new Vector3(100, 200, 30); b.Pos = new Vector3(102, 201, 30); World.Run(1200);
        string pi = J(z, "police:info", "", 0);
        string pib = J(b, "police:info", "", 0);
        Ok(pi.Contains("True") && pi.Contains("\"open\":true") && pi.Contains("\"job\":\"police\"") && pi.Contains("\"jobLabel\":\"Polizia\"") && pi.Contains("\"near\":[{") && pi.Contains("\"id\":2") && pi.Contains("\"near\":true") && pi.Contains("\"jailed\":false"), "polizia: info elenca i giocatori vicini con distanza e stato");
        Ok(pib.Contains("True") && pib.Contains("\"open\":false") && pib.Contains("\"near\":[]") && !J(b, "police:arrest", "60|Non sono polizia", 1).Contains("True"), "polizia: un civile non vede i vicini e non può arrestare");
        // turno di Bea (taxi) che verrà chiuso dall'arresto
        hire("2", "taxi", "0"); b.Pos = new Vector3(903.3f, -170.5f, 74.1f); World.Run(1200);
        Ok(J(b, "jobs:duty", "", 0).Contains("True") && (bool)World.Bag("player:2", "duty"), "polizia: Bea in turno come tassista prima dell'arresto");
        b.Pos = new Vector3(102, 201, 30); World.Run(1200);
        World.Heard.Clear();
        string arr = J(z, "police:arrest", "60|Rissa in piazza", 2);
        Ok(arr.Contains("True") && b.Jailed && b.Bucket == 8002 && (bool)World.Bag("player:2", "jail") && !(bool)World.Bag("player:2", "duty") && b.Ui.Any(u => u.Contains("Arrestato:")) && World.Heard.Any(h => h.StartsWith("nexo:playerJailed 2 60 Rissa in piazza 1")) && World.Kvp["actions"].Contains("carcere:arresto"), "polizia: arresto con teleport in cella, stato jail, turno di lavoro chiuso e avviso pubblico");
        Ok(Convert.ToBoolean(((System.Collections.Generic.IDictionary<string, object>)ex("GetJail").DynamicInvoke(2))["jailed"]) && Convert.ToBoolean(((System.Collections.Generic.IDictionary<string, object>)ex("GetPlayer").DynamicInvoke(2))["jailed"]) && Convert.ToBoolean(ex("IsPolice").DynamicInvoke(1)) && !Convert.ToBoolean(ex("IsPolice").DynamicInvoke(2)), "polizia: export GetJail/GetPlayer.jailed/IsPolice");
        Ok(!J(b, "inv:get", "", 0).Contains("True") && J(b, "inv:get", "", 0).Contains("cella") && !J(b, "shop:list", "", 0).Contains("True") && !J(b, "jobs:duty", "", 0).Contains("True") && J(b, "invoice:list", "", 0).Contains("True") && J(b, "police:info", "", 0).Contains("\"jailed\":true"), "carcere: in cella borsa, negozio e lavoro bloccati; fatture e info carcere restano accessibili");
        int modeBefore = World.Clients[2].Bucket; b.Rpc("modes:set", "arena"); World.Run(500);
        Ok(b.Mode == "rpfull" && b.Bucket == modeBefore, "carcere: in cella non si cambia modalità");
        Ok(!J(z, "police:release", "", 2).Contains("True") && b.Jailed, "carcere: un agente di pari grado non può scarcerare");
        hire("1", "police", "1"); World.Run(500);
        z.Pos = new Vector3(441.2f, -982.0f, 30.7f); World.Run(1200);
        Ok(J(z, "jobs:duty", "", 0).Contains("True"), "polizia: turno ripreso da Ispettore");
        World.Heard.Clear();
        Ok(J(z, "police:release", "", 2).Contains("True") && !b.Jailed && b.Bucket == 0 && !(bool)World.Bag("player:2", "jail") && World.Heard.Any(h => h.StartsWith("nexo:playerReleased 2 scarcerazione anticipata 1")) && World.Kvp["actions"].Contains("carcere:rilascio"), "carcere: il grado superiore scarcera in anticipo e riporta il giocatore in città");
        z.Pos = new Vector3(100, 200, 30); b.Pos = new Vector3(102, 201, 30); World.Run(1200);
        World.Heard.Clear();
        Ok(J(z, "police:arrest", "10|Disturbo", 2).Contains("True") && b.Jailed, "carcere: secondo arresto con pena breve (10 s)");
        World.Run(9500); Ok(b.Jailed, "carcere: prima della scadenza resta in cella");
        World.Run(1500); Ok(!b.Jailed && b.Bucket == 0 && World.Heard.Any(h => h.StartsWith("nexo:playerReleased 2 fine pena 0")) && World.Kvp["actions"].Contains("carcere:rilascio"), "carcere: allo scadere del timer il rilascio è automatico");
        Ok(J(z, "police:arrest", "60|Altro", 2).Contains("True") && b.Jailed, "carcere: terzo arresto per il comando console");
        ((Delegate)World.Commands["scarcera"]).DynamicInvoke(0, new System.Collections.Generic.List<object> { "2" }, "");
        Ok(!b.Jailed && b.Bucket == 0, "carcere: comando console scarcera <id> libera subito");
        World.Run(500);
        // chi esce dal gioco non cancella la pena
        Func<int> jailLeft = () => Convert.ToInt32(((System.Collections.Generic.IDictionary<string, object>)ex("GetJail").DynamicInvoke(2))["left"]);
        Ok(!World.Kvp.ContainsKey("jail:" + bcid), "carcere: dopo il rilascio non resta nessuna pena salvata");
        b.Pos = new Vector3(102, 201, 30); World.Run(1200);
        Ok(J(z, "police:arrest", "60|Tentata fuga", 2).Contains("True") && b.Jailed && World.Kvp["jail:" + bcid].StartsWith("1|60|60|"), "carcere: la pena si salva subito all'arresto");
        World.Run(20000); int leftOut = jailLeft(); World.Drop(2, "x"); World.Run(30000);
        Ok(leftOut > 30 && leftOut < 45 && World.Kvp["jail:" + bcid].StartsWith("1|" + leftOut + "|60|"), "carcere: uscendo dal gioco la pena si ferma e resta salvata");
        b = World.Join(2, "Bea"); World.Run(3000); World.Heard.Clear();
        Go("rpfull", b); World.Run(1500);
        Ok(b.Jailed && b.Bucket == 8002 && (bool)World.Bag("player:2", "jail") && jailLeft() <= leftOut && jailLeft() > leftOut - 10 && World.Heard.Any(h => h.StartsWith("nexo:playerJailed 2 ")), "carcere: rientrando in città si torna in cella per il tempo rimasto");
        Ok(!J(b, "inv:get", "", 0).Contains("True") && World.Kvp["actions"].Contains("carcere:ripresa"), "carcere: dopo il rientro i blocchi valgono ancora");
        World.Run(leftOut * 1000 + 2000);
        Ok(!b.Jailed && b.Bucket == 0 && !World.Kvp.ContainsKey("jail:" + bcid), "carcere: scontato il tempo rimasto si esce e la pena salvata sparisce");
        World.Drop(2, "x"); World.Run(1000); b = World.Join(2, "Bea"); World.Run(3000); Go("rpfull", b); World.Run(1500);
        Ok(!b.Jailed && Math.Abs(b.Pos.X - 102f) < 1f && Math.Abs(b.Pos.Y - 201f) < 1f, "carcere: dopo la pena si riparte dal posto dell'arresto, non dalla cella");
        b.Pos = new Vector3(102, 201, 30); World.Run(1200);
        // multe dalla polizia (usano le fatture di M3)
        string fine = J(z, "police:fine", "200|Eccesso di velocità", 2);
        Ok(fine.Contains("True") && World.Kvp.ContainsKey("invoice:4") && World.Kvp["invoice:4"].Contains("|police|") && World.Kvp["invoice:4"].Contains("|200|") && World.Kvp["invoice:4"].Contains("Eccesso di velocità") && World.Kvp["actions"].Contains("multa:emessa") && b.Last("notify").Contains("Nuova fattura #4"), "multe: la polizia emette una fattura-multa collegata a M3, con registro azioni");
        long bBankBefore = Convert.ToInt64(World.Bag("player:2", "bank"));
        Ok(J(b, "invoice:pay", "", 4).Contains("True") && Convert.ToInt64(World.Bag("player:2", "bank")) == bBankBefore - 200 && Convert.ToInt64(ex("GetSocietyMoney").DynamicInvoke("police")) == 200 && World.Kvp["invoice:4"].Contains("|paid|"), "multe: il cittadino paga la multa dal telefono e la cassa della polizia viene accreditata");
        Ok(!J(z, "police:fine", "0|Zero", 2).Contains("True") && !J(z, "police:fine", "999999|Troppo", 2).Contains("True") && !J(z, "police:fine", "100|", 2).Contains("True") && !J(b, "police:fine", "100|Non polizia", 1).Contains("True"), "multe: importi fuori limite, motivi vuoti e non-poliziotti rifiutati");
        string fine2 = J(z, "police:fine", "300|Sosta vietata", 2);
        Ok(fine2.Contains("True") && J(b, "invoice:list", "", 0).Contains("\"openTotal\":5300"), "multe: quella non pagata resta un debito aperto (insieme alla fattura #3)");
        // EMS: chiamata di soccorso, cura e rianimazione con il medico in turno
        hire("2", "medico", "0"); World.Run(500);
        b.Pos = new Vector3(298.6f, -584.5f, 43.3f); World.Run(1200);
        Ok(J(b, "jobs:duty", "", 0).Contains("True"), "EMS: medico in turno in sede");
        z.Pos = new Vector3(300, -580, 43); World.Run(1200);
        int medUi = b.Ui.Count;
        Ok(J(z, "chat:send", "/soccorso", 0).Contains("True") && b.Ui.Skip(medUi).Any(u => u.Contains("Chiamata di soccorso")) && z.Last("notify").Contains("Soccorso chiamato"), "EMS: /soccorso avvisa i medici in turno con la posizione senza finire in chat");
        J(z, "chat:send", "/soccorso", 0);
        Ok(z.Last("notify").Contains("già chiamato"), "EMS: la chiamata di soccorso ha un limite anti-spam");
        z.Health = 150; int zBefore = z.Ui.Count; long medicCash = Cash(b);
        string heal = J(b, "ems:heal", "", 1);
        Ok(heal.Contains("True") && z.Health == 200 && b.Ui.Any(u => u.Contains("Hai curato")) && Cash(b) > medicCash, "EMS: il medico cura un ferito vivo vicino e viene pagato");
        Ok(!J(b, "ems:heal", "", 1).Contains("True"), "EMS: chi è già in salute non si cura di nuovo");
        World.Heard.Clear();
        z.Die(null, "WEAPON_KNIFE"); World.Run(3000);
        World.Net(b, "ench_jobs:server:revive", 1); World.Run(2500);
        Ok(!z.Dead && World.Heard.Any(h => h.StartsWith("nexo:playerRevived 1 2")), "EMS: il medico rianima a terra e parte l'avviso pubblico nexo:playerRevived");
        Go("lobby", z, b); World.Run(1000);

        // --- M5: abbigliamento, armeria e oggetti nuovi
        Go("rpfull", z, b); World.Run(1500);
        ((Delegate)World.Commands["soldi"]).DynamicInvoke(0, new System.Collections.Generic.List<object> { "1", "200000" }, "");
        ((Delegate)World.Commands["soldi"]).DynamicInvoke(0, new System.Collections.Generic.List<object> { "2", "60000" }, "");
        ex("ClearItems").DynamicInvoke(1, "phone");
        z.Pos = new Vector3(100, 200, 30); World.Run(1200);
        string m5far = J(z, "cloth:list", "", 0);
        Ok(m5far.Contains("\"open\":false") && m5far.Contains("abbigliamento") && m5far.Contains("{\"id\":\"maglia\",\"label\":\"Maglia o giacca\",\"index\":63,\"prop\":false,\"none\":false,\"price\":25}") && m5far.Contains("{\"id\":\"pantaloni\",\"label\":\"Pantaloni\",\"index\":55,\"prop\":false,\"none\":false,\"price\":30}") && m5far.Contains("{\"id\":\"cappello\",\"label\":\"Cappello\",\"index\":65,\"prop\":true,\"none\":true,\"price\":15}") && m5far.Contains("{\"id\":\"occhiali\",\"label\":\"Occhiali\",\"index\":67,\"prop\":true,\"none\":true,\"price\":15}"), "abbigliamento: elenco capi derivato da Look con prezzi dal file; lontano dal negozio non si compra");
        z.Pos = new Vector3(-165.2f, -304.9f, 39.7f); World.Run(1200);
        string m5cl = J(z, "cloth:list", "", 0);
        Ok(m5cl.Contains("\"open\":true") && m5cl.Contains("\"look\":\"") && m5cl.Contains("\"money\":"), "abbigliamento: vicino al negozio si apre e mostra soldi e look indossato");
        string m5before = z.Look; long m5money = Cash(z) + Convert.ToInt64(World.Bag("player:1", "bank"));
        string m5buy = J(z, "cloth:buy", "pantaloni|15|2", 0);
        var m5exp = m5before.Split(','); m5exp[55] = "15"; m5exp[56] = "2"; string m5after1 = string.Join(",", m5exp);
        Ok(m5buy.Contains("\"open\":true") && z.Look == m5after1 && Cash(z) + Convert.ToInt64(World.Bag("player:1", "bank")) == m5money - 30 && z.Ui.Any(u => u.Contains("Comprato: Pantaloni")) && World.Kvp["actions"].Contains("abbigliamento"), "abbigliamento: capo comprato in Full RP, prezzo scalato e Look aggiornato subito");
        Ok(!J(z, "cloth:buy", "pantaloni|15|2", 0).Contains("True") && !J(z, "cloth:buy", "pantaloni|-1|0", 0).Contains("True") && !J(z, "cloth:buy", "pantaloni|3000|0", 0).Contains("True") && !J(z, "cloth:buy", "pantaloni|1|99", 0).Contains("True") && !J(z, "cloth:buy", "boh|1|0", 0).Contains("True") && !J(z, "cloth:buy", "pantaloni|1", 0).Contains("True") && !J(b, "cloth:buy", "pantaloni|1|0", 0).Contains("True"), "abbigliamento: già indossato, fuori limite, sconosciuto e chi è lontano rifiutati");
        Ok(J(z, "cloth:buy", "cappello|5|1", 0).Contains("True") && J(z, "cloth:buy", "cappello|-1|0", 0).Contains("True") && z.Look.Split(',')[65] == "-1" && z.Look.Split(',')[66] == "0", "abbigliamento: accessorio messo e tolto (-1 = niente)");
        string m5base = z.Look; var m5lk = m5base.Split(','); m5lk[57] = (int.Parse(m5lk[57]) + 1).ToString(); m5lk[58] = "0"; m5lk[63] = (int.Parse(m5lk[63]) + 1).ToString(); m5lk[64] = "0"; string m5preview = string.Join(",", m5lk);
        m5money = Cash(z) + Convert.ToInt64(World.Bag("player:1", "bank"));
        string m5all = J(z, "cloth:buyAll", m5preview, 0);
        Ok(m5all.Contains("\"open\":true") && z.Look == m5preview && Cash(z) + Convert.ToInt64(World.Bag("player:1", "bank")) == m5money - (45 + 25) && World.Kvp["actions"].Contains("abbigliamento:completo") && z.Ui.Any(u => u.Contains("Comprato il completo: 2 capi")), "abbigliamento: completo comprato in blocco (scarpe + maglia) e applicato");
        var m5lf = z.Look.Split(','); m5lf[5] = (int.Parse(m5lf[5]) + 1).ToString(); string m5face = string.Join(",", m5lf);
        Ok(!J(z, "cloth:buyAll", m5face, 0).Contains("True") && J(z, "cloth:buyAll", m5face, 0).Contains("niente") && !J(z, "cloth:buyAll", "1,2,3", 0).Contains("True") && z.Look == m5preview, "abbigliamento: il completo ignora il viso (si comprano solo i capi) e rifiuta un aspetto non valido");
        World.Drop(1, "x"); World.Run(1000); z = World.Join(1, "Nico"); World.Run(2000); Go("rpfull", z); World.Run(1000);
        Ok(Rpc(z, "char:list").Contains(m5preview), "abbigliamento: il vestito comprato resta al rientro (salvato in Look, char v4 invariato)");
        z.Pos = new Vector3(100, 200, 30); World.Run(1200);
        string m5arFar = J(z, "armory:list", "", 0);
        Ok(m5arFar.Contains("\"open\":false") && m5arFar.Contains("armeria") && m5arFar.Contains("\"licenseOn\":false") && m5arFar.Contains("\"licensed\":true"), "armeria: lontano non si compra (porto d'armi spento di default)");
        z.Pos = new Vector3(-662.0f, -935.3f, 21.8f); World.Run(1200);
        string m5ar = J(z, "armory:list", "", 0);
        Ok(m5ar.Contains("\"open\":true") && m5ar.Contains("{\"name\":\"pistol\",\"price\":1500,\"weapon\":true}") && m5ar.Contains("{\"name\":\"ammo\",\"price\":30,\"weapon\":false}") && m5ar.Contains("{\"name\":\"smg\",\"price\":6000,\"weapon\":true}") && m5ar.Contains("{\"name\":\"ammo_smg\",\"price\":45,\"weapon\":false}") && m5ar.Contains("{\"name\":\"shotgun\",\"price\":4000,\"weapon\":true}") && m5ar.Contains("{\"name\":\"ammo_shotgun\",\"price\":40,\"weapon\":false}") && m5ar.Contains("{\"name\":\"repairkit\",\"price\":80,\"weapon\":false}") && !m5ar.Contains("\"name\":\"bandage\"") && !m5ar.Contains("\"name\":\"bread\""), "armeria: catalogo dal file con prezzi del Full RP (armi, munizioni, kit) e niente cibo");
        m5money = Cash(z) + Convert.ToInt64(World.Bag("player:1", "bank"));
        string m5pb = J(z, "armory:buy", "pistol", 1);
        Ok(m5pb.Contains("\"open\":true") && Cash(z) + Convert.ToInt64(World.Bag("player:1", "bank")) == m5money - 1500 && z.Rpc("inv:get").Contains("\"name\":\"pistol\"") && World.Kvp["actions"].Contains("armeria"), "armeria: pistola comprata (prezzo dal file, scalati i soldi, registro azioni)");
        Ok(J(z, "inv:use", "", slot(z, "pistol")).Contains("True") && z.Arms == "WEAPON_PISTOL:0", "armeria: la pistola comprata si impugna dall'inventario");
        Ok(J(z, "armory:buy", "smg", 1).Contains("\"open\":true") && J(z, "armory:buy", "ammo_smg", 2).Contains("\"open\":true") && J(z, "inv:use", "", slot(z, "smg")).Contains("True") && z.Arms == "WEAPON_SMG:0" && J(z, "inv:use", "", slot(z, "ammo_smg")).Contains("True") && z.Arms == "WEAPON_SMG:30" && have(1, "ammo_smg") == 1, "oggetti nuovi: mitraglietta e munizioni proprie (30 colpi), consumate una volta");
        Ok(!J(z, "armory:buy", "bread", 1).Contains("True") && !J(z, "armory:buy", "pistol", 0).Contains("True") && !J(z, "armory:buy", "pistol", 21).Contains("True") && !J(b, "armory:buy", "ammo", 1).Contains("True"), "armeria: cibo, quantità fuori limite e chi è lontano rifiutati");
        z.Pos = new Vector3(26, -1346, 29.5f); World.Run(1200);
        string m5shop = J(z, "shop:list", "", 0);
        Ok(m5shop.Contains("\"name\":\"bandage\"") && m5shop.Contains("\"name\":\"bandage\",\"price\":8") && !m5shop.Contains("\"name\":\"pistol\"") && !m5shop.Contains("\"name\":\"repairkit\"") && J(z, "shop:buy", "pistol", 1).Contains("armeria") && J(z, "shop:buy", "bandage", 2).Contains("True") && have(1, "bandage") == 2, "negozio generale: vende la benda nuova ma non armi e kit (che stanno in armeria)");
        z.Health = 150;
        Ok(J(z, "inv:use", "", slot(z, "bandage")).Contains("True") && z.Health == 175 && have(1, "bandage") == 1, "oggetti nuovi: la benda cura 25 di salute e si consuma");
        b.Pos = new Vector3(-662.0f, -935.3f, 21.8f); World.Run(1200);
        World.Convars["ench_gun_license"] = "polizia";
        string m5lic = J(b, "armory:list", "", 0);
        Ok(m5lic.Contains("\"open\":true") && m5lic.Contains("\"licenseOn\":true") && m5lic.Contains("\"licensed\":false") && J(b, "armory:buy", "pistol", 1).Contains("porto d'armi") && J(b, "armory:buy", "ammo", 1).Contains("\"open\":true") && have(2, "ammo") >= 1, "armeria: con porto d'armi attivo il civile non compra armi ma sì munizioni");
        m5money = Cash(b) + Convert.ToInt64(World.Bag("player:2", "bank"));
        Ok(J(b, "armory:buy", "ammo", 1).Contains("\"open\":true") && Cash(b) + Convert.ToInt64(World.Bag("player:2", "bank")) == m5money - 30, "armeria: le munizioni si pagano anche senza porto d'armi");
        hire("2", "police", "0"); World.Run(500);
        Ok(J(b, "armory:list", "", 0).Contains("\"licensed\":true") && J(b, "armory:buy", "pistol", 1).Contains("\"open\":true") && have(2, "pistol") == 1, "armeria: con il lavoro di polizia il porto d'armi è valido e l'arma si compra");
        World.Convars.Remove("ench_gun_license");
        Go("lobby", z, b); World.Run(1000);

        // --- M6: abitazioni (affitto, acquisto, armadio)
        Go("rpfull", z, b); World.Run(1500);
        ((Delegate)World.Commands["soldi"]).DynamicInvoke(0, new System.Collections.Generic.List<object> { "1", "100000" }, "");
        ((Delegate)World.Commands["soldi"]).DynamicInvoke(0, new System.Collections.Generic.List<object> { "2", "100000" }, "");
        ex("ClearItems").DynamicInvoke(1, "phone");
        z.Pos = new Vector3(100, 200, 30); b.Pos = new Vector3(110, 200, 30); World.Run(1200);
        string c0 = J(z, "casa:info", "", 0);
        Ok(c0.Contains("\"open\":true") && c0.Contains("\"inside\":\"\"") && c0.Contains("\"mine\":null") && c0.Contains("{\"id\":\"monolocale\",\"label\":\"Monolocale a Strawberry\",\"rent\":75,\"buy\":30000,\"days\":3,\"mine\":false,\"occupied\":false,\"near\":false,\"inside\":false}") && c0.Contains("{\"id\":\"attico\",\"label\":\"Attico a Del Perro\",\"rent\":600,\"buy\":0,\"days\":7"), "case: elenco dal file con prezzi e giorni; nessun contratto all'inizio");
        Ok(!J(z, "casa:entra", "", 0).Contains("True") && J(z, "casa:entra", "", 0).Contains("Non hai una casa") && !J(z, "casa:armadio", "", 0).Contains("True") && J(z, "casa:armadio", "", 0).Contains("in casa") && !J(z, "casa:affitta", "boh", 0).Contains("True") && J(z, "casa:compra", "attico", 0).Contains("vendita"), "case: senza casa non si entra né si apre l'armadio; casa sconosciuta e casa non in vendita rifiutate");
        long cMoney = Cash(z) + Convert.ToInt64(World.Bag("player:1", "bank"));
        string cr = J(z, "casa:affitta", "monolocale", 0);
        string hkey = World.Kvp.Keys.First(k => k.StartsWith("house:"));
        var hp = World.Kvp[hkey].Split('|');
        Ok(cr.Contains("\"open\":true") && cr.Contains("\"id\":\"monolocale\",\"label\":\"Monolocale a Strawberry\",\"state\":\"rented\"") && cr.Contains("\"left\":") && Cash(z) + Convert.ToInt64(World.Bag("player:1", "bank")) == cMoney - 75 && hp.Length == 6 && hp[0] == "1" && hp[2] == "monolocale" && hp[3] == "rented" && long.Parse(hp[5]) - long.Parse(hp[4]) == 3 * 86400 && z.Ui.Any(u => u.Contains("Casa affittata")) && World.Kvp["actions"].Contains("casa:affitto"), "case: affitto di 3 giorni pagato in Full RP, KVP house:<cid> con scadenza e registro casa:affitto");
        long untilBefore = long.Parse(World.Kvp[hkey].Split('|')[5]);
        string renew = J(z, "casa:affitta", "monolocale", 0);
        Ok(renew.Contains("\"open\":true") && long.Parse(World.Kvp[hkey].Split('|')[5]) == untilBefore + 3 * 86400 && World.Kvp["actions"].Contains("casa:rinnovo") && z.Ui.Any(u => u.Contains("Affitto rinnovato")), "case: rinnovo dell'affitto in coda alla scadenza attuale");
        b.Pos = new Vector3(-288.0f, -1120.0f, 24.0f); World.Run(1200);
        string bInfo = J(b, "casa:info", "", 0);
        Ok(bInfo.Contains("\"id\":\"monolocale\",\"label\":\"Monolocale a Strawberry\",\"rent\":75,\"buy\":30000,\"days\":3,\"mine\":false,\"occupied\":true,\"near\":true") && !J(b, "casa:affitta", "monolocale", 0).Contains("True") && J(b, "casa:affitta", "monolocale", 0).Contains("occupata") && !J(b, "casa:compra", "monolocale", 0).Contains("True") && !J(b, "casa:entra", "", 0).Contains("True"), "case: casa occupata visibile, un altro non può affittarla, comprarla né entrare");
        z.Pos = new Vector3(-288.0f, -1120.0f, 24.0f); World.Run(1200);
        string zIn = J(z, "casa:info", "", 0);
        Ok(zIn.Contains("\"near\":true") && zIn.Contains("\"id\":\"monolocale\",\"label\":\"Monolocale a Strawberry\",\"rent\":75,\"buy\":30000,\"days\":3,\"mine\":true"), "case: alla porta della propria casa il gioco segna vicino e tua");
        string enter = J(z, "casa:entra", "", 0);
        Ok(enter.Contains("\"inside\":\"monolocale\"") && z.Bucket == 20000 && Math.Abs(z.Pos.X - 266.0f) < 0.1f && Math.Abs(z.Pos.Z - (-101.0f)) < 0.1f, "case: si entra nella propria casa in un'istanza dedicata (bucket 20000, interno)");
        ex("AddItem").DynamicInvoke(1, "water", 2); World.Run(400);
        string arm = J(z, "casa:armadio", "", 0);
        string bagIn = z.Rpc("inv:get");
        Ok(arm.Contains("True") && bagIn.Contains("\"box\":{\"label\":\"Armadio - Monolocale a Strawberry\"") && z.Menu == "inventory", "case: in casa l'armadio si apre come contenitore accanto alla borsa");
        int wslot = slot(z, "water");
        string put = P(z, "b|" + wslot + "|s|0|1|water");
        Ok(put.Contains("\"box\"") && have(1, "water") == 1, "case: un oggetto passa dalla borsa all'armadio");
        string out1 = J(z, "casa:esci", "", 0);
        Ok(out1.Contains("\"inside\":\"\"") && z.Bucket == 0 && Math.Abs(z.Pos.X - (-288.0f)) < 0.2f && World.Kvp.Keys.Any(k => k.StartsWith("stash:casa:") && World.Kvp[k].Contains("water")), "case: esci riporta alla porta, rimette il bucket RP e l'armadio resta salvato");
        World.Run(1600);
        string in2 = J(z, "casa:entra", "", 0);
        J(z, "casa:armadio", "", 0);
        string bag2 = z.Rpc("inv:get");
        Ok(in2.Contains("\"inside\":\"monolocale\"") && z.Bucket == 20000 && bag2.Contains("\"box\":") && bag2.Contains("\"name\":\"water\",\"count\":1"), "case: uscendo e rientrando l'oggetto nell'armadio c'è ancora");
        J(z, "casa:esci", "", 0);
        World.Drop(1, "x"); World.Run(1000); z = World.Join(1, "Nico"); World.Run(2000); Go("rpfull", z); World.Run(1000);
        string after = J(z, "casa:info", "", 0);
        Ok(after.Contains("\"open\":true") && after.Contains("\"id\":\"monolocale\",\"label\":\"Monolocale a Strawberry\",\"state\":\"rented\"") && after.Contains("\"inside\":\"\""), "case: contratto d'affitto ritrovato dopo uscita e rientro");
        b.Pos = new Vector3(136.0f, -1720.0f, 29.5f); World.Run(1200);
        long bMoney = Cash(b) + Convert.ToInt64(World.Bag("player:2", "bank"));
        string bbuy = J(b, "casa:compra", "bilocale", 0);
        Ok(bbuy.Contains("\"state\":\"owned\"") && bbuy.Contains("\"id\":\"bilocale\"") && Cash(b) + Convert.ToInt64(World.Bag("player:2", "bank")) == bMoney - 55000 && World.Kvp["actions"].Contains("casa:acquisto") && b.Ui.Any(u => u.Contains("Casa acquistata")), "case: acquisto della casa (prezzo scalato, contratto di proprietà, registro)");
        Ok(!J(b, "casa:affitta", "villetta", 0).Contains("True") && J(b, "casa:affitta", "villetta", 0).Contains("altra casa") && !J(b, "casa:compra", "villetta", 0).Contains("True") && !J(b, "casa:compra", "bilocale", 0).Contains("True") && J(b, "casa:compra", "bilocale", 0).Contains("già tua") && !J(b, "casa:affitta", "bilocale", 0).Contains("True") && J(b, "casa:affitta", "bilocale", 0).Contains("già tua"), "case: una casa per personaggio: niente secondo affitto o acquisto, la propria non si ricompra");
        string bIn = J(b, "casa:entra", "", 0);
        Ok(bIn.Contains("\"inside\":\"bilocale\"") && bIn.Contains("\"state\":\"owned\"") && b.Bucket == 20001, "case: il proprietario entra nella propria casa (bucket 20001)");
        hire("1", "police", "1"); z.Pos = new Vector3(441.2f, -982.0f, 30.7f); World.Run(1200);
        J(z, "jobs:duty", "", 0); z.Pos = b.Pos; World.Run(1200);
        bool homeArrest = J(z, "police:arrest", "10|Arresto in casa", 2).Contains("True") && b.Jailed && b.Bucket == 8002;
        World.Run(12500);
        Ok(homeArrest && !b.Jailed && b.Bucket == 0 && Math.Abs(b.Pos.X - 136.0f) < 5f && Math.Abs(b.Pos.Y + 1720.0f) < 5f && J(b, "casa:info", "", 0).Contains("\"inside\":\"\""), "case: chi viene arrestato in casa a fine pena riparte dalla porta, non dall'interno");
        b.Pos = new Vector3(136.0f, -1720.0f, 29.5f); World.Run(1200); J(b, "casa:entra", "", 0);
        Go("lobby", b); World.Run(1000);
        Ok(b.Bucket == 500 && !b.Rpc("casa:info").Contains("\"open\":true"), "case: cambiando modalità si esce dalla casa e si torna in lobby");
        Go("rpfull", b); World.Run(1500);
        string bBack = J(b, "casa:info", "", 0);
        Ok(b.Bucket == 0 && b.Pos.Z > -50f && Math.Abs(b.Pos.X - 346.5f) > 1f && bBack.Contains("\"inside\":\"\"") && bBack.Contains("\"state\":\"owned\""), "case: rientrando nell'RP si compare in città (non nell'interno) e la casa resta di proprietà");
        string hm6Cid = (string)((System.Collections.Generic.IDictionary<string, object>)ex("GetPlayer").DynamicInvoke(2))["cid"];
        var gh = ex("GetHouse").DynamicInvoke(hm6Cid) as System.Collections.Generic.IDictionary<string, object>;
        Ok(gh != null && (string)gh["house"] == "bilocale" && (string)gh["state"] == "owned" && ex("GetHouse").DynamicInvoke("ZZZ00000") == null && ex("GetHouses").DynamicInvoke() != null, "case: export GetHouse e GetHouses");
        Go("lobby", z, b); World.Run(1000);

        // --- M7: telefono (messaggi, rubrica, notifiche, squillo)
        Go("rpfull", z, b); World.Run(1500);
        string zCid = (string)((System.Collections.Generic.IDictionary<string, object>)ex("GetPlayer").DynamicInvoke(1))["cid"];
        string bCid = (string)((System.Collections.Generic.IDictionary<string, object>)ex("GetPlayer").DynamicInvoke(2))["cid"];
        string m7in = J(z, "msg:inbox", "", 0);
        Ok(m7in.Contains("\"me\":\"" + zCid + "\"") && m7in.Contains("\"unread\":0") && m7in.Contains("\"chats\":[]"), "telefono: casella vuota con il proprio numero");
        string m7send = J(z, "msg:send", bCid + "|Ciao Bea, tutto bene?", 0);
        Ok(m7send.Contains("\"other\":\"" + bCid + "\"") && m7send.Contains("\"name\":\"Prova Bea\"") && m7send.Contains("Ciao Bea, tutto bene?") && Convert.ToInt32(World.Bag("player:2", "msgunread")) == 1 && Convert.ToInt32(World.Bag("player:1", "msgunread")) == 0 && Convert.ToInt32(World.Bag("player:2", "noticesunread")) >= 1 && b.Ui.Any(u => u.Contains("Messaggio da Prova Nico")) && World.Kvp["actions"].Contains("telefono:messaggio"), "telefono: messaggio a un giocatore online con badge, notifica e registro");
        string m7bin = J(b, "msg:inbox", "", 0);
        Ok(m7bin.Contains("\"chats\":[{\"cid\":\"" + zCid + "\",\"name\":\"Prova Nico\",\"last\":\"Ciao Bea, tutto bene?\"") && m7bin.Contains("\"unread\":1"), "telefono: il destinatario vede la conversazione con il messaggio non letto");
        string m7bchat = J(b, "msg:chat", zCid, 0);
        Ok(m7bchat.Contains("\"me\":\"" + bCid + "\"") && m7bchat.Contains("\"from\":\"" + zCid + "\"") && m7bchat.Contains("Ciao Bea, tutto bene?") && Convert.ToInt32(World.Bag("player:2", "msgunread")) == 0, "telefono: aprendo la chat il messaggio risulta letto e il badge scende");
        string m7p = J(z, "msg:send", bCid + "|Prima", 0);
        World.Run(1100);
        string m7fast = z.Rpc("msg:send", bCid + "|Troppo presto");
        Ok(m7p.Contains("\"other\":\"" + bCid + "\"") && !m7fast.Contains("True") && m7fast.Contains("veloce") && !World.Kvp["messages:" + bCid].Contains("Troppo presto"), "telefono: antispam, secondo messaggio ravvicinato rifiutato e non salvato");
        World.Run(1000);
        J(b, "msg:chat", zCid, 0);
        World.Drop(2, "x"); World.Run(1000);
        string m7off = J(z, "msg:send", bCid + "|Aspetta il tuo ritorno", 0);
        Ok(m7off.Contains("\"other\":\"" + bCid + "\"") && World.Kvp["messages:" + bCid].Contains("Aspetta il tuo ritorno") && World.Kvp["notices:" + bCid].Contains("Messaggio da Prova Nico"), "telefono: messaggio a un personaggio offline salvato nel suo storico e nelle sue notifiche");
        b = World.Join(2, "Bea"); World.Run(2000);
        Ok(Convert.ToInt32(World.Bag("player:2", "msgunread")) == 1, "telefono: al rientro il badge segna il messaggio non letto");
        string m7bin2 = J(b, "msg:inbox", "", 0);
        Ok(m7bin2.Contains("\"last\":\"Aspetta il tuo ritorno\"") && m7bin2.Contains("\"unread\":1") && m7bin2.Contains("\"name\":\"Prova Nico\""), "telefono: il messaggio in attesa è arrivato al rientro");
        string m7bchat2 = J(b, "msg:chat", zCid, 0);
        Ok(m7bchat2.Contains("Aspetta il tuo ritorno") && !m7bchat2.Contains("Troppo presto") && Convert.ToInt32(World.Bag("player:2", "msgunread")) == 0, "telefono: storico completo al rientro, senza i messaggi rifiutati");
        var m7e = World.Join(5, "Dario"); World.Run(2000);
        string eCid = (string)((System.Collections.Generic.IDictionary<string, object>)ex("GetPlayer").DynamicInvoke(5))["cid"];
        string m7ein = J(m7e, "msg:inbox", "", 0);
        string m7echat = J(m7e, "msg:chat", zCid, 0);
        Ok(m7ein.Contains("\"chats\":[]") && m7echat.Contains("\"messages\":[]") && !m7echat.Contains("Ciao Bea") && !J(m7e, "msg:send", eCid + "|a me", 0).Contains("True") && !J(m7e, "msg:send", "ZZZ99999|ciao", 0).Contains("True") && !J(m7e, "msg:send", zCid + "|", 0).Contains("True"), "telefono: un altro personaggio non vede i messaggi altrui; a sé stessi, sconosciuti e testi vuoti rifiutati");
        string m7cadd = J(z, "contact:add", bCid + "|Bea Cuore", 0);
        string m7zchat = J(z, "msg:chat", bCid, 0);
        Ok(m7cadd.Contains("\"cid\":\"" + bCid + "\"") && m7cadd.Contains("\"name\":\"Bea Cuore\"") && m7cadd.Contains("\"online\":true") && World.Kvp["contacts:" + zCid].Contains("Bea Cuore") && m7zchat.Contains("\"name\":\"Bea Cuore\""), "rubrica: contatto con nome scelto, online, salvato e usato in chat");
        Ok(!J(z, "contact:add", "boh!", 0).Contains("True") && !J(z, "contact:add", zCid + "|Io", 0).Contains("True") && !J(z, "contact:add", "ZZZ99999|Nessuno", 0).Contains("True") && J(z, "contact:add", zCid + "|Io", 0).Contains("stesso"), "rubrica: numero non valido, sé stessi e sconosciuti rifiutati");
        string m7crem = J(z, "contact:remove", bCid, 0);
        Ok(m7crem.Contains("\"contacts\":[]") && !World.Kvp.ContainsKey("contacts:" + zCid) && !J(z, "contact:remove", bCid, 0).Contains("True"), "rubrica: contatto rimosso e chiave cancellata");
        string m7call = J(z, "phone:call", bCid, 0);
        Ok(m7call.Contains("True") && b.Ui.Any(u => u.Contains("Chiamata da Prova Nico")) && World.Heard.Any(h => h.StartsWith("nexo:phoneCall " + zCid + " " + bCid + " Prova Nico")) && World.Kvp["actions"].Contains("telefono:chiamata"), "telefono: squillo al destinatario online, segnale nexo:phoneCall per la voce esterna e registro");
        World.Run(5200);
        string m7call2 = z.Rpc("phone:call", bCid);
        Ok(!m7call2.Contains("True") && m7call2.Contains("già chiamato"), "telefono: lo squillo ha un cooldown lato server");
        World.Run(5200);
        string m7callOff = J(z, "phone:call", "ZZZ99999", 0);
        World.Run(5200);
        string m7callSelf = J(z, "phone:call", zCid, 0);
        Ok(!m7callOff.Contains("True") && m7callOff.Contains("Non risponde") && !m7callSelf.Contains("True") && m7callSelf.Contains("te stesso"), "telefono: numero che non risponde e chiamata a sé stessi rifiutati");
        string m7nt = J(b, "phone:notices", "", 0);
        Ok(Convert.ToInt32(World.Bag("player:2", "noticesunread")) > 0 && m7nt.Contains("\"unread\":") && m7nt.Contains("Chiamata da Prova Nico (squillo)") && m7nt.Contains("Messaggio da Prova Nico") && m7nt.Contains("Nuova fattura #"), "notifiche: centro notifiche con messaggi, chiamate, fatture e badge");
        string m7nr = J(b, "phone:noticesRead", "", 0);
        Ok(m7nr.Contains("\"unread\":0") && Convert.ToInt32(World.Bag("player:2", "noticesunread")) == 0 && !World.Kvp["notices:" + bCid].Contains("|0|"), "notifiche: segnandole tutte lette il badge si azzera");
        string m7en = J(m7e, "phone:notices", "", 0);
        Ok(m7en.Contains("\"unread\":0") && m7en.Contains("\"notices\":[]"), "notifiche: ogni personaggio ha le sue");
        World.Drop(5, "x"); World.Run(1000);
        Go("lobby", z, b); World.Run(1000);

        // --- M8: criminalità e attività (raccolta, preparazione, mercato nero)
        Go("rpfull", z, b); World.Run(1500);
        ex("ClearItems").DynamicInvoke(1, "phone");
        z.Pos = new Vector3(100, 200, 30); World.Run(1200);
        string m8far = J(z, "crim:list", "", 0);
        Ok(m8far.Contains("\"open\":true") && m8far.Contains("\"spot\":null") && m8far.Contains("\"crafting\":null") && m8far.Contains("\"harvest\":null") && m8far.Contains("\"recipes\":[]") && m8far.Contains("\"sell\":[]") && !J(z, "crim:raccogli", "", 0).Contains("True") && !J(z, "crim:prepara", "bustina", 0).Contains("True") && J(z, "crim:vendi", "bustina", 1).Contains("mercato"), "attività: lontano dai punti non c'è niente da fare");
        z.Pos = new Vector3(1700.0f, 4800.0f, 42.0f); World.Run(1200);
        string m8h0 = J(z, "crim:list", "", 0);
        Ok(m8h0.Contains("\"spot\":{\"id\":\"piantagione_nord\",\"kind\":\"raccolta\",\"name\":\"Piantagione Nord\"}") && m8h0.Contains("\"harvest\":{\"item\":\"canapa\",\"label\":\"Canapa\",\"quantity\":3,\"cooldownLeft\":0,\"capLeft\":15,\"have\":0}"), "attività: al punto di raccolta si vede oggetto, quantita, cooldown e tetto");
        string m8h1 = J(z, "crim:raccogli", "piantagione_nord", 0);
        Ok(m8h1.Contains("\"open\":true") && have(1, "canapa") == 3 && z.Ui.Any(u => u.Contains("Raccolto: Canapa x3")) && World.Kvp["actions"].Contains("raccolta") && m8h1.Contains("\"have\":3") && m8h1.Contains("\"capLeft\":12"), "attività: raccolta di 3 canapa con registro e tetto aggiornato");
        string m8fast = J(z, "crim:raccogli", "piantagione_nord", 0);
        Ok(!m8fast.Contains("True") && m8fast.Contains("Aspetta") && have(1, "canapa") == 3, "attività: cooldown di raccolta per personaggio rispettato");
        for (int i8 = 0; i8 < 4; i8++) { World.Run(46000); J(z, "crim:raccogli", "piantagione_nord", 0); }
        World.Run(46000);
        string m8cap = J(z, "crim:raccogli", "piantagione_nord", 0);
        Ok(have(1, "canapa") == 15 && !m8cap.Contains("True") && m8cap.Contains("tetto orario"), "attività: raggiunto il tetto orario di 15 pezzi la raccolta è rifiutata");
        z.Pos = new Vector3(948.0f, -1446.0f, 31.0f); World.Run(1200);
        string m8lab = J(z, "crim:list", "", 0);
        Ok(m8lab.Contains("\"spot\":{\"id\":\"laboratorio_rivera\",\"kind\":\"stazione\",\"name\":\"Laboratorio Rivera\"}") && m8lab.Contains("\"recipes\":[{\"id\":\"bustina\",\"name\":\"Bustina pronta\",\"seconds\":10,\"cost\":10") && m8lab.Contains("\"need\":3,\"have\":15") && m8lab.Contains("\"can\":true"), "attività: alla stazione la ricetta mostra ingredienti, tempo, costo e si può avviare");
        long m8money = Cash(z);
        string m8start = J(z, "crim:prepara", "bustina", 0);
        Ok(m8start.Contains("\"crafting\":{\"id\":\"bustina\",\"name\":\"Bustina pronta\",\"left\":") && have(1, "canapa") == 12 && Cash(z) == m8money - 10 && z.Ui.Any(u => u.Contains("Preparazione avviata")) && World.Kvp["actions"].Contains("preparazione:avvio"), "attività: preparazione avviata (ingredienti e costo scalati subito, tempo in corso)");
        string m8blocked = z.Rpc("inv:get");
        Ok(!m8blocked.Contains("True") && m8blocked.Contains("preparando") && !J(z, "crim:prepara", "bustina", 0).Contains("True"), "attività: mentre si prepara la borsa e le altre azioni sono bloccate");
        World.Run(10000);
        Ok(have(1, "bustina") == 1 && z.Ui.Any(u => u.Contains("Pronto: Bustina pronta")) && World.Kvp["actions"].Contains("preparazione:pronta"), "attività: allo scadere del tempo si riceve il risultato");
        for (int i8 = 0; i8 < 2; i8++) { J(z, "crim:prepara", "bustina", 0); World.Run(11500); }
        Ok(have(1, "bustina") == 3 && have(1, "canapa") == 6 && Cash(z) == m8money - 30, "attività: tre preparazioni completate (ingredienti e costo per ognuna)");
        J(z, "crim:prepara", "bustina", 0);
        Go("lobby", z); World.Run(1000);
        Ok(have(1, "canapa") == 6 && z.Ui.Any(u => u.Contains("Preparazione annullata")) && J(z, "crim:list", "", 0).Contains("\"open\":false"), "attività: cambiando modalità la preparazione si annulla con ingredienti e costo restituiti");
        Go("rpfull", z); World.Run(1500);
        z.Pos = new Vector3(948.0f, -1446.0f, 31.0f); World.Run(1200);
        J(z, "crim:prepara", "bustina", 0);
        World.Run(3000);
        int canapaMid = have(1, "canapa");
        Ok(!J(z, "crim:prepara", "bustina", 0).Contains("True"), "attività: non si avvia una seconda preparazione mentre la prima è in corso");
        World.Run(8000);
        Ok(canapaMid == 3 && have(1, "bustina") == 4 && have(1, "canapa") == 3, "attività: la quarta preparazione finisce da sola e dà il risultato");
        z.Pos = new Vector3(1120.0f, -1430.0f, 34.5f); World.Run(1200);
        string m8mkt = J(z, "crim:list", "", 0);
        Ok(m8mkt.Contains("\"spot\":{\"id\":\"mercatino\",\"kind\":\"mercato\",\"name\":\"Mercato nero\"}") && m8mkt.Contains("\"sell\":[{\"item\":\"bustina\",\"label\":\"Bustina pronta\",\"price\":75,\"have\":4,\"can\":true}]"), "attività: al mercato nero il prezzo viene dal file e si vede quanta merce si ha");
        m8money = Cash(z);
        string m8s1 = J(z, "crim:vendi", "bustina", 1);
        Ok(m8s1.Contains("\"have\":3") && Cash(z) == m8money + 75 && z.Ui.Any(u => u.Contains("Mercato nero")) && World.Kvp["actions"].Contains("mercato:nero") && World.Kvp["ledger"].Contains("Mercato nero"), "attività: vendita al mercato nero pagata in contanti con registro movimenti e azioni");
        string m8s2 = J(z, "crim:vendi", "bustina", 3);
        Ok(m8s2.Contains("\"have\":0") && Cash(z) == m8money + 75 * 4 && have(1, "bustina") == 0 && !J(z, "crim:vendi", "bustina", 1).Contains("True") && J(z, "crim:vendi", "bustina", 1).Contains("abbastanza"), "attività: vendita di più pezzi in blocco e rifiuto se non se ne hanno abbastanza");
        Ok(!J(z, "crim:vendi", "canapa", 1).Contains("True") && J(z, "crim:vendi", "canapa", 1).Contains("non compra") && !J(z, "crim:vendi", "bustina", 0).Contains("True") && !J(z, "crim:vendi", "bustina", 21).Contains("True") && !J(b, "crim:vendi", "bustina", 1).Contains("True") && J(b, "crim:vendi", "bustina", 1).Contains("mercato"), "attività: oggetti non comprati, quantità fuori limite e chi è lontano rifiutati");
        b.Pos = new Vector3(948.0f, -1446.0f, 31.0f); World.Run(1200);
        string m8b = J(b, "crim:list", "", 0);
        Ok(m8b.Contains("\"can\":false") && m8b.Contains("Ti serve: Canapa x3") && !J(b, "crim:prepara", "bustina", 0).Contains("True") && J(b, "crim:prepara", "bustina", 0).Contains("Ti serve") && !J(z, "crim:prepara", "bustina", 0).Contains("True") && !J(z, "crim:raccogli", "mercatino", 1).Contains("True"), "attività: senza ingredienti la ricetta non parte e non si prepara fuori dalla stazione");
        Ok(!J(z, "shop:list", "", 0).Contains("\"name\":\"canapa\"") && !J(z, "shop:list", "", 0).Contains("\"name\":\"bustina\"") && !J(z, "armory:list", "", 0).Contains("canapa"), "attività: canapa e bustina non si comprano al negozio né in armeria");
        Go("lobby", z, b); World.Run(1000);

        // --- pannello admin: risorse, comandi, server (meteo e punti di spawn)
        Ok(J(z, "admin:resources", "", 0).Contains("False") && J(z, "admin:command", "salva", 0).Contains("False") && J(z, "admin:server", "", 0).Contains("False") && J(z, "admin:weather", "RAIN", 0).Contains("False") && J(z, "admin:clock", "21:30|0", 0).Contains("False"), "pannello admin: risorse, comandi, server e meteo negati senza ACE");
        World.Admins.Add("1");
        World.Aces.Clear();
        string noAce9 = J(z, "admin:resource", "stop|ench_arena", 0) + J(z, "admin:spawn", "add|drift|spawn", 0);
        foreach (var r9 in new[] { "ench_core", "ench_nui", "ench_arena", "ench_drift" }) if (!World.ResourceList.Contains(r9)) World.ResourceList.Add(r9);
        World.Run(1000);
        noAce9 = J(z, "admin:resource", "stop|ench_arena", 0) + J(z, "admin:spawn", "add|drift|spawn", 0);
        Ok(noAce9.Contains("add_ace resource.ench_nui command.stop allow") && noAce9.Contains("add_ace resource.ench_core command.restart allow") && !World.SavedFiles.ContainsKey("ench_drift/data/partenze.txt") && World.CommandsRun.Count == 0, "permessi: senza ACE della risorsa il pannello lo dice e non scrive il file");
        foreach (string l9 in System.IO.File.ReadAllLines(System.IO.Path.Combine(World.ResRoot, "..", "..", "server.cfg")))
        {
            var ace9 = l9.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (ace9.Length >= 4 && ace9[0] == "add_ace" && ace9[1].StartsWith("resource.") && ace9[3] == "allow") World.Aces.Add(ace9[1] + " " + ace9[2]);
        }
        Ok(World.Aces.Count == 12 && !World.Aces.Any(a => a.EndsWith(" command")), "permessi: server.cfg dà alle risorse solo i comandi che servono");
        World.Run(1000);
        foreach (var r9 in new[] { "ench_core", "ench_nui", "ench_arena", "test_risorsa" }) if (!World.ResourceList.Contains(r9)) World.ResourceList.Add(r9);
        string res9 = J(z, "admin:resources", "", 0);
        Ok(res9.Contains("\"name\":\"test_risorsa\",\"state\":\"started\",\"protected\":false") && res9.Contains("\"name\":\"ench_nui\",\"state\":\"started\",\"protected\":true"), "risorse: elenco con stato e risorsa del pannello protetta");
        string resStop9 = J(z, "admin:resource", "stop|test_risorsa", 0);
        Ok(resStop9.Contains("\"name\":\"test_risorsa\",\"state\":\"stopped\"") && World.CommandsRun.Contains("stop test_risorsa") && World.Kvp["actions"].Contains("admin:risorsa"), "risorse: stop eseguito, stato aggiornato e registrato");
        string resStart9 = J(z, "admin:resource", "start|test_risorsa", 0);
        Ok(resStart9.Contains("\"name\":\"test_risorsa\",\"state\":\"started\"") && World.CommandsRun.Contains("start test_risorsa"), "risorse: avvio di una risorsa ferma");
        Ok(J(z, "admin:resource", "stop|ench_nui", 0).Contains("False") && J(z, "admin:resource", "stop|non_esiste", 0).Contains("False") && J(z, "admin:resource", "boh|test_risorsa", 0).Contains("False"), "risorse: pannello protetto, risorsa inesistente e azione storta rifiutati");
        long cashCmd9 = Cash(z);
        World.Stopped.Add("ench_aggiorna");
        Ok(J(z, "admin:update", "", 0).Contains("False") && J(z, "admin:resources", "", 0).Contains("\"update\":null"), "aggiornamento: senza ench_aggiorna il pannello lo dice");
        Ok(J(z, "admin:resource", "stop|ench_core", 0).Contains("False") && J(z, "admin:resource", "restart|ENCH_CORE", 0).Contains("False") && J(z, "admin:command", "ensure ench_core", 0).Contains("False"), "risorse: ench_core protetta da stop, riavvio ed ensure");
        World.Stopped.Remove("ench_aggiorna"); World.Run(1000); int runs9 = World.CommandsRun.Count;
        Ok(J(z, "admin:resource", "restart|ENCH_CORE", 0).Contains("True") && J(z, "admin:resource", "restart|test_risorsa", 0).Contains("True") && World.CommandsRun.Count == runs9 && J(z, "admin:resource", "stop|ench_core", 0).Contains("False"), "risorse: i riavvii passano da ench_aggiorna, lo stop della base resta vietato");
        World.Run(1000); Ok(J(z, "admin:update", "", 0).Contains("True") && J(b, "admin:update", "", 0).Contains("False"), "aggiornamento: lo chiede solo chi ha il permesso risorse");
        World.Run(1000); int run9 = World.CommandsRun.Count;
        Ok(J(z, "admin:command", "refresh; quit", 0).Contains("False") && J(z, "admin:command", "restart test_risorsa;quit", 0).Contains("False") && J(z, "admin:command", "restart test_risorsa ;quit", 0).Contains("False") && J(z, "admin:command", "stato;quit", 0).Contains("False") && World.CommandsRun.Count == run9, "comandi: niente comandi attaccati con il punto e virgola");
        string log9 = J(z, "admin:command", "stato", 0);
        Ok(log9.Contains("True") && log9.Contains("\"output\":\"") && log9.Contains("\\n") && log9.Contains(z.Name), "comandi: la risposta dei registri torna nel pannello");
        string bad9 = J(z, "admin:command", "soldi 999 25", 0), ban9 = J(z, "admin:command", "ban 1 7 per sbaglio", 0), ban9b = J(z, "admin:command", "ban " + z.License + " 7 per sbaglio", 0);
        Ok(bad9.Contains("False") && bad9.Contains("Uso: soldi") && ban9.Contains("Non puoi bannare te stesso") && ban9b.Contains("Non puoi bannare te stesso") && World.Clients.ContainsKey(1), "comandi: errori veri nel pannello e niente ban a se stessi");
        string job9 = J(z, "admin:command", "lavoro 2 boh 0", 0);
        Ok(job9.Contains("False") && job9.Contains("Lavoro sconosciuto") && J(b, "jobs:admin", "2 medico 0", 0).Contains("Non hai i permessi"), "comandi: lavoro sbagliato segnalato e richiesta diretta negata a chi non è admin");
        World.Run(1000); string ply9 = J(z, "admin:players", "", 0), cy9 = J(z, "jobs:admin", "2 cyber 3", 0);
        Ok(ply9.Contains("\"id\":\"cyber\"") && ply9.Contains("\"Vicecapo\"") && cy9.Contains("True") && (string)World.Bag("player:2", "job") == "cyber" && Convert.ToInt32(World.Bag("player:2", "jobgrade")) == 3, "F10: elenco dei lavori con i gradi e Cyber Bar assegnata");
        World.Run(1000); ply9 = J(z, "admin:players", "", 0);
        Ok(ply9.Contains("\"job\":\"cyber\",\"grade\":3") && J(z, "jobs:admin", "2 cyber 4", 0).Contains("False"), "F10: si vede il lavoro di adesso, un grado che non esiste è rifiutato");
        World.Run(1000); J(z, "jobs:admin", "2 nessuno", 0);
        Ok((string)World.Bag("player:2", "job") == "", "F10: lavoro tolto");
        World.Run(1000);
        string cmdOk9 = J(z, "admin:command", "soldi 1 25", 0);
        Ok(cmdOk9.Contains("True") && Cash(z) == cashCmd9 + 25 && cmdOk9.Contains("contanti") && World.Kvp["actions"].Contains("admin:comando"), "comandi: comando del server eseguito, con risposta, e registrato");
        Ok(J(z, "admin:command", "quit", 0).Contains("False") && J(z, "admin:command", "restart risorsa_inesistente", 0).Contains("False") && J(z, "admin:command", "salva\nquit", 0).Contains("False"), "comandi: comandi pericolosi, risorse inesistenti e righe storte rifiutati");
        Ok(J(z, "admin:command", "restart test_risorsa", 0).Contains("True") && World.CommandsRun.Contains("restart test_risorsa"), "comandi: riavvio risorsa consentito con nome valido");
        string cmdScreen9 = J(z, "admin:command", "/schermo 10", 0);
        Ok(cmdScreen9.Contains("True") && ((string)World.Bag("global", "ench_screens")).Contains("|10|2.5") && World.Kvp["actions"].Contains("admin:comando"), "comandi: /schermo dal pannello piazza il maxischermo come in gioco");
        int rep9 = World.Kvp.Keys.Count(k => k.StartsWith("report:"));
        Ok(J(z, "admin:command", "/report prova dal pannello", 0).Contains("True") && World.Kvp.Keys.Count(k => k.StartsWith("report:")) == rep9 + 1 && !J(z, "admin:command", "/report", 0).Contains("True") && J(z, "admin:command", "/report", 0).Contains("Scrivi il motivo"), "comandi: /report dal pannello apre una segnalazione e rifiuta il testo vuoto");
        int autoUi9 = z.Ui.Count;
        Ok(J(z, "admin:command", "/auto elegy2", 0).Contains("True") && z.Ui.Skip(autoUi9).Any(u => u.Contains("Entra in Drift")), "comandi: /auto dal pannello avvisa chi non è in Drift");
        Ok(J(z, "admin:command", "/soccorso", 0).Contains("True"), "comandi: /soccorso dal pannello avvia la chiamata ai medici");
        string skinCmd9 = J(z, "admin:command", "/skin", 0);
        bool skinOpen9 = skinCmd9.Contains("True") && z.Studio && z.StudioSkin;
        string skinSave9 = J(z, "char:skin", "Prova|Nico|" + z.Look, 0);
        World.Run(1500);
        Ok(skinOpen9 && skinSave9.Contains("True") && !z.Studio && z.Bucket == 500, "comandi: /skin dal pannello apre il creatore completo e si salva");
        string srv09 = J(z, "admin:server", "", 0);
        Ok(srv09.Contains("\"weather\":\"EXTRASUNNY\"") && srv09.Contains("\"weathers\":[\"EXTRASUNNY\"") && srv09.Contains("\"id\":\"lobby\"") && srv09.Contains("\"id\":\"studio\"") && srv09.Contains("\"id\":\"rp\"") && srv09.Contains("\"id\":\"drift\"") && srv09.Contains("\"kind\":\"list\"") && srv09.Contains("\"id\":\"duello\"") && srv09.Contains("\"kind\":\"fixed\"") && srv09.Contains("\"id\":\"gangwar\"") && srv09.Contains("Grove Street") && srv09.Contains("Partenze"), "server: elenco meteo e punti di spawn di tutte le modalità");
        Ok(J(z, "admin:weather", "PIETRA", 0).Contains("False") && J(z, "admin:weather", "rain", 0).Contains("\"weather\":\"RAIN\"") && World.Kvp["server_weather"] == "RAIN" && z.Weather == "RAIN" && b.Weather == "RAIN" && World.Kvp["actions"].Contains("admin:meteo"), "server: meteo valido applicato a tutti, salvato e registrato; meteo sconosciuto rifiutato");
        Ok(J(z, "admin:clock", "25:00|0", 0).Contains("False") && J(z, "admin:clock", "21:30|0", 0).Contains("\"clock\":77400,\"clockRuns\":false") && World.Kvp["server_clock"] == "f|77400" && z.Clock == "77400 False" && b.Clock == "77400 False" && World.Kvp["actions"].Contains("admin:orario") && J(z, "admin:clock", "06:00|1", 0).Contains("\"clockRuns\":true") && b.Clock.EndsWith(" True"), "server: orario fermo o che scorre mandato a tutti, salvato e registrato; ora sbagliata rifiutata");
        z.Pos = new Vector3(11f, 22f, 33f);
        string lobSet9 = J(z, "admin:spawn", "set|lobby|spawn", 0);
        Ok(lobSet9.Contains("\"x\":11,\"y\":22,\"z\":33,\"h\":90") && World.Kvp["server_spawn_lobby"] == "11.0,22.0,33.0,90.0", "spawn: lobby spostata dove sta l'admin e salvata");
        Go("arena", z); World.Run(1500); Go("lobby", z); World.Run(1200);
        Ok(z.Pos.X == 11f && z.Pos.Y == 22f && z.Pos.Z == 33f, "spawn: la lobby usa subito il nuovo punto");
        z.Pos = new Vector3(44f, 55f, 66f);
        string driftAdd9 = J(z, "admin:spawn", "add|drift|spawn", 0);
        Ok(driftAdd9.Contains("\"x\":44,\"y\":55,\"z\":66,\"h\":90") && World.SavedFiles.ContainsKey("ench_drift/data/partenze.txt") && World.SavedFiles["ench_drift/data/partenze.txt"].Contains("spawn|44.0,55.0,66.0,90.0") && World.CommandsRun.Contains("restart ench_drift"), "spawn: aggiunta una partenza Drift e riavviata la risorsa");
        z.Pos = new Vector3(77f, 88f, 99f);
        string arenaAdd9 = J(z, "admin:spawn", "add|arena|0", 0);
        Ok(arenaAdd9.Contains("\"x\":77,\"y\":88,\"z\":99,\"h\":90") && World.SavedFiles.ContainsKey("ench_arena/data/arene.txt") && World.SavedFiles["ench_arena/data/arene.txt"].Contains("spawn|77.0,88.0,99.0,90.0") && World.CommandsRun.Contains("restart ench_arena"), "spawn: aggiunto uno spawn all'arena scelta e riavviata la risorsa");
        string duelSet9 = J(z, "admin:spawn", "set|duello|1", 1);
        Ok(duelSet9.Contains("True") && World.SavedFiles["ench_duel/data/campi.txt"].Contains("77.0,88.0,99.0,90.0") && World.CommandsRun.Contains("restart ench_duel"), "spawn: impostato lo spawn del campo duello scelto");
        string gwSet9 = J(z, "admin:spawn", "set|gangwar|0", 0);
        Ok(gwSet9.Contains("True") && World.SavedFiles["ench_gangwar/data/zone.txt"].Contains("base|Viola|77.0,88.0,99.0,90.0") && World.CommandsRun.Contains("restart ench_gangwar"), "spawn: impostata la base di Gang War");
        string rpSet9 = J(z, "admin:spawn", "set|rp|ospedale", 0);
        Ok(rpSet9.Contains("True") && World.SavedFiles["ench_rp/data/citta.txt"].Contains("ospedale|77.0,88.0,99.0,90.0") && World.CommandsRun.Contains("restart ench_rp"), "spawn: impostato l'ospedale della città");
        string undo9 = J(z, "admin:spawn", "undo||", 0);
        Ok(undo9.Contains("True") && !World.SavedFiles["ench_rp/data/citta.txt"].Contains("ospedale|77.0,88.0,99.0,90.0") && undo9.Contains("\"undo\":\"gangwar\""), "spawn: Annulla rimette l'ospedale com'era e passa alla modifica prima");
        World.SavedFiles["ench_gangwar/data/zone.txt"] += "\n# a mano";
        Ok(J(z, "admin:spawn", "undo||", 0).Contains("False") && World.SavedFiles["ench_gangwar/data/zone.txt"].Contains("# a mano"), "spawn: Annulla non cancella le modifiche fatte a mano");
        for (int u9 = 0; u9 < 4; u9++) J(z, "admin:spawn", "undo||", 0);
        Ok(!World.Kvp.ContainsKey("server_spawn_lobby") && !World.SavedFiles["ench_drift/data/partenze.txt"].Contains("44.0,55.0,66.0") && J(z, "admin:spawn", "undo||", 0).Contains("Niente da annullare"), "spawn: annullate tutte, la lobby torna al punto di server.cfg");
        Ok(J(z, "admin:spawn", "remove|lobby|spawn", 0).Contains("False") && J(z, "admin:spawn", "set|mode|0", 0).Contains("False") && J(z, "admin:spawn", "boh|drift|spawn", 0).Contains("False") && J(z, "admin:spawn", "set|drift|spawn", 99).Contains("False"), "spawn: richieste storte, modalità sconosciuta e indice fuori posto rifiutati");
        // --- staff e permessi (F10 > Permessi), teletrasporto, segnaposto, torna indietro e noclip
        string stList10 = J(z, "admin:staff", "", 0);
        Ok(stList10.Contains("\"role\":\"owner\"") && stList10.Contains("\"license\":\"license:Nico\"") && stList10.Contains("\"role\":\"\"") && J(z, "admin:me", "", 0).Contains("\"owner\":true") && !J(b, "admin:me", "", 0).Contains("True"), "staff: il proprietario vede tutti; chi non è staff non apre il pannello");
        Ok(!J(b, "admin:staffSet", "license:Bea|noclip", 0).Contains("True") && !J(b, "admin:players", "", 0).Contains("True") && !J(b, "admin:heal", "", 3).Contains("True"), "staff: senza permesso non si dà niente agli altri e non si usano strumenti");
        string stSet10 = J(z, "admin:staffSet", "license:Bea|teletrasporto,noclip,giocatori", 0);
        Ok(stSet10.Contains("\"license\":\"license:Bea\"") && stSet10.Contains("\"perms\":[\"giocatori\",\"teletrasporto\",\"noclip\"]") && stSet10.Contains("\"all\":false") && World.Kvp["staff:license:Bea"].StartsWith("1|license:Bea|") && (string)World.Bag("player:2", "adminperms") == "giocatori,teletrasporto,noclip" && World.Kvp["actions"].Contains("staff:permessi"), "staff: dati i permessi a un giocatore online, salvati e pubblicati subito");
        string stMe10 = J(b, "admin:me", "", 0);
        Ok(stMe10.Contains("\"owner\":false") && stMe10.Contains("\"perms\":[\"giocatori\",\"teletrasporto\",\"noclip\"]") && J(b, "admin:players", "", 0).Contains("True"), "staff: lo staff vede le schede dei suoi permessi e l'elenco giocatori");
        c.Health = 120;
        Ok(J(b, "admin:heal", "", 3).Contains("True") && c.Health == 200 && J(b, "admin:lobby", "", 3).Contains("True"), "staff: col permesso giocatori cura e manda in lobby");
        long stCash10 = Cash(c);
        Ok(!J(b, "admin:cash", "100", 3).Contains("True") && Cash(c) == stCash10 && !J(b, "admin:bans", "", 0).Contains("True") && !J(b, "admin:server", "", 0).Contains("True") && !J(b, "admin:command", "soldi 3 10", 0).Contains("True"), "staff: senza i permessi soldi, moderazione, server e comandi sono negati");
        b.Pos = new Vector3(10, 20, 30); c.Pos = new Vector3(500, 600, 70); World.Run(1100);
        Ok(J(b, "admin:goto", "", 3).Contains("True") && b.Pos.X == 500f && b.Pos.Y == 600f, "teletrasporto: lo staff col permesso raggiunge il giocatore scelto");
        Ok(J(b, "admin:back", "", 0).Contains("True") && b.Pos.X == 10f && b.Pos.Y == 20f && b.Pos.Z == 30f, "teletrasporto: Torna indietro riporta dove stava l'admin");
        b.Pos = new Vector3(50, 60, 70); c.Pos = new Vector3(700, 800, 90);
        Ok(J(b, "admin:bring", "", 3).Contains("True") && c.Pos.X == 50f && c.Pos.Y == 60f, "teletrasporto: lo staff col permesso porta qui il giocatore");
        Ok(J(b, "admin:back", "", 0).Contains("True") && c.Pos.X == 700f && c.Pos.Y == 800f, "teletrasporto: Torna indietro riporta il giocatore portato qui");
        b.Pos = new Vector3(1, 2, 3);
        Ok(J(b, "admin:tp", "123.5,-456.5,78", 0).Contains("True") && b.Pos.X == 123.5f && b.Pos.Y == -456.5f && World.Kvp["actions"].Contains("admin:tp"), "teletrasporto: /tp al segnaposto porta l'admin alle coordinate indicate e lo registra");
        Ok(!J(b, "admin:tp", "1,2", 0).Contains("True") && !J(b, "admin:tp", "99999,0,0", 0).Contains("True") && !J(b, "admin:tp", "1,2,NaN", 0).Contains("True") && b.Pos.X == 123.5f, "teletrasporto: segnaposto senza coordinate valide o fuori mappa rifiutato");
        Ok(J(b, "admin:back", "", 0).Contains("True") && b.Pos.X == 1f && b.Pos.Y == 2f, "teletrasporto: Torna indietro riporta l'admin al punto di prima del segnaposto");
        string stBack10 = J(b, "admin:back", "", 0);
        Ok(!stBack10.Contains("True") && stBack10.Contains("Nessun punto precedente"), "teletrasporto: senza punti in memoria Torna indietro lo dice");
        string stNc10 = J(b, "admin:noclip", "", 0);
        Ok(stNc10.Contains("\"on\":true") && b.Noclip && J(b, "admin:me", "", 0).Contains("\"noclip\":true") && World.Kvp["actions"].Contains("admin:noclip"), "noclip: acceso dal pannello, il client vola e il server lo sa");
        World.Net(b, "ench_nui:server:noclipOff");
        Ok(!J(b, "admin:me", "", 0).Contains("\"noclip\":true") && J(b, "admin:noclip", "", 0).Contains("\"on\":true") && b.Noclip, "noclip: se il client lo spegne da solo il server si riallinea e si riaccende");
        Ok(J(b, "chat:send", "/noclip", 0).Contains("True") && !b.Noclip && J(b, "chat:send", "/nc", 0).Contains("True") && b.Noclip, "noclip: anche /noclip e /nc dalla chat accendono e spengono");
        b.Pos = new Vector3(11, 22, 33);
        Ok(J(b, "admin:tp", "44,55,66", 0).Contains("True") && b.Pos.X == 44f && J(b, "chat:send", "/back", 0).Contains("True") && b.Pos.X == 11f && b.Pos.Y == 22f, "chat: /back riporta al punto precedente");
        string stTorna10 = J(b, "chat:send", "/torna", 0);
        Ok(!stTorna10.Contains("True") && stTorna10.Contains("Nessun punto precedente"), "chat: /torna senza punti in memoria è rifiutato");
        int stUi10 = c.Ui.Count;
        Ok(!J(c, "chat:send", "/noclip", 0).Contains("True") && !J(c, "chat:send", "/back", 0).Contains("True") && !J(c, "admin:tp", "1,2,3", 0).Contains("True") && !c.Ui.Skip(stUi10).Any(u => u.Contains("\"action\":\"chat\"")), "chat: /noclip, /back e /tp negati a chi non è staff e non finiscono in chat");
        string stAll10 = J(z, "admin:staffSet", "license:Bea|*", 0);
        Ok(stAll10.Contains("\"all\":true") && J(b, "admin:me", "", 0).Contains("\"all\":true") && World.Kvp["staff:license:Bea"].Contains("|*|"), "staff: scorciatoia Tutto = tutti i permessi come il proprietario");
        long stCash10b = Cash(c);
        Ok(J(b, "admin:cash", "100", 3).Contains("True") && Cash(c) == stCash10b + 100 && J(b, "admin:command", "soldi 3 10", 0).Contains("True") && Cash(c) == stCash10b + 110, "staff: con Tutto può dare soldi anche dai comandi");
        Ok(J(b, "admin:server", "", 0).Contains("\"weather\"") && J(b, "admin:staff", "", 0).Contains("\"staff\":") && J(b, "admin:command", "bans", 0).Contains("True"), "staff: con Tutto vede server, staff e ban");
        J(z, "admin:staffSet", "license:Bea|comandi,economia", 0);
        Ok(J(b, "admin:command", "soldi 3 5", 0).Contains("True") && !J(b, "admin:command", "restart test_risorsa", 0).Contains("True") && !J(b, "admin:command", "bans", 0).Contains("True") && !J(b, "admin:ban", "7|no", 3).Contains("True"), "comandi: con Comandi+Soldi gira solo soldi, non risorse, ban o moderazione");
        string stNoPerm10 = J(z, "admin:staffSet", "license:Bea|", 0), stBadLic10 = J(z, "admin:staffSet", "steam:123|noclip", 0), stBadPerm10 = J(z, "admin:staffSet", "license:Bea|boh", 0);
        Ok(!stNoPerm10.Contains("True") && stNoPerm10.Contains("Scegli almeno un permesso") && !stBadLic10.Contains("True") && stBadPerm10.Contains("Scegli almeno un permesso"), "staff: licenza sbagliata e permessi vuoti o sconosciuti rifiutati");
        string stPartial10 = J(z, "admin:staffSet", "license:Bea|noclip,boh", 0);
        Ok(stPartial10.Contains("\"perms\":[\"noclip\"]") && stPartial10.Contains("\"all\":false"), "staff: i permessi sconosciuti si scartano, restano quelli validi");
        World.Drop(2, "x"); World.Run(1000); b = World.Join(2, "Bea"); World.Run(2000);
        Ok(J(b, "admin:me", "", 0).Contains("\"perms\":[\"noclip\"]"), "staff: dopo l'uscita e il rientro i permessi restano al suo account");
        string stRem10 = J(z, "admin:staffRemove", "license:Bea", 0);
        Ok(stRem10.Contains("True") && stRem10.Contains("\"staff\":[]") && !World.Kvp.ContainsKey("staff:license:Bea") && (string)World.Bag("player:2", "adminperms") == "" && World.Kvp["actions"].Contains("staff:togli"), "staff: tolti i permessi, la voce sparisce e il giocatore non è più staff");
        Ok(!J(b, "admin:me", "", 0).Contains("True") && !J(b, "admin:heal", "", 3).Contains("True") && !J(z, "admin:staffRemove", "license:Bea", 0).Contains("True"), "staff: dopo il toglimento i permessi spariscono subito");
        World.Admins.Remove("1");

        // --- modalità portate da ENCH 2
        World.Run(30000); foreach (var x in new[] { z, b, c }) x.Vehicle = 0;
        string all2 = Rpc(z, "modes:list");
        Ok(new[] { "aimlab", "rush", "ipower", "extraction", "battleroyale", "survival", "sport", "gta1" }.All(m => all2.Contains("\"" + m + "\"")), "F5 elenca le modalità portate da ENCH 2");
        Go("aimlab", z, b); Ok(z.Mode == "aimlab" && b.Mode == "aimlab" && z.Bucket != b.Bucket && z.Bucket >= 40000 && !z.Dead, "aimlab: ognuno da solo nella sua stanza");
        Go("extraction", z, b); Ok(z.Mode == "extraction" && !z.Dead && z.Bucket == 1000 && z.Arms != "", "extraction: ingresso con armi");
        World.Run(3000); z.Pos = new Vector3(1410.2f, 1145f, 114.3f); int lootAt = z.Ui.Count; World.Net(z, "ench_extraction:server:loot", 0); World.Net(b, "ench_extraction:server:loot", 1);
        Ok(z.Ui.Skip(lootAt).Any(u => u.Contains("Raccolto")) && !b.Ui.Any(u => u.Contains("Raccolto")), "extraction: la cassa si apre solo da vicino");
        z.Pos = new Vector3(1450f, 1120f, 114.3f); World.Run(8000); Ok(!World.Kvp.ContainsKey("stash:license:Nico"), "extraction: prima del tempo niente è al sicuro");
        World.Run(6000); Ok(World.Kvp.TryGetValue("stash:license:Nico", out var saved2) && saved2 == "1", "extraction: dopo 12 secondi nella zona l'oggetto è in deposito");
        World.Run(8000); b.Pos = new Vector3(1432.8f, 1098.4f, 114.3f); World.Net(b, "ench_extraction:server:loot", 1); int stealAt = z.Ui.Count; b.Die(z, "WEAPON_PISTOL"); World.Run(500);
        Ok(z.Ui.Skip(stealAt).Any(u => u.Contains("Hai preso 1 oggetti")) && b.Ui.Any(u => u.Contains("hai perso 1 oggetti")), "extraction: chi muore perde lo zaino e lo prende chi l'ha eliminato");
        World.Run(9000); Ok(!b.Dead, "extraction: si ricompare");
        Go("battleroyale", z, b); Ok(z.Mode == "battleroyale" && z.Bucket == 510 && z.Arms == "", "battle royale: si aspetta senza armi");
        for (int i = 0; i < 90 && !z.Arms.Contains("KNIFE"); i++) World.Run(1000);
        Ok(z.Arms.Contains("KNIFE") && b.Arms.Contains("KNIFE") && z.Last("match").Contains("2 in gioco su 2"), "battle royale: in due parte da sola");
        b.Die(z, "WEAPON_KNIFE"); World.Run(1000); Ok(z.Ui.Any(u => u.Contains("Nico vince")) && b.Ui.Any(u => u.Contains("2° posto")), "battle royale: vince l'ultimo in piedi");
        World.Run(12000); Ok(!b.Dead && !z.Dead, "battle royale: dopo la partita si torna in attesa");
        Go("survival", z, b); Ok(z.Mode == "survival" && z.Bucket == 620 && z.Arms != "", "zombie: ingresso con armi");
        Ok(z.Arms.Contains("WEAPON_TAIKO_HAMMER:1") && z.Arms.Contains("WEAPON_SAWNOFFSHOTGUN:32") && z.Arms.Contains("WEAPON_PISTOL:150") && !z.Arms.Contains("WEAPON_BAT:1"), "zombie: il Taiko Hammer e' l'arma da mischia dell'equipaggiamento iniziale");
        int peds0 = World.Vehicles.Count; for (int i = 0; i < 20 && !z.Last("match").Contains("Ondata 1"); i++) World.Run(1000);
        for (int i = 0; i < 40; i++) { World.Run(1000); foreach (var x in new[] { z, b }) World.Net(x, "ench_zombie:server:spots", string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1},{2}", x.Pos.X + 40, x.Pos.Y, x.Pos.Z)); }
        var rhizome = new[] { "ath_germeur", "ath_germeuses", "ath_muet", "ath_ronceuses", "ath_ronceux" }.Select(x => CitizenFX.Core.Native.API.GetHashKey(x)).ToArray();
        var undead = World.Cars.Where(k => k.Value.Type == "ped" && World.Vehicles.ContainsKey(k.Key)).Select(k => k.Value).ToList();
        Ok(undead.Count > 0 && undead.All(u => u.Bucket == 620 && !rhizome.Contains(u.Model)), "zombie: compaiono nel mondo della modalità (" + undead.Count + ")");
        void Near() { foreach (var x in new[] { z, b }) World.Net(x, "ench_zombie:server:spots", string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1},{2}", x.Pos.X + 40, x.Pos.Y, x.Pos.Z)); }
        int bossHash = CitizenFX.Core.Native.API.GetHashKey("tarantula");
        World.Car[] Alive() => World.Cars.Where(k => k.Value.Type == "ped" && World.Vehicles.ContainsKey(k.Key) && k.Value.Health >= 100).Select(k => k.Value).ToArray();
        bool Boss() => Alive().Any(u => u.Model == bossHash);
        bool WaveBoss(int wave)
        {
            for (int i = 0; i < 120 && !Boss(); i++) { foreach (var u in Alive().Where(u => u.Model != bossHash)) { u.Health = 0; u.Killer = z.Id; } World.Run(1000); Near(); }
            bool seen = Boss();
            Ok(seen, "zombie: alla fine dell'ondata " + wave + " compare il boss Tarantula");
            if (seen) World.Run(1000); // il server lo vede vivo e lo segna come caricato
            for (int i = 0; i < 30 && !z.Ui.Any(u => u.Contains("Ondata " + wave + " superata")); i++) { foreach (var u in Alive()) { u.Health = 0; u.Killer = z.Id; } World.Run(1000); Near(); }
            return seen;
        }
        WaveBoss(1);
        Ok(z.Ui.Any(u => u.Contains("Ondata 1 superata")), "zombie: eliminati tutti e il boss, l'ondata è superata");
        for (int i = 0; i < 25 && !z.Last("match").Contains("Ondata 2"); i++) { World.Run(1000); Near(); }
        for (int i = 0; i < 12; i++) { World.Run(1000); Near(); }
        var wave2 = World.Cars.Where(k => k.Value.Type == "ped" && World.Vehicles.ContainsKey(k.Key)).Select(k => k.Value).ToList();
        Ok(z.Last("match").Contains("Ondata 2") && wave2.Count > 0 && wave2.Any(u => rhizome.Contains(u.Model)) && wave2.Any(u => u.Model == CitizenFX.Core.Native.API.GetHashKey("sera_armadillo")), "zombie: dalla seconda ondata compaiono i Rhizome mescolati agli altri (" + wave2.Count + ")");
        WaveBoss(2);
        int Hash(string n) => CitizenFX.Core.Native.API.GetHashKey(n);
        int beast = Hash("sera_armadillo"), strong = Hash("sera_fafnir"), giant = Hash("sera_tauron");
        World.Car[] ReachWave(int wave)
        {
            for (int i = 0; i < 150 && !z.Last("match").Contains("Ondata " + wave); i++) { foreach (var u in Alive()) { u.Health = 0; u.Killer = z.Id; } World.Run(1000); Near(); }
            for (int i = 0; i < 14; i++) { World.Run(1000); Near(); }
            return Alive();
        }
        var third = ReachWave(3);
        Ok(third.Length > 5 && third.All(u => u.Model == beast), "zombie: la terza ondata e' di soli Armadillo (" + third.Length + ")");
        WaveBoss(3);
        var fourth = ReachWave(4);
        Ok(fourth.Length > 5 && fourth.Select(u => u.Model).Distinct().Count(m => m == beast || m == strong || m == giant || rhizome.Contains(m)) >= 3, "zombie: la quarta ondata mescola le categorie (" + fourth.Select(u => u.Model).Distinct().Count() + " personaggi)");
        // L'ultimo resta incastrato a 30 metri: prima non si recuperava mai.
        for (int i = 0; i < 60 && !z.Last("match").Contains("\"1 zombie rimasti"); i++) { foreach (var u in Alive().Skip(1)) { u.Health = 0; u.Killer = z.Id; } World.Run(1000); Near(); }
        var stuck = Alive().FirstOrDefault(); int stuckModel = stuck?.Model ?? 0; if (stuck != null) { stuck.Pos = new Vector3(z.Pos.X + 30, z.Pos.Y, z.Pos.Z); stuck.Health = 140; }
        World.Run(12000); bool still = stuck != null && Alive().Contains(stuck); for (int i = 0; i < 14; i++) { World.Run(1000); Near(); }
        Ok(still && !Alive().Contains(stuck) && Alive().Length == 1 && (Alive()[0].Model == stuckModel || rhizome.Contains(Alive()[0].Model) && rhizome.Contains(stuckModel)) && z.Last("match").Contains("\"1 zombie rimasti"), "zombie: l'ultimo incastrato torna in gioco da solo, della stessa categoria");
        // Boss sparito: torna come boss.
        for (int i = 0; i < 60 && !Boss(); i++) { foreach (var u in Alive()) { u.Health = 0; u.Killer = z.Id; } World.Run(1000); Near(); }
        World.Run(4000); foreach (int k in World.Cars.Where(k => k.Value.Model == bossHash).Select(k => k.Key).ToArray()) World.Vehicles.Remove(k);
        for (int i = 0; i < 8; i++) { World.Run(1000); Near(); }
        Ok(Boss() && z.Last("match").Contains("Boss finale"), "zombie: se il boss sparisce torna lui, non uno zombie qualunque");
        WaveBoss(4);
        string RulesOf(Client c, string name, string text) { int at = c.Ui.Count; return c.Rpc(name, text) + string.Concat(c.Ui.Skip(at)); }
        string bagOf() => World.Bags["global/ench_zombie"] as string ?? "";
        World.Admins.Clear(); World.Run(1000); RulesOf(b, "zombie:set", "boss.vel:250"); Ok(bagOf().Contains("boss.vel:170"), "zombie: chi non ha il permesso non cambia le impostazioni");
        World.Admins.Add(z.Id.ToString()); World.Run(1000); int toldAt = b.Ui.Count; RulesOf(z, "zombie:set", "boss.vel:200"); World.Run(500);
        Ok(bagOf().Contains("boss.vel:200") && World.Kvp["zombie:regole"].Contains("boss.vel:200") && b.Ui.Skip(toldAt).Any(u => u.Contains("zombieRules")), "zombie: l'admin cambia un valore, resta salvato e lo vedono tutti");
        RulesOf(z, "zombie:set", "boss.vel:999"); World.Run(500); Ok(bagOf().Contains("boss.vel:200"), "zombie: un valore fuori dai limiti non passa");
        RulesOf(z, "zombie:set", "*"); World.Run(500); Ok(bagOf().Contains("boss.vel:170"), "zombie: tutto come di fabbrica"); World.Admins.Clear();
        Go("rush", z, b); Ok(z.Mode == "rush" && z.Bucket == 1300 && !z.Dead && !World.Cars.Any(k => k.Value.Type == "ped" && World.Vehicles.ContainsKey(k.Key)), "rush: ingresso, e gli zombie spariscono quando non c'è più nessuno");
        z.Pos = b.Pos = new Vector3(0, 0, 70); World.Run(1500); int nearAt = b.Ui.Count; z.Rpc("chat:send", "/v ci vediamo dietro"); Ok(b.Ui.Skip(nearAt).Any(u => u.Contains("ci vediamo dietro") && u.Contains("\"near\"")), "chat: in Rush si parla anche da vicino");
        b.Pos = new Vector3(17, 0, 70); World.Run(1500); nearAt = b.Ui.Count; z.Rpc("chat:send", "/v troppo lontano"); Ok(!b.Ui.Skip(nearAt).Any(u => u.Contains("troppo lontano")), "chat: oltre 16 metri in Rush non si sente");
        Go("ipower", z, b); Ok(z.Mode == "ipower" && z.Bucket == 900 && !z.Dead, "ipower: ingresso");
        Ok(World.Cars.Any(k => World.Vehicles.ContainsKey(k.Key) && k.Value.Bucket == 900 && k.Value.Type == "automobile"), "ipower: appena entrati c'è già l'auto");
        World.Run(9000); World.Net(z, "ench_ipower:server:duelAction", "car"); World.Run(1000); Ok(World.Cars.Any(k => World.Vehicles.ContainsKey(k.Key) && k.Value.Bucket == 900), "ipower: auto per girare");
        World.Net(z, "ench_ipower:server:duelAction", "bot:round:1"); World.Run(3000); Ok(z.Bucket > 90000 && b.Bucket == 900 && World.Cars.Any(k => World.Vehicles.ContainsKey(k.Key) && k.Value.Bucket == z.Bucket), "ipower: sfida col bot in una stanza a parte (" + z.Bucket + ")");
        World.Run(1000); World.Net(z, "ench_ipower:server:duelAction", "leave"); World.Run(2000); Ok(z.Bucket == 900 && !World.Cars.Any(k => World.Vehicles.ContainsKey(k.Key) && k.Value.Bucket > 90000), "ipower: chi si ritira torna dov'era e le auto spariscono");
        World.Run(1000); World.Net(z, "ench_ipower:server:duelAction", "bot:ring:2"); World.Run(3000); Ok(z.Bucket > 90000 && World.Cars.Count(k => World.Vehicles.ContainsKey(k.Key) && k.Value.Bucket == z.Bucket && k.Value.Type == "automobile") == 4, "ipower: gara a RB Ring, quattro auto in una stanza a parte");
        World.Run(1000); World.Net(z, "ench_ipower:server:duelAction", "leave"); World.Run(2000); Ok(z.Bucket == 900 && !World.Cars.Any(k => World.Vehicles.ContainsKey(k.Key) && k.Value.Bucket > 90000), "ipower: ritirati dalla gara, auto e bot spariscono");
        World.Net(z, "ench_ipower:server:duelAction", "join:ring"); World.Net(b, "ench_ipower:server:duelAction", "join:ring"); World.Run(15000); bool waits = z.Bucket == 900; World.Run(8000); Ok(waits && z.Bucket > 90000 && z.Bucket == b.Bucket, "ipower: in due in coda per RB Ring, dopo 20 secondi si parte insieme");
        World.Net(z, "ench_ipower:server:duelAction", "leave"); World.Net(b, "ench_ipower:server:duelAction", "leave"); World.Run(2000);
        // Calcio: il pallone finto si sposta a mano, le uscite le calcola il server.
        Go("sport", z); World.Run(1500); var ball = World.Cars.Where(k => k.Value.Type == "object" && World.Vehicles.ContainsKey(k.Key)).Select(k => k.Value).SingleOrDefault();
        Ok(z.Mode == "sport" && z.Bucket == 800 && z.Arms == "" && ball != null && ball.Bucket == 800, "calcio: da soli ci si allena, senza armi e col pallone nel campo");
        Vector3 Field(double s, double t, double up) => new Vector3((float)(771.02 + s * 0.8970 + t * 0.4420), (float)(-233.89 - s * 0.4420 + t * 0.8970), (float)(66.11 + up));
        long cash0 = Cash(z); int goalAt = z.Ui.Count; ball.Pos = Field(36, 0.5, 0.5); World.Run(300); Ok(z.Ui.Skip(goalAt).Any(u => u.Contains("Gol!")) && Cash(z) == cash0, "calcio: gol in allenamento, senza soldi");
        World.Run(3000); goalAt = z.Ui.Count; ball.Pos = Field(36, 9, 0.5); World.Run(300); Ok(!z.Ui.Skip(goalAt).Any(u => u.Contains("Gol!")), "calcio: fuori dalla porta non è gol");
        Go("sport", b); World.Run(6000); Ok(z.Last("match").Contains("0 - 0") && z.Last("match").Contains("Calcio 1 contro 1"), "calcio: in due parte la partita 1 contro 1");
        bool zRed = z.Last("match").Contains("\"value\":\"Rossi  0\"") && z.Ui.Last(u => u.Contains("Squadra ")).Contains("Rossi"); Client red = zRed ? z : b, blue = zRed ? b : z;
        red.Pos = blue.Pos = ball.Pos; World.Net(red, "ench_sport:server:touch", "shot"); World.Run(200); World.Net(blue, "ench_sport:server:touch", "shot"); World.Run(200); World.Net(red, "ench_sport:server:touch", "shot"); World.Run(200);
        ball.Pos = Field(12.5, 0, 0.5); World.Run(1200); Ok(z.Last("match").Contains("1 - 0") && b.Ui.Any(u => u.Contains("Gol dei Rossi")), "calcio: gol dei Rossi nella porta blu");
        World.Run(12000); red.Pos = blue.Pos = ball.Pos; World.Net(blue, "ench_sport:server:touch", "pass"); World.Run(200); World.Net(red, "ench_sport:server:touch", "pass"); World.Run(200);
        ball.Pos = Field(0, 8, 0.2); World.Run(400); Ok(Math.Abs(ball.Pos.X - Field(0, 5.6, 0).X) < 0.6f && z.Last("match").Contains("1 - 0"), "calcio: la palla uscita di lato torna sulla linea");
        World.Run(130000); Ok(z.Ui.Any(u => u.Contains("Vincono i Rossi")) && Cash(red) > (red == z ? cash0 : 0), "calcio: a tempo scaduto vince chi è avanti e prende il premio");
        Go("gta1", z, b); Ok(z.Mode == "gta1" && z.Bucket == 1400 && !z.Dead, "gta alle origini: ingresso"); World.Run(1000); Ok(!World.Cars.Any(k => k.Value.Type == "object" && World.Vehicles.ContainsKey(k.Key)), "calcio: campo vuoto, il pallone sparisce");
        World.Net(z, "ench_camera:server:save", "top||{\"height\":60,\"fov\":50,\"tilt\":-89}"); Ok(!World.Kvp.ContainsKey("visuals"), "visuali: senza permesso non si salvano");
        World.Admins.Add("1"); World.Run(1000); World.Net(z, "ench_camera:server:save", "top||{\"height\":600,\"fov\":50,\"tilt\":-89}"); World.Run(1000); World.Net(z, "ench_camera:server:save", "weapon|WEAPON_PISTOL|{\"back\":-0.3,\"side\":0,\"up\":0.04,\"fov\":45}");
        Ok(World.Kvp.TryGetValue("visuals", out var seen) && seen.Contains("\"height\":120") && seen.Contains("WEAPON_PISTOL"), "visuali: salvate una parte alla volta e riportate nei limiti");
        World.Run(1000); World.Net(z, "ench_camera:server:save", "weapon|WEAPON_PISTOL|"); World.Run(1000); World.Net(z, "ench_camera:server:save", "x||{}"); Ok(!World.Kvp["visuals"].Contains("WEAPON_PISTOL") && World.Kvp["visuals"].Contains("\"height\":120"), "visuali: arma tolta, richieste storte ignorate"); World.Admins.Clear();
        Go("arena", z, b); z.Rpc("chat:send", "primo messaggio"); World.Run(900); Ok(z.Rpc("chat:send", "secondo messaggio").Contains("ogni"), "chat: in Arena bisogna aspettare fra un messaggio e l'altro");
        World.Run(2000); nearAt = b.Ui.Count; z.Rpc("chat:send", "che merda di classe"); Ok(b.Ui.Skip(nearAt).Any(u => u.Contains("che ***** di classe")), "chat: parole dell'elenco nascoste, le altre intere");
        World.Run(2000); Ok(!z.Rpc("chat:send", "/do una porta si apre").Contains("True"), "chat: i comandi di ruolo non valgono in Arena");
        Go("rpfull", z, b); World.Run(2000); b.Pos = z.Pos; World.Run(1500); nearAt = b.Ui.Count; z.Rpc("chat:send", "/dices"); World.Run(1500); z.Rpc("chat:send", "/try apre la porta"); World.Run(1500); z.Rpc("chat:send", "/do piove");
        Ok(new[] { "tira i dadi", "ci riesce)", "\"do\"" }.All(w => b.Ui.Skip(nearAt).Any(u => u.Contains(w))), "chat: /dices, /try e /do nel Full RP");
        Go("lobby", z, b, c);

        // --- tenuta
        World.Stopped.Add("ench_gangwar"); World.Run(5000); Ok(z.Mode == "lobby" && b.Mode == "lobby" && !z.Dead && !Rpc(z, "modes:list").Contains("\"gangwar\""), "modulo spento: giocatori in lobby e voce sparita da F5");
        z.AutoSpawn = false; Go("arena", z); int s0 = z.Spawns; z.AutoSpawn = true; World.Run(17000); Ok(z.Spawns > s0 && !z.Dead, "comparsa persa: ripetuta da sola");
        Go("drift", z); int s1 = z.Spawns, car1 = z.Vehicle; z.Pos = new Vector3(1f, 2f, 3f); Go("drift", z);
        Ok(z.Spawns == s1 + 1 && z.Mode == "drift" && World.Bag("player:" + z.Id, "gamemode") as string == "drift" && z.Pos.X != 1f && !z.Dead, "F5: nella stessa modalità si rientra dal punto iniziale");
        Rpc(z, "modes:set", "drift"); World.Run(1500); Ok(z.Spawns == s1 + 1, "F5: il rientro aspetta come ogni cambio di modalità");
        Go("rpfull", z); int s2 = z.Spawns; Go("rpfull", z); Ok(z.Spawns == s2 && z.Mode == "rpfull", "F5: in città il rientro non ricarica il personaggio");
        Go("duello", z, b); World.Run(9000); b.AutoSpawn = false; z.Die(b, "WEAPON_PISTOL"); b.Freezes = 0; World.Run(9000); int waited = b.Freezes; b.AutoSpawn = true; World.Net(b, "ench_core:server:spawned"); World.Run(6000);
        int held = b.Freezes; World.Run(4000); Ok(waited >= 2 && b.Freezes == held, "duello: si aspetta chi carica la mappa, poi si parte (" + waited + ")");
        Go("lobby", z, b);
        Rpc(z, "char:switch", ""); Ok(z.StudioLook.Length > 20, "personaggi: il primo salvato arriva già con il suo aspetto"); World.Run(2500);
        ((Delegate)World.Commands["salva"]).DynamicInvoke(0, new System.Collections.Generic.List<object>(), ""); Ok(CitizenFX.Core.Native.API.Saved.Contains("char:license:Nico:0=4|Prova Nico|"), "backup dei giocatori scritto");
        var rnd = new Random(7); for (int i = 0; i < 600; i++) { var x = World.Clients.Values.ElementAt(rnd.Next(World.Clients.Count)); var y = World.Clients.Values.ElementAt(rnd.Next(World.Clients.Count)); if (rnd.Next(4) == 0) { World.Run(1000); Rpc(x, "modes:set", new[] { "arena", "gungame", "duello", "drift", "lobby", "rpfull", "rpsemi" }[rnd.Next(7)]); } else if (!x.Dead) x.Die(rnd.Next(5) == 0 ? null : y, "WEAPON_KNIFE"); World.Run(rnd.Next(5000)); }
        World.Run(40000); Ok(World.Clients.Values.All(x => !x.Dead), "600 azioni casuali: nessuno resta a terra");
        World.Net(z, "ench_nui:server:torch", "120;-12"); World.Run(200); bool lit9 = World.Bag("player:" + z.Id, "torcia") as string == "120;-12";
        foreach (string t9 in new[] { "120", "a;b", "9999;0", "10;-91", "1;2;3" }) World.Net(z, "ench_nui:server:torch", t9);
        World.Run(200); lit9 &= World.Bag("player:" + z.Id, "torcia") as string == "120;-12"; World.Net(z, "ench_nui:server:torch", ""); World.Run(200);
        Ok(lit9 && World.Bag("player:" + z.Id, "torcia") as string == "", "torcia: direzione valida agli altri, valori storti ignorati, vuoto spegne");
        int ren9 = World.CommandsRun.Count(x => x == "restart ench_aggiorna"); World.Convars["ench_aggiorna_stato"] = "{\"busy\":true,\"last\":\"\"}"; World.Run(40000);
        bool wait9 = World.CommandsRun.Count(x => x == "restart ench_aggiorna") == ren9; World.Convars["ench_aggiorna_stato"] = "{\"busy\":false,\"renew\":true}"; World.Run(60000);
        int once9 = World.CommandsRun.Count(x => x == "restart ench_aggiorna"); World.Convars["ench_aggiorna_stato"] = "{\"busy\":false,\"renew\":false}"; World.Run(60000);
        Ok(wait9 && once9 == ren9 + 1 && World.CommandsRun.Count(x => x == "restart ench_aggiorna") == once9, "aggiornamento: ench_nui rinnova ench_aggiorna una volta, a lavoro finito");
        // Riavvio di ench_core a server acceso: chi gioca viene salvato come se uscisse. Ultima prova: dopo, la base non risponde piu'.
        Go("lobby", z); Go("rpfull", z); World.Run(3000); z.Pos = new Vector3(321.4f, -654.3f, 29.1f); nearAt = World.Logs.Count;
        World.ResourceStates["ench_core"] = "stopping"; World.Fire("onResourceStop", null, new object[] { "ench_core" });
        Ok(z.Mode == "rpfull" && World.Kvp["char:license:Nico:" + World.Kvp.Keys.Where(k => k.StartsWith("char:license:Nico:") && World.Kvp[k].Contains("321.4,-654.3")).Select(k => k.Substring(18)).DefaultIfEmpty("0").First()].Contains("321.4,-654.3") && !World.Logs.Skip(nearAt).Any(l => l.Contains("errore in")), "riavvio di ench_core: posto in città e dati salvati");
        foreach (var l in World.Logs.Where(l => l.Contains("errore in")).Distinct().Take(10)) { _bad++; Console.WriteLine("LOG " + l); }
        Console.WriteLine((_n - _bad) + "/" + _n + " prove superate, eccezioni: " + World.Failures); return _bad + World.Failures;
    }
}
