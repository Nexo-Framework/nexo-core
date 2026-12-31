# Prove e verifiche

Ci sono quattro livelli di prova, dal più economico al più costoso:

1. **Logica pura** (`test/logic`, .NET 10) — regole di `src/Logic/`.
2. **Simulatore del server** (`test/sim`, .NET Framework 4.5.2) — i DLL veri delle risorse `ench_*`, con CitizenFX finto e client finti.
3. **Ponti Lua** (`test/lua`, Lua 5.4) — `[compat]` (ESX, QBCore, Qbox, inventari) con un FiveM finto.
4. **In gioco** (FiveM client + server) — il solo livello che valida grafica, input, animazioni e rete veri.

I primi tre si lanciano tutti con `test.ps1` (o `test/run.sh` su Linux); il quarto è una checklist manuale (§ "Smoke test in gioco"). C'è poi il **test SQL con MariaDB vero** (`test/lua/prova_sql.lua`): su Windows ha lo script dedicato `test-sql.ps1` (sotto), su Linux/WSL si attiva con `NEXO_SQL=1`. A parte c'è il **test di carico** (`test/load.ps1`, M10.5), che lancia molti giocatori finti nel simulatore.

## `test.ps1` (Windows)

Da `<NEXO>`, dopo `build.ps1` (il simulatore carica i DLL che stanno in `server-data/resources/[nexo]`):

```powershell
powershell -ExecutionPolicy Bypass -File test.ps1                 # logica + simulatore + ponti Lua
powershell -ExecutionPolicy Bypass -File test.ps1 -SkipLua        # senza Lua (se non hai lua54.exe)
powershell -ExecutionPolicy Bypass -File test.ps1 -SkipLogic -SkipSim   # solo ponti Lua
powershell -ExecutionPolicy Bypass -File test.ps1 -Lua C:\percorso\lua54.exe
```

Cosa fa, in ordine:

| Passo | Comando | Cosa serve | Output atteso (baseline 25/12/2026, M10) |
|---|---|---|---|
| Logica | `dotnet run -c Release -v q -- <lavori.cfg>` in `test/logic` | .NET SDK 10 | `139/139 prove su .NET 10.x` |
| Simulatore | compila `test/sim/stub` e `test/sim/exe` in `test/out`, poi `Sim.exe server-data/resources/[nexo]` | .NET SDK (compila `net452`), Windows (.exe nativo) o Mono su Linux | `488/488 prove superate, eccezioni: 0` |
| Ponti Lua | `lua54.exe prova.lua` in `test/lua` | Lua 5.4 (`.tools/lua54/lua54.exe` o PATH) | `299 prove passate, 0 fallite` |
| Chiusura | — | — | `Tutte le prove eseguite sono passate.` ed exit code 0 |

Note pratiche:

- PowerShell 5.1 può stampare righe `NativeCommandError` su stderr anche quando il comando è riuscito (es. il banner .NET o gli avvisi di npm): guarda l'exit code e le righe "prove superate/passate", non il colore rosso.
- `test.ps1` accetta altri argomenti dopo le opzioni e li passa a `Sim.exe` (`-SimArgs` implicito: es. `test.ps1 -SkipLogic -SkipLua` per solo simulatore).
- `Sim.exe` su Windows gira **senza Mono**: è un eseguibile `net452` che usa il .NET Framework 4.8 di sistema. Su Linux/WSL serve `mono` (`test/run.sh`).
- Dopo una modifica al C#: `build.ps1` **prima** di `test.ps1`, altrimenti il simulatore prova i DLL vecchi.

### Cosa copre ogni livello

**Logica (`test/logic/Prova.cs`, 100 prove)**: lettura di `lavori.cfg` senza errori (6 lavori, incluse cassa, grado_cassa, stipendio, stipendi_ogni e `[police]` con poteri, armi di servizio e armatura); poteri di polizia, armi di servizio normalizzate e poteri/armi non validi rifiutati; flag polizia in `JobRoles` (anche ruoli vecchi senza flag); promozioni a compiti e per nomina; paga con aumento di grado e moltiplicatore; giro con 5 tappe, sede e nuovo giro; file con errori (il lavoro giusto resta, 5 avvisi); livelli (`Level`); usura letta e scritta senza toccare gli altri dati; conti e saldi società (`Accounts`); registro movimenti (`LedgerBook`: tetto, rotazione, escape dei separatori, filtro, JSON); registro azioni (`ActionBook`); ruoli e permessi (`JobRoles`, ruoli estesi con cassa/grado cassa/stipendio/intervallo); app del telefono (`PhoneApps`: validazione, formato KVP, normalizzazione); catalogo veicoli (`VehicleCatalog`), punti garage/sequestro/concessionario (`GarageBook`), veicolo di proprietà (`OwnedVehicle`: formato KVP, stati, rifiuto versioni/campi storti), targhe uniche (`VehicleRules.NewPlate`), rivendita/tariffa sequestro, indice veicoli per personaggio; fatture (`Invoice`, `InvoiceRules`: formato KVP, stati aperta/scaduta/pagata, scadenze, motivo ripulito, indice); moderazione (`BanEntry` con scadenza/permanente, `Report`, `AccessBook`, `RecentBook`: formati KVP, rotazione, JSON, filtri); giustizia (`JusticeRules`: durata carcere tra 10 s e 3600 s con predefinito, scarcerazione anticipata solo con grado strettamente superiore, tempo leggibile, limiti delle multe 1..massimo, formato armi di servizio `NOME_ARMA:colpi`); abbigliamento e armeria (`ClothingBook`, `ClothingRules`, `ArmoryBook`: 8 tipi derivati da `Look`, prezzi per modalità e predefiniti, errori di file segnalati, validazione di `tipo|modello|variante`, applicazione su `Look`, completo come somma dei capi cambiati con rifiuto di capi fuori limiti o non in vendita, catalogo armeria dal file/predefinito, arma da porto d'armi distinta da munizioni e kit, `LicenseOn`, oggetti nuovi `bandage`/`smg`/`ammo_smg`/`shotgun`/`ammo_shotgun`); abitazioni (`HouseBook`, `HouseContract`, `HouseRules`: catalogo case con affitto/acquisto a 0 e giorni facoltativi, righe sbagliate scartate, formato KVP `house:<cid>`, contratto di proprietà e contratti rotti rifiutati, scadenza dell'affitto al secondo esatto, accesso solo alla propria casa, tempo rimasto, rinnovo in coda alla scadenza attiva, giorni limitati, durata leggibile); telefono (`MessageRules`, `MessageBook`, `ContactBook`, `NoticeBook`: codice valido come numero, testo ripulito e limitato a 160, cooldown e tetto di 20 messaggi al minuto, storico con tetto e rotazione e non letti per destinatario, KVP `messages:<cid>` e conversazione filtrata, lettura dei ricevuti, separatori protetti, righe rotte ignorate, rubrica con aggiornamento nome e massimo 50 contatti, KVP `contacts:<cid>`, notifiche con rotazione, tipo sconosciuto = info, lettura singola o di tutte, KVP `notices:<cid>`, tetti dei registri); criminalità e attività (`ActivityBook`, `CraftRules`, `HarvestRules`: punti, ricette e prezzi dal file con righe/ricette sbagliate scartate, ricetta con ingredienti/risultato/tempo/costo, ingredienti mancanti, risultato senza posto per peso, borsa o ricetta mancanti, raccolta con cooldown, tetto orario e svuotamento dopo un'ora).

**Simulatore (`test/sim/exe/Sim.cs`, 377 prove)**: carica i DLL server di `ench_core`, `ench_nui`, `ench_jobs`, `ench_rp`, `ench_arena`, `ench_gungame`, `ench_duel`, `ench_drift`, `ench_gangwar` e simula 3 client con RPC, eventi, State Bag, KVP, tick e tempo. Copre:

- ingresso, sessione legata alla license, stesso account due volte rifiutato, F5 con le 5 modalità, admin negato senza permesso;
- personaggi: creazione/aspetto/modifica/cambio/eliminazione, stanza personaggi isolata (bucket `10000+id`), posti, nomi/aspetto invalidi;
- soldi e banca (versa/preleva/limiti), chat, esperienza, classifiche, fame e sete;
- borsa: dotazione iniziale, spostamento/unisci, pesi, zaino, telefono non buttato, uso di cibo/acqua/kit, richieste malformate;
- modalità: Arena, Gungame, Duello (coda, bucket, round, uscita), Drift, Gang War; premi con tetto orario, uccisore di un'altra modalità ignorato, comparsa persa ripetuta;
- Full RP e Semi RP: morte/ospedale, negozi, noleggio, morte gestita da altri, inventario esterno, modulo spento (ritorno in lobby), maxischermo;
- lavori: corriere, netturbino, tassista, meccanico, medico, polizia (turni, tappe, paghe, capo, assunzioni, rianimazione, armi/armatura di servizio), deposito di lavoro;
- depositi personali, bauli e cruscotto: distanza, istanze, due giocatori sullo stesso oggetto, pesi, portellone, targa che cambia, targhe doppie, auto sparita, auto di garage/traffico/noleggio (provvisorio), depositi degli script, rimpicciolimento senza perdite, 1000 spostamenti casuali in due senza duplicati né perdite;
- usura: colpo a segno, colpi falsi dei client ignorati, caricatore, riparazione, kit non sprecato, rottura, spegnimento da `server.cfg`, persistenza;
- abusi: eventi interni chiamati da un client, messaggi con dati storti su ogni evento senza perdere gestori, 600 azioni casuali senza bloccare nessuno;
- salvataggi: rientro con soldi/borsa, backup giocatori, API/export (`GetPlayer`, ecc.);
- RPC NUI: whitelist, cooldown, admin, `inv:*`, `char:*`, `shop:*`, `rp:rent`, `jobs:*`, `phone:apps`, `admin:ledger`/`admin:log`;
- M1 strumenti comuni: conti società e `nexo:moneyChanged`, export `GetMoney`/`GetMoneyOffline`, permessi `HasJob`/`HasGrade`/`IsBoss`/`OnDuty`/`IsAdmin`, registro movimenti (`admin:ledger`, comando `movimenti`, export `GetLedger`), registro azioni (`Audit.Log` da `ench_nui`, `admin:log`, comando `azioni`, export `GetActions`/`LogAction`), notifiche (`Notify`), app del telefono (`RegisterPhoneApp`/`UnregisterPhoneApp`/`phone:apps`), misura KVP (`kvp`, `GetStorageStats`);
- M2 veicoli di proprietà: catalogo `dealer:list`, acquisto (`dealer:buy`) con soldi (prima contanti poi banca), targhe uniche, KVP `veh:<TARGA>` e indice `vehicles:<cid>`, posti auto pieni, rivendita al 60% in banca, richiamo/parcheggio al garage vicino, un solo veicolo fuori, baule dell'auto di proprietà non provvisorio (`stash:veh`), sequestro dopo distruzione con tariffa del punto più vicino, riscatto solo pagando (anche con 0 esatti in banca), abbandono uscendo dall'RP e RPC chiuse in lobby, export `GetVehicles`/`GetVehicle`/`GetGarages`, eventi `nexo:vehicle*`;
- M3 società, cassa e fatture: turno al lavoro di casa, `society:info` senza saldo/movimenti per il dipendente non autorizzato, versamento in turno (contanti prima) e rifiuto fuori turno, prelievo solo dal grado `>= grado_cassa` e limiti di saldo, saldo/movimenti/colleghi per il grado autorizzato, stipendio automatico ogni 10 minuti (meccanico) con registro/notifica e nessuno stipendio fuori turno, emissione fattura con permessi e vicinanza (10 m), lista debitore con stato/importo/motivo, pagamento una sola volta con accredito alla cassa emittente e avvisi, export `CreateInvoice`/`GetInvoice`/`GetInvoices`/`PayInvoice` con pagamento misto contanti+banca, fattura senza soldi che resta aperta;
- M9 moderazione: RPC admin negate senza ACE, storico accessi e ultimi personaggi, `/report` con segnalazione KVP + notifiche ad admin e segnalante, `/report` vuoto rifiutato, chiusura con nota e registro, ban con espulsione e KVP `ban:<licenza>`, motivi corti/auto-ban rifiutati, ingresso bannato rifiutato e registrato in `access`, revoca, ban scaduto rimosso da solo all'ingresso, comandi console `ban`/`bans`/`unban` (anche permanente), rientro dopo revoca;
- M4 polizia, carcere, multe ed EMS: turno in sede con armi di servizio da `lavori.cfg`, `police:info` (giocatori vicini con distanza/stato; civili senza elenco e senza poteri), arresto con teleport in cella (`bucket 8000 + id`), `StateBag jail`, fine turno (`ench_core:l:jail`), avviso `nexo:playerJailed`, registro `carcere:arresto`, export `GetJail`/`GetPlayer.jailed`/`IsPolice`, blocco in cella di borsa/negozi/lavoro/cambio modalità con fatture e info carcere ancora accessibili, scarcerazione negata a pari grado, grado superiore che scarcera con `nexo:playerReleased` e ritorno in città, rilascio automatico allo scadere del timer (e permanenza prima), comando console `scarcera`; multe come fatture M3 (`issuerJob = police`) con registro `multa:emessa`, pagamento dal telefono con accredito a `society:police`, limiti/errori e debito aperto; EMS: medico in turno, `/soccorso` con avviso e posizione (non in chat), anti-spam, `ems:heal` con cura e paga, rifiuto se già in salute, rianimazione con `nexo:playerRevived`;
- M5 abbigliamento, armeria e oggetti nuovi: `cloth:list` lontano (chiuso, elenco capi con indici di `Look` e prezzi del Full RP dal file), vicino al punto `abbigliamento` aperto con soldi e look; acquisto capo (`cloth:buy` `pantaloni|15|2`) con prezzo scalato, `Look` aggiornato subito e registro `abbigliamento`; già indossato/fuori limite/sconosciuto/lontano rifiutati; accessorio messo e tolto (`-1`); completo (`cloth:buyAll`) con somma dei capi cambiati (scarpe + maglia) e registro `abbigliamento:completo`; completo che ignora il viso e rifiuta un aspetto non valido; vestito ritrovato dopo uscita e rientro (`char:list`); armeria: `armory:list` lontano e vicino con catalogo dal file (`pistol`, `ammo`, `smg`, `ammo_smg`, `shotgun`, `ammo_shotgun`, `repairkit`, niente cibo), acquisto pistola con prezzo scalato e registro `armeria`, impugnatura dall'inventario, mitraglietta + `ammo_smg` (30 colpi) e consumo; cibo/quantità/lontano rifiutati; negozio generale in RP con la benda nuova ma senza armi/kit; benda che cura 25; porto d'armi (`ench_gun_license = polizia`): civile senza armi ma con munizioni (pagate), dopo `lavoro police` l'arma si compra;
- M6 abitazioni: `casa:info` in RP (case dal file con prezzi e giorni, `mine` null, lontano), senza casa niente ingresso né armadio, casa sconosciuta e non in vendita rifiutate, affitto di 3 giorni pagato con KVP `house:<cid>` (`until - since = 3 giorni`) e registro `casa:affitto`, rinnovo in coda (`until + 3 giorni`) con `casa:rinnovo`, casa occupata visibile agli altri (non si affitta, non si compra, non si entra), alla porta `near: true` e `mine: true`, ingresso in istanza dedicata (`bucket 20000`, coordinate dell'interno), armadio aperto come box `Armadio - <casa>` (`z.Menu == "inventory"`), passaggio di un oggetto dalla borsa all'armadio, uscita alla porta (`bucket 0`, `stash:casa:<cid>` conservato), rientro con l'oggetto ancora nell'armadio, contratto ritrovato dopo uscita e rientro del giocatore, acquisto di un'altra casa (prezzo scalato, `owned`, `casa:acquisto`), una casa per personaggio (niente secondo affitto/acquisto, la propria non si ricompra/riaffitta), ingresso del proprietario in `bucket 20001`, uscita automatica cambiando modalità (lobby, `open: false`), rientro nell'RP in città e non nell'interno (casa ancora di proprietà), export `GetHouse`/`GetHouses`;
- M7 telefono: `msg:inbox` vuota con il proprio numero, `msg:send` verso un giocatore online (conversazione restituita, badge `msgunread` a 1 sul destinatario e 0 sul mittente, `noticesunread`, avviso e registro `telefono:messaggio`), inbox del destinatario con conversazione e non letto, `msg:chat` che segna letto e azzera il badge, antispam (messaggio dopo 1,1 s rifiutato e non salvato), messaggio a destinatario offline salvato in `messages:<cid>` e `notices:<cid>`, rientro del giocatore con badge `msgunread` = 1, inbox con il messaggio in attesa, storico al rientro senza i rifiutati, privacy (un altro personaggio ha inbox vuota e chat vuota con il primo; messaggi a sé stessi/sconosciuti/vuoti rifiutati), rubrica (aggiunta con nome scelto e salvata in `contacts:<cid>`, nome usato in chat, rifiuti di codice non valido/sé stessi/sconosciuto, rimozione con chiave cancellata), squillo `phone:call` (avviso al destinatario, `nexo:phoneCall`, registro `telefono:chiamata`, cooldown server oltre i 5 s della RPC, numero che non risponde e sé stessi rifiutati), centro notifiche (`phone:notices` con messaggi, squillo, fatture e badge; `phone:noticesRead` azzera badge e stato letto nel KVP; ognuno ha le sue);
- M8 criminalità e attività: `crim:list` lontano dai punti (aperto ma senza punto, niente azioni), al punto di raccolta (oggetto, quantità, cooldown, tetto, posseduti), raccolta di 3 canapa con registro e tetto a 12, cooldown rispettato al secondo tentativo, ciclo di raccolte fino al tetto orario di 15 pezzi con rifiuto successivo, alla stazione ricetta con ingredienti/tempo/costo e avvio, preparazione che scala ingredienti e costo e blocca borsa e altre RPC, risultato dopo 10 s con registro, tre preparazioni completate, cambio modalità durante la preparazione che annulla e rimborsa ingredienti e costo, quarta preparazione completata, mercato nero con prezzo dal file e quantità posseduta, vendita di 1 e di 3 pezzi pagata in contanti con ledger/azioni, rifiuti di oggetto non comprato/quantità fuori limite/lontano, senza ingredienti la ricetta non parte e non si prepara fuori dalla stazione, canapa e bustina non si comprano al negozio né in armeria.
- Comando `/skin`: dalla modifica aspetto (`char:edit`) `char:skin` è rifiutato; `/skin` in chat apre il creatore completo nella stanza (`StudioEdit` e `StudioSkin`, bucket `10004`); nome o aspetto non validi rifiutati; il salvataggio aggiorna nome, corpo e aspetto sullo stesso personaggio, tiene contanti e borsa, scrive `char:<licenza>:<posto>` e `personaggio:skin` in `azioni`, non risponde più fuori dalla stanza; `char:list` rilegge `first`/`last`; `/skin` in RP è rifiutato con "Puoi farlo solo nella lobby".
- Permessi del pannello: gli ACE `resource.*` si leggono dal `server.cfg` vero e lo stub rifiuta `ExecuteCommand` senza; senza permesso il pannello lo dice e non scrive file. Controllati anche `;`, ban a se stessi, errori veri, risposta dei registri e Annulla dei punti di spawn.
- Staff e permessi (F10 > Permessi): il proprietario vede tutti e chi non è staff non apre il pannello; senza permesso non si danno permessi né si usano gli strumenti; `admin:staffSet` salva `staff:<licenza>`, pubblica `adminperms` e registra `staff:permessi`; lo staff vede solo le schede e i moduli permessi (`admin:me`); con Giocatori cura e manda in lobby ma soldi/moderazione/server/comandi sono negati; con Teletrasporto Raggiungi, Porta qui, segnaposto (`admin:tp` con coordinate validate) e Torna indietro (riporta l'admin o il giocatore portato qui, "Nessun punto precedente" se vuoto); Noclip acceso/spento dal pannello e da `/noclip`/`/nc`, riallineamento dopo spegnimento dal client (`noclipOff`); `/back` e `/torna`; `/noclip`, `/back`, `/tp` negati a chi non è staff e mai in chat; scorciatoia `*` = tutti i permessi; con Comandi+Soldi gira solo il modulo soldi e non risorse/ban; licenza sbagliata, permessi vuoti o sconosciuti rifiutati; i permessi restano dopo uscita e rientro; `admin:staffRemove` toglie voce, KVP e permessi `staff:togli`. Logica: normalizzazione/`*`, scorciatoie, permesso per comando, coordinate del segnaposto, `StaffEntry` valido e rifiutato.
- Pannello admin (F10 > Risorse, Comandi, Server): senza ACE `admin:resources`, `admin:command`, `admin:server` e `admin:weather` sono negati; `admin:resources` elenca stato e `ench_core` ed `ench_nui` protette; `admin:resource` esegue `stop`/`start`, aggiorna lo stato e scrive `admin:risorsa`; rifiuta `ench_nui`, risorse inesistenti e azioni storte; `admin:command` esegue `soldi 1 25` (contanti cambiati e `admin:comando` in `azioni`), `restart test_risorsa`, rifiuta `quit`, risorse inesistenti e righe con caratteri di controllo; i comandi chat dal pannello: `/schermo 10` piazza il maxischermo davanti all'admin, `/report testo` crea una segnalazione e `/report` vuoto è rifiutato, `/auto elegy2` avvisa chi non è in Drift, `/soccorso` avvia la chiamata, `/skin` apre il creatore completo e `char:skin` lo salva; `admin:server` elenca meteo e spawn di tutte le modalità; `admin:weather` rifiuta un meteo sconosciuto, accetta `rain`, salva `server_weather`, invia `Ev.CWeather` a tutti e scrive `admin:meteo`; `admin:spawn` sposta la lobby (KVP e uso immediato), aggiunge una partenza Drift, aggiunge uno spawn all'arena, imposta campo Duello/base Gang War/ospedale RP (file in `World.SavedFiles` + `restart <risorsa>`), rifiuta richieste storte, modalità sconosciuta e indici fuori posto.

**Ponti Lua (`test/lua/prova.lua`, 299 prove)**: usa `fivem.lua` (FiveM in miniatura: risorse, eventi, export, callback, State Bag, tempo simulato, controllo dei parametri delle native con `native.txt`) e `core_finto.lua` (un `ench_core` finto che risponde agli export come il vero). Copre `ench_bridge`, `es_extended`, `qb-core`, `qbx_core` e gli inventari finti (Quasar, ox, qb, ps, lj, codem, core, jaksam): soldi, oggetti, lavori, bande, veicoli, callback, depositi. Le risorse vere vengono lette da `server-data/resources/[compat]` con `fivem.lua`. Dal M10 (M10.4) `core_finto.lua` conta le chiamate per export e `prova.lua` controlla che ogni export di `ench_core` usato dai ponti esista nel finto e sia chiamato almeno una volta (2 controlli globali) e ha 6 prove nuove sugli export (`Save`, `SetName`, `SetItemMeta`/`ClearItems`, `CreateInventory`/`ClearStash`, `SetJobOffline`, `GetVehicles`); altre 6 prove caricano la risorsa di esempio `[esempio]/esempio_nexo` (M10.2).

**Database (`test/lua/prova_sql.lua` + `sql.py`, non parte di `test.ps1`)**: 14 prove in più dentro `prova.lua` (12 della baseline + 2 veicoli M2), con un **MariaDB vero** e un `oxmysql` finto; crea e svuota solo il database `nexo_prova`.

- **Windows — `test-sql.ps1`** (provato il 25/12/2026: `313 prove passate, 0 fallite`; 299 ponti + 14 DB):
  ```powershell
  powershell -ExecutionPolicy Bypass -File test-sql.ps1        # opzioni: -Port 3307 -Lua <exe> -Python <exe> -MariaDb <cartella>
  ```
  Usa MariaDB 11.4.5 portatile (`.tools\mariadb`) e Python 3.12.8 embedded + PyMySQL 2.2.8 (`.tools\python`), entrambi ignorati da git. Se la porta 3307 è libera, avvia un `mariadbd` temporaneo con i dati in `%TEMP%\nexo_mariadb_data` (`--skip-grant-tables`) e lo ferma alla fine; se trova già un MariaDB in ascolto lo riusa senza fermarlo. Avvia `sql.py --dir %TEMP%\nexo_sql_relay` (relay su file `q_<n>`/`a_<n>`, perché Windows non ha FIFO), imposta `NEXO_SQL=1`, `NEXO_SQL_DIR`, `NEXO_SQL_HOST=127.0.0.1`, `NEXO_SQL_PORT=3307`, esegue `lua54.exe prova.lua` in `test/lua`, poi ferma `sql.py` e pulisce la cartella di relay. Non tocca altri database.
- **Linux/WSL — FIFO e socket** (modalità originale, non rieseguita il 24/12 perché WSL non è abilitato): MariaDB su `/run/mysqld/mysqld.sock` (utente root senza password), Python 3 con `pymysql`; `prova_sql.lua` crea le FIFO `/tmp/nx_q` e `/tmp/nx_a` e lancia `python3 sql.py`. Da `test/lua`: `NEXO_SQL=1 lua5.4 prova.lua` (oppure `NEXO_SQL=1 sh test/run.sh`).
- `sql.py` accetta anche `NEXO_SQL_HOST`, `NEXO_SQL_PORT`, `NEXO_SQL_USER`, `NEXO_SQL_PASSWORD` per collegarsi a un MariaDB TCP (default Windows: `127.0.0.1:3307`).

## `test/load.ps1` (test di carico, M10.5)

Misura il costo lato server di più giocatori fittizi in Full RP, senza client né rete:

```powershell
powershell -ExecutionPolicy Bypass -File test/load.ps1                        # 40 giocatori, 60 s simulati
powershell -ExecutionPolicy Bypass -File test/load.ps1 -Players 60 -Seconds 120
# in alternativa: Sim.exe server-data/resources/[nexo] load 40 60  (la compilazione la fa test/load.ps1)
```

Compila `test/sim` in `test/out` e lancia `Sim.exe` in modalità `load`: crea i personaggi e i client finti, fa entrare i primi 32 in RP (gli altri restano in lobby) e simula tick da 500 ms con RPC periodiche miste (`bank:move`, `char:list`, `chat:send`, `crim:list`, `garage:list`, `inv:get`, `msg:inbox`, `msg:send`, `phone:notices`, `police:info`, `shop:list`). Stampa ingresso, tick (tempo reale e massimo), RPC (chiamate/riuscite, media, p95, massimo, per nome), KVP (chiavi, caratteri, chiave più grande, scansione completa e `salva`+backup) e memoria gestita; chiude con `ESITO: ok (eccezioni 0, errori nei gestori 0)`.

Esiti del 25/12/2026 (i tempi variano tra un'esecuzione e l'altra; ordine di grandezza):

| Prova | Giocatori | RPC | Tick | KVP | `salva`+backup | Memoria |
|---|---|---|---|---|---|---|
| 40 giocatori, 60 s | 32 RP + 8 lobby | 4800/4800, media 0,20 ms, p95 0,53 ms, max 12,04 ms | 120 in 21 ms reali (max 3,56 ms) | 124 chiavi, 170.953 car. (`actions` 15.609), scansione 1,93 ms | 3,55 ms | 0,5→7,4 MB |
| 60 giocatori, 120 s | 32 RP + 28 lobby | 14400/14400, media 0,31 ms, p95 0,99 ms, max 15,40 ms | 240 in 55 ms reali (max 2,58 ms) | 184 chiavi, 328.055 car. (`actions` 15.910), scansione 1,84 ms | 9,36 ms | 0,5→26,3 MB |

Misura solo il server simulato (FiveM finto, niente rete, CEF, streaming né client veri): i numeri reali con client collegati restano **da verificare in gioco** (M0).

## Avvio del server senza client (verifica di startup)

Per controllare che le risorse si carichino senza aprire FiveM, dalla radice della cartella del progetto (che ha `server\` e `server-data\secrets.cfg`):

```powershell
$p = Start-Process -FilePath ".\server\FXServer.exe" -ArgumentList '+exec','server.cfg' `
     -WorkingDirectory ".\server-data" -RedirectStandardOutput "$env:TEMP\nexo_smoke_out.log" `
     -RedirectStandardError "$env:TEMP\nexo_smoke_err.log" -PassThru -WindowStyle Hidden
Start-Sleep -Seconds 45      # poi si controlla il log e si termina con: taskkill /PID $p.Id /T /F
```

Cosa guardare nel log (`$env:TEMP\nexo_smoke_out.log`): `Authenticating server license key... succeeded`, `Started resource ench_loading|ench_core|ench_nui|ench_arena|ench_gungame|ench_duel|ench_drift|ench_gangwar|ench_rp|ench_jobs`, `[ench_jobs] lavori pronti: Corriere, Netturbino, Tassista, Meccanico, Medico, Polizia`, e nessuna riga `error`/`Exception`/`Failed`. Senza stdin interattivo FXServer termina da solo con `Quitting: Ctrl-C pressed in server console`: è il comportamento atteso di uno script, non un errore. Attenzione: avviare il server occupa la porta 30120 e (con `avvia_server.bat`) crea un backup in `backups\` e può scrivere in `cache\`/`db\`; non lasciarlo acceso a vuoto.


## Anteprima NUI nel browser

- `cd web; npm.cmd run dev` → http://localhost:5173 (dati finti, barra scene in basso).
- `cd web; npm.cmd run preview:build` → cartella `preview/` statica. **Servirla via HTTP**, non aprire `preview/index.html` con doppio clic (`file://`): la CSP dell'anteprima locale vieta `wasm-unsafe-eval` e il CDN, quindi Rive non carica il WASM e riempie la console di errori. Esempio senza dipendenze, dalla radice `<NEXO>`:
  ```powershell
  .\.tools\python\python.exe -m http.server 8765 --directory preview
  # poi: http://127.0.0.1:8765/index.html
  ```
- Verifica del 24/12/2026: 25 scene su 25 raggiunte con le frecce della barra in basso; unici errori console i 404 di `favicon.ico` (il file non c'è, innocuo). Non sostituisce il controllo in CEF di FiveM.
- L'anteprima non prova né rete FiveM né C#: serve per grafica, testi e interazioni dei componenti. `web/src/dev/` non entra nei bundle di gioco.

## Smoke test in gioco (checklist manuale)

Da fare su un server avviato con `avvia_server.bat` (o `FXServer.exe +exec server.cfg`), con FiveM normale (non Enhanced) e `connect 127.0.0.1`. Ideale con 2 client (per bauli, chat, lavori, modalità). Spunta e annota data/esito in `docs/CHANGELOG.md`.

### A. Avvio e ingresso
- [ ] La console del server mostra tutte le risorse `ench_*` avviate e `[ench_jobs] lavori pronti: ...`, senza errori.
- [ ] Il client entra: schermata di caricamento NEXO, poi la stanza dei personaggi (il caricamento si chiude da solo). Nessun riquadro `Loading game` residuo sopra il gioco (verificato il 25/12 con FiveM b3889).
- [ ] Creazione del primo personaggio: nome, cognome, aspetto (69 valori), anteprima 3D del ped, rotazione; "Annulla" non salva.
- [ ] Secondo accesso con lo stesso account da un altro client: rifiutato.
- [ ] Selezione personaggio → lobby (`ench_lobby_spawn`), HUD visibile, soldi 500 $ contanti / 500 $ banca per un personaggio nuovo.
- [ ] Rientro: soldi, borsa, posizione in città e aspetto ritrovati.

### B. HUD, tasti, chat, pausa
- [ ] F7 apre "Il tuo HUD": un pezzo spostato, ruotato e ingrandito resta così dopo essere usciti e rientrati, in quella modalità o in tutte; i valori (soldi, banca, fame, sete, nome, modalità) si aggiornano.
- [ ] T apre la chat; TAB cambia canale (vicino, tutti, lavoro); messaggi lunghi/vuoti/raffica bloccati; `/me` funziona.
- [ ] ESC/P apre il menu pausa (personaggio, mappa, tasti, regolamento da `pausa.json`, opzioni); F3 apre il telefono.
- [ ] Preferenze grafiche (F3 > Impostazioni) sopravvivono al rientro.

### C. Inventario, negozio, oggetti
- [ ] TAB/F2 apre l'inventario; trascinamento, unione, scambio, uso con 1–5, "usa" dal menu.
- [ ] Acquisto al negozio (F3): soldi scalati, oggetto in borsa; acquisto oltre il saldo/peso rifiutato con messaggio.
- [ ] Cibo/acqua riducono fame/sete; kit medico cura; arma equipaggiata e munizioni; telefono non si butta.
- [ ] Fame e sete scendono nel tempo (lobby, Drift, RP) e non nelle partite.

### D. Modalità (F5)
- [ ] F5 elenca le 5 modalità con foto e filtri; cambiare modalità porta nel posto giusto con armi/kit corretti.
- [ ] Arena: riscaldamento, partita in due, eliminazione pagata (tetto orario), 25 eliminazioni = vittoria e premio XP.
- [ ] Gungame: arma successiva dopo l'uccisione, coltello ruba un livello, vittoria e ripartenza.
- [ ] Duello: coda, bucket privato per la coppia, 3 round, uscita che libera l'altro.
- [ ] Drift: punteggio in tempo reale, Backspace rimette l'auto in pista, record/classifica.
- [ ] Gang War: due squadre e zone, vittoria; chi esce dalla zona viene riportato dentro.
- [ ] `stop ench_arena` (o commentare `ensure`): chi è dentro torna in lobby e la voce sparisce da F5.

### E. Full RP / Semi RP (F4)
- [ ] Entrata in città (bucket 0 / 610), comparsa all'arrivo, niente interferenze con le altre modalità.
- [ ] Morte → ospedale; `ench_rp_death 0` con script esterno non testato qui.
- [ ] Negozi, deposito personale (4 punti, 40 posti / 100 kg), noleggio auto.
- [ ] Tasto E su punti d'interesse (negozio, deposito, centro impiego, sedi, compiti); K dietro l'auto apre il baule; TAB in auto apre il cruscotto.

### F. Lavori (solo RP)
- [ ] Centro impiego: assunzione Corriere / Netturbino / Tassista / Meccanico; Medico solo su invito (`lavoro <id> medico 2`).
- [ ] Sede + E: inizio/fine turno, compiti, tappe, paga, XP, promozione; centro impiego per licenziarsi.
- [ ] Capo (ultimo grado): assunzione/promozione/licenziamento dalla UI lavori (`jobs:staff`).
- [ ] Medico: rianimazione di un ferito vicino; Meccanico: riparazione veicolo.
- [ ] Deposito di lavoro: solo in sede e solo per chi ci lavora.

### G. Depositi, bauli, cruscotto, usura
- [ ] Deposito personale: prelievo/deposito, limite posti/kg, stesso contenuto in tutti i punti, chiusura se ci si allontana.
- [ ] Baule (K, dietro l'auto): porte, animazione per gli altri, portellone chiuso = non si apre, chiusura a chiave.
- [ ] Baule salvato con la targa: uscire e rientrare (auto da garage/concessionario) ritrova il contenuto; auto di traffico/noleggio/lavoro provvisorie.
- [ ] Cruscotto da seduti (TAB): si apre solo in auto; scendendo si chiude.
- [ ] Usura: coltello/mazza/pistola, caricatore, riparazione con kit, a 0 non si impugna; `ench_wear 0` spegne.
- [ ] Contenuto di bauli e depositi presente nella copia di sicurezza (`salva` → `ench_core/data/backup-<giorno>.txt`).

### H. Admin e maxischermi
- [ ] Senza ACE `ench.admin`: F10 negato, RPC admin negate, comandi `soldi/dai/xp/lavoro/schermo/salva/stato` negati.
- [ ] Con ACE: F10 (giocatori, goto, bring, heal, lobby, kick, item, cash, chat admin), comandi console, `xp`, `lavoro`.
- [ ] `schermo <metri>` / `schermo via`: lo schermo compare davanti all'admin, è visibile agli altri, F3 > Impostazioni lo spegne per sé; `setr ench_screens 0` per tutti.
- [ ] `pos` in F8 stampa una riga copiabile nei file `data/*.txt`; dopo modifica `restart <risorsa>` la nuova posizione vale.
- [ ] F10 > **Risorse**: elenco con stato; **Avvia** su una risorsa ferma, **Ferma** e **Riavvia** su una avviata funzionano (es. `ench_arena`); `ench_nui` non si ferma dal pannello; in `azioni` compare `admin:risorsa`.
- [ ] F10 > **Comandi**: i moduli mostrano elenchi e pulsanti (scegli il giocatore, poi soldi, oggetto dalla lista con quantità ±, esperienza, lavoro dalla lista + grado, maxischermo, `/skin`, `/soccorso`, `/auto` dalla lista auto, `/report` con testo, ban con durata/motivo, revoca ban, scarcerazione, lista approvati, pulsanti di registri/stato, risorse); ogni azione va a segno e in `azioni` compare `admin:comando`; `quit`, comandi sconosciuti e risorse inesistenti sono rifiutati; il comando libero avanzato funziona per `stato`/`soldi 1 100`/`restart ench_arena`.
- [ ] F10 > **Server**: il meteo scelto (es. Pioggia) cambia subito la scena per tutti e resta dopo il riavvio del server; i punti di spawn di tutte le modalità sono elencati; **Imposta qui** sposta Lobby/Stanza/RP/Duello/Gang War, **Aggiungi qui** e **Rimuovi** funzionano su Drift e arene (mai sotto il minimo); dopo il riavvio della risorsa il punto è usato in gioco e il file `data/*.txt` è aggiornato.
- [ ] F10 > **Permessi**: con un secondo account non admin (senza ACE) il pannello non si apre; dal proprietario si sceglie il giocatore, si dà **Supporto** o **Tutto** e si salva (`staff:permessi` in `azioni`); il secondo account riapre F10 e vede solo le schede/modi permessi (es. con Teletrasporto e Noclip: Giocatori limitato, strumenti in alto, niente Ban/Risorse/Server); togliendo i permessi il pannello non si apre più; dopo uscita e rientro restano; con lista approvati chiusa lo staff entra lo stesso; in CEF le scorciatoie Tutto/Moderatore/Supporto/Nessuno e le caselle si leggono bene.
- [ ] **Teletrasporto**: segnaposto sulla mappa (ESC > Mappa, tasto destro), **Vai al segnaposto** in F10 o `/tp` in chat porta l'admin sul posto (sul terreno, non sotto la mappa); **Torna indietro** o `/back` lo riporta dov'era; dopo **Porta qui** Torna indietro riporta il giocatore al suo posto; in cella o in una casa il segnaposto è rifiutato; chi non ha Teletrasporto riceve "Non hai i permessi".
- [ ] **Noclip**: pulsante in F10 o `/noclip`/`/nc` accende il volo (WASD, Spazio su, Ctrl giù, Shift veloce, si passa attraverso i muri); morendo o entrando in cella/altra modalità si spegne da solo; riaprendo F10 il pulsante torna "Noclip"; chi non ha Noclip è rifiutato.

### I. Stabilità
- [ ] 10–15 minuti con 2 client tra lobby, una modalità e RP: nessun crash, nessun hitch persistente, console senza errori/`Exception`.
- [ ] Uscita e rientro ripetuti: sessione chiusa e riaperta pulita.
- [ ] `avvia_server.bat` crea il backup in `backups\`; `salva` aggiorna il backup testuale.

### J. Strumenti comuni M1
- [ ] Console admin: `movimenti 10` e `azioni 10` mostrano le righe dei registri; `kvp` stampa chiavi, caratteri e tempi di prova. `salva` include `ledger`/`actions` nel backup.
- [ ] F10: un admin con ACE `ench.admin` fa `admin:cash`/`admin:item`/`admin:kick` e le righe compaiono in `azioni`; senza ACE le RPC `admin:ledger`/`admin:log` sono negate.
- [ ] `soldi`/`acquisti`/`stipendi` compaiono in `movimenti`; un versamento in banca produce due righe (contanti e banca).
- [ ] Da console/script: `AddMoney(0, 'society:corriere', 1000)` aggiorna il saldo società, `GetMoney` lo rilegge e `nexo:moneyChanged` arriva con conto `society:corriere`.
- [ ] Permessi: con un lavoro su invito all'ultimo grado `IsBoss` è vero, con un grado inferiore no; `OnDuty` segue il turno; `IsAdmin` segue l'ACE.
- [ ] Telefono (F3): un'app registrata con `RegisterPhoneApp` compare solo nelle modalità indicate, al tocco chiama la sua RPC e mostra righe/testo; `Notify` fa comparire la notifica.
- [ ] Misura KVP (M1.6): con più personaggi, auto e depositi, annotare in `CHANGELOG.md` i valori di `kvp` (chiavi, caratteri, chiave più grande, tempi) e valutare se i limiti bastano.

### K. Veicoli di proprietà, garage e sequestro (M2, solo RP)
- [ ] In Full RP o Semi RP, F3 → Concessionario: catalogo di `data/veicoli.txt`, acquisto con conferma, soldi scalati (prima contanti poi banca), auto in garage; con posti pieni o soldi insufficienti l'acquisto è rifiutato con messaggio.
- [ ] Sulla mappa si vedono i blip di garage, sequestri e concessionari (`data/garage.txt`); in lobby/arena le app Garage e Concessionario non ci sono e le RPC rispondono "solo nell'RP".
- [ ] F3 → Garage vicino a un garage: "Richiama" crea l'auto con la sua targa e i suoi colori, senza potenziamenti forzati; una seconda auto non si richiama finché la prima è fuori; "Parcheggia" vicino al garage la rimette via.
- [ ] Il baule dell'auto di proprietà (K) conserva il contenuto dopo parcheggio/richiamo e riavvio del server (targa `NX...` in `stash:veh:`); noleggio e mezzi di lavoro restano provvisori.
- [ ] Distruggendo l'auto (o facendola sparire) va al sequestro con il costo del punto più vicino; senza soldi non si ritira, pagando torna in garage; tornando in lobby con l'auto fuori va al sequestro ("abbandonata"), disconnettendosi invece torna in garage gratis; con l'auto lontana dal garage non si parcheggia — provare anche `ench_impound_destroyed 0` / `ench_impound_abandoned 0`.
- [ ] "Vendi" restituisce il 60% del prezzo d'acquisto in banca (voce "Vendita auto" in `movimenti`) e l'auto sparisce dall'elenco e dal KVP.
- [ ] Con `compat.cfg` e MariaDB: dopo acquisto/richiamo/vendita le righe in `owned_vehicles` e `player_vehicles` corrispondono (solo andata; modifiche fatte da uno script esterno vengono sovrascritte).

### L. Società, cassa e fatture (M3, solo RP)
- [ ] App Lavori (telefono in RP) come dipendente: in turno compare "Versa nella cassa" ma non il saldo; fuori turno il versamento è rifiutato; il dipendente non vede saldo né movimenti.
- [ ] Da grado `>= grado_cassa`: si vedono saldo, ultimi movimenti e colleghi online (con turno e vicinanza); "Preleva in banca" scala la cassa e accredita la banca; oltre il saldo è rifiutato; ogni movimento compare in `movimenti` e `azioni`.
- [ ] Menu capo: assunzione/promozione/licenziamento con collega vicino; emissione fattura (ID, importo, motivo, giorni) verso un giocatore vicino; lontano o senza permessi è rifiutata.
- [ ] Il debitore riceve la notifica della fattura, la vede in F3 → Fatture (aperta/scaduta/pagata, importo, motivo, scadenza) e la paga con conferma: prima contanti poi banca, una sola volta; il secondo tentativo è rifiutato; la cassa del lavoro emittente riceve l'importo.
- [ ] Una fattura senza soldi resta aperta; una fattura con scadenza passata (o creata con pochi giorni) appare "Scaduta" ma resta pagabile.
- [ ] Stipendi: in turno arriva lo stipendio del grado all'intervallo configurato (`stipendi_ogni`, 10 minuti nel file di casa), con notifica, riga `Stipendio` in `movimenti` e `stipendio` in `azioni`; fuori turno non arriva nulla; `stipendio = no` lo spegne.

### M. Moderazione, ban e pannello admin (M9)
- [ ] F10 senza ACE `ench.admin`: RPC admin negate; con ACE: schede Giocatori, Ban, Segnalazioni, Accessi, Personaggi funzionanti e leggibili in CEF.
- [ ] Da Giocatori: banna un altro giocatore con motivo e giorni (o 0 = permanente); viene espulso con messaggio; al nuovo ingresso è rifiutato con motivo e scadenza; compare nella scheda Ban e in `azioni` (`admin:ban`).
- [ ] Scheda Ban: Revoca toglie il ban e il giocatore rientra; un ban con scadenza breve sparisce da solo dopo la scadenza (controllo all'ingresso e pulizia periodica) e finisce in `azioni` come `ban:scaduto`.
- [ ] Comandi console `ban <id|licenza> [giorni] <motivo>`, `bans`, `unban <licenza>` funzionano e sono riservati agli admin; `salva` include `ban:`, `report:`, `access`, `recent_chars`.
- [ ] Chat `/report <testo>`: il testo non appare in chat, il giocatore riceve conferma, gli admin online un avviso; la scheda Segnalazioni la mostra aperta; "Chiudi" (nota facoltativa) la chiude, avvisa il segnalante e scrive `report:chiuso` in `azioni`.
- [ ] Schede Accessi (ok/bannato/rifiutato) e Personaggi (ultimi personaggi giocati con codice e posto) mostrano i dati recenti; il tetto `ench_access_cap` ruota le voci vecchie.

### N. Polizia, carcere, multe ed EMS (M4, solo RP)
- [ ] Da admin `lavoro <id> police 0` e in sede (blip della polizia) E per iniziare il turno: arrivano pistola, manganello e armatura di servizio; a fine turno le armi di servizio spariscono.
- [ ] F3 → Polizia senza poteri (civile o fuori turno): messaggio sul perché; da agente in turno: elenco dei giocatori entro 25 m con distanza, chi è entro 6 m è selezionabile.
- [ ] Arresto (secondi e motivo): il prigioniero sparisce dalla strada, finisce nella cella (istanza dedicata, `ench_jail_spot`), è ammanettato/bloccato, senza armi impugnate, senza turno di lavoro, senza morte; compare in `azioni` (`carcere:arresto`) e altri script sentono `nexo:playerJailed`.
- [ ] In cella: TAB/F2, negozi, noleggio, garage, società, cambio modalità e lavoro rifiutati con messaggio; fatture e app Polizia (timer) ancora accessibili; il timer scende e allo scadere il rilascio è automatico (ritorno dove era) con `nexo:playerReleased`.
- [ ] Scarcerazione anticipata: un agente di grado pari o inferiore viene rifiutato; Ispettore/Commissario (o admin dal pannello/comando `scarcera <id>`) libera subito; uscendo dal server e rientrando in città si torna in cella per il tempo rimasto, e a pena finita si riappare dove si è stati arrestati.
- [ ] Multa dall'app Polizia: il giocatore riceve la notifica, la trova in F3 → Fatture, la paga una volta (contanti poi banca) e l'importo va alla cassa `society:police`; motivo vuoto o importo oltre `ench_fine_max` rifiutati; una multa non pagata resta un debito aperto.
- [ ] Da medico in turno: `/soccorso` in chat (o app Soccorso) avvisa i medici con posizione sulla mappa, non appare in chat, anti-spam; cura un ferito vivo con `ems:heal` (cooldown 5 min); rianimazione con `nexo:playerRevived`; nessun medico in turno = messaggio "Nessun medico in turno".
- [ ] Verificare in gioco la coordinata della cella `ench_jail_spot` (402.9,-996.8,-99.0,180) e l'effetto di ammanettamento/blocco (nessuna fuga, nessun uso di armi, camera e animazioni accettabili).
- [ ] Con `compat.cfg`: impostare `job` `police` da uno script ESX/QB e controllare che tipo `leo`, gradi e `defaultDuty` restino quelli del ponte e i poteri NEXO dipendano dal flag `poteri = polizia`.

### O. Abbigliamento, armerie e oggetti (M5, solo RP)
- [ ] Sulla mappa si vedono i blip dei negozi di abbigliamento (73) e delle armerie (156) nei punti di `citta.txt`; avvicinandosi compare il marker e con E si apre il pannello. **Verificare le coordinate con `pos` e correggerle in `citta.txt`** (sono di partenza).
- [ ] Negozio di abbigliamento: il personaggio è inquadrato dalla telecamera, i cursori di modello/variante cambiano il vestito dal vivo; chiudendo con ESC senza comprare torna il vestito di prima.
- [ ] "Compra capo": soldi scalati del prezzo del tipo (Full RP o Semi RP), il capo resta addosso; uscendo e rientrando (o riavviando il server) il vestito è ancora quello; in `azioni` compare `abbigliamento`.
- [ ] "Compra completo": cambiando maglia e scarpe l'anteprima di entrambe si applica in blocco, il costo è la somma dei capi cambiati; cambiare solo il viso non fa pagare niente ("Non hai cambiato niente"); con soldi insufficienti o capo non in vendita è rifiutato.
- [ ] Armeria: il catalogo mostra i prezzi di `armeria.txt` del Full RP; comprare pistola/mitraglietta/fucile e le loro munizioni; usarle dall'inventario (1–5) e ricaricare; il fucile a pompa e la mitraglietta hanno le proprie munizioni; il kit di riparazione funziona anche su di esse.
- [ ] Il negozio generale in RP non mostra più armi, munizioni e kit: vende la benda (`bandage`) che cura 25; fuori dall'RP il negozio resta come prima.
- [ ] Con `set ench_gun_license "polizia"` (e riavvio): un civile non compra armi in armeria ("Ti serve il porto d'armi") ma sì munizioni e kit; con il lavoro di polizia (anche fuori turno) le armi si comprano. Riportare `ench_gun_license` a `no` per il server normale.
- [ ] Verificare in CEF i pannelli Abbigliamento e Armeria (testi, cursori, anteprima, disposizione) e l'icona degli oggetti nuovi in inventario (benda, mitraglietta, fucile a pompa, munizioni).

### P. Abitazioni (M6, solo RP)
- [ ] Sulla mappa si vedono i blip delle case (40) nelle porte di `ench_core/data/case.txt`; avvicinandosi compare il marker e con E si apre il pannello Casa (stesso contenuto dell'app **Casa** nel telefono). **Verificare con `pos` le porte e soprattutto le coordinate degli interni** (sono di partenza) e correggerle in `case.txt`.
- [ ] Senza casa: dall'app Casa si vedono le case in città con prezzi e giorni; "Affitta" scala il prezzo del periodo (contanti poi banca) e mostra il contratto con il tempo rimasto; "Compra" scala il prezzo e segna la casa "Di proprietà"; in `azioni` compaiono `casa:affitto`/`casa:acquisto`; una seconda casa è rifiutata finché si ha la prima.
- [ ] Un secondo personaggio vede la casa occupata e non può affittarla, comprarla né entrarci; alla porta di una casa non propria il tasto E apre solo il pannello (non entra).
- [ ] Alla porta della propria casa il pannello segna "Entra in casa" attivo: entrando si finisce nell'interno (bucket `20000 + indice`), senza vedere l'esterno né altri giocatori in città; l'inventario (F3 → Casa → Armadio) mostra borsa e armadio, si spostano oggetti, si chiude.
- [ ] "Esci" riporta alla porta della casa in città; rientrando e riaprendo l'armadio gli oggetti sono ancora lì; uscendo dal server e rientrando il contratto e l'armadio restano.
- [ ] Da dentro casa: morendo si torna in ospedale (non nell'interno); cambiando modalità (F5/F4 → lobby o altra modalità) si esce dalla casa e rientrando in RP si compare in città, non nell'interno.
- [ ] "Rinnova affitto" aggiunge un periodo alla scadenza attuale; un affitto con scadenza breve (es. `giorni = 1` o modifica temporanea) scade da solo: il contratto sparisce (`casa:fine` in `azioni`), chi era dentro torna alla porta e l'armadio resta al suo posto; riaffittando la stessa casa gli oggetti sono ancora nell'armadio.
- [ ] Con un inventario esterno (`ench_inventory`) l'armadio non si apre (come depositi e bauli); `salva` include `house:` e `stash:casa:` nel backup.

### Q. Telefono: messaggi, rubrica, notifiche, squillo (M7)
- [ ] F3 mostra le app Messaggi, Rubrica e Notifiche con i badge dei non letti quando ci sono messaggi o notifiche non lette (il badge si aggiorna senza riaprire il telefono).
- [ ] Messaggi: copia il proprio numero (codice personaggio) dall'app e invialo a un secondo personaggio; scrivendo a quel numero il messaggio arriva, compare in cima alla conversazione con il pallino/numero non letto per il destinatario e una notifica; aprendo la chat il badge scende; gli accenti e i simboli comuni si leggono bene.
- [ ] Messaggio a un personaggio **offline**: al rientro del destinatario il badge segna 1, l'app mostra il messaggio in attesa e la notifica nel centro notifiche; nessun altro personaggio vede quella conversazione.
- [ ] Antispam: due messaggi molto ravvicinati danno il messaggio "Stai scrivendo troppo veloce" (nessun blocco dell'app); oltre 20 in un minuto rifiuta con "Troppi messaggi";
- [ ] Rubrica: aggiunta per numero con nome personalizzato, pallino online/offline, "Scrivi" apre la chat col contatto, il nome salvato compare nella chat, rimozione; numeri inesistenti e sé stessi rifiutati.
- [ ] Notifiche: il centro notifiche elenca messaggi, fatture/multe, stipendi, sequestri, fine affitto e avvisi di altri script (`Notify`); toccando una notifica o "Segna tutte lette" il badge si azzera.
- [ ] Chiamata: "Chiama" nella chat manda lo squillo al destinatario online (notifica "Chiamata da ... (squillo)"); una seconda chiamata ravvicinata è rifiutata ("Hai già chiamato da poco"); con una risorsa voce esterna che ascolta `nexo:phoneCall` verificare che il segnale parta (NEXO non dà voce da solo). Numero offline = "Non risponde".
- [ ] In CEF: testi delle bolle, input, pulsanti e badge nelle app Messaggi/Rubrica/Notifiche leggibili nella finestra stretta del telefono (`chrome103`); `salva` include `messages:`, `contacts:`, `notices:` nel backup.

### S. Criminalità e attività (M8, solo RP)
- [ ] Sulla mappa si vedono i blip delle attività (piantagioni, laboratori, mercato nero) dai punti di `attivita.txt`; avvicinandosi compare il marker e con E si apre il pannello Attività. **Verificare le coordinate con `pos` e correggerle in `attivita.txt`**.
- [ ] Alla piantagione: "Raccogli" dà 3 canapa, notifica e registro in `azioni`; il pulsante si disabilita col conto alla rovescia del cooldown (~45 s); in un'ora non si superano 15 pezzi (rifiuto con "tetto orario"); borsa piena o peso eccessivo rifiutati.
- [ ] Al laboratorio con almeno 3 canapa e 10 $: "Prepara" scala 3 canapa e 10 $, mostra il countdown (~10 s), blocca borsa e altre azioni; allo scadere arriva "Bustina pronta" con notifica e registro; senza ingredienti o soldi il pulsante è disabilitato col motivo.
- [ ] Preparando e poi cambiando modalità (o facendo uccidere il personaggio in RP): la preparazione si annulla e ingredienti e costo tornano; uscendo dal server idem al rientro.
- [ ] Al mercato nero: "Vendi 1" e "Vendi tutte" pagano in contanti (voce "Mercato nero" in `movimenti` e in `azioni`); oggetti senza prezzo, quantità eccessive e chi è lontano rifiutati; `canapa` e `bustina` non compaiono al negozio né in armeria.
- [ ] In CEF: pannello Attività leggibile (icona, testi, pulsanti disabilitati con motivo) e icone dei nuovi oggetti (Canapa, Bustina pronta) in inventario.
- [ ] Verificare in gioco che il blocco RPC durante la preparazione non lasci bloccato nulla dopo la fine (menu, inventario, telefono tornano normali).

### T. Ecosistema, esempio e carico (M10)
- [ ] In `server-data/server.cfg` togliere `#` davanti a `ensure esempio_nexo` e riavviare: la console avvia `esempio_nexo` senza errori; nella console del server il comando `esempio <id>` aggiunge un oggetto, manda una notifica e scrive in `azioni` (`esempio:comando`).
- [ ] Nel telefono (F3) compare l'app **Esempio** (in RP e fuori): aprendola chiama la RPC esterna `esempio:scheda` e mostra i dati del personaggio (nome, soldi, lavoro); con il token sbagliato o fuori whitelist la richiesta non risponde.
- [ ] Entrando con un personaggio compare il benvenuto dell'esempio (`nexo:playerLoaded`); il `README.md` dell'esempio e le guide in `docs/templates/` bastano a un autore esterno per copiare/estendere la risorsa senza toccare `src/`.
- [ ] `FRAMEWORK.md` corrisponde a export e avvisi reali (provare almeno un export D13–D30 da uno script esterno e un avviso `nexo:*` in ascolto).
- [ ] Test di carico: `powershell -ExecutionPolicy Bypass -File test/load.ps1 -Players 40 -Seconds 60` chiude con `ESITO: ok (eccezioni 0, errori nei gestori 0)`; annotare eventuali differenze con i numeri di `docs/TESTING.md` (tempi variabili, rete e CEF non coperti).
- [ ] Con client reali (2 persone) e `ench_core` carico: controllare che tick/RPC non generino hitch o errori in console; confrontare con M1.6 (`kvp`) per i limiti reali.
- [ ] `VERSION` = `0.1.0-beta.1` e `docs/CHANGELOG.md` coerente; solo dopo A–U e M1.6 si passa a `1.0.0` (D19/D30).

### U. Accessi e sicurezza (`sicurezza.cfg`)

- [ ] Di fabbrica si entra con la sola licenza; il comando `accessi` in console dice "licenza Rockstar" e "avvisa soltanto".
- [ ] `ench_access_steam 1` + `sv_enforceSteamAuth true`: chi non ha Steam collegato viene invitato a collegarlo e non entra.
- [ ] `ench_access_discord 1`: con Discord chiuso o non autorizzato il rifiuto spiega cosa fare; dopo averlo collegato si entra.
- [ ] `ench_access_guild` + `ench_access_roles` con un bot vero: `accessi` risponde "Discord collegato"; senza ruolo non si entra, dopo aver ricevuto il ruolo si entra subito.
- [ ] `ench_access_list 1`: il rifiutato compare in F10 > Accessi, "Approva" lo fa entrare; un admin entra anche se non è in lista.
- [ ] Un bannato è fermato nella schermata di connessione, anche con un'altra licenza ma lo stesso Steam o Discord.
- [ ] Con `ench_guard 1` un'ora di gioco normale (RP, PvP, lavori, script di `compat.cfg`) non produce avvisi nella scheda Sicurezza.
- [ ] Con `ench_rp_lockdown inactive` un modello di `ench_guard_models` creato da un client dà l'avviso; con `ench_guard 2` sparisce. Le auto di NEXO e degli script comprati restano.
- [ ] Una alla volta: `sv_pureLevel 1`, `sv_filterRequestControl 2`, `sv_enableNetworkedSounds false`; si sale ancora sulle auto e i suoni degli script funzionano.

### V. Caricamento, creatore e guida

- [ ] Con un giocatore senza permessi: F1, segna "Non va" con una nota e manda un'idea; in F10 > Note compaiono tutte e due col suo nome.
- [ ] `ench_core/data/note_giocatori.csv` si apre in Excel con le colonne separate e gli accenti giusti.

La guida in gioco (F1) copre le stesse funzionalità di questa lista, scritte per chi gioca. Le prove segnate si leggono con `note 50` o in F10 > Note.

- [ ] Caricamento: la barra avanza sempre, il testo cambia, i secondi scorrono; mai ferma e mai indietro.
- [ ] Creatore: "Tutto a caso" più volte, uomo e donna: nessun buco tra maglia e braccia, nessun pezzo mancante.
- [ ] Creatore: Precedente e Successivo riportano lo stesso personaggio, colori compresi; l'interruttore toglie e rimette gli accessori.
- [ ] F1 apre la guida; "Vai nel Semi RP" entra in città; "Portami lì" non fa cadere sotto la mappa.
- [ ] Senza ACE `ench.admin`: "Portami lì" e i comandi non compaiono.
- [ ] Telefono in città: Garage, Concessionario, Fatture, Polizia, Soccorso e Casa si aprono.
- [ ] In lobby, `/skin` in chat (T) apre **Rifai personaggio** con nome, cognome, corpo e aspetto già compilati; **Salva personaggio** torna in lobby con lo stesso personaggio (soldi, oggetti, lavori e progressi intatti) e scrive `personaggio:skin` in `azioni`; **Annulla** torna al personaggio di prima; fuori dalla lobby (es. in RP) risponde che si può fare solo nella lobby. Provare anche un cambio di nome o di corpo (Uomo/Donna) e rientrare nel server per verificare che resti salvato.

## Cosa NON è coperto dai test automatici

- Grafica, layout, animazioni, suoni, input reali (mouse/tastiera), NUI in CEF di FiveM.
- Traffico/passanti (`ench_traffic 1`, `ench_rp_traffic 1`): spenti di default, non simulati.
- FiveM vero: streaming asset, rete, OneSync, voce, entità, passaggio su Enhanced.
- Script comprati/protetti e `oxmysql`/`ox_lib` veri (vedi `COMPATIBILITA.md`): il test SQL usa un MariaDB vero ma un `oxmysql` finto e il FiveM simulato.
- Test SQL dentro `test.ps1`: è uno script separato (`test-sql.ps1`) e richiede MariaDB/Python in `.tools`; su Linux la modalità FIFO/socket non è stata rieseguita il 24/12.
- Test di carico: misura il server simulato con client finti (nessuna rete, CEF, streaming o carico grafico reali); i tempi variano tra un'esecuzione e l'altra e non sostituiscono la prova in gioco.
- Prestazioni su PC modesti.
