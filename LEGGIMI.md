# NEXO - FiveM Legacy

Versione per FiveM normale (Legacy), separata da quella Enhanced. Non serve compilare e non serve MariaDB. Per usare script fatti per ESX, QBCore o Qbox: [COMPATIBILITA.md](COMPATIBILITA.md).

## Cosa serve per la beta (chi apre il server)

| Cosa | Dove / note |
|---|---|
| Windows 10 o 11 a 64 bit | PowerShell è già incluso, non serve installare altro |
| GTA V **Legacy** + client **FiveM Legacy** (non Enhanced) | per giocare; il collegamento sul Desktop ti fa collegare da solo |
| Server FiveM Legacy (`server.7z`) | non è incluso: `avvia_server.bat` lo scarica da solo la prima volta. A mano: scaricalo da https://docs.fivem.net/docs/server-download/ scegliendo **FiveM/RedM** (non Enhanced), **Windows**, **Recommended**, e scompattalo tutto dentro `server\` (deve esistere `server\FXServer.exe`) |
| Una chiave Cfx.re gratuita | creala su https://portal.cfx.re (nuova, non quella di Enhanced) e mettila in `server-data\secrets.cfg` |

Non servono .NET SDK, Node, Python, MariaDB, Visual Studio né compilare: i file già compilati sono nella cartella. MariaDB serve solo se accendi gli script ESX/QBCore/Qbox (`compat.cfg`, vedi [COMPATIBILITA.md](COMPATIBILITA.md)).

## Prima volta sul portatile

1. Scompatta questa cartella, per esempio in `C:\nexo_legacy` (non dentro OneDrive).
2. Il server FiveM lo scarica da solo `avvia_server.bat` la prima volta, dal sito ufficiale. Se non riesce: scaricalo da https://docs.fivem.net/docs/server-download/ scegliendo **FiveM/RedM** (non Enhanced), **Windows**, **Recommended** (`server.7z`) e scompatta tutto dentro `server\`: deve esistere `server\FXServer.exe`.
3. Crea una chiave gratuita nuova su https://portal.cfx.re.
4. Doppio clic su **`prepara_server.bat`** (facoltativo: lo fa anche `avvia_server.bat`): controlla cosa manca e mette sul Desktop l'icona **Avvia Nexo Core Legacy** e in questa cartella **NEXO Core Legacy - FiveM**. Se il client FiveM non è ancora installato, il collegamento FiveM compare al primo avvio dopo l'installazione.
5. Doppio clic su **`avvia_server.bat`** (o su **Avvia Nexo Core Legacy**): la prima volta chiede la chiave nella finestra (la prende dagli appunti dopo **Copy Key** sul portale), la salva in `server-data\secrets.cfg` e avvia il server. Per cambiarla: `cambia_chiave.bat`. A ogni avvio fa il backup in `backups\` e rifà i collegamenti sul Desktop.
6. Per giocare: doppio clic su **NEXO Core Legacy - FiveM** in questa cartella (apre FiveM e si collega a `fivem://connect/127.0.0.1:30120`) oppure in FiveM premi `F8` e scrivi `connect 127.0.0.1`.
7. Per diventare admin: nella console del server compare la tua license quando entri. Mettila in `secrets.cfg` come spiegato nel file e riavvia. Da F10, oltre a giocatori, ban, segnalazioni e accessi, trovi **Permessi** (dai a qualsiasi giocatore online tutto come te oppure solo alcuni permessi: teletrasporto, noclip, giocatori, soldi, ban, risorse, server), **Risorse** (avvia, ferma o riavvia le risorse), **Comandi** (moduli con elenchi, menu a tendina e pulsanti per tutti i comandi del server e della chat: soldi, oggetti, lavori, ban, `/skin`, `/report`, `/soccorso`, `/auto`, maxischermi, risorse e altro) e **Server** (meteo e punti di spawn di ogni modalità). In alto ci sono **Vai al segnaposto** (metti un segnaposto sulla mappa con ESC > Mappa, tasto destro, poi premi il pulsante o scrivi `/tp` in chat), **Torna indietro** (`/back` o `/torna`) e **Noclip** (`/noclip`).
8. Chi può entrare (Steam, Discord, ruolo, lista approvati) e l'anti-cheat si scelgono in `server-data\sicurezza.cfg`: ogni voce è spiegata lì. Di fabbrica entra chiunque e l'anti-cheat avvisa soltanto.

## Primo ingresso

Schermata di caricamento NEXO, poi la stanza dei personaggi: la prima volta si apre subito il creatore, dopo scegli tra i tuoi personaggi (fino a 3). Soldi, statistiche, oggetti e aspetto appartengono al personaggio. Dal telefono, nella lobby, puoi modificare l'aspetto o cambiare personaggio; in chat (T), nella lobby, `/skin` riapre la creazione completa del personaggio (nome, cognome, corpo e aspetto) e salva sullo stesso tenendo soldi, oggetti e progressi.

Se la stanza dei personaggi è nel posto sbagliato, correggi `ench_studio` in `server.cfg` (x,y,z,direzione). Altezza e corporatura non ci sono: su Enhanced bloccavano il personaggio.

## Tasti

| Tasto | Cosa fa |
|---|---|
| F5 | scelta modalità; griglia con foto e filtri (`web/src/modules/modes/Hub.tsx`) |
| F4 | Full RP e Semi RP, pagina a parte |
| K | nell'RP: baule dell'auto, stando dietro |
| E | nell'RP: negozi, depositi, centro impiego, sedi e compiti di lavoro |
| F3 | telefono: banca, statistiche, classifiche, negozio (lobby e Drift), noleggio auto (RP), impostazioni |
| F9 | in Full RP e Semi RP, se c'è lo smartphone di un altro script (che prende F3): le app di NEXO |
| TAB o F2 | inventario (lobby, Drift e RP); in auto, nell'RP, si apre anche il cruscotto |
| da 1 a 5 | in lobby, Drift e RP usa l'oggetto in quel posto dell'inventario |
| T | chat; TAB cambia canale (vicino, tutti, lavoro) |
| ESC o P | menu pausa: personaggio, mappa, tasti, regolamento, opzioni |
| F7 | mostra o nasconde l'HUD |
| F10 | pannello admin (giocatori, ban, segnalazioni, accessi, permessi, risorse, comandi, server: meteo e spawn; strumenti teletrasporto, Torna indietro e noclip) |
| F6 | menu della modalità in cui sei (esercizi, squadre, sfide) |
| Q | in auto: radio (tienilo premuto per scegliere la stazione) |
| I | prima persona, nelle modalità che la permettono |
| Controller | freccia su: telefono; freccia giù tenuta: ruota dei menu; nei menu frecce, A, B, LB e RB |
| Q / E mentre miri, tasto sopra TAB | sporgenza e riparo in Arena |
| V a telefono aperto | cambia visuale: spalla, prima persona, di fronte (`/telefono` per scegliere il modello) |
| Backspace | rimette l'auto alla partenza (solo Drift) |
| numeri, rotellina | cambio arma nelle modalità |

In chat (T): `/auto elegy2` cambia auto nel Drift; nella lobby `/skin` rifà il personaggio dalla creazione (tenendo soldi e oggetti). In F8: `pos` stampa la posizione.
Nella console del server: `stato`, `salva`, `soldi <id> <importo>`, `dai <id> <oggetto> [quantità]`. `xp <id> <punti>` dà esperienza, `lavoro <id> <lavoro> [grado]` assegna un lavoro. Gli oggetti sono water, bread, apple, medkit, phone, backpack, knife, bat, pistol, ammo, repairkit; si danno anche da F10.
Un personaggio eliminato resta nell'archivio con la chiave `deleted:char:<license>:<posto>` finché non ne elimini un altro nello stesso posto.

## Moduli

Ogni modalità è una risorsa. Per spegnerla metti `#` davanti alla sua riga in `server-data\server.cfg`, oppure nella console `stop ench_drift`: chi c'è dentro torna nella lobby.

| Risorsa | Modalità | Dati da modificare |
|---|---|---|
| ench_loading | schermata di caricamento, in Svelte | `web/loading/Loading.svelte` |
| ench_core | ingresso, personaggi, inventario, soldi, comparse, morti, premi | `server.cfg` |
| ench_nui | interfaccia | `web/` |
| ench_arena | Arena PvP, 25 eliminazioni o 10 minuti | `data/arene.txt` |
| ench_gungame | Gungame, 15 livelli | `data/arene.txt` |
| ench_duel | Duello, primo a 3 round | `data/campi.txt` |
| ench_camera | telecamere per arma e auto, prima persona (I); si regolano da F10, Visuali | F10 |
| ench_sport | Sport: calcio a squadre con palla vera | |
| ench_gta1 | GTA alle origini: vista dall'alto | `data/` |
| ench_drift | Drift | `data/partenze.txt` |
| ench_gangwar | Gang War, due squadre e tre zone | `data/zone.txt` |
| ench_aimlab | Aim Lab: allenamento da soli (F6 esercizi) | |
| ench_rush | Rush District: rapine, bottino e rifugi | `data/rush.json` |
| ench_ipower | iPower: sfide in auto con EMP e Overcharge (F6) | `data/percorsi.txt` |
| ench_extraction | Extraction: casse, zaino e zona di estrazione | `data/raid.txt` |
| ench_royale | Battle Royale | `data/mappe.txt` |
| ench_zombie | Zombie, a ondate | `data/luoghi.txt` |
| ench_pvp | PvP Mappe: scegli mappa, una sola arma e 1v1, 2v2 o 3v3, su luoghi di GTA | `data/mappe.txt` |
| ench_pvpsquadre | PvP Squadre: 3v3, 4v4 o 5v5, squadra A o B, mappa in rotazione o votata (luoghi di GTA) | `data/mappe.txt` |
| ench_danno | danno delle armi in PvP (F10) | `data/armi.txt` |
| ench_moto, ench_mirage | Moto Sprint e Moto Cross con moto di GTA, assetto e cambio | `data/` |
| ench_vinewood | insegna sulla collina (F10, Insegna). Licenza GPL-3.0, si può togliere | F10 |
| nexo_mappa, nexo_minimappa | mappa sul tablet (M) e minimappa rotonda | `config.lua` |
| nexo_zone | zone verdi e di emergenza | `zone.lua`, `config.lua` |
| nexo_target, nexo_consumi | interazioni con pallino e scheda, animazioni di cibo e bevande | `config.lua` |
| nexo_regole_pvp, nexo_corpi, nexo_visuali | regole del PvP, corpi degli NPC a terra, visuali | `config.lua` |
| nexo_livree | livree Nexo 6 su auto e moto di GTA nelle gare | `config.lua` |
| nexo_effetti, nexo_effetti_gara | effetti del noclip, delle gare, del NOS e delle uccisioni | |
| nexo_cyber, nexo_cyberbar, nexo_internetcafe, nexo_rbring | Cyber Bar, cartelli dell'Internet Café e di RB Ring (spenti: servono le mappe dei loro autori, vedi `docs/MAPPE.md`) | `config.lua` |
| ench_radio | radio in auto (Q) e `/radio`: l'elenco è vuoto, le stazioni le aggiungi tu (vedi [Radio](#radio)) | `data/stazioni.json` |
| nexo_telefono | il personaggio tiene in mano il telefono F3, visibile anche agli altri | `config.lua` |
| nexo_sporgenza | sporgenza con Q / E mentre si mira e riparo, in Arena | `config.lua` |
| ench_jobs | lavori dell'RP: corriere, netturbino, tassista, meccanico, medico, polizia | `config/lavori.cfg` |
| ench_bridge, es_extended, qb-core, qbx_core | script e inventari di altri, spenti di serie | `compat.cfg`, `ench_bridge/dati/` |
| esempio_nexo (`[esempio]`) | risorsa di esempio commentata in `server.cfg`: usa export, `nexo:playerLoaded`, `RegisterPhoneApp` e la RPC esterna `esempio:scheda` senza toccare `src/` | `[esempio]/esempio_nexo/README.md`; guide in `docs/templates/` |
| ench_aggiorna | aggiornamenti e riavvii a server acceso, senza far uscire nessuno (F10 > Risorse) | nessuno: i file li copia `aggiorna.ps1 -Guarda`, acceso con il server |
| ench_rp | Full RP e Semi RP | `data/citta.txt`; regole in `src/ench_rp/Server/RpModes.cs`, prezzi in `src/Logic/Items.cs` |

Le tue risorse si accendono in `server-data/moduli.cfg`, una riga `ensure` ciascuna: gli aggiornamenti della base non lo toccano.


I punti di comparsa si correggono senza compilare: vai nel posto giusto, F8, `pos`, copia la riga nel file e nella console scrivi `restart ench_arena`. Per `ench_core` ed `ench_nui` usa invece `aggiorna ench_core` (o F10 > Risorse > Riavvia): `restart` spegne anche tutte le risorse che ne dipendono e non le riaccende.

## Lavori

Ci si fa assumere al centro impiego (icona sulla mappa), poi si va in sede e si preme E. Il medico e la polizia si assumono solo su invito: per averne uno, `lavoro <id> medico 2` oppure `lavoro <id> police 0`. Paghe, gradi, sedi e tappe stanno in `ench_jobs/config/lavori.cfg`. Nell'RP il telefono ha le app Polizia (arresto in cella con timer, multa, scarcerazione anticipata per i gradi superiori) e Soccorso (chiama i medici in turno, come `/soccorso` in chat). Regolamento e link Discord del menu pausa: `ench_nui/data/pausa.json`. Come usare NEXO da altri script e come passare a Enhanced: [FRAMEWORK.md](FRAMEWORK.md).

## Radio

La radio in auto è pronta ma senza stazioni: aggiungi in `ench_radio/data/stazioni.json` solo dirette che hai il permesso di usare. Servono indirizzi `https` in formato mp3, aac o m3u8. Poi `restart ench_radio`.

```json
{ "stazioni": [ { "id": "mia", "nome": "La mia radio", "genere": "Dance", "colore": "#4da3ff", "url": "https://esempio.it/diretta.mp3" } ] }
```

## Concessionario

Nel Concessionario Premium ci sono auto esposte: vicino a un'auto o al punto del catalogo premi E, scegli il modello (compare in sala) e compra. L'auto ti aspetta davanti all'ingresso; se ne hai già una fuori va in garage. Dal telefono si compra come prima. Auto esposte e punto di consegna in `ench_core/data/concessionario.txt`, catalogo in `ench_core/data/veicoli.txt`. Gli interni di GTA che il gioco non carica da solo stanno in `ench_core/data/interni.txt`.

## Abbigliamento e armerie

Nell'RP sulla mappa trovi i negozi di abbigliamento e le armerie (blip e marker, tasto E come i negozi). Dal negozio di abbigliamento provi dal vivo vestiti e accessori e compri il singolo capo o il completo; il vestito resta al personaggio. In armeria compri armi, munizioni e kit di riparazione; con `ench_gun_license "polizia"` in `server.cfg` le armi le comprano solo i poliziotti. Prezzi in `ench_core/data/armeria.txt` e `ench_core/data/abbigliamento.txt`, punti in `ench_rp/data/citta.txt`. Fuori dall'RP il negozio del telefono resta come prima.

## Telefono: messaggi, rubrica, notifiche

Nel telefono (F3) ci sono anche **GPS** (mappa e destinazione), **Fotocamera**, **Galleria** e **Mirino** (forma, colore e misure; lo stesso editor si apre con `/mirino`); le foto restano sul PC di chi le scatta. Hai poi le app **Messaggi**, **Rubrica** e **Notifiche** con i pallini dei non letti. Il tuo numero è il codice del personaggio (lo leggi in Messaggi o Rubrica): scrivendo a quel numero il messaggio arriva anche se sei offline e lo trovi al rientro. In Rubrica salvi i contatti con un nome tuo; in Notifiche trovi messaggi, fatture, stipendi, sequestri e avvisi della casa. "Chiama" manda solo uno squillo al telefono del destinatario: per parlare serve una risorsa voce esterna (es. `pma-voice`), NEXO la voce non la gestisce.

## Case

Nell'RP sulla mappa trovi le porte delle case (blip e marker, tasto E apre il pannello Casa; lo stesso contenuto è nell'app Casa del telefono). Puoi affittare una casa a periodi (rinnovabili) o comprarla: una casa per personaggio. Alla porta della tua casa entri in un interno tutto tuo, apri l'armadio (deposito della casa) ed esci quando vuoi. Se l'affitto scade perdi la casa ma l'armadio resta al suo posto. Case, prezzi e giorni in `ench_core/data/case.txt`; posti e kg dell'armadio in `server.cfg`.

## Attività e mercato nero

Nell'RP sulla mappa trovi i punti di **raccolta** (piantagioni di canapa), le **stazioni** (laboratori) e il **mercato nero** (blip e tasto E come gli altri punti). Alla piantagione raccogli canapa con un'attesa tra una raccolta e l'altra e un tetto massimo all'ora; al laboratorio prepari la bustina con canapa e un piccolo costo, aspettando che finisca (se muori o cambi modalità ti tornano ingredienti e soldi); al mercato nero vendi quello che hai prodotto e vieni pagato in contanti. Punti, ricette, tempi e prezzi stanno in `ench_core/data/attivita.txt`.

## Scrivere una risorsa propria

NEXO si usa anche da fuori, senza toccare i suoi sorgenti: [FRAMEWORK.md](FRAMEWORK.md) elenca export, avvisi `nexo:*`, State Bag e RPC; in `docs/templates/` ci sono le guide brevi per una risorsa esterna (`NUOVO_SISTEMA.md`), un'app del telefono (`NUOVA_APP.md`), un lavoro (`NUOVO_LAVORO.md`) e una modalità PvP (`NUOVA_MODALITA.md`). Esempio completo e commentato: `server-data/resources/[esempio]/esempio_nexo/`, spento di serie in `server-data/server.cfg` (togli il `#` davanti a `ensure esempio_nexo` per provarlo). Per gli script ESX/QBCore/Qbox e gli inventari esterni vedi [COMPATIBILITA.md](COMPATIBILITA.md).

## Depositi, bauli e usura

- **Deposito personale:** quattro punti sulla mappa, stesso contenuto in tutti, 40 posti e 100 kg. Punti in `ench_rp/data/citta.txt`, misure in `server.cfg`.
- **Deposito di lavoro:** comune ai colleghi, dal menu dei lavori in sede. Misure e grado minimo nella riga `deposito` di `lavori.cfg`.
- **Baule e cruscotto:** misure per modello in `ench_core/data/bauli.txt`. Si salvano con la targa per le auto create da un garage o concessionario. Noleggi, mezzi di lavoro e traffico sono provvisori: il contenuto sparisce con l'auto. Un'auto chiusa a chiave non si apre.
- Il telefono resta sempre con te. Depositi e bauli sono compresi nella copia di sicurezza in `ench_core/data`.
- **Usura:** un colpo a segno consuma il coltello dell'1% e la mazza dello 0,5%, ogni caricatore consuma la pistola del 2%. A zero l'arma non si impugna più finché non usi un kit di riparazione. `set ench_wear 0` la spegne, `2` la raddoppia.

## Esperienza

Dal livello 1 al 2 servono 500 punti, poi 250 in più a ogni livello (livello 10 = 13.500, livello 50 = 318.500, massimo 100). A ogni livello il premio è 10 $ per il numero del livello.

| Cosa | Punti |
|---|---|
| Eliminazione | 100 (20 se è la stessa persona entro 5 minuti) |
| Vittoria in Arena o Gungame | 500 |
| Duello vinto | 300 |
| Gang War vinta | 400, più 150 per ogni zona presa |
| Drift | 1 ogni 100 punti, massimo 60 per derapata |
| RP | 50 ogni 10 minuti, 15 per ogni compito di lavoro |

Eliminazione e premio si cambiano in `server.cfg` (`ench_xp_kill`, `ench_xp_kill_repeat`, `ench_level_pay`). Fame e sete scendono in lobby, Drift e RP, mai nelle partite: `ench_food_minutes` e `ench_water_minutes` dicono in quanti minuti si svuotano.

## Maxischermi

Un admin si mette dove starà chi legge, guarda il punto giusto e scrive in F8 `schermo 8` (8 = metri di larghezza); lo schermo compare davanti, girato verso di lui. `schermo via` toglie il più vicino. Nella lobby mostra le statistiche del personaggio e i migliori, al Drift il record e chi è in pista, in Arena la partita. Ogni giocatore li può spegnere da F3 > Impostazioni; per tutti: `setr ench_screens 0`.

## Se il PC fatica

- Versione nuova: si mette `nexo-legacy-aggiornamento.zip` accanto alla cartella. A server acceso si applica da sola dopo un avviso di 10 secondi, senza far uscire nessuno; con `set ench_aggiorna_auto 0` in `server.cfg` aspetta F10 > Risorse > Applica, o `aggiorna` nella finestra del server. Chiave e dati restano; i file sostituiti sono in `aggiornamenti\`.
- F3 > Impostazioni: spegni icone animate, animazioni grandi o maxischermi.
- Logo 3D del caricamento: metti `false` in `ench_loading\ui\config.js`.

- In FiveM: risoluzione più bassa, texture su Normale, ombre e riflessi al minimo.
- `setr ench_hud_ms 100` in `server.cfg`.
- Traffico e passanti sono già spenti.

## Aggiungere un oggetto

Due righe: peso ed effetto in `src/Logic/Items.cs`, nome, icona e descrizione in `web/src/lib/items.ts`. Poi `build.ps1` (Windows) o `build.sh` (Linux). Le icone animate sono in `web/rive/build.mjs` (`node rive/build.mjs` rifà il file .riv).

## Regole di sicurezza nel codice

- Soldi, premi, oggetti, personaggi, modalità e auto li decide il server.
- Gli eventi interni tra risorse portano un token segreto (`src/Shared/Server/Token.cs`), perché nel C# di Legacy un client potrebbe chiamarli.
- Gli eventi si registrano solo con `On.Event`, `OnServer.Net` e `OnServer.Local`: il runtime di Legacy cancella per sempre un gestore che lancia un'eccezione.
- La vittima dichiara chi l'ha uccisa: il server controlla che sia nella stessa partita e a distanza credibile.

## Differenze da Enhanced

C# su Mono (.NET Framework 4.5.2) invece di .NET 10, JSON scritto da noi al posto di System.Text.Json, NUI senza sfocature né Framer Motion, dati nel KVP di FiveM invece di MariaDB.
Prove della logica del server: `test.ps1` (Windows) o `test/run.sh` (Linux); dettagli in `docs/TESTING.md`.
