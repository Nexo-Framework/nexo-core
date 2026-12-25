# NEXO come framework

## Le risorse

| Risorsa | Cosa fa | Si può togliere |
|---|---|---|
| ench_core | giocatori, personaggi, soldi, oggetti, esperienza, lavoro e grado, salvataggio | no |
| ench_nui | tutte le schermate: HUD, menu, telefono, chat, pausa, admin, maxischermi | no |
| ench_loading | schermata di caricamento | sì |
| ench_rp | Full RP e Semi RP | sì |
| ench_jobs | lavori | sì |
| ench_arena, ench_gungame, ench_duel, ench_drift, ench_gangwar | modalità | sì, una per una |
| ench_bridge, es_extended, qb-core, qbx_core | compatibilità con script ESX, QBCore e Qbox: [COMPATIBILITA.md](COMPATIBILITA.md) | sì, spenti di serie |

La chat e il menu pausa non sono risorse a parte: stanno in ench_nui, così c'è una sola pagina web aperta invece di tre. Chat, pausa, lavori e "In arrivo" sono in Svelte (`web/src/modules/.../*.svelte`), il resto in React.

## Scrivere una risorsa propria (M10.1)

NEXO si usa da fuori **senza toccare `src/`**: una risorsa Lua (o C#) accanto alle altre in `server-data/resources/[script]` può chiamare gli export, ascoltare gli avvisi `nexo:*`, leggere State Bag e GlobalState e rispondere alla NUI come app del telefono. Guide brevi:

- **[docs/templates/NUOVO_SISTEMA.md](docs/templates/NUOVO_SISTEMA.md)** — una risorsa esterna che usa export, avvisi e RPC (sicurezza, token, checklist).
- **[docs/templates/NUOVA_APP.md](docs/templates/NUOVA_APP.md)** — una app del telefono con schermata generica (`RegisterPhoneApp` + RPC esterna).
- **[docs/templates/NUOVO_LAVORO.md](docs/templates/NUOVO_LAVORO.md)** — un lavoro RP data-driven in `lavori.cfg`.
- **[docs/templates/NUOVA_MODALITA.md](docs/templates/NUOVA_MODALITA.md)** — una modalità PvP in C#.

Esempio completo e commentato, pronto da copiare: **`server-data/resources/[esempio]/esempio_nexo/`** (vedi il suo `README.md`; in `server.cfg` la riga `# ensure esempio_nexo` è commentata). Usa `GetPlayer`, `Notify`, `AddItem`, `LogAction`, `RegisterPhoneApp`, l'avviso `nexo:playerLoaded` e una RPC NUI esterna (`esempio:scheda`) senza modificare `ench_core`/`ench_nui`.

## Creare un lavoro

Si modifica solo `server-data/resources/[nexo]/ench_jobs/config/lavori.cfg`, poi `restart ench_jobs`. Il file spiega ogni voce. Un lavoro scritto male viene saltato e la console dice quale riga correggere.

Comando admin: `lavoro <id> <lavoro|nessuno> [grado]`. Nei lavori "su invito" l'ultimo grado può assumere, promuovere e licenziare chi gli sta vicino.

## Usarlo da un altro script

Solo dal server. In Lua:

```lua
local p = exports.ench_core:GetPlayer(source)   -- nil se non ha scelto il personaggio
print(p.name, p.job, p.grade, p.duty, p.cash, p.bank, p.level, p.mode)

exports.ench_core:AddMoney(source, 'cash', 500)            -- 'cash' o 'bank', risponde true o false
if exports.ench_core:RemoveMoney(source, 'bank', 1000) then ... end   -- false se non bastano, e non toglie niente
exports.ench_core:AddMoney(0, 'society:police', 500, 'Fondo cassa')   -- conto società condiviso del lavoro
local saldo = exports.ench_core:GetMoney(source, 'society:police')    -- numero, oppure -1 se non valido
if exports.ench_core:HasGrade(source, 'police', 2) and exports.ench_core:OnDuty(source) then ... end
exports.ench_core:Notify(source, 'ok', 'Multa pagata')                -- notifica NUI (info, ok, warn, error, money)
exports.ench_core:AddItem(source, 'water', 2)
exports.ench_core:RemoveItem(source, 'water', 1)
exports.ench_core:GetItemCount(source, 'water')
exports.ench_core:SetJob(source, 'taxi', 1)
```

| Export | Risposta |
|---|---|
| `GetPlayers()` | elenco degli id con un personaggio |
| `GetCharacter(codice)` | dati di un personaggio, anche se non è in gioco |
| `AddMoney`, `RemoveMoney`, `SetMoney(id, conto, importo, motivo)` | true o false; `conto` = `cash`, `bank` oppure `society:<lavoro>` (per la società `id` può essere `0`) |
| `GetMoney(id, conto)`, `GetMoneyOffline(codice, conto)` | saldo attuale (numero) oppure `-1` se personaggio/conto non valido |
| `AddMoneyOffline(codice, conto, importo)`, `SetJobOffline(codice, lavoro, grado)`, `SetExtraOffline(codice, testo)` | true o false, solo se non è in gioco (`AddMoneyOffline` accetta anche `society:<lavoro>`) |
| `SetJob(id, lavoro, grado)`, `SetDuty(id, true)` | true o false |
| `HasJob(id, lavoro)`, `HasGrade(id, lavoro, gradoMinimo)`, `IsBoss(id)`, `OnDuty(id)`, `IsAdmin(id)` | true o false: permessi unici (lavoro, grado, capo dei lavori su invito all'ultimo grado, turno; `IsAdmin` = proprietario ACE `ench.admin` oppure membro dello staff con permessi, vedi F10 > Permessi) |
| `Notify(id, tipo, testo)` | true o false: notifica alla NUI (`info`, `ok`, `warn`, `error`, `money`; max 240 caratteri) |
| `LogAction(chi, azione, dettaglio)` | true o false: scrive nel registro azioni (`actions`) |
| `GetLedger(filtro, righe)`, `GetActions(filtro, righe)` | elenco dal più recente (filtro su conto/chi/motivo o chi/azione/dettaglio; max 500 righe) |
| `GetStorageStats()` | chiavi, caratteri, chiave più grande e tempi di scrittura/flush/lettura del KVP (misura M1.6) |
| `RegisterPhoneApp(id, nome, icona, colore, rpc, modalità)`, `UnregisterPhoneApp(id)` | true o false: aggiunge/toglie un'app del telefono e la pubblica in `ench_phone_apps` |
| `GetVehicles(cid)`, `GetVehicle(targa)` | elenco dei veicoli di proprietà di un personaggio (anche fuori gioco) / un veicolo, con `plate`, `model`, `name`, `brand`, `category`, `type`, `owner`, `state` (`parked`, `out`, `impounded`), `garage`, `color1`, `color2`, `price`, `bought`, `fee`, `reason`, `resale`; `null` se non c'è |
| `GetGarages()` | elenco dei garage da `data/garage.txt` con `id`, `label`, `slots`, `used`, `x`, `y`, `z`, `h` |
| `GetSocietyMoney(lavoro)` | saldo del conto società del lavoro (numero, 0 se sconosciuto) |
| `CreateInvoice(codiceDebitore, lavoroEmittente, importo, motivo, giorniScadenza)` | id della fattura emessa (intero > 0) oppure 0 se i dati non vanno bene; `lavoroEmittente` può essere `""` (sistema), `giorniScadenza` 0 = `ench_invoice_days` |
| `GetInvoice(id)`, `GetInvoices(codice)` | una fattura (anche di un personaggio offline) / elenco delle fatture di un debitore: `{id, debtor, issuerJob, issuerLabel, issuer, amount, reason, created, due, state, paidAt, paidBy}` con `state` = `open`, `expired` o `paid` |
| `PayInvoice(codice, id)` | true o false: fa pagare la fattura al debitore **se è online** (contanti poi banca, una sola volta); false se già pagata, senza soldi o offline |
| `BanLicense(licenza, giorni, motivo)` | true o false: banna una licenza (`giorni` 0 = permanente, max 3650); l'eventuale giocatore online viene espulso |
| `UnbanLicense(licenza)` | true o false: revoca il ban |
| `AllowPlayer(identificativo, nome)`, `DisallowPlayer(identificativo)` | true o false: aggiunge o toglie dalla lista approvati (`license:`, `steam:`, `discord:`, `fivem:`) |
| `IsAllowed(identificativo)` | true se è nella lista approvati |
| `GetBan(licenza)`, `GetBans()` | un ban attivo / elenco dei ban attivi: `{license, reason, created, expires, permanent, by}` |
| `GetAccessLog(filtro, righe)`, `GetRecentCharacters(filtro, righe)`, `GetReports(filtro, righe)` | elenchi per il pannello admin (accessi, ultimi personaggi giocati, segnalazioni), dal più recente |
| `IsPolice(id)` | true o false: il lavoro del giocatore ha il flag `poteri = polizia` (non controlla il turno) |
| `GetJail(id)` | `{id, jailed, left, total, reason, by, byGrade}` per un giocatore online; `null` se non c'è |
| `GetHouse(codice)`, `GetHouses()` | contratto casa del personaggio `{house, label, state, since, until, left, rent, buy, days}` o `null` / elenco del catalogo case `{id, label, rent, buy, days, doorX, doorY, doorZ}` |
| `SetName(id, nome, cognome)`, `SetNeeds(id, fame, sete)`, `Save(id)` | true o false |
| `SetExtra(id, testo)` | salva fino a 60.000 caratteri tuoi insieme al personaggio, li rileggi in `GetPlayer(id).extra`; con ench_bridge acceso lo usa lui |
| `RegisterItem(nome, etichetta, grammi, massimo, usabile, descrizione, immagine)` | aggiunge un oggetto |
| `SetUsable(nome)` | chi lo usa fa partire `nexo:useItem` |
| `GetItems(id)`, `GetItemList()`, `GetWeight(id)`, `CanCarry(id, oggetto, quantità)` | borsa, elenco, `{adesso, massimo}`, true o false |
| `AddItem`, `RemoveItem(id, oggetto, quantità, datiJson, posto)` | true o false |
| `SetItemMeta(id, posto, datiJson)`, `ClearItems(id, "da,tenere")` | true o false |
| `OpenStash(id, codice, nome, posti, grammi)` | apre un deposito al giocatore; si chiude se si allontana |
| `RegisterStash(codice, nome, posti, grammi)`, `GetStash(codice)`, `AddToStash`, `RemoveFromStash(codice, oggetto, quantità, datiJson)`, `ClearStash(codice)` | anche senza giocatori davanti. Bauli: `veh:TARGA`, cruscotti: `glove:TARGA`, personali: `cid:CODICE`, lavori: `job:LAVORO` |

Usura: nei dati dell'oggetto, `{"durability":80}` (si legge anche `quality`). La barra compare da sola.

Avvisi sul server: `nexo:stashMoved(id, codice, oggetto, quantità)` (positiva = messo dentro), `nexo:playerLoaded(id)`, `nexo:playerUnloaded(id, uscito)` (ingresso e uscita dalla città), `nexo:moneyChanged(id, conto, differenza, adesso, motivo)` (anche per `society:<lavoro>`, con `id` del giocatore che ha causato il movimento oppure `0`), `nexo:jobChanged(id, lavoro, grado)`, `nexo:itemChanged(id, oggetto, quantità, differenza)`, `nexo:needsChanged(id, fame, sete)`, `nexo:playerDown(id, uccisore, arma)`, `nexo:playerUp(id)`, `nexo:useItem(id, oggetto, posto, datiJson)`, `nexo:characterDeleted(codice)`, `nexo:vehicleBought(id, targa, modello, prezzo)`, `nexo:vehicleSold(id, targa, modello, rimborso)`, `nexo:vehicleSummoned(id, targa, modello)`, `nexo:vehicleParked(id, targa, modello)`, `nexo:vehicleImpounded(id, targa, modello, motivo, tariffa)`, `nexo:vehicleReleased(id, targa, modello, tariffa)`, `nexo:invoiceCreated(idOnlineODebitore, idFattura, codiceDebitore, lavoroEmittente, importo, motivo, scadenza)`, `nexo:invoicePaid(idGiocatore, idFattura, codiceDebitore, lavoroEmittente, importo)`, `nexo:reportCreated(idGiocatore, idSegnalazione, codiceSegnalante, testo)`, `nexo:playerJailed(id, secondi, motivo, idAgente)`, `nexo:playerReleased(id, motivo, idAutore)`, `nexo:playerRevived(id, idMedico)`, `nexo:phoneCall(daCodice, aCodice, nomeChiamante)` (squillo del telefono M7.5, per una risorsa voce esterna).

### State Bag del giocatore

Le scrive solo il server; il client le legge con `LocalPlayer.state.<nome>` (anche in Lua) e gli script server con `GetStateBagValue('player:' .. id, '<nome>')` (oppure `Player(id).state.<nome>`).

| State Bag | Tipo | Cosa contiene |
|---|---|---|
| `cash`, `bank` | numero | contanti e saldo in banca (aggiornati a ogni movimento) |
| `job`, `jobgrade`, `duty` | testo, numero, true/false | lavoro, grado e turno (`duty` la scrive `ench_jobs`) |
| `jail` | true/false | in cella (M4: lo scrive `ench_core`; con pena salvata in `jail:<cid>`) |
| `gamemode`, `charname` | testo | modalità (`lobby`, `rpfull`, `rpsemi`, `arena`, ...) e nome del personaggio |
| `xp` | numero | esperienza del personaggio |
| `food`, `water` | numero | fame e sete (0..100) |
| `kills`, `deaths`, `wins`, `drift`, `jobdone` | numero | contatori di partita, compiti del lavoro, record drift |
| `msgunread`, `noticesunread` | numero | badge del telefono: messaggi e notifiche non letti (M7) |

### GlobalState (dati pubblicati dal server)

Si leggono dal client e dal server con `GlobalState.<nome>` / `GetStateBagValue('global', '<nome>')`. Formati in `docs/PROTOCOL.md` e `docs/DATA_AND_CONFIG.md`.

| GlobalState | Formato | Cosa contiene |
|---|---|---|
| `ench_modes` | JSON | modalità disponibili e giocatori (per la schermata F5) |
| `ench_boards` | JSON | classifiche (xp, kills, wins, drift) |
| `ench_screens` | `id\|x,y,z,dir\|...;...` | maxischermi piazzati dagli admin |
| `ench_shops`, `ench_deposits` | `tipo\|id\|nome\|x,y,z,dir\|valore;...` | negozi e depositi della città |
| `ench_cloth`, `ench_armories` | `x,y,z;...` | punti di abbigliamento e armerie (M5) |
| `ench_houses` | `id\|nome\|x,y,z;...` | porte delle case (M6) |
| `ench_activity` | `id\|tipo\|nome\|x,y,z;...` | punti delle attività: raccolta, stazione, mercato (M8) |
| `ench_garages` | `tipo\|id\|nome\|x,y,z,dir\|valore;...` | garage, sequestri, concessionari (M2) |
| `ench_jobs` | `lavoro\|nome\|icona\|colore\|x,y,z,dir\|rianima;...` | lavori e centri impiego (`*` = centro impiego) |
| `ench_jobroles` | `lavoro\|aperto\|ultimoGrado\|gradi~...\|...;...` | ruoli/permessi dei lavori (cassa, stipendio, flag `polizia`) |
| `ench_phone_apps` | JSON | app del telefono registrate con `RegisterPhoneApp` (M1) |

La chat accetta i messaggi della chat di FiveM: `chat:addMessage`, `chat:addSuggestion`, `chat:removeSuggestion`, `chat:clear`.

Una risorsa C# può rispondere alla NUI senza modificare ench_nui: vedi `src/Shared/Server/RpcHost.cs` e come lo usa `ench_jobs`. Per loggare un'azione dal C# di una risorsa server si usa `Audit.Log(...)` (`src/Shared/Server/Audit.cs`), che finisce nel registro `actions` di `ench_core`; da Lua si usa l'export `LogAction`.

## App del telefono, notifiche e registri (M1)

- **App nel telefono**: `exports.ench_core:RegisterPhoneApp('garage', 'Garage', 'car', 'rose', 'garage:list', 'rpfull,rpsemi')` salva l'app (KVP `phone:<id>`), la pubblica in `ench_phone_apps` e la fa comparire nel telefono (filtrata per modalità; modalità vuota = in tutte). La RPC `garage:list` va registrata dalla risorsa che possiede l'app con `RpcHost` (o in `NuiServer`), quindi è in whitelist. Toccando l'app il telefono chiama quella RPC e mostra la risposta generica `{ "title": "...", "text": "...", "rows": [ { "label": "...", "value": "..." } ] }`; per una schermata dedicata l'app va aggiunta in `web/` (M7). Dettagli in `PROTOCOL.md`.
- **Notifiche**: dal server C# `Ui.Notify(Players[id], "ok", "testo")`; dagli script esterni `exports.ench_core:Notify(id, "ok", "testo")`. Tipi: `info`, `ok`, `warn`, `error`, `money`; niente nuova RPC. Vedi `Ui.cs` / `Notify` in `ServerMain.Framework.cs`.
- **Registri**: ogni movimento di denaro finisce in `ledger`, ogni azione in `actions` (entrambi in KVP, con tetto e rotazione; vedi `DATA_AND_CONFIG.md`). Li consultano gli admin con i comandi `movimenti`, `azioni`, le RPC `admin:ledger`/`admin:log` e gli export `GetLedger`/`GetActions`; lo stato delle chiavi si misura con `kvp` / `GetStorageStats`.

## Veicoli di proprietà, garage e sequestro (M2)

- I veicoli si comprano dal **Concessionario** (telefono, solo in Full RP o Semi RP) con il catalogo in `ench_core/data/veicoli.txt`: il server controlla soldi (prima contanti, poi banca), posti auto (`ench_garage_slots`, default 4) e capienza del garage scelto (`ench_core/data/garage.txt`).
- Nel **Garage** (telefono, in RP e vicino a un punto `garage` entro 15 m) si richiama un veicolo parcheggiato (viene creato dal server con la sua targa, i suoi colori e senza potenziamenti forzati: `ev.CVehicle` con `stock = true`), si parcheggia quello fuori, si vende un veicolo parcheggiato (`ench_resale_percent`, default 60% del prezzo d'acquisto, in banca) o si ritira dal sequestro pagando la tariffa.
- Un solo veicolo fuori per personaggio. Se un veicolo fuori viene distrutto o abbandonato (ritorno in lobby) va al **sequestro** con la tariffa del punto `sequestro` più vicino (o `ench_impound_fee`, default 50): si libera solo pagando. Regole configurabili con `ench_impound_destroyed`/`ench_impound_abandoned`. Chi si disconnette ritrova l'auto in garage senza pagare.
- I garage, i sequestri e i concessionari sono punti in mappa pubblicati in GlobalState `ench_garages` (blip client in `RpClient`). Il baule/cruscotto del veicolo di proprietà usa già `stash:veh:<TARGA>`/`stash:glove:<TARGA>`. Noleggi, mezzi di lavoro e modalità PvP restano con i loro veicoli temporanei.
- Export utili ad altri script: `GetVehicles(cid)`, `GetVehicle(targa)`, `GetGarages()`; avvisi `nexo:vehicle*` (vedi sopra). Con `ench_bridge` e database collegato i veicoli vengono copiati solo andata in `owned_vehicles` (ESX) e `player_vehicles` (QBCore/Qbox): dettagli e limiti in `COMPATIBILITA.md`.

## Società, cassa del lavoro e fatture (M3)

- **Cassa**: ogni lavoro con `cassa = si` (default) ha il conto `society:<lavoro>` di M1. In `lavori.cfg` si configurano `cassa`, `grado_cassa` (grado minimo che vede saldo/movimenti, preleva ed emette fatture; default ultimo grado), `stipendio` e `stipendi_ogni` (secondi, default 600; in `[generale]` o per lavoro). I dipendenti **in turno** versano nella cassa (prima contanti poi banca); solo il grado autorizzato preleva (accredito in banca) e vede saldo e ultimi movimenti; chi non è autorizzato riceve `balance: null` e `ledger: []`.
- **Menu capo**: l'app **Lavori** del telefono mostra, per chi ha i permessi, cassa (saldo, movimenti, versa/preleva), elenco dei colleghi online, assunzione/promozione/licenziamento (regole dei lavori "su invito", ultimo grado) ed emissione di una fattura verso un giocatore vicino. Gli stipendi automatici arrivano ogni `stipendi_ogni` secondi a chi è in turno (se `stipendio = si`), con riga in `ledger`, `actions` (`stipendio`) e notifica.
- **Fatture e multe**: emesse da lavoro (`invoice:create`) o da script (`CreateInvoice`), con scadenza (`ench_invoice_days`, default 7 giorni); il debitore le vede e le paga dall'app **Fatture** del telefono (`invoice:list`/`invoice:pay`) con conferma, una sola volta, da contanti e poi banca; l'importo va al conto società del lavoro emittente (se presente). Stato `open`/`expired`/`paid`; gli avvisi sono `nexo:invoiceCreated` e `nexo:invoicePaid`.
- Export per script: `GetSocietyMoney(lavoro)`, `GetMoney(0, 'society:<lavoro>')`, `AddMoney`/`RemoveMoney(0, 'society:<lavoro>', importo, motivo)`, `CreateInvoice`, `GetInvoice`, `GetInvoices`, `PayInvoice`. I ponti ESX/QB non collegano `society_*`/`qb-management`: vedi `COMPATIBILITA.md` § "Società e fatture".

## Moderazione, ban e pannello admin (M9)

- **Ban per licenza**: `ban <id|licenza> [giorni, 0 = permanente] <motivo>` in console (o scheda Ban/giocatore del pannello F10) scrive `ban:<licenza>` (`1|licenza|motivo|creato|scadenza|admin`) ed espelle subito il giocatore online; all'ingresso il controllo usa la licenza (`license:...`) e rifiuta con motivo e scadenza; un ban scaduto si cancella da solo (controllo all'ingresso e pulizia ogni 60 s). `unban <licenza>` lo revoca, `bans` elenca i ban attivi.
- **Pannello admin (F10)**: schede Giocatori (azioni esistenti + Banna), Ban (elenco e Revoca), Segnalazioni (aperte/chiuse, Chiudi), Accessi (storico tentativi di ingresso: ok, bannato, rifiutato), Personaggi (ultimi personaggi giocati), Note, Permessi (staff e 12 permessi, KVP `staff:<licenza>`), Risorse, Comandi, Server; strumenti Vai al segnaposto, Torna indietro e Noclip. Tutte le RPC admin passano da `NuiServer` e chiedono il permesso della loro scheda (il proprietario ACE `ench.admin` li ha sempre tutti; lo staff con permessi passa sempre dai controlli d'ingresso).
- **Segnalazioni**: `/report <testo>` in chat non è un messaggio pubblico: `NuiServer` lo gira a `ench_core` (`ench_core:l:report`), che salva `report:<id>` (`open`/`closed`), avvisa gli admin online e conferma al giocatore; la chiusura dall'admin (con nota facoltativa) avvisa il segnalante.
- **Export e avvisi**: `BanLicense`, `UnbanLicense`, `GetBan`, `GetBans`, `GetAccessLog`, `GetRecentCharacters`, `GetReports`; `nexo:reportCreated(idGiocatore, idSegnalazione, codiceSegnalante, testo)`. Ogni azione admin (ban, revoca, chiusura segnalazione e quelle di `NuiServer`) finisce nel registro `actions`; i tentativi di ingresso in `access` (tetto `ench_access_cap`).
- **Accessi e guardia**: tutto in `server-data/sicurezza.cfg`. `nexo:guard(idGiocatore, tipo, dettaglio, bloccato)` arriva a ogni avviso della guardia (`messaggi`, `creazione`), al massimo uno al minuto per giocatore e tipo.

## Polizia, carcere, multe ed EMS (M4)

- **Lavoro polizia**: sezione `[police]` in `lavori.cfg` con `poteri = polizia`, `armi_servizio`, `armatura_servizio`, 3 gradi (Agente, Ispettore, Commissario). All'inizio del turno il server dà le armi/armatura di servizio e a fine turno le toglie. Il flag `police` è pubblicato in `ench_jobroles` (`Perms.HasPolice`, export `IsPolice`).
- **Arresto e carcere**: dal telefono (app **Polizia**, in RP) un agente in turno entro 6 m può arrestare un giocatore vivo con durata (`ench_jail_seconds` default 300 s, 10..3600) e motivo: il prigioniero finisce in un'istanza dedicata (`bucket 8000 + id`) al punto `ench_jail_spot`, con `StateBag jail = true`, armi impugnate tolte, turno di lavoro chiuso, borsa/negozi/noleggio/garage/società/cambio modalità bloccati e client bloccato/ammanettato (`ench_core:client:jail`). Il timer scorre nel tick del server e rilascia da solo (`nexo:playerReleased`); un grado di polizia strettamente superiore a chi ha arrestato (o un admin/`scarcera <id>`) può scarcerare prima. Uscire dal server non cancella la pena: il tempo si ferma (`nexo:playerReleased` con motivo `disconnesso`) e, rientrando in città, si torna in cella per i secondi rimasti (di nuovo `nexo:playerJailed`, con `idAgente` 0). Se si spegne la modalità RP il motivo è `modalità chiusa`.
- **Multe**: l'app Polizia emette una multa (`police:fine`, importo 1..`ench_fine_max` default 1000, motivo obbligatorio) che è una fattura M3.3 con `issuerJob = police`: si vede e si paga dall'app Fatture, una sola volta, e l'importo va alla cassa `society:police`; se non pagata resta un debito aperto.
- **EMS**: `/soccorso` in chat (o export/RPC `ems:call`, anti-spam 30 s) avvisa i medici in turno della stessa modalità con la posizione sulla mappa; `ems:heal` cura un ferito vivo vicino (una volta ogni 5 minuti per coppia, paga il medico); la rianimazione del lavoro `medico` (`rianima = si`) rianima a terra e emette `nexo:playerRevived`. Ricovero, costi e tempi restano quelli di `RpModes`.
- **Avvisi ed export**: `nexo:playerJailed(id, secondi, motivo, idAgente)`, `nexo:playerReleased(id, motivo, idAutore)`, `nexo:playerRevived(id, idMedico)`; `IsPolice(id)`, `GetJail(id)`; `GetPlayer(id).jailed`. Nel ponte `[compat]` il lavoro `police` resta quello di `dati/lavori.lua` (tipo `leo`, turno dal framework) e `medico` è `ambulance` (`ems`); i menu/celle/multe degli script esterni non sono mappati (vedi `COMPATIBILITA.md`).

## Negozi, abbigliamento e armerie (M5)

- **Negozi generali**: stessi export (`AddItem`, `GetItems`, ...) e RPC `shop:list`/`shop:buy`; in RP vendono solo cibo, bevande, kit, zaini e la benda nuova `bandage` (cura 25). Armi, munizioni e kit di riparazione in RP si comprano **solo in armeria**.
- **Abbigliamento**: punto mappa in `ench_rp/data/citta.txt` (`abbigliamento|x,y,z`) → `GlobalState ench_cloth`. Dal tasto E si apre il negozio (`cloth:list`): 8 tipi derivati da `Look` (maglia, sotto, braccia, pantaloni, scarpe, collane, cappello, occhiali), prezzi in `ench_core/data/abbigliamento.txt`; anteprima sul personaggio (`fetchNui('look')` → `ench_core:client:previewLook`) e acquisto di un capo (`cloth:buy`, `tipo|modello|variante`) o del completo mostrato (`cloth:buyAll`, CSV dei 69 valori di Look: il server guarda solo i capi cambiati e ne somma i prezzi). Il risultato aggiorna `Look` (salvato in `char v4`) e arriva subito al client con `ench_core:client:look`.
- **Armeria**: punto mappa `armeria|x,y,z` → `GlobalState ench_armories`; dal tasto E si apre (`armory:list`/`armory:buy`). Catalogo in `ench_core/data/armeria.txt` (`oggetto|prezzo_semi|prezzo_full`): armi, munizioni e kit di riparazione definiti in `Items.cs` (`knife`, `bat`, `pistol`, `ammo`, `smg`, `ammo_smg`, `shotgun`, `ammo_shotgun`, `repairkit`). Porto d'armi con `ench_gun_license`: `no` (default) = tutti; `polizia`/`police`/`1`/`si` = solo lavori con `poteri = polizia` per le armi (non per munizioni e kit). Export e avvisi pubblici: nessuno nuovo (gli oggetti nuovi si vedono con `GetItemList` e `RegisterItem` come sempre).
- **Oggetti nuovi**: `bandage` (benda, cura 25), `smg` (WEAPON_SMG) + `ammo_smg` (30 colpi), `shotgun` (WEAPON_PUMP_SHOTGUN) + `ammo_shotgun` (8 cartucce). Stessi campi di `Items.cs` (peso, usura, prezzi) e specchio in `web/src/lib/items.ts`. Accessori arma non implementati.
- **Registri**: acquisti in `actions` come `acquisto` (negozio), `abbigliamento`/`abbigliamento:completo` e `armeria`, con righe in `ledger` (`Acquisto`, `Abbigliamento`, `Armeria`).

## Abitazioni (M6)

- **Catalogo**: `ench_core/data/case.txt` (`id|nome|ingresso|interno|affitto|acquisto|giorni`); GlobalState `ench_houses` (`id|nome|x,y,z;...`) per blip e marker delle porte; lo stato di chi è dentro casa non è pubblico.
- **Contratto**: KVP `house:<cid>` (`1|codice|idCasa|stato|dal|fino`): `rented` (scadenza in secondi Unix) o `owned` (`fino = 0`). Un personaggio ha una sola casa e una casa un solo inquilino/proprietario. `casa:affitta` (affitto o rinnovo in coda), `casa:compra` (acquisto, anche della casa già affittata), `casa:entra` (dalla porta, entro 4,5 m), `casa:esci` (riporta alla porta), `casa:armadio` (apre `stash:casa:<cid>` mentre si è dentro). Alla scadenza dell'affitto il contratto si chiude (`casa:fine` in `actions`) ma l'armadio non viene svuotato.
- **Export**: `GetHouse(cid)` → `{house, label, state, since, until, left, rent, buy, days}` o `null`; `GetHouses()` → elenco del catalogo `{id, label, rent, buy, days, doorX, doorY, doorZ}`. Nessun avviso pubblico nuovo.
- **Compatibilità**: i sistemi casa di ESX/QB non sono mappati (vedi `COMPATIBILITA.md`); con un inventario esterno l'armadio non si apre dall'inventario NEXO.

## Telefono: messaggi, rubrica, notifiche e chiamate (M7)

- **Numero**: il codice del personaggio (`Cid`, es. `ABC12345`). **Messaggi** (`msg:inbox`/`msg:chat`/`msg:send`): storico per personaggio in KVP `messages:<cid>` (tetto `ench_msg_cap` 50, 10..500, rotazione), scritto sia per il mittente sia per il destinatario (anche offline: arriva al rientro con il badge); antispam 1,5 s tra due messaggi e massimo 20 al minuto; nessuna lettura di conversazioni altrui.
- **Rubrica** (`contact:list`/`add`/`remove`): KVP `contacts:<cid>` (max 50 contatti con codice e nome scelto o del personaggio, stato online/offline).
- **Centro notifiche** (`phone:notices`/`phone:noticesRead`): KVP `notices:<cid>` (tetto `ench_notice_cap` 30, 5..200); il server vi registra messaggi, squilli, fatture/multe, stipendi e paghe, sequestri auto, fine affitto e le chiamate all'export `Notify`. Badge in State Bag `msgunread` e `noticesunread` (negli `stats` della NUI).
- **Chiamate (M7.5)**: solo squillo (`phone:call`): notifica al destinatario online e avviso pubblico **`nexo:phoneCall(daCodice, aCodice, nomeChiamante)`** per una risorsa voce esterna (es. `pma-voice`). NEXO non gestisce voce, risposta o canale vocale; cooldown 5 s (RPC) / 10 s (server).
- **Dipendenza da risorse esterne**: nessuna per le app NEXO; la voce è l'unica parte delegata (se nessuno ascolta `nexo:phoneCall`, la chiamata resta uno squillo).

## Criminalità e attività (M8)

- **Dati**: `ench_core/data/attivita.txt` con righe `raccolta`, `stazione`, `ricetta`, `mercato`, `prezzo`; punti pubblicati in GlobalState `ench_activity` (`id|tipo|nome|x,y,z;...`) per blip e tasto E (`attivita`); regole pure in `src/Logic/Crime.cs`.
- **RPC** (solo RP, vivo, non in cella): `crim:list` (punto vicino, raccolta/ricette/vendita con conteggi e motivi, preparazione in corso), `crim:raccogli` (cooldown per personaggio e tetto orario per personaggio, registro in memoria), `crim:prepara` (stazione giusta, ingredienti, costo, posto per il risultato; blocco delle altre RPC finché finisce; risultato nel tick del server; annullamento con rimborso su morte/cambio modalità/uscita), `crim:vendi` (solo oggetti con `prezzo`, quantità 1..20, pagamento in contanti).
- **Filiera di casa**: `canapa` → ricetta `bustina` (laboratorio, 3 canapa + 10 $, 10 s) → `bustina` al mercato nero (75 $). `canapa` e `bustina` sono oggetti nuovi non in vendita altrove.
- **Nessun export o avviso pubblico nuovo**; niente conto nero (pagamenti in contanti, D29). Furti e rapine non sono gestiti da NEXO (M8.4).

## Regole di sicurezza

- Un client non può chiamare gli export né gli eventi interni: le richieste che arrivano dalla rete vengono scartate.
- Il server controlla posizione, tempo minimo e auto di servizio prima di pagare un compito.

## Passare a FiveM Enhanced

Su Enhanced il C# gira su .NET 10 al posto di Mono. Per questo il codice è diviso in tre parti:

| Parte | Cosa succede |
|---|---|
| `web/` (tutte le schermate) | resta uguale: stesse pagine, stessi messaggi |
| `src/Logic/` (lavori, paghe, oggetti, livelli, configurazioni, eventi) | resta uguale: `test.ps1` (Windows) o `test/run.sh` (Linux) lo compila e lo prova già su .NET 10 |
| File `.cfg`, `.txt`, `.json` | restano uguali |
| Il resto di `src/` (eventi, tick, funzioni del gioco) | da adattare e ricompilare con la libreria di Enhanced |

Da ricontrollare lì, secondo la [guida ufficiale](https://docs.fivem.net/docs/developers/legacy-vs-enhanced/):

- i dati salvati (KVP) vanno convertiti;
- gli ID dei giocatori vengono riusati subito dopo un'uscita (qui le sessioni sono già legate alla license);
- le State Bag si replicano solo se richiesto (qui è già così);
- `nui_callback_strict_mode` è acceso di serie (qui è già acceso);
- i ponti in `[compat]` sono Lua: vanno provati lì, e lo stesso vale per ogni script comprato (serve la versione che supporta Enhanced);
- mappe e veicoli vogliono la cartella `stream_enhanced`;
- gli export scritti in C#: sul PC fisso con la build 182 non funzionavano tra risorse diverse. Da riprovare.
