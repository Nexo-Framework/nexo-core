# Usare script per ESX, QBCore e Qbox

NEXO risponde agli script come se fosse ESX, QBCore e Qbox insieme. Dietro c'è un solo giocatore: i soldi dati da uno script ESX li vede subito anche uno script Qbox. Il codice dei ponti è nostro, scritto dalla documentazione pubblica: non contiene ESX, QBCore, Qbox né codice di Quasar.

**Stato (25/12/2026):** provato con script di esempio, inventari finti e un MariaDB vero, su un FiveM simulato. Non ancora provato in gioco né con script comprati. I veicoli di proprietà NEXO vengono copiati solo andata nelle tabelle `owned_vehicles` e `player_vehicles` (vedi "Veicoli di proprietà" sotto). Polizia e ambulanza restano i lavori di `dati/lavori.lua` (vedi "Polizia, giustizia ed EMS" sotto); negozi di vestiti e armerie NEXO non sono mappati sugli script esterni (vedi "Abbigliamento e armerie" sotto). La matrice completa è in **"Matrice di compatibilità"** qui sotto.

## Matrice di compatibilità (M10.3)

Stato reale al 25/12/2026. **Nessuna voce è "provato reale in gioco"**: il client FiveM non è ancora stato usato (M0). Le prove sono con copie finte (Lua 5.4, `test/lua/prova.lua`) oppure con MariaDB vero e FiveM simulato (`test-sql.ps1`); il resto è scritto dalla documentazione pubblica e mai eseguito.

### Inventari

| Inventario (`ench_inventory`) | Oggetti e pesi | Depositi e bauli | Stato | Prova |
|---|---|---|---|---|
| NEXO (`nexo`) | sì | sì | **provato con finto** | `test/lua/prova.lua` (294/294): il nostro inventario con i ponti ESX/QB/Qbox |
| `qs-inventory` (Quasar) | sì | sì | **provato con finto** | `test/lua/prova.lua` |
| `ox_inventory` | sì, contanti come oggetto | sì | **provato con finto** | `test/lua/prova.lua` |
| `qb-inventory` | sì | sì | **provato con finto** | `test/lua/prova.lua` |
| `ps-inventory` | sì | sì | **non provato** (scritto dalla documentazione, mai eseguito) | usa il blocco `qbLike` di `qb-inventory` con le funzioni «old» |
| `lj-inventory` | sì | sì | **non provato** (scritto dalla documentazione, mai eseguito) | usa il blocco `qbLike` di `qb-inventory` con le funzioni «old» |
| `codem-inventory` | sì | no (solo da script, non dal ponte) | **non provato** (scritto dalla documentazione, mai eseguito) | blocco `CODEM` in `inventari.lua` |
| `core_inventory` | sì | sì | **non provato** (scritto dalla documentazione, mai eseguito) | blocco `CORE` in `inventari.lua` |
| `jaksam_inventory` | sì | sì | **non provato** (scritto dalla documentazione, mai eseguito) | blocco `JAKSAM` in `inventari.lua` |

### Sistemi

| Sistema | Cosa è collegato | Stato | Prova / limiti |
|---|---|---|---|
| **Soldi** | conti `cash`/`bank` dei personaggi tramite le funzioni ESX, QBCore e Qbox (`getMoney`/`addMoney`/`removeMoney`, `PlayerData.money`, `GetMoney`/`AddMoney`/`RemoveMoney`), avvisi di cambiamento; con `ox_inventory` i contanti sono l'oggetto `money`; niente conto nero (D17/D29) | **provato con finto** | `test/lua/prova.lua`: ESX+QB+Qbox insieme sui conti, soldi sporchi solo ESX non mappati; gli script di banca esterni non sono sostituiti |
| **Lavori** | lavori, gradi, turno e bande (`setJob`, `GetJob`, `SetDuty`, `GetPlayersOnDuty`, `SetGang`, `HasPrimaryGroup`...); lavori di casa in `dati/lavori.lua` e `bande.lua`; lavori aggiunti nel database (`jobs`/`job_grades`) | **provato con finto**; lettura dal database **provata con MariaDB vero e FiveM simulato** | `test/lua/prova.lua` (finto) e `test-sql.ps1` (308/308 = 294 ponti + 14 DB: `fornaio` dal DB, lavori di casa nel DB); gradi di `police` diversi tra ponte (5) e `lavori.cfg` (3), vedi "Polizia, giustizia ed EMS" |
| **Società** | **non mappato** (D23): conti `society_*`, `qb-management`, fatture e buste paga di script esterni restano separati | **non provato** (non collegato) | per integrare usare gli export `GetSocietyMoney`/`GetMoney`/`AddMoney`/`RemoveMoney` con `society:<lavoro>`, `CreateInvoice`, `GetInvoice`, `GetInvoices`, `PayInvoice` e gli avvisi `nexo:invoiceCreated`/`nexo:invoicePaid` (vedi sotto) |
| **Veicoli** | veicoli di proprietà NEXO copiati solo andata in `owned_vehicles` (ESX) e `player_vehicles` (QBCore/Qbox) a ogni evento `nexo:vehicle*` | **provato con finto** (MariaDB vero + FiveM simulato) | `test-sql.ps1` (308/308 = 294 ponti + 14 DB, 2 prove veicoli): righe, stato `stored`/`state`/`pound`, riscrittura allo stato `out`; **non provato in gioco** con uno script di garage reale; garage/sequestri/concessionari esterni non sono collegati a NEXO |

### Altri sistemi (M4–M8)

| Sistema | Mappato sugli script esterni? | Stato |
|---|---|---|
| Polizia, giustizia ed EMS | solo i lavori `police` (tipo `leo`, 5 gradi) e `medico` → `ambulance` (`ems`) in `dati/lavori.lua`, più export e avvisi; menu, armadi, celle e fatture esterni non mappati | **non provato** con script di polizia/EMS reali (export e avvisi coperti dal simulatore, non dal vivo) |
| Abbigliamento e armerie | no: i negozi NEXO vivono in `ench_core`/`ench_rp` | **non provato** (non collegato) |
| Abitazioni | no: case NEXO in `ench_core`/`ench_rp`, export `GetHouse`/`GetHouses` | **non provato** (non collegato) |
| Telefono | export `Notify` (aggiunge anche una voce al centro notifiche) e avviso `nexo:phoneCall` per una risorsa voce esterna | **non provato** con risorsa voce reale o script che chiamano `Notify` da fuori |
| Criminalità e attività | no (D29) | **non provato** (non collegato) |

## Accendere la compatibilità

1. In `server-data/server.cfg` togli il cancelletto davanti a `exec compat.cfg`.
2. Scarica [oxmysql](https://github.com/overextended/oxmysql/releases) e ox_lib, mettili in `resources/[librerie]` e togli il cancelletto alle loro righe in `compat.cfg`.
3. Installa MariaDB, crea un database vuoto chiamato `nexo` e scrivi la riga `mysql_connection_string` in `secrets.cfg`. Le tabelle comuni (`users`, `players`, `jobs`, `items`, veicoli) le crea NEXO da solo.
4. Avvia. In console deve comparire `[ench_bridge] pronto: ... lavori, inventario ...`.

Senza database NEXO funziona lo stesso, ma quasi tutti gli script comprati ne hanno bisogno.

## Aggiungere uno script

1. Metti la cartella in `resources/[script]`. **Non** installare es_extended, qb-core o qbx_core originali: hanno lo stesso nome dei nostri.
2. Importa il suo file SQL, se ce l'ha.
3. Nella sua configurazione scegli il framework. Se puoi scegliere, usa sempre lo stesso per tutti gli script di veicoli e garage.
4. Aggiungi `ensure nome_script` in fondo a `compat.cfg`.
5. Riavvia, entra in Full RP o Semi RP e prova. Aggiungine pochi alla volta.

Gli script comprati e protetti funzionano solo se la chiave del server (`sv_licenseKey`) è dello stesso account Cfx.re che li ha acquistati.

## Quando esiste il giocatore

Per questi script il giocatore entra quando va in Full RP o Semi RP ed esce quando torna nella lobby. Così non disturbano Arena, Drift e le altre modalità. Il Full RP sta nell'istanza 0, quella dove gli script mettono di solito personaggi e oggetti. Quello che uno script crea nell'istanza 0 non si vede nel Semi RP.

## Inventario

`ench_inventory "auto"` in `compat.cfg` usa il primo inventario che trova acceso, altrimenti il nostro.

| Inventario | Oggetti e pesi | Depositi e bauli |
|---|---|---|
| NEXO | sì | sì |
| qs-inventory (Quasar) | sì | sì |
| ox_inventory | sì, i contanti sono un oggetto | sì |
| qb-inventory, ps-inventory, lj-inventory | sì | sì |
| codem-inventory | sì | da script, non dal ponte |
| core_inventory, jaksam_inventory | sì | sì |

Provati con copie finte: Quasar, ox e qb. Gli altri sono scritti dalla loro documentazione e mai eseguiti. tgiann-inventory e origen_inventory non ci sono: non ho trovato documentazione pubblica.

- Con un inventario esterno TAB, F2 e i tasti da 1 a 5 diventano suoi, e gli oggetti si aggiungono nel suo elenco.
- Con quello di NEXO gli oggetti si incollano in `ench_bridge/dati/oggetti.lua`, nel formato di QBCore o di ox. Le immagini vanno in `ench_nui/oggetti/`.
- Quasar consegna versioni già modificate dei framework per creare oggetti dal gioco: quella funzione qui potrebbe non andare. Gli oggetti scritti nei suoi file sì.
- Con quello di NEXO rispondiamo anche agli script che chiamano per nome `qb-inventory`, `ps-inventory`, `lj-inventory`, `qs-inventory` o `ox_inventory`: aprire e riempire un deposito, dare, togliere e contare oggetti. Solo dal lato server. Se lo script controlla che quella risorsa sia accesa, o apre i depositi dal client, serve l'inventario vero.
- Il baule dell'auto si salva con la targa: funziona con i garage che ricreano l'auto con la stessa targa.
- Con ox_inventory lascia `setr inventory:framework "esx"`.

## Lavori e bande

- `ench_bridge/dati/lavori.lua` e `bande.lua`, nel formato di QBCore. Si leggono anche i lavori aggiunti dagli script nelle tabelle `jobs` e `job_grades`.
- I nostri medico e meccanico per gli script si chiamano `ambulance` e `mechanic`.
- Il lavoro `police` (presente anche in `lavori.cfg` di NEXO) per gli script resta quello di `dati/lavori.lua`: tipo `leo`, 5 gradi (Recluta…Capo) e `defaultDuty = true`; i gradi di `lavori.cfg` valgono per i menu NEXO, non per gli script. Il flag `poteri = polizia` di `lavori.cfg` è indipendente dal nome e vale per i poteri NEXO.
- Lo stipendio degli altri lavori arriva ogni 10 minuti a chi è in turno.

## Veicoli di proprietà (M2)

- Con il database collegato, `ench_bridge/server/veicoli.lua` + `NX.dbVehicles` copiano i veicoli NEXO in **`owned_vehicles`** (ESX: `owner` = codice personaggio, `plate`, `vehicle` = JSON `{model, plate, color1, color2}`, `type` `car`/`bike`, `stored` 1/0, `parking` = id garage, `pound` = tariffa se sequestrato) e in **`player_vehicles`** (QBCore/Qbox: `license`, `citizenid`, `vehicle` = modello, `hash`, `mods` = `{color1, color2}`, `plate`, `garage`, `state` 1 parcheggiato / 2 sequestrato / 0 fuori, `depotprice`).
- La copia avviene all'ingresso del personaggio in città e a ogni evento `nexo:vehicleBought`, `nexo:vehicleSold`, `nexo:vehicleSummoned`, `nexo:vehicleParked`, `nexo:vehicleImpounded`, `nexo:vehicleReleased`: le righe del personaggio vengono riscritte.
- **Solo andata**: se uno script esterno crea, elimina o modifica righe in `owned_vehicles`/`player_vehicles`, NEXO non le importa e alla successiva sincronizzazione le sovrascrive con le sue. I garage, i sequestri e i concessionari degli script esterni non usano i veicoli NEXO (e viceversa): per quelli serve il loro sistema o un adattamento dedicato.
- Provato con MariaDB vero e FiveM simulato (`test-sql.ps1`: 308/308, 294 ponti + 14 prove DB, di cui 2 sui veicoli); **non** provato in gioco con uno script di garage reale.

## Impostazioni in compat.cfg

| Voce | A cosa serve |
|---|---|
| `ench_rp_lockdown` | `inactive` permette agli script di creare auto e oggetti dal giocatore. Toglie una protezione, solo nell'RP |
| `ench_rp_death` | `0` se morte e soccorsi li gestisce il tuo script medico |
| `ench_hud_show` | `0` se usi un altro HUD |
| `sv_stateBagStrictMode` | mettilo a `false` solo se uno script lo chiede |
| `ench_guard` (in `sicurezza.cfg`) | con 1 avvisa soltanto e non tocca gli script. Prima di passare a 2 guarda F10 > Sicurezza: se compare un tuo script, alza `ench_guard_entities` o togli il modello da `ench_guard_models` |

## Società e fatture (M3)

- Le società NEXO (cassa del lavoro, `society:<lavoro>`) e le fatture vivono in `ench_core` (KVP e registri); il menu capo è l'app **Lavori** del telefono NEXO.
- **Non mappato**: gli account `society_*` di ESX (`esx_society`/`esx_addonaccount`), i menu capo e le casse di QBCore/Qbox (`qb-management`, `qb-bossmenu`), le tabelle SQL di fatture/buste paga di script esterni. Tali risorse usano strutture proprie e non sono collegate a NEXO (decisione D23).
- Per integrare uno script esterno: usare gli export di `ench_core` lato server (`GetSocietyMoney(lavoro)`, `GetMoney(0, 'society:<lavoro>')`, `AddMoney`/`RemoveMoney(0, 'society:<lavoro>', importo, motivo)`, `CreateInvoice(codiceDebitore, lavoroEmittente, importo, motivo, giorni)`, `GetInvoice`, `GetInvoices`, `PayInvoice(codice, id)`) e gli avvisi `nexo:invoiceCreated`/`nexo:invoicePaid`. Dettagli in `FRAMEWORK.md`.
- Gli stipendi automatici dei lavori di casa (`ench_jobs`) restano su `lavori.cfg` (`stipendio`, `stipendi_ogni`); gli stipendi dei lavori di altri script (`ench_bridge`, `SALARY_MS = 600000`) restano invariati.

## Polizia, giustizia ed EMS (M4)

- Il lavoro di polizia NEXO (`lavori.cfg` `[police]`, `poteri = polizia`) e l'ambulanza (`medico` → `ambulance`, tipo `ems`, `rianima = si`) esistono anche per gli script tramite `dati/lavori.lua` (tipo `leo`/`ems`, così `IsPoliceJob`/`IsAmbulanceJob` di QBCore/Qbox e i controlli sul tipo di ESX li riconoscono).
- **Non mappato**: i menu, gli armadi, le armi di servizio, le celle e i blip di `esx_policejob`/`qb-policejob`/`esx_ambulancejob`/`qb-ambulancejob`, i loro conti `society_police`/`society_ambulance` e le fatture/multe degli script esterni. Arresto, carcere, multe e soccorso dal lato NEXO usano le app del telefono NEXO (`Polizia`, `Soccorso`, `Fatture`) e le RPC `police:*`/`ems:*`, non i menu di quegli script.
- Per integrare uno script esterno: usare gli export di `ench_core` lato server (`IsPolice(id)`, `GetJail(id)`, `HasJob`/`HasGrade`/`OnDuty`, `CreateInvoice`, `Notify`) e gli avvisi `nexo:playerJailed`, `nexo:playerReleased`, `nexo:playerRevived` (dettagli in `FRAMEWORK.md`).
- Se usi il tuo script medico, imposta `ench_rp_death 0` in `compat.cfg`: la morte e i soccorsi restano suoi.
- Nel ponte il lavoro `police` ha 5 gradi mentre `lavori.cfg` ne ha 3: un grado scelto da uno script esterno viene salvato così com'è (0..50) e i poteri NEXO dipendono dal flag del lavoro, non dal grado; la scarcerazione anticipata confronta i numeri di grado, quindi un grado più alto di quelli di `lavori.cfg` ha comunque più potere.

## Abbigliamento e armerie (M5)

- Abbigliamento NEXO (punti `abbigliamento` in `citta.txt`, anteprima e acquisto capo/completo) e armerie NEXO (punti `armeria`, catalogo `data/armeria.txt`, porto d'armi `ench_gun_license`) vivono in `ench_core`/`ench_rp`; gli script di negozi di vestiti o di armi di ESX/QB (`esx_clotheshop`, `esx_weaponshop`, `qb-clothing`, `qb-shops`, `qb-weapons`, ...) non sono mappati: i loro negozi e cataloghi non sono collegati a NEXO.
- Gli oggetti nuovi (`bandage`, `smg`, `ammo_smg`, `shotgun`, `ammo_shotgun`) sono oggetti NEXO: per gli script esterni si vedono tramite gli export e l'inventario (con un inventario esterno servono le definizioni nel loro formato).

## Abitazioni (M6)

- Le case NEXO (catalogo `ench_core/data/case.txt`, contratto `house:<cid>`, istanza dedicata `bucket 20000 + indice`, armadio `stash:casa:<cid>`) vivono in `ench_core`/`ench_rp`; i sistemi casa di ESX/QB (`esx_property`, `qb-houses`, `ps-housing`, ...) non sono mappati: proprietà, chiavi, armadi e mobili di quegli script restano separati.
- Con un inventario esterno (`ench_inventory` diverso da `nexo`) l'armadio di casa, come il deposito personale e i bauli, non si apre dal nostro inventario: serve l'inventario NEXO (o un adattamento dello script).
- Per integrare uno script esterno: export `GetHouse(codicePersonaggio)` e `GetHouses()` lato server (dettagli in `FRAMEWORK.md`).

## Telefono (M7)

- Messaggi, rubrica e centro notifiche sono funzioni NEXO (KVP `messages:`, `contacts:`, `notices:`) e non hanno bisogno di risorse esterne; gli script esterni che chiamano `exports.ench_core:Notify(id, tipo, testo)` ora aggiungono anche una voce al centro notifiche del personaggio, oltre all'avviso a schermo.
- **Chiamate**: NEXO manda solo uno squillo (`phone:call`) e l'avviso pubblico `nexo:phoneCall(codiceChiamante, codiceChiamato, nomeChiamante)`. Una risorsa voce esterna (es. `pma-voice`) può ascoltare quell'avviso per aprire il canale vocale; NEXO non gestisce voce, risposta o chiusura della chiamata e non dipende da quella risorsa per il resto del telefono.

## Criminalità e attività (M8)

- Raccolta, preparazione e mercato nero NEXO (`ench_core/data/attivita.txt`, RPC `crim:*`, GlobalState `ench_activity`) vivono in `ench_core`/`ench_rp`; gli script di droga, crafting, lavaggio o mercato nero di ESX/QB non sono mappati (nessun export o evento pubblico nuovo). Gli oggetti `canapa` e `bustina` sono oggetti NEXO: con un inventario esterno servono le loro definizioni in quel formato.
- I soldi del mercato nero sono contanti normali (`AddCash`), nessun conto nero separato (D29): gli script esterni che gestiscono denaro sporco non sono collegati.
- Furti e rapine non sono gestiti da NEXO (M8.4): restano a script esterni o a una fase successiva.

## Limiti conosciuti

- Le auto comprate con uno script ESX (`owned_vehicles`) non compaiono negli script QBCore (`player_vehicles`), e viceversa; le auto comprate dal concessionario NEXO invece compaiono in tutte e due le tabelle (solo andata, riscritte da NEXO).
- Il personaggio si sceglie dalla schermata di NEXO: gli script di multipersonaggio e di creazione non servono.
- L'aspetto salvato da script di vestiti di altri non è collegato al nostro creatore.
- I menu `esx_menu_default`, `esx_menu_dialog` ed `esx_context` funzionano solo se aggiungi quelle risorse originali.
- `QBCore.Shared.Vehicles` contiene 172 veicoli: gli altri si aggiungono in `qb-core/shared/veicoli.lua`.
- Uno script che modifica i file interni del framework, invece di usarne le funzioni, va adattato a mano.

## Se uno script non va

Copia la prima riga rossa della console del server o di F8. `No such export X in resource Y` vuol dire che manca una funzione: si aggiunge in pochi minuti sapendo il nome.
