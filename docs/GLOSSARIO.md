# Glossario

I nomi italiani usati nel progetto (codice, UI, documenti) e cosa significano. Tra parentesi il termine tecnico o la chiave quando serve.

## Gioco

| Termine | Significato |
|---|---|
| **Lobby** | L'istanza d'attesa (routing bucket `500`) dove il personaggio compare dopo la scelta; da lì si accede a modalità, negozio, telefono. |
| **Stanza personaggi** (studio) | Istanza privata per giocatore (`10000 + id`) dove si crea, modifica, sceglie o elimina il personaggio. Posizione in `ench_studio`. |
| **Personaggio** | Uno dei 3 posti per account (`char:<license>:<slot>`): nome, cognome, aspetto, soldi, borsa, statistiche, lavoro, ecc. |
| **Slot** | Posizione del personaggio (0–2) nella lista dell'account. |
| **Cid** | Codice di 3 lettere + 5 cifre del personaggio (stile QBCore), stabile e non riusato. |
| **Modalità** | Una risorsa di gioco registrata al core (`ModeBase`/`FfaMode`) e mostrata in F5: `arena`, `gungame`, `duel`, `drift`, `gangwar`, `rpfull`, `rpsemi`. |
| **Full RP / Semi RP** | Le due modalità di ruolo (`ench_rp`), rispettivamente bucket `0` e `610`. |
| **Routing bucket** (istanza) | Separazione di FiveM tra mondi: chi è in bucket diversi non si vede né si sente. |
| **Registrazione modalità** | Messaggio `Ev.LRegister` con cui una modalità si fa conoscere al core (ogni 5 secondi). |
| **Borsa** | Inventario del personaggio (40 posti, 30 kg base; lo zaino aggiunge 15 kg). |
| **Contenitore** (stash) | Deposito con posti e peso propri, salvato con `stash:<id>`: deposito personale (`cid:...`), deposito di lavoro (`job:...`), baule (`veh:TARGA`), cruscotto (`glove:TARGA`), contenitori di altri script. |
| **Deposito personale** | Contenitore unico del personaggio, accessibile da 4 punti in città nell'RP (40 posti / 100 kg di default). |
| **Deposito di lavoro** | Contenitore comune ai colleghi, si apre in sede dal menu lavori; misure e grado minimo in `lavori.cfg`. |
| **Baule** | Contenitore del portabagagli dell'auto (tasto K da dietro nell'RP), legato alla targa. |
| **Cruscotto** | Contenitore dell'auto da seduti (TAB in auto nell'RP), legato alla targa. |
| **Provvisorio** | Contenitore non salvato (auto di traffico, noleggio, mezzi di lavoro): il contenuto sparisce con l'auto. |
| **Usura** | Consumo delle armi: colpi a segno (coltello 1%, mazza 0,5%, pistola 2% a caricatore), riparazione con kit; a 0 l'arma non si impugna. |
| **Kit di riparazione** (`repairkit`) | Oggetto che riporta l'usura dell'arma impugnata al massimo. |
| **Fame / sete** | Valori 0–100 (`food`, `water`) che scendono in lobby, Drift e RP; a zero fanno danno. |
| **Lavoro** | Uno dei lavori RP definiti in `lavori.cfg` (corriere, netturbino, tassista, meccanico, medico, polizia). |
| **Sede** | Luogo del lavoro (punto in `lavori.cfg`), dove si prende/chiude il turno e si usa il deposito. |
| **Centro impiego** | Punto (icona `*` in `ench_jobs`) dove ci si fa assumere/licenziare. |
| **Turno** (duty) | Stato di servizio del lavoro (`duty` in State Bag): solo in turno si lavora e si prende lo stipendio. |
| **Tappa** | Punto di un giro (consegne) o di una corsa (taxi), definito in `lavori.cfg`. |
| **Giro** | Sequenza di tappe di un lavoro di consegna (es. 5 tappe), con paga finale. |
| **Grado** | Livello del lavoro: paga oraria, aumento % sui compiti, compiti per promuovere; l'ultimo grado può essere per nomina. |
| **Capo** | Chi ha l'ultimo grado di un lavoro: assume, promuove, licenzia (`jobs:staff`). |
| **Rianima** | Azione del medico su un ferito vicino (`ench_jobs:server:revive`). |
| **Poteri di polizia** | Flag `poteri = polizia` di un lavoro in `lavori.cfg`: abilita app Polizia (arresto, multa, scarcerazione anticipata) per chi è in turno. |
| **Carcere** (cella) | Stato della sessione del prigioniero: istanza dedicata (`bucket 8000 + id`) al punto `ench_jail_spot`, timer `ench_jail_seconds`, rilascio automatico o anticipato (grado superiore/admin). Uscire dal gioco ferma la pena, non la cancella. |
| **Multa** | Fattura emessa dalla polizia (`police:fine`) con `issuerJob` = lavoro dell'agente, pagabile dall'app Fatture. |
| **Soccorso** | Chiamata ai medici in turno (`/soccorso` o `ems:call`) con posizione sulla mappa; cura (`ems:heal`) e rianimazione con avviso `nexo:playerRevived`. |
| **Abbigliamento** | Negozio di RP (punto `abbigliamento` in `citta.txt`, tasto E) dove si compra un capo o un completo con anteprima dal vivo; i tipi sono gli 8 campi vestiti/accessori di `Look`, i prezzi in `abbigliamento.txt`. |
| **Armeria** | Negozio di RP (punto `armeria` in `citta.txt`, tasto E) con armi, munizioni e kit di riparazione; catalogo e prezzi in `armeria.txt`, acquisto con `armory:list`/`armory:buy`. |
| **Porto d'armi** | Regola di `ench_gun_license`: se `polizia`, solo un lavoro con `poteri = polizia` può comprare armi in armeria (munizioni e kit restano liberi). |
| **Casa** | Abitazione del catalogo `data/case.txt`: porta in città, interno in un'istanza dedicata (`bucket 20000 + indice`), contratto di affitto o proprietà in `house:<cid>`. |
| **Contratto della casa** | `house:<cid>`: `rented` con scadenza (rinnovabile) o `owned` senza scadenza; un personaggio ha una sola casa e una casa un solo inquilino/proprietario. |
| **Armadio** | Deposito della casa (`stash:casa:<cid>`): si apre solo da dentro casa e non viene mai svuotato alla fine dell'affitto. |
| **Numero del personaggio** | Il codice del personaggio (`Cid`, es. `ABC12345`): è il numero con cui si cercano i contatti e si mandano messaggi o squilli. |
| **Messaggi** | App del telefono (`msg:inbox`/`chat`/`send`): conversazioni tra personaggi con storico in `messages:<cid>`, tetto e antispam; funzionano anche se il destinatario è offline. |
| **Rubrica** | App del telefono (`contact:list`/`add`/`remove`): contatti salvati in `contacts:<cid>` (max 50) con nome e stato online/offline. |
| **Centro notifiche** | App del telefono (`phone:notices`/`noticesRead`): elenco delle notifiche in `notices:<cid>` con badge dei non letti (`noticesunread`). |
| **Squillo** (chiamata) | `phone:call`: avvisa il destinatario online ed emette `nexo:phoneCall` per una risorsa voce esterna; NEXO non gestisce la voce. |
| **Raccolta** | Punto attività (`raccolta` in `attivita.txt`, tasto E): dà un oggetto in quantità fissa con cooldown per personaggio e tetto orario. |
| **Preparazione** (ricetta) | Lavorazione a una stazione (`crim:prepara`): ingredienti + costo scalati all'avvio, tempo di attesa, risultato alla fine; annullando (morte, cambio modalità, uscita) torna tutto. |
| **Mercato nero** | Punto attività (`mercato`) che compra in contanti gli oggetti con `prezzo` configurato (nessun conto nero separato). |
| **Tetto orario** | Massimo di pezzi raccoglibili in un'ora per personaggio (finestra scorrevole in memoria). |
| **Maxischermo** (schermo) | Pannello 3D piazzato in un luogo (`schermi.txt`, comando `schermo <metri>`) che mostra dati di gioco. |

## Modalità PvP

| Termine | Significato |
|---|---|
| **Arena** | Tutti contro tutti, 25 eliminazioni o 10 minuti. |
| **Gungame** | Eliminazioni fanno passare all'arma successiva (15 livelli); il coltello ruba un livello. |
| **Duello** | 1 contro 1, primo a 3 round, coda e bucket dedicato per coppia (`701+`). |
| **PvP Mappe** | PvP su luoghi di GTA: all'ingresso si sceglie mappa, arma (una sola, non si cambia) e formato 1v1/2v2/3v3; coda per mappa e formato, primo a 3 round, bucket dedicato per partita (`50000+`). |
| **PvP Squadre** | PvP a squadre (3v3, 4v4, 5v5) su Arena X5 e luoghi di GTA: si sceglie squadra A o B, una sola arma e facoltativamente la mappa; coda separata per A e B, mappe in rotazione o vinte dal voto dei giocatori in coda, primo a 3 round, bucket dedicato per partita (`51000+`). |
| **Drift** | Derapata libera all'aeroporto, punteggio misurato dal client e validato dal server; Backspace rimette l'auto in pista. |
| **Gang War** | Due squadre, tre zone da conquistare. |
| **Premio** (pay) | Pagamento in denaro per un'azione di gioco, con tetto orario (`ench_hour_cap`). |
| **Tetto orario** | Massimo di premi PvP pagabili in un'ora (`ench_hour_cap`, default 300 $). |
| **Classifica** (boards) | Elenchi migliori per XP, eliminazioni, vittorie, drift (`ench_boards`). |
| **XP / livello** | Esperienza accumulata; `Level.Need(livello) = 500 + 250 × (livello-1)`, massimo 100. |

## Tecnica

| Termine | Significato |
|---|---|
| **Risorsa** | Unità di FiveM (cartella con `fxmanifest.lua`): es. `ench_core`, `ench_nui`, `ench_jobs`. |
| **Core** (`ench_core`) | Risorsa che possiede sessioni, personaggi, soldi, inventario, contenitori, usura, salvataggio KVP, export pubblici. |
| **NUI** | Interfaccia web dentro FiveM (pagina React/Svelte in `web/`, servita da `ench_nui`). |
| **RPC** | Richiesta della NUI al server (`fetch https://<risorsa>/<rpc>` → whitelist in `NuiServer`). |
| **`RpcHost`** | Canale con cui una risorsa (es. `ench_jobs`) registra e annuncia le proprie RPC a `ench_nui`. |
| **Evento di rete / locale / di gioco** | Rispettivamente client↔server (`OnServer.Net`), server↔server (`OnServer.Local`, con token), notifiche del gioco (`OnServer.Game`, es. `weaponDamageEvent`). |
| **Token** | Segreto casuale creato da `ench_core` all'avvio (`ench_token`), primo argomento obbligatorio degli eventi locali tra risorse. |
| **`Ev`** | Classe `src/Logic/Ev.cs` con i nomi condivisi di eventi, modalità e chiavi di stato. |
| **State Bag** | Dati per giocatore replicati dal server al client (`cash`, `bank`, `gamemode`, `food`, ...). |
| **Global State** | Dati globali del server (`ench_modes`, `ench_boards`, `ench_screens`, `ench_shops`, `ench_deposits`, `ench_jobs`). |
| **Convar** | Impostazione del server (`set`/`setr` in `server.cfg`, es. `ench_wear`). |
| **KVP** | Key-Value store persistente di FiveM usato da `ench_core` per i salvataggi (`char:...`, `stash:...`). |
| **Export** | Funzione pubblica di una risorsa per altre risorse (`exports.ench_core:Nome`), solo lato server. |
| **Avviso `nexo:*`** | Evento pubblico emesso dal server quando cambia qualcosa (es. `nexo:playerLoaded`), in ascolto per gli script esterni. |
| **Ponte** (`[compat]`) | Script Lua che fa credere a uno script ESX/QBCore/Qbox di parlare con il proprio framework (`ench_bridge` + `es_extended`/`qb-core`/`qbx_core`). |
| **Core finto** (`core_finto.lua`) | `ench_core` simulato in Lua per provare i ponti senza server. |
| **FiveM finto** (`fivem.lua`) | Ambiente Lua che simula risorse, eventi, export, native (con controllo dei parametri) per `test/lua`. |
| **Simulatore** (`test/sim`) | Programma .NET che carica i DLL server veri e simula client, tick, KVP e RPC per provare il comportamento del server. |
| **Stub** (`test/sim/stub`) | Finta `CitizenFX.Core.Server` che il simulatore usa al posto del runtime di FiveM. |
| **Test SQL** (`test/lua/prova_sql.lua` + `sql.py`) | 14 prove delle query dei ponti contro un MariaDB vero con un `oxmysql` finto (12 della baseline + 2 veicoli M2, dentro `prova.lua`: 308/308 con i 294 ponti); su Windows si lanciano con `test-sql.ps1` (MariaDB e Python portatili in `.tools`, relay su file `q_<n>`/`a_<n>` e TCP sulla porta 3307), su Linux con FIFO e socket. |
| **Test di carico** (`test/load.ps1` + `test/sim/exe/Load.cs`) | Prova M10.5 nel simulatore con 40 o 60 giocatori fittizi (32 in RP, gli altri in lobby): misura tick, RPC, KVP, `salva` e memoria del server simulato, non rete/CEF né client veri. |
| **Matrice di compatibilità** | Tabella in `COMPATIBILITA.md` (M10.3) con lo stato reale di ogni inventario e sistema: "provato con finto", "provato con MariaDB vero e FiveM simulato", "non provato", "non mappato"; nessuna voce "provato reale in gioco". |
| **Risorsa di esempio** (`[esempio]/esempio_nexo`) | Risorsa Lua spenta di serie che usa export, avviso `nexo:playerLoaded` e RPC esterna `esempio:scheda` senza toccare `src/`; base per chi scrive una risorsa propria (guide in `docs/templates/`). |
| **Beta** (`0.1.0-beta.1`, "NEXO 0.1 Beta") | Versione dichiarata in `VERSION` (D34): si può provare, ma non ha ancora tutti i moduli. `1.0.0` arriva quando ci saranno tutti e saranno provati in gioco. |
| **Smoke test** | Prova manuale in gioco (checklist in `docs/TESTING.md`) per validare ciò che i test automatici non coprono. |
