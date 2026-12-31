# Protocollo: eventi, RPC, stato

Contratti tra client, server, NUI e altre risorse. I nomi condivisi stanno in `src/Logic/Ev.cs` (`Ev.*`), gli helper di registrazione in `src/Shared/On.cs` e `src/Shared/Server/OnServer.cs`. Per export e avvisi pubblici (`nexo:*`) la fonte è `FRAMEWORK.md`.

## Convenzioni dei nomi

| Prefisso | Significato |
|---|---|
| `ench_<risorsa>:server:*` | evento di rete client → server, registrato con `OnServer.Net` |
| `ench_<risorsa>:client:*` | evento server → client (o client → proprio client) |
| `ench_core:l:*`, `ench_rp:l:*`, `ench_nui:l:*` | evento locale tra risorse del server, **primo argomento sempre il token** (`Token.Get()`), registrato con `OnServer.Local` |
| `nexo:*` | avviso pubblico del server verso gli altri script (solo ascolto) |
| `ench_nui:server:rpc` | unico ingresso delle richieste NUI |

**Token**: creato da `ench_core` all'avvio (`Token.Create()` → convar `ench_token`, non replicata). Un evento locale senza token valido viene ignorato senza errori. La fonte è `src/Shared/Server/Token.cs`.

**Argomenti**: si leggono sempre con `Args` (`a.Str(i)`, `a.Int(i)`, `a.Float(i)`, `a.Bool(i)`, `a.Hash(i)`): un tipo sbagliato diventa `0`/`null`, mai un'eccezione. I numeri da rete/StateBag vanno convertiti con `Conv.Long`.

## Eventi di rete

### Client → server

| Evento | Argomenti | Chi lo gestisce | Cosa fa |
|---|---|---|---|
| `Ev.Ready` (`ench_core:server:ready`) | — | `ServerMain.OnReady` | Avvia la sessione legata alla license; porta nella stanza personaggi |
| `Ev.Spawned` (`ench_core:server:spawned`) | — | `ServerMain.OnSpawned` | Conferma comparsa avvenuta |
| `Ev.Died` (`ench_core:server:died`) | `killerId` (int), `arma` (hash), `testa` (bool, solo per l'elenco delle uccisioni) | `ServerMain.OnDied` | Vittima dichiara l'uccisore; il server verifica partita, distanza, tempi, usura e paga/rinasce |
| `Ev.Trunk` (`ench_core:server:trunk`) | `idReteAuto` (int; `0` = cruscotto dell'auto su cui è seduto) | `ServerMain.Stash` | Apre baule/cruscotto dopo controlli (distanza, bucket, chiusura a chiave) |
| `Ev.Deposit` (`ench_core:server:deposit`) | — | `ServerMain.Stash` | Apre il deposito personale se vicino a un punto `deposito` |
| `Ev.StashClose` (`ench_core:server:stashClose`) | — | `ServerMain.Stash` | Chiude il contenitore aperto |
| `Ev.Hand` (`ench_core:server:hand`) | int | `ServerMain.Hands` | Mette nell'inventario l'oggetto in mano |
| `Ev.HandGive` (`ench_core:server:handGive`) | id giocatore | `ServerMain.Hands` | Porge l'oggetto in mano a chi è vicino (Full RP) |
| `Ev.HandTake` (`ench_core:server:handTake`) | id giocatore | `ServerMain.Hands` | Prende in mano l'oggetto che l'altro porge |
| `Ev.Pick` (`ench_core:server:pick`) | id oggetto a terra | `ServerMain.Hands` | Raccoglie da terra, controllando distanza, posto e peso |
| `ench_drift:server:chain` | punti della catena (int) | `DriftMode` | Segnala punteggio drift (validato e limitato) |
| `ench_drift:server:reset` | — | `DriftMode` | Rimette l'auto alla partenza (Backspace) |
| `ench_pvp:server:action` | azione (`sync`, `select|mappa|formato|arma|round`, `join|mappa|formato|arma|round`, `leave`) | `PvpMode` | Menu F6 di PvP Mappe: scelta di mappa, formato 1v1/2v2/3v3 e una sola arma, coda e uscita; il server valida tutto |
| `ench_pvpsquadre:server:action` | azione (`sync`, `select|formato|squadra|arma|mappa`, `join|formato|squadra|arma|mappa`, `vote|mappa`, `leave`) | `PvpSquadreMode` | Menu F6 di PvP Squadre: formato 3/4/5, squadra `A`/`B` (o `0`/`1`), una sola arma, mappa facoltativa (`""` = rotazione) o voto; coda per formato e squadra, uscita; il server valida tutto |
| `ench_jobs:server:duty` | — | `JobsServer` | Inizia/finisce il turno (solo in sede) |
| `ench_jobs:server:done` | `tappa` (int) | `JobsServer` | Segnala compito completato (verifica posizione, tempo, auto di servizio) |
| `ench_jobs:server:revive` | `idGiocatore` (int) | `JobsServer` | Medico rianima un ferito vicino |
| `ench_nui:server:rpc` | `requestId` (int), `nome` (string), `testo` (string), `numero` (string) | `NuiServer.OnRpc` | Unica porta delle richieste NUI (vedi sotto) |
| `ench_nui:server:quit` | — | `NuiServer` | Disconnette il giocatore (`Drop`) |
| `ench_nui:server:noclipOff` | — | `NuiServer` | Il client dice di aver spento da solo il noclip (morte, cella, comparsa): il server toglie il giocatore dall'elenco dei noclip attivi |
| `weaponDamageEvent` | evento di gioco | `ServerMain.Wear` con `OnServer.Game` | Conferma i colpi a segno per l'usura; le chiamate da client vengono scartate |

### Server → client

| Evento | Argomenti | Significato |
|---|---|---|
| `Ev.CStudio` (`ench_core:client:studio`) | x, y, z, h, aspetto (se modifica), `edit` (bool), `skin` (bool, facoltativo) | Entra nella stanza personaggi (o nel creatore); `edit` = creatore aperto sul personaggio, `skin` = creatore completo con nome, cognome e corpo (`/skin`) |
| `Ev.CWeather` (`ench_core:client:weather`) | tipo di meteo GTA V (es. `EXTRASUNNY`, `RAIN`) | Applica il meteo scelto dal pannello admin (anche a chi entra: inviato in `OnReady`) |
| `Ev.CSpawn` | x, y, z, h, protezione ms | Comparsa (teletrasporto) |
| `Ev.CFreeze` | millisecondi (0 = sblocca) | Blocca il movimento per l'attesa (es. 4000 nel Duello) |
| `Ev.CLoadout` | `armi` (`"WEAPON_X:colpi,..."`), `armatura` | Equipaggiamento della modalità |
| `Ev.CMode` | modalità | Cambio modalità lato client |
| `Ev.CTeam` | squadra | Squadra nella Gang War, in PvP Mappe e in PvP Squadre (`0` = A, `1` = B, `-1` = nessuna squadra) |
| `Ev.CVehicle` | `idReteAuto`, `stock` (bool facoltativo) | Fai salire il giocatore sull'auto creata dal server; `stock = true` (veicolo di proprietà) evita i potenziamenti forzati di motore/freni/cambio/turbo |
| `Ev.CWeapon` | `arma`, `colpi` (`0` = solo impugna, `-1` = togli) | Metti/togli arma di mano |
| `Ev.CHurt` | danno, salute minima | Effetto colpo subito |
| `Ev.CTeleport` | x, y, z, `sulTerreno` (bool, facoltativo) | Teletrasporto (admin, guida, ritorno). Con `sulTerreno = true` (segnaposto sulla mappa) scende in verticale sul terreno dopo il caricamento della zona |
| `Ev.CNoclip` (`ench_core:client:noclip`) | `acceso` (bool) | Accende/spegne il volo noclip dell'admin (personaggio invisibile, WASD, E/Spazio su, Q/Ctrl giù, rotella velocità, Shift veloce, Alt lento) |
| `Ev.CNoclipHint` (`ench_nui:client:noclip`) | `acceso`, `marcia`, `marce`, `km/h` | locale, da ench_core a ench_nui: mostra tasti e velocità del volo |
| `Ev.CHeal` | salute da ridare (vuoto = tutto) | Cura (kit medico, admin, medico) |
| `Ev.CJail` (`ench_core:client:jail`) | `inCella` (bool), x, y, z, direzione, secondi, motivo | Arresto (`true`: teletrasporto in cella, ammanettato, bloccato, invincibile, niente armi) o rilascio (`false`: toglie blocchi e riporta alle coordinate) — M4 |
| `Ev.CLook` (`ench_core:client:look`) | aspetto (CSV di 69 valori) | Applica il look al personaggio (subito se è in gioco fuori dalla stanza/anteprima, e alle prossime comparse); usato da creazione/modifica, acquisti di abbigliamento (M5) e ritorno in lobby |
| `Ev.CLook` | aspetto | Aspetto da applicare alle prossime comparse |
| `Ev.CTrunk` | `idReteAuto`, `aperto` (bool) | Animazione portellone per gli altri |
| `Ev.CPush` (`ench_nui:client:push`) | JSON già pronto | Messaggio del server alla NUI (`action`, ...) |
| `ench_pvp:client:state` | JSON per la NUI (`action: "pvp"`) | Stato del menu di PvP Mappe, inoltrato dal client a `Ev.CPush` |
| `ench_pvpsquadre:client:state` | JSON per la NUI (`action: "pvpsquadre"`) | Stato del menu di PvP Squadre (mappe, armi, scelta, coda per squadra, voti, partita), inoltrato dal client a `Ev.CPush` |
| `ench_pvp:client:kit`, `ench_pvpsquadre:client:kit` | squadra (0, 1) o -1 | Divisa Nexo 6 da indossare in partita; -1 ridà i vestiti di prima. La scelta dei pezzi (`kit|0,1,2,-1` dal menu) resta nel client e non arriva al server |

Altri eventi interni lato client: `ench_nui:client:open` (apre una schermata: `"phone"`, `"admin"`, `"shop"`, `"cloth"`, `"armory"`, ...), `ench_nui:client:rpc` (risposta RPC: `requestId`, `ok`, `risultato`), `ench_nui:client:stats`/`screens`/`hello`, `ench_core:client:spawned`/`studioReady` (bool `edit`, bool `skin`)/`camera`/`previewLook`/`turn`/`clothPreview`/`clothEnd` (M5: apre/chiude l'anteprima dal vivo del negozio di abbigliamento, con `previewLook` che applica il look mostrato senza salvarlo), `ench_jobs:client:step`/`call`, `ench_gangwar:client:zones`, `ench_gangwar:client:npc` (ordini dei Ballas, `GangOrder`), `ench_gangwar:client:npcDown` (`net`, `effetto`), `nexo_minimappa:client:npc` (ped da mostrare sul radar, separati da virgola). Dal client: `ench_gangwar:server:seen` (id di rete dei Ballas che lo vedono) e `ench_gangwar:server:shot` (arma silenziata).

## Eventi locali (server ↔ server, con token)

| Evento | Argomenti dopo il token | Mittente → destinatario |
|---|---|---|
| `Ev.LRegister` (`ench_core:l:register`) | id, risorsa, etichetta, descrizione, bucket, max, killPays, istanza | modalità → `ench_core` (ogni 5 s) |
| `Ev.LSetMode` (`ench_core:l:setMode`) | id giocatore, modalità | `ench_nui`/admin → `ench_core` |
| `Ev.LSpawn` | id, x, y, z, h, motivo | modalità → `ench_core` |
| `Ev.LPay` | id, importo, motivo | modalità → `ench_core` (con tetto orario) |
| `Ev.LXp` | id, punti, motivo, vittoria (bool), record drift (int) | modalità → `ench_core` |
| `Ev.LMoney` | id, importo (admin) | `ench_nui` → `ench_core` |
| `Ev.LGive` | id, oggetto, quantità, id admin | `ench_nui` → `ench_core` |
| `Ev.LBank` | id, importo (± versa/preleva) | `ench_nui` → `ench_core` |
| `Ev.LRpc` (`ench_core:l:rpc`) | id, requestId, nome, testo, numero | `ench_nui` → `RpcHost` di `ench_core` |
| `Ev.LDeathCost` | id, % contanti persa, conto ospedale, perde armi (bool) | `ench_rp` → `ench_core` |
| `Ev.LRented` | id, modalità | `ench_core` → `ench_rp` (crea l'auto a noleggio) |
| `Ev.LJob` | id, lavoro (`""` = nessuno), grado, compiti fatti | `ench_jobs` → `ench_core` |
| `Ev.LWage` | id, importo, motivo | `ench_jobs` → `ench_core` (stipendio senza tetto PvP) |
| `Ev.LAudit` (`ench_core:l:audit`) | chi, azione, dettaglio | qualsiasi risorsa server (`Audit.Log`) → `ench_core` (registro azioni `actions`, max dettaglio 240 caratteri) |
| `Ev.LReport` (`ench_core:l:report`) | id giocatore, testo | `ench_nui` (`/report` in chat o dal pannello Comandi) → `ench_core` (crea la segnalazione `report:<id>`, avvisa gli admin online e conferma al giocatore) |
| `Ev.LSkin` (`ench_core:l:skin`) | id giocatore | `ench_nui` (`/skin` in chat o dal pannello Comandi) → `ench_core` (riapre il creatore completo sul personaggio attuale, solo nella lobby; al salvataggio RPC `char:skin`) |
| `Ev.LDriftCar` (`ench_drift:l:car`) | id giocatore, modello (facoltativo) | `ench_nui` (`/auto <modello>` in chat o dal pannello Comandi) → `ench_drift` (cambia l'auto nel Drift; fuori dal Drift avvisa il giocatore) |
| `Ev.LDriftRace` (`ench_drift:l:race`) | id giocatore, testo (vuoto, giri, `esci`, `stop`) | `ench_nui` (`/gara` o `/race` in chat) → `ench_drift` (gare a checkpoint; il client riceve `ench_drift:client:race` con il prossimo checkpoint) |
| `Ev.LScreen` (`ench_nui:l:screen`) | id admin, argomento (larghezza o `via`) | `ScreenServer` di `ench_nui` (pannello Comandi `schermo`) → piazza/toglie il maxischermo davanti all'admin, come il comando in gioco |
| `Ev.LJail` (`ench_core:l:jail`) | id giocatore | `ench_core` → `ench_jobs` (arresto: chiude il turno di lavoro attivo, M4) |
| `Ev.LSOS` (`ench_core:l:sos`) | id giocatore | `ench_nui` (`/soccorso` in chat) → `ench_jobs` (chiamata di soccorso ai medici in turno, M4) |
| `Ev.LRevive` (`ench_rp:l:revive`) | id | `ench_jobs` → `ench_rp` (medico rialza; poi `ench_jobs` emette `nexo:playerRevived`) |
| `Ev.LStash` | id, codice, nome, posti, grammi | `ench_jobs` → `ench_core` (apre un contenitore) |
| `Ev.LTempCar` | idReteAuto | `Garage` → `ench_core` (auto provvisoria, baule non salvato) |
| `Ev.LEnter` / `Ev.LLeave` | id | `ench_core` → modalità (ingresso/uscita) |
| `Ev.LSpawned` | id | `ench_core` → modalità (comparsa confermata) |
| `Ev.LKilled` | id vittima, id uccisore, arma | `ench_core` → modalità |
| `Ev.LRpcAdd` (`ench_nui:l:rpcAdd`) | nome, cooldown ms | `RpcHost` → `ench_nui` (annuncio periodico) |
| `Ev.LRpcCall` (`ench_nui:l:rpcCall`) | id, requestId, nome, testo, numero | `ench_nui` → `RpcHost` esterno |

## RPC NUI

Flusso: la pagina chiama `fetchRpc(nome, testo, numero)` (`web/src/lib/nui.ts`) → il client C# (§ `NuiClient`) inoltra `ench_nui:server:rpc` → `NuiServer.OnRpc` controlla:
1. il nome è in whitelist (altrimenti "Richiesta sconosciuta");
2. il permesso: `null` = pubblica; elenco vuoto = qualsiasi staff (proprietario ACE `ench.admin` oppure almeno un permesso in State Bag `adminperms`); altrimenti serve uno dei permessi indicati (`Perms.Has`/`Perms.HasAny` in `src/Shared/Server/Perms.cs`, elenco in `src/Logic/AdminPerms.cs`);
3. cooldown per `handle|nome` (`GetGameTimer()`);
4. esegue in casa, oppure gira a `ench_core`/`RpcHost` (che rispondono con `ench_nui:client:rpc`).

Risposta: `requestId, ok (bool), risultato (stringa, JSON o messaggio d'errore)`. Gli errori "da mostrare al giocatore" sono `RpcError`/`UserError`/`RpcHost.UserError`; ogni altra eccezione diventa "Errore del server" e viene scritta nel log.

### Gestite da `ench_nui` (`src/ench_nui/Server/NuiServer.cs`)

| Nome | Cooldown | Permesso | Testo / numero | Risposta |
|---|---|---|---|---|
| `ping` | 500 | no | — | `{"ok":true}` |
| `modes:list` | 300 | no | — | `{current, online, modes}` (da `gamemode` e `ench_modes`) |
| `modes:set` | 1000 | no | testo = id modalità | `{}` (invia `Ev.LSetMode`) |
| `bank:move` | 500 | no | numero = importo ± | `{}` (invia `Ev.LBank`) |
| `phone:apps` | 500 | no | — | JSON elenco app del telefono registrate (`ench_phone_apps`) |
| `boards` | 500 | no | — | classifiche (`ench_boards`) |
| `guide:info` | 300 | no | — | `{admin, go}`: `admin` = proprietario (comandi della guida), `go` = ha Teletrasporto (**Portami lì**) |
| `guide:mark` | 300 | no | testo = `voce\|ok o no\|nota` (nota max 300) | `{}` (girata a `ench_core`: salva `feedback:<id>`; lo stesso esito ripetuto non si salva) |
| `guide:idea` | 5000 | no | testo libero, 3..500 caratteri | `{}` (girata a `ench_core`: salva `feedback:<id>`) |
| `guide:go` | 1000 | teletrasporto | testo = tipo di posto (`negozio`, `casa`, `police`...) | `{}` (solo in RP e fuori da celle e case: `Ev.CTeleport` al punto più vicino dei Global State, con Torna indietro) |
| `chat:send` | 800 | no | testo (max 200; `//` tutto il server, `/me ` azione, `/l ` colleghi, `/report <testo>` segnalazione agli admin, `/soccorso`/`/sos` chiamata ai medici in turno, `/skin` rifai il personaggio nella lobby, `/auto <modello>`/`/car` cambia l'auto nel Drift, `/noclip`/`/nc` vola con il permesso Noclip, `/back`/`/torna` torna al punto precedente con il permesso Teletrasporto) | `{}` (per `/report`, `/soccorso`, `/skin`, `/auto` passa un evento locale a `ench_core`/`ench_jobs`/`ench_drift`; `/noclip` e `/back` girano sul giocatore; non appaiono in chat) |
| `admin:open` | 500 | staff | — | `{}` (apre la schermata admin) |
| `admin:me` | 300 | staff | — | `{owner, perms, all, noclip}`: permessi effettivi (`all` = `*`) e stato del noclip |
| `admin:players` | 500 | staff | — | `{players:[{id,name,ping,mode,money,job,grade}],jobs:[{id,label,grades}]}` |
| `admin:goto` / `admin:bring` | 300 | teletrasporto | numero = id giocatore | `{}` (prima memorizza il punto di chi si sposta per Torna indietro) |
| `admin:tp` | 500 | teletrasporto | testo = `x,y,z` del segnaposto (max 15000 in x/y, -3000..8000 in z) | `{}` (memorizza il punto attuale, `Ev.CTeleport` con `sulTerreno = true`, scrive `admin:tp`; rifiutato in cella o in istanza `bucket >= 8000`) |
| `admin:back` | 500 | teletrasporto | — | `{}` (riprende l'ultima mossa dell'admin: riporta l'admin o il giocatore portato qui al punto e bucket di prima; scrive `admin:back`; "Nessun punto precedente" se vuoto) |
| `admin:quick` | 500 | uno qualsiasi | — | apre il menu admin rapido (F11) |
| `admin:noclip` | 300 | noclip | — | `{on}` (accende/spegne `Ev.CNoclip`, scrive `admin:noclip`; rifiutato in cella) |
| `admin:heal` / `admin:lobby` / `admin:kick` | 300 | giocatori | numero = id giocatore | `{}` |
| `admin:item` | 300 | economia | testo = oggetto, numero = id | `{}` |
| `admin:cash` | 300 | economia | testo = importo (±1..1.000.000), numero = id | `{}` |
| `admin:resources` | 500 | risorse | — | `{resources:[{name,state,protected}]}` (tutte le risorse con stato; `protected` = `ench_core` ed `ench_nui`) |
| `admin:resource` | 500 | risorse | testo = `azione\|risorsa` (`start`, `stop`, `restart`) | `{resources:[...]}` (esegue `ExecuteCommand`, scrive `admin:risorsa`; rifiuta risorsa inesistente, azione storta, stop di `ench_core` ed `ench_nui` e permesso `add_ace resource.ench_nui command.*` mancante) |
| `admin:update` | 1000 | risorse | nessuno | `{resources:[...], update:{alive, ready, busy, last, ok}}`: chiede a `ench_aggiorna` (evento locale `ench_aggiorna:applica`) di copiare il pacchetto e riavviare le risorse cambiate. I riavvii di `admin:resource` passano da `ench_aggiorna:riavvia`, che riaccende anche chi dipende dalla risorsa |
| `admin:command` | 500 | comandi + permesso del modulo | testo = riga di comando (max 300, senza caratteri di controllo); ammette anche i comandi della chat `/skin`, `/report <testo>`, `/soccorso`/`/sos`, `/auto <modello>`/`/car`, `/back`/`/torna`, `/noclip`/`/nc` e `schermo`/`screen` | `{}` (i comandi della chat e `schermo` girano sul giocatore admin con gli eventi locali `Ev.LSkin`/`Ev.LReport`/`Ev.LSOS`/`Ev.LDriftCar`/`Ev.LScreen`; i comandi di `ench_core` passano ad `admin:run` e `lavoro` a `jobs:admin`, che rispondono `{output}` con le righe della console o con l'errore; in console vanno solo `start`/`stop`/`restart`/`ensure <risorsa>` (permesso risorse), `refresh` ed `esempio <id>`; ogni comando chiede il permesso del suo modulo (`AdminPerms.CommandPerm`); scrive `admin:comando`) |

### Eventi fra le risorse del client (`ench_nui`)

| Evento | Dati | Uso |
|---|---|---|
| `ench_nui:client:mod:<risorsa>` | azione, testo (max 4096) | dalla pagina alla risorsa (`toMod`) |
| `ench_nui:client:push` | JSON | dalla risorsa alla pagina |
| `ench_nui:client:view` | motivo, acceso | mette in pausa le telecamere di `ench_camera` |
| `ench_camera:client:first` | acceso | prima persona di Nexo a piedi (tasto I): chi disegna un'altra terza persona si ferma |
| `ench_nui:client:hudWanted` | visibile | HUD acceso o spento dal menu di pausa o da F7: lo segue `nexo_minimappa` |
| `ench_nui:client:mod:hud` | `posti`, testo | posti scelti da F7 per i pezzi disegnati da altre risorse: `pezzo:x,y,grandezza,rotazione,nascosto;...` (minimappa, quadrante, cruscotto) |
| `ench_nui:client:hudAsk` | misura JSON o vuoto | una risorsa chiede di ricevere di nuovo i posti |
| `ench_nui:client:cruscotto` | visibile | il cruscotto delle moto (`ench_mirage/html`) o del Drift (`ench_drift/html`) è a schermo: `ench_nui` toglie il suo tachimetro |
| `ench_nui:client:mod:nos` | `leggi`, `scegli`, `salva`, `prova`; testo `stile` o `stile|grandezza|colore` | guida F1 del Drift verso `ench_drift` (`NosEffects.cs`); risponde con il messaggio NUI `nosFx` (`style`, `looks`) |
| `ench_nui:client:mod:uccisioni` | `leggi`, `scegli` (effetto), `mostra` (`1`/`0`), `prova` | guida F1 della Gang War verso `ench_gangwar` (`KillShow.cs`); risponde con il messaggio NUI `killFx` (`style`, `on`). La cam di morte usa il messaggio `deathCam` (`card`: `by`, `team`, `weapon`, `meters`, `head`, `ms`, oppure `null`) |
| `ench_nui:client:mod:tachimetri` | `leggi`, `scegli`, `sposta`, `prova`, `salva`, `azzera`; testo `id` o `id|x|y|grandezza` | guida F1 del Drift verso `ench_drift` (centro in millesimi, grandezza 50-200); risponde con il messaggio NUI `dials` (`style`, `places`) |
| `ench_nui:client:torch` | acceso | torcia del telefono accesa o spenta; chi tiene il telefono in mano può restare in posa: luce e braccio li muove `NuiClient.Torch.cs` |
| `ench_nui:client:hand` | vero, falso | il mouse muove la torcia: la prima persona di `ench_camera` tiene fermo lo sguardo |
| `ench_nui:client:zoom` | ingrandimento (testo, da 1) | la prima persona di `ench_camera` stringe il campo (torcia: tasto destro e rotella) |
| `ench_nui:client:aimCam` | acceso | un modulo mira con una sua telecamera in terza persona: la pagina disegna il mirino, che GTA lì non mostra |
| `ench_nui:client:keepInput` | acceso | lascia passare i comandi di gioco con un menu aperto |
| `ench_nui:client:phoneOutside` | vero, falso | uno script ha un suo telefono pronto: in Full RP e Semi RP F3 apre quello, le app di NEXO passano su F9. Da rimandare a ogni `ench_nui:client:ready` |
| `ench_nui:client:phoneOutsideOpen` | vero, falso | quel telefono è aperto adesso: gli altri tasti di NEXO tacciono e F3 lo chiude |
| `ench_nui:client:phoneKey` | nessuno | da `ench_nui` allo script: apri il telefono, o chiudilo se è aperto |

### Girate a `ench_core` (`RpcHost` in `ServerMain.Characters.cs`)

| Nome | Cooldown | Testo / numero | Note |
|---|---|---|---|
| `char:list` | 150 | — | Elenco 3 posti, aspetto, `first`/`last` del personaggio attuale, limiti del creatore |
| `char:play` / `char:delete` / `char:edit` / `char:switch` / `char:create` / `char:look` | 1000 | posti (numero), nome\|cognome\|aspetto (testo di `char:create`), aspetto (testo di `char:look`) | Creazione/modifica solo nella stanza personaggi; `char:switch` dalla lobby; `/skin` apre il creatore completo (`skin`) |
| `char:skin` | 1000 | nome\|cognome\|aspetto | Solo nella stanza con il creatore completo aperto da `/skin`: aggiorna nome, cognome, corpo e aspetto dello stesso personaggio (soldi, oggetti e progressi restano), scrive `personaggio:skin` e torna in lobby; `char:look` vuoto annulla |
| `inv:get` | 150 | — | Borsa + eventuale contenitore aperto |
| `inv:move` | 150 | numero = `da * 100 + a` (posti 0-based della borsa) | Sposta/unisce/scambia nella borsa |
| `inv:use` / `inv:drop` | 150 | numero = posto (0-based); `inv:drop`: testo = quantità, vuoto = tutto | Usa (cibo, acqua, kit, arma, telefono, oggetti di altri) / getta: a terra nei due RP, distrutto altrove |
| `inv:put` | 150 | testo = `da|posto|a|posto|quantità|oggetto` (`b` = borsa, `s` = contenitore; posto `-1` = dove c'è spazio; quantità `0` = tutto) | Spostamento tra borsa e deposito/baule/cruscotto aperto |
| `inv:sort` | 150 | numero = `0` borsa, `1` contenitore aperto | Riordina lo Zaino o il contenitore |
| `inv:hand` | 500 | testo = `posto|quantità|oggetto` (quantità `0` = tutto) | Solo Full RP: prende l'oggetto in mano |
| `inv:store` | 150 | numero = `0` nella borsa, `1` a terra | Toglie l'oggetto dalla mano |
| `inv:near` | 150 | — | Persone abbastanza vicine per dare oggetti (Semi RP) |
| `inv:exam` | 150 | numero = posto del contenitore | Guarda un oggetto coperto (scoperta graduale); il tempo lo tiene il server |
| `lab:get` `lab:new` `lab:sort` `lab:put` `lab:exam` | 150 | come `inv:` | Laboratorio della lobby: borsa e cassa finte, mai gli oggetti veri |
| `lab:set` | 150 | testo = `scoperta` o `tasche`, numero = 0/1 | Accende o spegne una regola nel laboratorio |
| `admin:handList` `admin:handSave` | — | testo = `u:oggetto` o `h:oggetto`, `\|`, posa (`HandPose`) | Posizione degli oggetti in mano per tutti (permesso Server); pubblicata nello state bag globale `nexo_mano` |
| `inv:give` | 500 | testo = `idServer|posto:quantità:oggetto,…` | Solo Semi RP: dà più oggetti insieme, tutto o niente |
| `shop:list` / `shop:buy` | 150 | testo = nome oggetto, numero = quantità | Negozio (lobby, Drift, RP, con prezzi per modalità) |
| `rp:rent` | 1000 | mezzo | Noleggio auto nell'RP |
| `admin:ledger` | 500 | testo = filtro (conto/chi/motivo/controparte), numero = righe (default 50, max 500) | Permesso Comandi e registri (controllato da `NuiServer`); JSON dei movimenti dal più recente |
| `admin:log` | 500 | testo = filtro (chi/azione/dettaglio), numero = righe (default 50, max 500) | Permesso Comandi e registri o Accessi e approvati; JSON delle azioni dal più recente |
| `admin:server` | 500 | — | Stato personalizzazione server: `{weather, weathers, modes:[{id,label,resource,live,groups:[{id,name,kind,min,points:[{x,y,z,h}]}]}]}` |
| `admin:clock` | 500 | testo = `HH:MM\|0` (fermo) o `HH:MM\|1` (scorre, un giorno in 48 minuti) | Salva `server_clock`, invia `Ev.CClock` (secondi dalla mezzanotte, scorre) a tutti, scrive `admin:orario`; risponde con `admin:server` |
| `admin:weather` | 500 | testo = tipo di meteo (es. `RAIN`) | Salva `server_weather`, invia `Ev.CWeather` a tutti, scrive `admin:meteo`; risponde con `admin:server` |
| `admin:spawn` | 500 | testo = `operazione\|modalità\|gruppo` (`set`, `add`, `remove`, `undo`), numero = indice del punto | Permesso Server; usa posizione e direzione dell'admin; lobby/stanza in KVP, gli altri riscrivono il `data/*.txt` della risorsa e la riavviano; scrive `admin:spawn`; risponde con `admin:server` |
| `admin:staff` | 500 | — | Permesso Staff e permessi; `{staff:[{license, name, perms, all, by, since, when, online, id}], online:[{id, name, license, role, perms, all}]}` (`role`: `owner`, `staff` o `""`) |
| `admin:staffSet` | 500 | testo = `licenza\|permessi` (`*` = tutti, altrimenti elenco separato da virgola) | Salva la voce in `staff:<licenza>` (`StaffEntry` v1), aggiorna subito la State Bag `adminperms` di chi è online, scrive `staff:permessi`; rifiuta licenza non valida o nessun permesso valido; risponde con `admin:staff` |
| `admin:staffRemove` | 500 | testo = licenza | Toglie la voce, azzera la State Bag del giocatore online, scrive `staff:togli`; risponde con `admin:staff` |
| `garage:list` | 300 | — | `{open, why, money, nearGarage, used, max, garages:[{id,label,parked,slots,near}], impounds:[{id,label,fee}], cars:[{plate,model,name,brand,category,state,garage,garageLabel,color1,color2,price,bought,fee,reason,resale}]}` |
| `dealer:list` | 300 | — | `{open, why, money, used, max, full, items:[{model,name,brand,category,type,price,color1,color2}]}` |
| `garage:summon` | 1000 | testo = targa | Richiama l'auto al suo garage (serve essere entro 15 m, in RP vivi, nessun altro veicolo fuori); risponde con `garage:list` aggiornato |
| `garage:park` | 1000 | testo = targa (vuoto = quella fuori) | Parcheggia l'auto fuori se si è entro 15 m da un garage e l'auto è entro 20 m dallo stesso garage; risponde con `garage:list` |
| `garage:sell` | 1000 | testo = targa | Vende un'auto parcheggiata (percentuale in banca, `ench_resale_percent`); risponde con `garage:list` |
| `garage:release` | 1000 | testo = targa | Ritira un'auto sequestrata pagando la tariffa (prima contanti, poi banca); risponde con `garage:list` |
| `dealer:buy` | 1000 | testo = modello | Compra un veicolo del catalogo (`data/veicoli.txt`) se ci sono soldi e posti auto/garage; risponde con `dealer:list` |
| `society:info` | 300 | — | Cassa del lavoro: `{open, why, job, jobLabel, cassa, grade, gradeName, cashGrade, cashGradeName, canManage, duty, canDeposit, balance, money, ledger:[{seq,time,when,who,account,amount,after,why,other}], members:[{id,name,grade,gradeName,duty,near}]}`. Se `canManage` è falso, `balance` è `null`, `ledger` è `[]` e `members` è `[]` (chi non gestisce non vede la cassa) |
| `society:deposit` | 1000 | numero = importo | Versa nella cassa del proprio lavoro: solo in RP, vivo, in turno e con `cassa = si`; scala prima contanti poi banca; risponde con `society:info` |
| `society:withdraw` | 1000 | numero = importo | Preleva dalla cassa alla propria banca: solo in RP, vivo, con grado `>= grado_cassa`; risponde con `society:info` |
| `invoice:list` | 300 | — | Fatture del personaggio: `{money, cash, bank, openTotal, invoices:[{id,debtor,issuerJob,issuerLabel,issuer,amount,reason,created,due,state,paidAt,paidBy}]}` (`state` = `open`, `expired`, `paid`) |
| `invoice:pay` | 1000 | numero = id fattura | Paga una propria fattura (una sola volta; contanti poi banca; accredita la cassa del lavoro emittente); risponde con `invoice:list` |
| `invoice:create` | 1000 | testo = `idGiocatore\|importo\|motivo`, numero = giorni di scadenza (0 = `ench_invoice_days`) | Emette una fattura: solo in RP, vivo, con grado `>= grado_cassa`, verso un giocatore online, vivo, nello stesso modo ed entro 10 m; risponde `{id, due}` |
| `admin:bans` | 500 | — (permesso Ban e scarcerazione) | `{now, bans:[{license, reason, created, when, expires, expiresWhen, permanent, by}]}`; prima toglie i ban scaduti |
| `admin:ban` | 500 | testo = `giorni\|motivo`, numero = id giocatore (permesso Ban e scarcerazione) | Banna la licenza del giocatore online (0 giorni = permanente), lo espelle, scrive in `actions`; risponde con `admin:bans`; vietato su se stessi |
| `admin:unban` | 500 | testo = licenza (permesso Ban e scarcerazione) | Revoca il ban; risponde con `admin:bans` |
| `admin:history` | 500 | testo = filtro, numero = righe (permesso Accessi e approvati) | Storico accessi dal più recente (JSON: `seq, time, when, license, name, result, detail`) |
| `admin:characters` | 500 | testo = filtro, numero = righe (permesso Accessi e approvati) | Ultimi personaggi giocati (JSON: `seq, time, when, cid, name, license, slot`) |
| `admin:reports` | 500 | testo = filtro, numero = righe (permesso Segnalazioni) | `{open, reports:[{id, reporterCid, reporterName, text, created, when, state, closedBy, closedAt, closedWhen, note}]}` (aperte prima) |
| `admin:reportClose` | 500 | testo = nota facoltativa, numero = id segnalazione (permesso Segnalazioni) | Chiude una segnalazione aperta, avvisa il segnalante, scrive in `actions`; risponde con `admin:reports` |
| `admin:feedback` | 300 | testo = `ok`, `no`, `idea` o vuoto, numero = righe (permesso Note) | `{total, file, rows, topics}`: note dei giocatori, prima le aperte, e conto per funzionalità |
| `admin:feedbackDone` | 200 | numero = id nota (permesso Note) | Segna la nota come fatta, o la riapre |
| `admin:allowed` | 500 | — (permesso Accessi e approvati) | `{enabled, rules, allowed:[{id, name, by, when}]}`: lista approvati e cosa serve per entrare |
| `admin:allow` | 500 | testo = `identificativo\|nome` (permesso Accessi e approvati) | Approva `license:`, `steam:`, `discord:`, `fivem:` o il solo ID Discord; scrive in `actions`; risponde con `admin:allowed` |
| `admin:disallow` | 500 | testo = identificativo (permesso Accessi e approvati) | Toglie dalla lista; risponde con `admin:allowed` |
| `police:info` | 300 | — | `{open, why, duty, job, jobLabel, jailed, jailLeft, jailTotal, jailReason, near:[{id, name, distance, near, jailed, jailLeft, canRelease}]}`: disponibile anche a chi è in cella (per tutti mostra il proprio stato); `near` elenca i giocatori entro 25 m della stessa modalità con `near` = entro 6 m (solo se `open`) |
| `police:arrest` | 1000 | testo = `secondi\|motivo` (secondi 0 = `ench_jail_seconds`), numero = id giocatore | Solo in RP, vivo, in turno, con flag polizia, non in cella, bersaglio vivo della stessa modalità entro 6 m: teleporta in cella (bucket `8000 + id`), chiude borsa e turno, toglie le armi impugnate, avvisa con `nexo:playerJailed`; risponde con `police:info` |
| `police:release` | 1000 | numero = id giocatore | Scarcera prima della scadenza: serve un grado di polizia **strettamente superiore** a chi ha arrestato, oppure il permesso Ban e scarcerazione (o il proprietario ACE `ench.admin`); avvisa con `nexo:playerReleased`; risponde con `police:info` |
| `police:fine` | 1000 | testo = `importo\|motivo`, numero = id giocatore | Emette una multa come fattura M3 (`issuerJob` = lavoro dell'agente, importo 1..`ench_fine_max`, motivo 1..80): stessi controlli di `police:arrest`; risponde con `police:info` |
| `cloth:list` | 300 | — | `{open, why, money, look, slots:[{id, label, index, prop, none, price}]}`: negozio di abbigliamento (solo RP, vivo, entro 8 m da un punto `abbigliamento`); `look` = CSV indossato, `price` per la modalità (0 = non venduto) |
| `cloth:buy` | 1000 | testo = `tipo\|modello\|variante` | Compra un capo (tipo tra i 8 di `ClothingBook.Slots`, modello/variante validi per `Look`, diverso da quello indossato, prezzo > 0 e soldi sufficienti): scala i soldi, aggiorna `Look`, salva e manda `Ev.CLook`; risponde con `cloth:list` |
| `cloth:buyAll` | 1000 | testo = anteprima CSV di 69 valori (Look) | Compra il completo: il server guarda **solo** i campi vestiti/accessori cambiati rispetto al look indossato, somma i loro prezzi e rifiuta se uno non è in vendita, se non cambia niente o se non bastano i soldi; risponde con `cloth:list` |
| `armory:list` | 300 | — | `{open, why, money, licenseOn, licensed, items:[{name, price, weapon}]}`: armeria (solo RP, vivo, entro 8 m da un punto `armeria`); `weapon` = arma da porto d'armi |
| `armory:buy` | 1000 | testo = oggetto, numero = quantità (1..20) | Compra all'armeria: articolo del catalogo `armeria.txt` con prezzo > 0 nella modalità, soldi e posto nella borsa; se è un'arma e `ench_gun_license` è attivo serve un lavoro con `poteri = polizia`; risponde con `armory:list` |
| `casa:info` | 300 | — | `{open, why, money, inside, mine, houses:[{id, label, rent, buy, days, mine, occupied, near, inside}]}` (M6): solo RP, vivo, non in cella; `mine` = `{id, label, state, since, until, left, rent, buy, days, inside}` oppure `null`; `near` = entro 4,5 m dalla porta; toglie prima gli affitti scaduti |
| `casa:affitta` | 1000 | testo = id casa | Affitta un periodo (o rinnova in coda alla scadenza attiva) della propria casa: solo se libera e se non si ha già un'altra casa; paga il prezzo del periodo (contanti poi banca), salva `house:<cid>`, scrive `casa:affitto`/`casa:rinnovo`; risponde con `casa:info` |
| `casa:compra` | 1000 | testo = id casa | Compra la casa (anche se già affittata dallo stesso personaggio): solo se in vendita (prezzo > 0), libera e senza un'altra casa; salva il contratto `owned`, scrive `casa:acquisto`; risponde con `casa:info` |
| `casa:entra` | 1000 | — | Entra nella propria casa (serve contratto attivo e essere entro 4,5 m dalla porta): bucket `20000 + indice`, comparsa all'interno, avviso; risponde con `casa:info` |
| `casa:esci` | 1000 | — | Esce dalla casa in cui si è: chiude l'armadio, rimette il bucket della modalità e riporta alla porta; risponde con `casa:info` |
| `casa:armadio` | 500 | — | Solo mentre si è dentro casa: apre il deposito `casa:<cid>` (posti `ench_house_slots`, kg `ench_house_kg`) nell'inventario; risponde `{}` |
| `msg:inbox` | 300 | — | `{me, unread, chats:[{cid, name, last, time, unread}]}`: conversazioni del personaggio (solo le proprie), dalla più recente; `name` = nome in rubrica o del personaggio; richiede vivo e non in cella (M7) |
| `msg:chat` | 300 | testo = codice dell'altro | `{me, other, name, messages:[{id, from, to, text, time, read}]}`: conversazione con quel codice; segna letti i messaggi ricevuti e aggiorna il badge; errore se codice non valido, sé stessi o personaggio inesistente |
| `msg:send` | 1000 | testo = `codice\|testo` | Invia un messaggio (testo 1..160 ripulito): scrive nello storico del mittente (letto) e del destinatario (non letto, anche offline), notifica il destinatario, antispam 1,5 s e 20 al minuto; risponde come `msg:chat` |
| `contact:list` | 300 | — | `{me, contacts:[{cid, name, online}]}`: rubrica del personaggio |
| `contact:add` | 500 | testo = `codice[\|nome]` | Aggiunge o aggiorna un contatto (codice di un personaggio esistente, non sé stessi; nome facoltativo 1..24; max 50); risponde con `contact:list` |
| `contact:remove` | 500 | testo = codice | Toglie un contatto (cancella la chiave se la rubrica resta vuota); risponde con `contact:list` |
| `phone:call` | 5000 | testo = codice | Squillo di chiamata (M7.5): solo se il destinatario è online e vivo e non è sé stessi; notifica il destinatario, emette `nexo:phoneCall`, scrive `telefono:chiamata` in `actions`; cooldown server 10 s; nessuna voce gestita da NEXO |
| `phone:notices` | 300 | — | `{unread, notices:[{id, time, when, kind, text, read}]}`: centro notifiche del personaggio, dalla più recente |
| `phone:noticesRead` | 300 | numero = id notifica (0 = tutte) | Segna letta una notifica o tutte, aggiorna il badge; risponde con `phone:notices` |
| `crim:list` | 300 | — | `{open, why, money, spot, crafting, harvest, recipes, sell}` (M8): solo RP, vivo, non in cella; `spot` = `{id, kind, name}` del punto attività più vicino entro 4,5 m (o `null`); `harvest` = `{item, label, quantity, cooldownLeft, capLeft, have}`; `recipes` = `[{id, name, seconds, cost, inputs:[{item, label, need, have}], output:{item, label, qty}, can, why}]`; `sell` = `[{item, label, price, have, can}]`; `crafting` = `{id, name, left}` o `null` |
| `crim:raccogli` | 1000 | testo = id punto di raccolta (vuoto = quello vicino) | Raccoglie dal punto (solo `raccolta` entro 4,5 m): controlla cooldown per personaggio e tetto orario, posto nella borsa; aggiunge l'oggetto, scrive `raccolta` in `actions`; risponde con `crim:list` |
| `crim:prepara` | 1000 | testo = id ricetta | Avvia la preparazione alla stazione giusta: ingredienti in borsa, costo, posto per il risultato; scala ingredienti e costo, blocca le altre RPC finché non finisce (tranne `crim:list`), risultato nel tick; risponde con `crim:list` |
| `crim:vendi` | 1000 | testo = oggetto, numero = quantità (1..20) | Vende al mercato nero (solo `mercato` entro 4,5 m) un oggetto con `prezzo` configurato che si possiede: contanti in `AddCash` (`Mercato nero`), riga in `ledger` e `azioni`; risponde con `crim:list` |

Tutte queste richieste richiedono che il personaggio sia scelto (`session.Slot >= 0`); `inv:get`/`inv:put` in più che la borsa non sia gestita da un inventario esterno. **In cella** (`Session.Jailed`) solo `invoice:list`, `invoice:pay` e `police:info` sono ammessi: le altre rispondono "Sei in cella: puoi solo pagare le fatture". **Mentre si prepara** (`Session.CraftId` valorizzato) solo `crim:list` è ammessa: le altre rispondono "Stai preparando: aspetta che finisca". `NuiServer.Core(nome, cooldownMs, admin)` permette di girare a `ench_core` anche RPC admin (come `admin:ledger`/`admin:log`): il controllo ACE resta in `NuiServer`.

### Girate a `ench_jobs` (`RpcHost` in `JobsServer.cs`, annunciate ogni ~5 s)

| Nome | Cooldown | Testo / numero |
|---|---|---|
| `jobs:list` | 300 | — |
| `jobs:take` | 1000 | testo = id lavoro |
| `jobs:quit` | 1000 | — |
| `jobs:duty` | 1500 | — |
| `jobs:stash` | 500 | — (apre il deposito di lavoro in sede) |
| `jobs:staff` | 500 | testo = azione (`hire`, `up`, `down`), numero = id giocatore (solo il capo, giocatore vicino) |
| `ems:call` | 15000 | — (chiamata di soccorso: come `/soccorso`, avvisa i medici in turno della stessa modalità; anti-spam 30 s; errore "Nessun medico in turno" se nessuno è in servizio) |
| `ems:heal` | 1500 | numero = id giocatore (medico in turno con `rianima = si`: cura un ferito vivo entro 6 m; paga una volta ogni 5 minuti per coppia; errore se a terra, già in salute o non medico) |

`jobs:take`, `jobs:quit`, `jobs:duty`, `jobs:stash`, `jobs:staff` rispondono "Sei in cella" quando `StateBag jail` è vero.

### RPC di altre risorse

Qualsiasi risorsa C# che vuole rispondere alla NUI senza toccare `ench_nui` crea un `RpcHost` (`src/Shared/Server/RpcHost.cs`), registra `Add(nome, cooldownMs, run)` e chiama `Announce()` ogni pochi secondi. Le richieste di casa non si possono sostituire (`NuiServer`: `_rpc.TryGetValue(name, out old) && !old.External`). Esempio completa: `JobsServer`.

## App del telefono e notifiche (M1.4)

Un modo solo per aggiungere app al telefono e notifiche alla NUI, senza toccare `ench_nui`:

1. **Registrare l'app** (solo lato server): `exports.ench_core:RegisterPhoneApp(id, nome, icona, colore, rpc, modalità)`. `id` = `[a-z0-9_]{1,24}`, `nome` 1–32 caratteri (niente `|` né `;`), `icona`/`colore` = token `[a-z0-9_-]` (riserve `phone`/`slate`; il web le mappa sulle icone e palette di `Phone.tsx`), `rpc` = `dominio:azione` in minuscolo (stessa forma delle RPC NUI), `modalità` = elenco separato da virgole (es. `rpfull,rpsemi`; vuoto = in tutte). L'app è salvata in KVP `phone:<id>` e pubblicata in GlobalState `ench_phone_apps` come JSON `[{"id","label","icon","color","rpc","modes"}]`; `UnregisterPhoneApp(id)` la toglie.
2. **La sua RPC** va messa in whitelist con `RpcHost.Add(rpc, cooldownMs, run)` e `Announce()` (o in `NuiServer`), altrimenti la chiamata risponde "Richiesta sconosciuta".
3. **Il telefono** legge `phone:apps` (RPC in whitelist, cooldown 500 ms), mostra le app filtrate per modalità e, al tocco, chiama `fetchRpc(rpc)`. La risposta generica è un oggetto JSON `{ "title"?: "...", "text"?: "...", "rows"?: [ { "label": "...", "value": "..." } ] }`; se manca tutto compare "Nessun dato". Per una schermata dedicata l'app va aggiunta in `web/src/modules/phone/Phone.tsx` (M7).
4. **Notifiche**: dal C# server `Ui.Notify(Players[id], kind, text)`; da altri script `exports.ench_core:Notify(id, kind, text)` (tipi `info`, `ok`, `warn`, `error`, `money`, testo max 240). Arrivano alla NUI come `action: "notify"` già esistente: nessuna nuova RPC né callback.

Limiti: al massimo 32 app registrate; la chiave `phone:<id>` resta finché non si chiama `UnregisterPhoneApp`.

## State Bag e Global State

State Bag del giocatore (scritte **solo dal server**, replicate al client; il client le legge senza chiedere):

| Chiave | Tipo | Chi la scrive |
|---|---|---|
| `cash`, `bank` | int | `ench_core` (`PublishBags`) |
| `gamemode` | string (`lobby`, `arena`, `drift`, `rpfull`, `rpsemi`, ...) | `ench_core` |
| `charname` | string | `ench_core` |
| `kills`, `deaths`, `xp`, `wins`, `drift` | int | `ench_core` |
| `food`, `water` | int 0..100 | `ench_core` (`PublishNeeds`) |
| `job` | string (id lavoro, `""` = nessuno) | `ench_core` |
| `jobgrade` | int | `ench_core` |
| `jobdone` | int | `ench_core` |
| `duty` | bool | `ench_core` / `ench_jobs` |
| `jail` | bool | `ench_core` (in cella, M4) |
| `adminperms` | string (`*` = tutti, elenco separato da virgola, `""` = nessuno) | `ench_core` (permessi dello staff, `StaffEntry` in `staff:<licenza>`; letti da tutte le risorse con `Perms.Has`) |
| `msgunread` | int | `ench_core` (messaggi non letti, badge telefono; M7) |
| `noticesunread` | int | `ench_core` (notifiche non lette del centro notifiche; M7) |

Global State:

| Chiave | Formato |
|---|---|
| `ench_modes` | JSON: elenco modalità registrate `{id, label, desc, max, players, ...}` (vedi `ServerMain.cs` `OnRegister`/`PublishModes`) |
| `ench_boards` | JSON `{xp:[], kills:[], wins:[], drift:[]}` |
| `ench_jobs` | `lavoro|nome|icona|colore|x,y,z,dir|rianima;...` (`*` = centro impiego) |
| `ench_jobroles` | `lavoro|aperto(1/0)|ultimo grado|grado1~grado2~...|cassa(1/0)|grado cassa|stipendio(1/0)|secondi stipendio|nome|polizia(1/0);...` (ruoli e regole dei lavori da `lavori.cfg`; i campi dopo il quarto sono facoltativi con riserve: cassa sì, grado cassa = ultimo, stipendio sì, 600 s, nome vuoto, polizia no; il lavoro è "capo" solo se `aperto = 0` e grado = ultimo; per la cassa vale `grado >= grado cassa`; `polizia = 1` dal flag `poteri = polizia`, M4) |
| `ench_phone_apps` | JSON `[{id, label, icon, color, rpc, modes}]` (app del telefono registrate con `RegisterPhoneApp`) |
| `ench_showroom` | `modello|scritta|x,y,z,dir|colore1|colore2;...`: auto esposte, lette da `ShowroomClient` |
| `ench_garages` | `tipo|id|nome|x,y,z,dir|valore;...`: `garage` (posti), `sequestro` (costo di uscita), `concessionario` (0). Letto da `RpClient` per i blip in mappa e usato da `ench_core` per distanze e tariffe |
| `ench_shops` | stringa con i punti negozio (usata anche da `ench_core` per la distanza) |
| `ench_deposits` | stringa con i punti deposito personale |
| `ench_cloth` | stringa con i punti dei negozi di abbigliamento (`x,y,z` separati da `;`, da `citta.txt`; M5) |
| `ench_armories` | stringa con i punti delle armerie (`x,y,z` separati da `;`, da `citta.txt`; M5) |
| `ench_houses` | `id\|nome\|x,y,z;...`: porte delle case (da `data/case.txt`; M6, letto da `RpClient` per blip e tasto E) |
| `ench_activity` | `id\|tipo\|nome\|x,y,z;...`: punti di raccolta, stazioni e mercato nero (da `data/attivita.txt`; M8, letto da `RpClient` per blip e tasto E) |
| `ench_screens` | stringa con i maxischermi piazzati |

## Messaggi NUI (server/client → pagina web)

Inviati con `Ui.Push` / `SendNuiMessage` (JSON con campo `action`) e ascoltati in `web/src/bridge.ts` con il **solo** listener globale `onNuiMessage`:

| `action` | Contenuto |
|---|---|
| `setMenu` | `{menu}` (apre/chiude una schermata: `modes`, `rp`, `phone`, `inventory`, `shop`, `cloth`, `armory`, `casa`, `attivita`, `admin`, `chat`, `pause`, ...) |
| `hud`, `hudVisible`, `stats` | valori HUD e statistiche del personaggio |
| `settings`, `fps` | impostazioni del menu di pausa `{boost, lod, showFps, fps, hud, view, voice}` e fotogrammi al secondo |
| `padDevice` | `{on, only}`: controller in uso, "Pad friendly" scelto |
| `match` | stato partita (null = nessuna) |
| `notify` | `{kind, text}` (`info`, `ok`, `warn`, `error`, `money`) |
| `kill` | riga kill feed |
| `announce` | `{title, sub, ms, kind}` (`info`, `enter`, `win`, `lose`, `record`, `level`) |
| `xp` | `{amount, why}` |
| `welcome`, `death`, `spawned` | schermate di ingresso/morte |
| `drift` | punteggio drift attivo |
| `chat`, `chatClear`, `chatHint` | chat e suggerimenti comandi |
| `lookLimits`, `gotItem`, `quickUse` | creatore personaggio (`lookLimits` = `{sex, look, max}`), notifica oggetto, uso rapido (tasto 1–5) |

Chiamate `fetchNui` della pagina (callback C# lato client in `src/ench_nui/Client/NuiClient.cs`, strict mode attivo): `ready`, `rpc`, `close`, `open`, `pause` (azione `quit`/...), `look`, `camera`, `turn`, `screens`, `command`, `setting` (`{key, value}`: `boost`, `lod`, `fps`, `hud`, `view`, `voice`, `voiceReset`, `pad`), `pauseCamera` (`{view, ms, dof}`). In `web/src/lib/nui.ts` un 403 in strict mode **non lancia**: va controllato `response.ok`.

## Export e avvisi pubblici

Sintassi e firma di ogni export (`GetPlayer`, `AddMoney`, `GetMoney`, `AddMoney`/`RemoveMoney`/`SetMoney` con `society:<lavoro>`, `GetSocietyMoney`, `HasJob`/`HasGrade`/`IsBoss`/`OnDuty`/`IsAdmin`, `Notify`, `RegisterPhoneApp`, `GetLedger`/`GetActions`, `GetVehicles`/`GetVehicle`/`GetGarages`, `CreateInvoice`/`GetInvoice`/`GetInvoices`/`PayInvoice`, `BanLicense`/`UnbanLicense`/`GetBan`/`GetBans`/`GetAccessLog`/`GetRecentCharacters`/`GetReports`, `AddItem`, `OpenStash`, `RegisterItem`, ...) e di ogni avviso (`nexo:playerLoaded`, `nexo:moneyChanged`, `nexo:stashMoved`, `nexo:useItem`, `nexo:vehicle*`, `nexo:invoice*`, `nexo:reportCreated`, ...) sono documentati in `FRAMEWORK.md`. Regola: **solo dal server**; `ServerMain.Api.cs` incapsula gli export in un `Gate` che scarta le chiamate con `src` valorizzato (client). Le compatibilità (`ench_bridge`) usano solo questi export. In `nexo:moneyChanged(id, conto, differenza, adesso, motivo)` il conto può essere `cash`, `bank` o `society:<lavoro>` (in quel caso `id` è il giocatore che ha causato il movimento, `0` se nessuno). Gli avvisi veicolo (`nexo:vehicleBought`, `Sold`, `Summoned`, `Parked`, `Impounded`, `Released`) portano id giocatore, targa, modello e, dove serve, prezzo/rimborso/tariffa; `nexo:vehicleImpounded` aggiunge il motivo (`distrutta`/`abbandonata`). Gli avvisi fattura sono `nexo:invoiceCreated(idGiocatore, idFattura, codiceDebitore, lavoroEmittente, importo, motivo, scadenza)` (id 0 se il debitore è offline) e `nexo:invoicePaid(idGiocatore, idFattura, codiceDebitore, lavoroEmittente, importo)`. Gli avvisi moderazione sono `nexo:reportCreated(idGiocatore, idSegnalazione, codiceSegnalante, testo)`. Gli avvisi di giustizia/EMS (M4) sono `nexo:playerJailed(id, secondi, motivo, idAgente)` (idAgente 0 = sistema), `nexo:playerReleased(id, motivo, idAutore)` (`fine pena`, `scarcerazione anticipata`, `scarcera admin`, `disconnesso`; idAutore 0 = automatico/sistema) e `nexo:playerRevived(id, idMedico)`; export `IsPolice(id)` e `GetJail(id)`. L'avviso del telefono (M7) è `nexo:phoneCall(codiceChiamante, codiceChiamato, nomeChiamante)`: solo lo squillo per una risorsa voce esterna (nessun testo di messaggi è mai pubblico).
