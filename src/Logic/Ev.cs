using System;

namespace Nexo
{
    /// <summary>Nomi di eventi e State Bag usati da tutte le risorse.</summary>
    internal static class Ev
    {
        // ---- client -> server (rete) ----
        public const string Ready = "ench_core:server:ready";
        public const string Spawned = "ench_core:server:spawned";
        /// <summary>id di rete dell'auto, 0 = cruscotto dell'auto in cui si è seduti</summary>
        public const string Trunk = "ench_core:server:trunk";
        public const string Deposit = "ench_core:server:deposit";
        public const string StashClose = "ench_core:server:stashClose";
        public const string Died = "ench_core:server:died";
        /// <summary>Oggetto tenuto in mano: 0 = rimettilo via, 1 = posalo a terra.</summary>
        public const string Hand = "ench_core:server:hand";
        /// <summary>id di chi deve riceverlo</summary>
        public const string HandGive = "ench_core:server:handGive";
        /// <summary>id di chi lo sta porgendo</summary>
        public const string HandTake = "ench_core:server:handTake";
        /// <summary>numero dell'oggetto a terra</summary>
        public const string Pick = "ench_core:server:pick";

        // ---- server -> client (rete) ----
        public const string CSpawn = "ench_core:client:spawn";
        public const string CLoadout = "ench_core:client:loadout";
        public const string CMode = "ench_core:client:mode";
        public const string CFreeze = "ench_core:client:freeze";
        public const string CTeam = "ench_core:client:team";
        public const string CVehicle = "ench_core:client:vehicle";
        /// <summary>arma, colpi (0 = solo l'arma, -1 = toglila)</summary>
        public const string CWeapon = "ench_core:client:weapon";
        /// <summary>danno, salute minima a cui fermarsi (0 = puo' uccidere)</summary>
        public const string CHurt = "ench_core:client:hurt";
        public const string CTeleport = "ench_core:client:teleport";
        public const string CHeal = "ench_core:client:heal";
        /// <summary>Oggetto consumato (nome): il client mostra l'animazione di cibo/bevanda (nexo_consumi).</summary>
        public const string CConsumed = "ench_core:client:consumed";
        /// <summary>Aspetto da usare alle prossime comparse (vedi Look.cs).</summary>
        public const string CLook = "ench_core:client:look";
        /// <summary>Stanza di scelta e creazione del personaggio.</summary>
        public const string CStudio = "ench_core:client:studio";
        /// <summary>JSON già pronto da girare alla NUI (vedi web/src/lib/types.ts).</summary>
        public const string CPush = "ench_nui:client:push";
        /// <summary>Meteo scelto dal pannello admin (tipi GTA V, es. "EXTRASUNNY"): il client lo applica a tutti.</summary>
        public const string CWeather = "ench_core:client:weather";
        /// <summary>Orario scelto dal pannello admin: secondi di gioco dalla mezzanotte, scorre (bool).</summary>
        public const string CClock = "ench_core:client:clock";
        /// <summary>Noclip (bool): acceso = vola attraverso i muri, spento = torna a terra (pannello admin o /noclip).</summary>
        public const string CNoclip = "ench_core:client:noclip";
        /// <summary>Locale, da ench_core a ench_nui: acceso, marcia, marce, km/h. Mostra i tasti e la velocità del volo.</summary>
        public const string CNoclipHint = "ench_nui:client:noclip";
        /// <summary>In cella (bool), x, y, z, direzione, secondi, motivo: teleporta, blocca e mostra il feedback; false = rilascio alle coordinate date.</summary>
        public const string CJail = "ench_core:client:jail";

        /// <summary>id di rete dell'auto, aperto (bool): solo il portellone</summary>
        public const string CTrunk = "ench_core:client:trunk";

        /// <summary>Passaggio di mano: fase ("porgi", "ricevi", "passa", "prendi", ""), id dell'altra persona, nome dell'oggetto.</summary>
        public const string CHand = "ench_core:client:hand";
        /// <summary>Oggetti a terra nella stessa zona del giocatore: numero|oggetto|quantità|x|y|z|nome;...</summary>
        public const string CGround = "ench_core:client:ground";
        /// <summary>State bag del giocatore: oggetto in mano ("nome", o "nome|1" mentre lo porge), "" = niente. Ogni client ci attacca il suo oggetto.</summary>
        public const string BagHand = "inmano";
        /// <summary>State bag globale: posizioni e modelli degli oggetti in mano cambiati dallo staff (HandPose.PackAll). Lo legge anche resources/nexo_consumi.</summary>
        public const string GlobalPoses = "nexo_mano";

        // ---- server -> server (locali). Il primo argomento e' SEMPRE il token: vedi Token.cs ----
        public const string LRegister = "ench_core:l:register";
        public const string LSetMode = "ench_core:l:setMode";
        public const string LSpawn = "ench_core:l:spawn";
        public const string LPay = "ench_core:l:pay";
        public const string LMoney = "ench_core:l:money";
        public const string LGive = "ench_core:l:give";
        public const string LBank = "ench_core:l:bank";
        /// <summary>Richiesta della NUI girata da ench_nui a ench_core, che risponde direttamente al giocatore.</summary>
        public const string LRpc = "ench_core:l:rpc";
        /// <summary>id, xp, motivo, vittoria (bool), record di drift (0 = nessuno)</summary>
        public const string LXp = "ench_core:l:xp";
        /// <summary>id, percentuale dei contanti persa, conto dell'ospedale, perde le armi (bool)</summary>
        public const string LDeathCost = "ench_core:l:deathCost";
        /// <summary>id, modalità: noleggio già pagato, ench_rp crea l'auto</summary>
        public const string LRented = "ench_core:l:rented";
        /// <summary>id, lavoro ("" = nessuno), grado, compiti fatti</summary>
        public const string LJob = "ench_core:l:job";
        /// <summary>id, importo, motivo: paga di lavoro, senza il tetto orario dei premi PvP</summary>
        public const string LWage = "ench_core:l:wage";
        /// <summary>chi, azione, dettaglio: registro azioni/moderazione di ench_core (vedi Audit.cs)</summary>
        public const string LAudit = "ench_core:l:audit";
        /// <summary>id, tipo, dettaglio, bloccato (bool): avviso della guardia (Flood.cs -> ench_core)</summary>
        public const string LGuard = "ench_core:l:guard";
        /// <summary>id, testo: segnalazione /report di un giocatore (NuiServer -> ench_core)</summary>
        public const string LReport = "ench_core:l:report";
        /// <summary>id: /skin dalla chat, riapre la creazione del personaggio sul personaggio attuale (NuiServer -> ench_core)</summary>
        public const string LSkin = "ench_core:l:skin";
        /// <summary>id: il giocatore è stato arrestato, chi ha un turno aperto lo chiuda (ench_core -> ench_jobs)</summary>
        public const string LJail = "ench_core:l:jail";
        /// <summary>id: chiamata di soccorso /soccorso (NuiServer -> ench_jobs)</summary>
        public const string LSOS = "ench_core:l:sos";
        /// <summary>id, modello (facoltativo): cambia l'auto nel Drift (pannello admin / chat)</summary>
        public const string LDriftCar = "ench_drift:l:car";
        /// <summary>id, testo dopo /gara ("" = apri o entra, numero = giri, "esci", "stop"): gare a checkpoint nel Drift</summary>
        public const string LDriftRace = "ench_drift:l:race";
        /// <summary>id dell'admin, argomento (larghezza o "via"): piazza/toglie un maxischermo come se il comando lo scrivesse il giocatore</summary>
        public const string LScreen = "ench_nui:l:screen";
        /// <summary>id: un medico rialza un giocatore a terra (lo gestisce ench_rp)</summary>
        public const string LRevive = "ench_rp:l:revive";
        /// <summary>nome, ms minimi tra due richieste: un'altra risorsa risponde a una richiesta della NUI (vedi RpcHost)</summary>
        public const string LRpcAdd = "ench_nui:l:rpcAdd";
        /// <summary>id, richiesta, nome, testo, numero</summary>
        public const string LRpcCall = "ench_nui:l:rpcCall";
        /// <summary>id, codice, nome, posti, grammi: apre un deposito a un giocatore, che resta aperto finché non si allontana. Chi chiama ha già controllato il permesso</summary>
        public const string LStash = "ench_core:l:stash";
        /// <summary>auto creata dal server e destinata a sparire (noleggio, lavoro): il suo baule non si salva</summary>
        public const string LTempCar = "ench_core:l:tempCar";
        public const string LEnter = "ench_core:l:enter";
        public const string LLeave = "ench_core:l:leave";
        public const string LSpawned = "ench_core:l:spawned";
        public const string LKilled = "ench_core:l:killed";

        // ---- State Bag del giocatore (li scrive solo il server) ----
        public const string BagCash = "cash";
        public const string BagBank = "bank";
        public const string BagMode = "gamemode";
        /// <summary>Modalità in cui il giocatore ora non può entrare: "arena,pvp|motivo da mostrare". Lo scrive un modulo sul server (nexo_regole_pvp).</summary>
        public const string BagModeBlock = "bloccomodo";
        public const string BagTorch = "torcia", Torch = "ench_nui:server:torch";
        public const string BagChar = "charname";
        public const string BagKills = "kills";
        public const string BagDeaths = "deaths";
        public const string BagXp = "xp";
        public const string BagWins = "wins";
        public const string BagDrift = "drift";
        public const string BagFood = "food";
        public const string BagWater = "water";
        public const string BagJob = "job";
        public const string BagGrade = "jobgrade";
        public const string BagJobDone = "jobdone";
        /// <summary>In turno: lo scrive ench_jobs.</summary>
        public const string BagDuty = "duty";
        /// <summary>In cella (M4): lo scrive ench_core.</summary>
        public const string BagJail = "jail";
        /// <summary>Permessi dello staff per questo giocatore: "*" o elenco separato da virgola (vedi AdminPerms); lo scrive ench_core.</summary>
        public const string BagPerms = "adminperms";
        /// <summary>Messaggi non letti del personaggio (badge telefono, M7): lo scrive ench_core.</summary>
        public const string BagMsgUnread = "msgunread";
        /// <summary>Notifiche non lette del centro notifiche (badge telefono, M7): lo scrive ench_core.</summary>
        public const string BagNoticesUnread = "noticesunread";
        // ---- GlobalState: testi JSON o elenchi pubblicati dal server ----
        public const string GlobalModes = "ench_modes";
        public const string GlobalBoards = "ench_boards";
        public const string GlobalScreens = "ench_screens";
        public const string GlobalShops = "ench_shops";
        public const string GlobalDeposits = "ench_deposits";
        /// <summary>Punti dei negozi di abbigliamento (data/citta.txt, M5): x,y,z separati da ;</summary>
        public const string GlobalCloth = "ench_cloth";
        /// <summary>Punti delle armerie (data/citta.txt, M5): x,y,z separati da ;</summary>
        public const string GlobalArmories = "ench_armories";
        /// <summary>Porte delle case (data/case.txt, M6): id|nome|x,y,z separati da ;</summary>
        public const string GlobalHouses = "ench_houses";
        /// <summary>Punti delle attività (data/attivita.txt, M8): id|tipo|nome|x,y,z separati da ;</summary>
        public const string GlobalActivity = "ench_activity";
        /// <summary>lavoro|nome|icona|colore|x,y,z,dir|rianima (0 o 1);...  ("*" = centro impiego)</summary>
        public const string GlobalJobs = "ench_jobs";
        /// <summary>lavoro|aperto(1/0)|ultimo grado|grado1~grado2~...;... per i permessi (vedi Roles.cs)</summary>
        public const string GlobalJobRoles = "ench_jobroles";
        /// <summary>JSON: app del telefono registrate con RegisterPhoneApp (vedi PhoneApps.cs)</summary>
        public const string GlobalPhoneApps = "ench_phone_apps";
        /// <summary>tipo|id|nome|x,y,z,dir|valore;... garage (posti), sequestro (costo), concessionario (0) da data/garage.txt</summary>
        public const string GlobalGarages = "ench_garages";
        /// <summary>modello|scritta|x,y,z,dir|colore1|colore2;... auto esposte, da data/concessionario.txt</summary>
        public const string GlobalShowroom = "ench_showroom";

        public const string Lobby = "lobby";
        public const string Drift = "drift";
        public const string RpFull = "rpfull";
        public const string RpSemi = "rpsemi";

        public static bool IsRp(string mode) => mode == RpFull || mode == RpSemi;
        /// <summary>Dove calano fame e sete e si usa l'inventario. Nel PvP l'equipaggiamento e' uguale per tutti.</summary>
        public static bool IsLife(string mode) => mode == Lobby || mode == Drift || IsRp(mode);
    }

    internal static class Conv
    {
        /// <summary>I numeri arrivano da eventi e State Bag come byte, int, long o double: mai fare cast diretti.</summary>
        public static long Long(object v)
        {
            if (v == null) return 0;
            try { return Convert.ToInt64(v, System.Globalization.CultureInfo.InvariantCulture); }
            catch (Exception) { return 0; }
        }
    }
}
