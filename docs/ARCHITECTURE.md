# Architettura

NEXO è un server **FiveM Legacy** il cui framework è scritto interamente in **C# su Mono (`.NET Framework 4.5.2`, C# 12)**, con l'interfaccia in **React 19 + Svelte 5 + Tailwind 4 + Vite 8** (cartella `web/`). Non ci sono framework di terze parti (ESX, QBCore, Qbox): la compatibilità con quegli script è un livello di ponti Lua nostro (`server-data/resources/[compat]`), spento di default.

## Principi

1. **Il server decide tutto.** Client e NUI chiedono e mostrano; il server valida (posizione, distanza, tempo, permessi, pesi, soldi) e risponde con lo stato vero.
2. **Regole pure in `src/Logic/`.** Nessuna dipendenza da FiveM: compilano su `net452` per Legacy e su `net10.0` per `test/logic`, quindi restano valide per il passaggio a Enhanced.
3. **Eventi sicuri per costruzione.** In Legacy il runtime C# cancella per sempre un gestore che lancia un'eccezione; per questo si registra solo con `On.Event` / `OnServer.Net` / `OnServer.Local` / `OnServer.Game` e gli eventi interni portano un token segreto.
4. **Dati nel KVP di FiveM.** Nessun database obbligatorio; chi usa script esterni può accendere MariaDB via `oxmysql` (`COMPATIBILITA.md`).

## Mappa del repository

| Percorso | Contenuto |
|---|---|
| `src/Logic/` | Regole pure: `Items` (oggetti, pesi, borse), `Jobs` (lettura `lavori.cfg`, paghe, turni, cassa/stipendi), `Level` (XP), `Look` (aspetto, 69 valori), `Stash` (depositi/bauli), `Wear` (usura, JSON), `Accounts` (conti cash/bank/society), `Ledger` (registro movimenti), `Actions` (registro azioni), `Roles` (ruoli, permessi e regole cassa), `PhoneApps` (app del telefono), `Vehicles` (catalogo concessionario, garage/sequestri, veicolo di proprietà, targhe, rivendita), `Invoices` (fatture/multe: formato, stati, scadenze, indice), `Moderation` (ban con scadenza, segnalazioni, storico accessi, ultimi personaggi, formati KVP), `Justice` (M4: durata e limiti del carcere, scarcerazione anticipata, limiti multe, armi di servizio), `Clothing` (M5: tipi di capo derivati da Look, prezzi del negozio di abbigliamento, differenze per il completo), `Armory` (M5: catalogo armeria, porto d'armi), `Houses` (M6: catalogo case, contratto affitto/proprietà, scadenze e rinnovo), `Phone` (M7: messaggi, rubrica, centro notifiche, antispam), `Crime` (M8: punti attività, ricette, raccolta con cooldown/tetto, regole di preparazione), `Json`, `Ini`, `Ev` (nomi di eventi e State Bag) |
| `src/Shared/` | `On.cs` (registrazione eventi a prova di eccezione + `Args`), `Server/OnServer.cs`, `Server/Token.cs`, `Server/RpcHost.cs`, `Server/Ui.cs`, `Server/Garage.cs` (auto create solo dal server, temporanee o di proprietà con targa e colori), `Server/Audit.cs` (registro azioni condiviso), `Server/Perms.cs` (permessi e gradi) |
| `src/ShModes/` | `ModeBase` e `FfaMode`: base delle modalità PvP |
| `src/ench_core/` | `Server/ServerMain*.cs` (partial class: personaggi, inventario, negozi, stash, usura, lavori, soldi, progressi, API, `Framework` per conti società/registri/app telefono/misura KVP, `Vehicles` per veicoli di proprietà/garage/sequestro, `Economy` per cassa del lavoro e fatture, `Moderation` per ban/accessi/segnalazioni, `Justice` per polizia/arresto/carcere/multe, `Shop` per negozio generale, abbigliamento con anteprima e armeria, `Houses` per abitazioni/affitto/acquisto/armadio, `Phone` per messaggi/rubrica/notifiche/squillo, `Crime` per raccolta/preparazione/mercato nero) e `Client/ClientMain*.cs` |
| `src/ench_nui/` | `Server/NuiServer.cs` (gateway RPC), `Server/ScreenServer.cs` (maxischermi), `Client/NuiClient.cs`, `Client/ScreenClient.cs` |
| `web/loading/` | Sorgenti Svelte della schermata di caricamento (`ench_loading`), nessun C# |
| `src/ench_rp/`, `src/ench_jobs/` | Modalità RP e lavori |
| `src/ench_arena/`, `ench_gungame/`, `ench_duel/`, `ench_drift/`, `ench_gangwar/` | Modalità PvP |
| `web/` | Sorgenti NUI: `web/src/modules/...` (React + 3 moduli Svelte: chat, pausa, lavori), `web/loading/` (Svelte), `web/screen/` (maxischermi, Svelte), `web/schermi/` (schermi animati della Cyber Bar: ingressi, cabinato arcade e loghi, Svelte), `web/src/dev/` (anteprima) |
| `src/ench_arena/`, `ench_gungame/`, `ench_duel/`, `ench_pvp/`, `ench_pvpsquadre/`, `ench_drift/`, `ench_gangwar/` | Modalità PvP |
| `server-data/` | `server.cfg`, `compat.cfg`, `secrets.cfg.example`, `resources/[nexo]` (una cartella per risorsa, con `fxmanifest.lua`, `dist/`, `data/`), `resources/[compat]` e `resources/[esempio]/esempio_nexo/` (risorsa di esempio spenta di serie) |
| `test/` | `logic/` (.NET 10), `sim/` (stub CitizenFX + `Sim.exe` + `Load.cs`), `lua/` (FiveM finto in Lua 5.4), `load.ps1` (carico), `run.sh` |
| `docs/` | Documentazione (vedi `AGENTS.md`), con le guide per autori esterni in `docs/templates/` |

## Build

- `src/Directory.Build.props`: `net452`, `LangVersion 12`, `TreatWarningsAsErrors`, build deterministico, niente informazioni assembly generate.
- `src/Side.props` (importato da ogni `.csproj`): nome assembly `$(Res).$(Side).net` (FiveM carica solo `.net.dll`), output direttamente in `server-data/resources/[nexo]/$(Res)/dist/`, e include automaticamente `*.cs` della cartella + `Logic/*.cs` + `Shared/*.cs` (+ `Shared/Server/*.cs` lato server). Pacchetti: `CitizenFX.Core.Client|Server 1.0.26803` (`ExcludeAssets="runtime"`: il gioco fornisce la sua copia) e `Microsoft.NETFramework.ReferenceAssemblies 1.0.3`.
- Progetti di partenza (più quelli arrivati da ENCH 2: `ench_aimlab`, `ench_rush`, `ench_ipower`, `ench_extraction`, `ench_royale`, `ench_zombie`, `ench_radio`, `ench_camera`, `ench_sport`, `ench_gta1`): 9 server (`ench_core`, `ench_nui`, `ench_jobs`, `ench_rp`, `ench_arena`, `ench_gungame`, `ench_duel`, `ench_drift`, `ench_gangwar`) e 6 client (`ench_core`, `ench_nui`, `ench_jobs`, `ench_rp`, `ench_drift`, `ench_gangwar`).
- `web/`: `npm run build` = `tsc -b` + tre build Vite:
  - `ench_nui/ui` (NUI principale, target `chrome103`),
  - `ench_nui/ui/screen` (maxischermi),
  - `ench_loading/ui` (schermata di caricamento).
  `npm run preview:build` produce `preview/` con dati finti e barra scene (`web/src/dev/`).
- `build.ps1` (Windows) e `build.sh` (Linux) fanno entrambe le cose. I file generati (`dist/*.dll`, `ui/**`) fanno parte della release e vanno rigenerati con la build, mai modificati a mano.

## Risorse

| Risorsa | Ruolo | Note |
|---|---|---|
| `ench_core` | Cuore: sessioni legate alla license, ban per licenza, storico accessi e ultimi personaggi, segnalazioni, fino a 3 personaggi per account, soldi (cash/bank/society), cassa del lavoro e fatture/multe, inventario, negozi/abbigliamento/armeria, case (affitto/acquisto, istanza dedicata, armadio), XP/livelli/classifiche, fame/sete, lavori (dati), depositi/bauli/cruscotto, usura, registri movimenti/azioni, app del telefono, veicoli di proprietà/garage/sequestro, polizia/arresto/carcere (istanza dedicata, timer, scarcerazione), salvataggio KVP, export pubblici | Sempre attiva; `fxmanifest` carica client + server; dati in `data/veicoli.txt`, `data/garage.txt`, `data/armeria.txt`, `data/abbigliamento.txt`, `data/case.txt` |
| `ench_nui` | Tutte le schermate (HUD, F5 modalità, F4 RP, F3 telefono, inventario, admin F10, chat, pausa) + gateway RPC + maxischermi | `ui_page 'ui/index.html'`, `nui_callback_strict_mode 'true'` |
| `ench_loading` | Schermata di caricamento Svelte; si chiude da sola quando il gioco ha finito di caricare (senza `loadscreen_manual_shutdown`, che con FiveM b3889 lasciava `Loading game (2%)` sopra il gioco) | Si può togliere |
| `ench_rp` | Full RP (istanza 0) e Semi RP (istanza 610): morte/ospedale, negozi, abbigliamento, armerie, depositi personali, noleggio, posizione salvata | `data/citta.txt` (punti pubblicati in GlobalState e usati da blip/tasto E in `RpClient`) |
| `ench_jobs` | Lavori RP: corriere, netturbino, tassista, meccanico, medico, polizia; turni, tappe, paghe con intervallo configurabile, deposito di lavoro, assunzioni, armi/armatura di servizio (polizia), chiamata di soccorso (`/soccorso`), cura e rianimazione; pubblica ruoli e regole (`ench_jobroles`: permessi, cassa, grado cassa, stipendio, flag polizia) | Tutto in `config/lavori.cfg`; RPC via `RpcHost` |
| `ench_arena`, `ench_gungame`, `ench_duel`, `ench_drift`, `ench_gangwar` | Modalità PvP (ereditano `ModeBase`/`FfaMode`) | Si spengono commentando la riga `ensure` in `server.cfg` |
| `ench_arena`, `ench_gungame`, `ench_duel`, `ench_pvp`, `ench_pvpsquadre`, `ench_drift`, `ench_gangwar` | Modalità PvP (ereditano `ModeBase`/`FfaMode`) | Si spengono commentando la riga `ensure` in `server.cfg` |
| `ench_camera` | Telecamere per arma e veicolo, prima persona; sezioni salvate in KVP e modificate da F10 una alla volta (`Visuals.With`) | Si mette in pausa con `ench_nui:client:view` |
| `ench_sport`, `ench_gta1` | Calcio (bucket 800) e vista dall'alto (bucket 1400) | Il pallone lo muove il server |
| `nexo_telefono`, `nexo_sporgenza` | Lua, solo client più uno state bag: telefono tenuto in mano con lo schermo vero (render target) e sporgenza Q / E in Arena; usano gli agganci di `ench_nui` | `config.lua`; modello 3D originale, sorgenti in `tools/telefono-3d`; prove in `test/lua/moduli.lua` |
| `moduli.cfg` | Le risorse di chi gestisce il server, una riga `ensure` ciascuna | Gli aggiornamenti non lo toccano |
| `ench_vinewood` | Insegna, Lua, facoltativa | GPL-3.0 |
| `ench_bridge`, `es_extended`, `qb-core`, `qbx_core` (`[compat]`) | Ponti Lua per script ESX/QBCore/Qbox, database (`oxmysql`), inventari esterni; copia solo andata dei veicoli NEXO in `owned_vehicles`/`player_vehicles` | Spenti di default (`exec compat.cfg` commentato) |

Ordine in `server.cfg`: `ench_loading` → `ench_core` → `ench_nui` → (eventuale `compat.cfg`, prima delle modalità) → modalità e `ench_rp` → `ench_jobs`.

## Flusso di gioco

1. **Ingresso**: il client invia `Ev.Ready` (`ench_core:server:ready`). `ench_core` lega la sessione alla **license** (gli id di gioco vengono riusati, la license no; stesso account due volte = rifiutato) e manda il giocatore nella **stanza personaggi** con routing bucket `10000 + id` (`StudioBucket + s.Id`), dove è da solo. `ench_loading` si chiude da sola quando il gioco ha finito di caricare (senza `loadscreen_manual_shutdown`: con FiveM b3889 lasciava `Loading game (2%)` sopra il gioco).
2. **Personaggi**: la NUI chiama `char:list`, `char:create`, `char:play`, `char:delete`, `char:look`, `char:edit`, `char:switch` e `char:skin`. Al primo accesso si crea il personaggio (nome, cognome, aspetto). Solo dopo `char:play` esiste una sessione di gioco (`Session.Slot >= 0`): prima di allora modalità, borsa e soldi sono negati. Dalla lobby, `/skin` in chat riapre il creatore completo sul personaggio attuale (`char:skin` salva nome, cognome, corpo e aspetto sullo stesso personaggio).
3. **Lobby**: bucket `500`. Il personaggio compare a `ench_lobby_spawn`; il client invia `Ev.Spawned`. Fame e sete scendono qui, in Drift e in RP (non nelle partite).
4. **Scelta modalità**: la NUI chiama `modes:set` → `ench_nui` gira `Ev.LSetMode` con token → `ench_core` valida, cambia routing bucket, aggiorna `StateBag.gamemode`, manda `Ev.LEnter` alla modalità e `Ev.CMode`/`Ev.CLoadout`/`Ev.CFreeze` al client.
5. **Modalità**: si registra al core ogni 5 secondi con `Ev.LRegister` (id, risorsa, etichette, bucket, capienza, `killPays`, istanza). `ench_core` pubblica l'elenco in GlobalState `ench_modes`; il menu F5 si popola da lì: una modalità spenta non compare. Se una risorsa si ferma (`onResourceStop`), chi c'è dentro torna in lobby.
6. **In gioco**: il client segnala `Ev.Died` (vittima dichiara l'uccisore) e, per il Drift, i punteggi; il server valida partita, distanza, tempo e tetto orario dei premi, aggiorna XP/classifiche, paga e fa rinascere/rientrare (`Ev.LSpawn`, `Ev.LPay`, `Ev.LXp`, `Ev.LKilled`...).
7. **RP**: entrare in Full RP o Semi RP porta il giocatore nella città corrispondente (bucket 0 o 610) e lo annuncia agli altri script (`nexo:playerLoaded`); tornare in lobby genera `nexo:playerUnloaded`. La posizione in città è salvata per modalità. I lavori sono attivi solo nell'RP.
8. **Veicoli di proprietà (RP)**: dal telefono si compra al Concessionario (`dealer:list`/`dealer:buy`, catalogo `data/veicoli.txt`, controllo soldi e posti/garage) e si gestisce il Garage (`garage:list`/`summon`/`park`/`sell`/`release`, punti in `data/garage.txt`). Un solo veicolo fuori per personaggio; spawn solo server con targa e colori suoi; distruzione/abbandono portano al sequestro (tariffa del punto più vicino o `ench_impound_fee`) e si libera pagando. I punti garage/sequestri/concessionari sono in GlobalState `ench_garages` per i blip.
9. **Società, cassa e fatture (RP)**: l'app Lavori mostra la cassa del proprio lavoro (`society:info`/`deposit`/`withdraw`): il dipendente in turno versa, il grado `>= grado_cassa` vede saldo e movimenti, preleva in banca ed emette fatture verso un giocatore vicino. Le fatture si vedono e si pagano dall'app Fatture del telefono (`invoice:list`/`pay`), una sola volta, contanti poi banca, con accredito alla cassa del lavoro emittente; gli script possono emettere/pagare con gli export `CreateInvoice`/`PayInvoice`. Gli stipendi automatici di `ench_jobs` seguono `stipendio`/`stipendi_ogni`.
10. **Moderazione (M9)**: all'ingresso (`OnReady`) il controllo del ban per licenza avviene prima di creare la sessione; ogni tentativo (ok, bannato, rifiutato) finisce in `access`, e quando un personaggio viene scelto si aggiorna `recent_chars`. `/report <testo>` in chat passa da `NuiServer` a `ench_core`, che salva `report:<id>` e avvisa gli admin; il pannello F10 legge ban, segnalazioni, accessi e personaggi. I ban scaduti si rimuovono all'ingresso e ogni 60 s.
11. **Polizia, carcere ed EMS (M4, RP)**: l'app Polizia (`police:info`/`arrest`/`release`/`fine`) è per gli agenti in turno con `poteri = polizia` entro 6 m; l'arresto porta il giocatore in un'istanza dedicata (`bucket 8000 + id`) al punto `ench_jail_spot`, chiude borsa/turno e toglie le armi impugnate; timer nel tick di `SecondTick` con rilascio automatico (`nexo:playerReleased`), scarcerazione anticipata solo con grado superiore o admin (`scarcera <id>`). In cella solo fatture e info carcere; il client è ammanettato e bloccato (`Ev.CJail`). Le multe sono fatture M3 emesse dalla polizia. EMS: `/soccorso`/`ems:call` avvisa i medici in turno, `ems:heal` cura un ferito vivo vicino, la rianimazione (`ench_jobs:server:revive`) emette `nexo:playerRevived`.
12. **Negozi, abbigliamento e armerie (M5, RP)**: i punti `abbigliamento` e `armeria` in `citta.txt` diventano blip e marker (tasto E come i negozi). Abbigliamento (`cloth:list`/`buy`/`buyAll`): anteprima dal vivo sul ped (`clothPreview`/`previewLook`/`clothEnd`), capo singolo o completo (somma dei capi cambiati, il viso non conta), `Look` aggiornato e salvato in `char v4`; il negozio generale non vende più armi/kit in RP. Armeria (`armory:list`/`buy`): catalogo e prezzi in `data/armeria.txt`, porto d'armi con `ench_gun_license` legato a `poteri = polizia`. Nuovi oggetti: `bandage`, `smg`+`ammo_smg`, `shotgun`+`ammo_shotgun`.
13. **Abitazioni (M6, RP)**: le porte delle case (`data/case.txt`) sono blip e marker (tasto E apre il pannello `casa`; lo stesso contenuto è nell'app **Casa** del telefono). `casa:affitta`/`casa:compra` creano il contratto `house:<cid>` (un personaggio ha una casa, una casa ha un inquilino); `casa:entra` (dalla porta) porta in un'istanza dedicata (`bucket 20000 + indice`), `casa:armadio` apre il deposito `casa:<cid>` (mai svuotato), `casa:esci` riporta alla porta; morte, cambio modalità e disconnessione fanno uscire dall'istanza. Gli affitti scaduti si chiudono da soli (`casa:fine`, pulizia ogni 10 s e controllo sugli accessi).
14. **Telefono (M7)**: il numero di un personaggio è il suo codice (`Cid`); l'app **Messaggi** (`msg:inbox`/`chat`/`send`) usa lo storico KVP `messages:<cid>` per mittente e destinatario (anche offline; antispam 1,5 s e 20 al minuto), l'app **Rubrica** (`contact:list`/`add`/`remove`) salva fino a 50 contatti in `contacts:<cid>`; il **centro notifiche** (`phone:notices`/`noticesRead`, KVP `notices:<cid>`) raccoglie messaggi, squilli, fatture, stipendi, sequestri, fine affitto e l'export `Notify`; i non letti stanno nelle State Bag `msgunread`/`noticesunread` e nei badge delle app. Le chiamate (`phone:call`) sono solo uno squillo con avviso `nexo:phoneCall` per una risorsa voce esterna.
15. **Uscita**: `playerDropped` chiude la sessione, salva e pulisce i rate-limit; un veicolo di proprietà lasciato fuori torna in garage senza multa (chi invece torna in lobby restando collegato segue `ench_impound_abandoned`); per chi era in cella la pena rimasta resta in KVP `jail:<cid>` (`nexo:playerReleased` con motivo `disconnesso`) e riprende al rientro in città.

### Routing bucket

| Bucket | Uso |
|---|---|
| `500` | Lobby (`LobbyBucket`) |
| `0` | Full RP (`FullRpBucket`): è l'istanza predefinita di FiveM, dove gli script esterni creano veicoli e personaggi |
| `610` | Semi RP (`SemiRpBucket`) |
| `10000 + id` | Stanza personaggi (uno per giocatore) |
| `8000 + id` | Cella del carcere (uno per carcerato, al punto `ench_jail_spot`; M4) |
| `20000 + indice` | Casa (una per casa di `data/case.txt`, anche il giocatore è da solo salvo il proprietario; M6) |
| definito dal costruttore della modalità (es. `100` per Arena) | Modalità PvP |
| `701+` | Un bucket per ogni partita di Duello (`FirstBucket = 701`), liberato alla fine |
| `1600` + `50000+` | PvP Mappe: `1600` per l'attesa e i menu; un bucket per ogni partita (`FirstBucket = 50000`), liberato alla fine |
| `1700` + `51000+` | PvP Squadre: `1700` per l'attesa e i menu; un bucket per ogni partita (`FirstMatchBucket = 51000`), liberato alla fine |

Per ogni bucket il core imposta popolazione (traffico) e lockdown entità: `strict` di default, `relaxed` con traffico, `inactive` in RP solo con `ench_rp_lockdown "inactive"` (`compat.cfg`).

### `ModeBase` / `FfaMode`

`src/ShModes/ModeBase.cs` è la base di ogni modalità: registrazione al core, elenco giocatori, comparse, armi, premi, classifica, auto (create con `Garage`, quindi solo lato server). La modalità scrive solo le sue regole (es. `ArenaMode` sceglie i kit e vince a 25 eliminazioni; `DuelMode` gestisce coda e partite 1v1 con i propri bucket). `FfaMode` aggiunge timer di partita, zona, riscaldamento e fine partita per i tutti-contro-tutti.

## Comunicazione

| Livello | Meccanismo | Dove |
|---|---|---|
| Client → server | eventi di rete `ench_*:server:*` registrati con `OnServer.Net` (accettano solo `Player` validi, argomenti letti con `Args` che non lancia mai) | `On.cs`, `OnServer.cs`, `Ev.cs` |
| Server → client | `TriggerEvent` verso eventi `ench_*:client:*`; JSON per la NUI con `Ui.Push` (`action`, ...) | `Ui.cs`, `Ev.cs` |
| Server ↔ server | eventi locali `ench_core:l:*`, `ench_rp:l:*`, `ench_nui:l:*` con **token** come primo argomento (`Token.Get()` → `OnServer.Local`) | `Token.cs`, `OnServer.cs` |
| NUI → server | `fetch https://<risorsa>/<rpc>` → `NuiClient` → `ench_nui:server:rpc` → `NuiServer`: whitelist, cooldown per giocatore+richiesta, permesso richiesto (pubblico, qualsiasi staff, oppure un permesso in `AdminPerms.cs`: proprietario ACE `ench.admin` o State Bag `adminperms`); poi esegue in casa o gira a `ench_core` (`Ev.LRpc`) / `RpcHost` esterno (`Ev.LRpcCall`); risposta al client con `ench_nui:client:rpc` (requestId, ok, JSON) | `NuiServer.cs`, `RpcHost.cs` |
| Stato pubblico | State Bag del giocatore (`cash`, `bank`, `gamemode`, `charname`, `kills`, `deaths`, `xp`, `wins`, `drift`, `food`, `water`, `job`, `jobgrade`, `jobdone`, `duty`, `jail`, `adminperms`, `msgunread`, `noticesunread`) scritte solo dal server; GlobalState (`ench_modes`, `ench_boards`, `ench_screens`, `ench_shops`, `ench_deposits`, `ench_jobs`, `ench_jobroles`, `ench_phone_apps`, `ench_garages`, `ench_cloth`, `ench_armories`, `ench_houses`, `ench_activity`) | `Ev.cs` |
| Export e avvisi | solo lato server: `exports.ench_core:Nome(...)` passa da un gate che scarta le chiamate con `src` (client); avvisi `nexo:*` via `TriggerEvent`; export e helper comuni M1 (conti società, permessi, notifiche, app telefono, registri) in `ServerMain.Framework.cs` e `FRAMEWORK.md` | `ServerMain.Api.cs`, `FRAMEWORK.md` |

Dettaglio completo di nomi, argomenti e formati: `docs/PROTOCOL.md`.

## Persistenza

Tutto in KVP della risorsa `ench_core` (`GetResourceKvpString` / `SetResourceKvp*`), con scritture differite (`Save(s, false)` + `FlushResourceKvp` periodico) e salvataggio immediato dove serve.

| Chiave | Contenuto |
|---|---|
| `char:<license>:<slot>` | Personaggio (formato testuale `4|...`, vedi `docs/DATA_AND_CONFIG.md`) |
| `deleted:char:<license>:<slot>` | Copia del personaggio eliminato finché non se ne elimina un altro nello stesso posto |
| `stash:<id>` | Contenitore (`1|posti|grammi|nome|oggetti`). Id: `cid:PERSONAGGIO` (deposito personale), `job:LAVORO`, `veh:TARGA` (baule), `glove:TARGA` (cruscotto), `casa:PERSONAGGIO` (armadio di casa, M6), più gli id scelti da altri script |
| `house:<cid>` | Contratto della casa (`1\|codice\|idCasa\|stato\|dal\|fino`, v1; `rented`/`owned`; M6) |
| `messages:<cid>` | Storico messaggi del personaggio (`1\|seq\|numero;seq\|quando\|da\|a\|letto\|testo;...`, v1; tetto `ench_msg_cap`, rotazione; M7) |
| `contacts:<cid>` | Rubrica del personaggio (`1\|numero;codice\|nome;...`, v1; max 50; M7) |
| `notices:<cid>` | Centro notifiche del personaggio (`1\|seq\|numero;seq\|quando\|tipo\|letta\|testo;...`, v1; tetto `ench_notice_cap`, rotazione; M7) |
| `account:society:<lavoro>` | Conto società del lavoro (`1\|saldo`, v1; saldo 0 = chiave cancellata) |
| `ledger` | Registro movimenti di denaro (`1\|seq\|numero\|voci`, v1; tetto `ench_ledger_cap`, rotazione) |
| `actions` | Registro azioni/moderazione (`1\|seq\|numero\|voci`, v1; tetto `ench_log_cap`, rotazione) |
| `phone:<id>` | App del telefono registrata (`1\|id\|nome\|icona\|colore\|rpc\|modalità`, v1; max 32) |
| `veh:<TARGA>` | Veicolo di proprietà (`1\|targa\|modello\|proprietario\|stato\|garage\|colore1\|colore2\|acquisto\|motivo\|prezzo\|tariffa`, v1; stati `parked`/`out`/`impounded`; venduto = chiave cancellata) |
| `vehicles:<cid>` | Indice per personaggio delle targhe possedute (`1\|targa;targa;...`, v1) |
| `invoice:<id>` | Fattura/multa (`1\|id\|debitore\|lavoroEmittente\|emittente\|importo\|motivo\|creata\|scadenza\|stato\|pagataIl\|pagataDa`, v1; stato `open`/`paid`, `expired` calcolato) |
| `invoices:<cid>` | Indice delle fatture del debitore (`1\|id;id;...`, v1) |
| `ban:<licenza>` | Ban per licenza (`1\|licenza\|motivo\|creato\|scadenza\|admin`, v1; scadenza 0 = permanente; scaduto = rimosso) |
| `allow:<id>` | Persone approvate (`1\|id\|nome\|creato\|da`, v1), usate con `ench_access_list 1` |
| `access` | Storico accessi (`1\|seq\|count\|...`, v1; tetto `ench_access_cap`, rotazione) |
| `recent_chars` | Ultimi personaggi giocati (`1\|seq\|count\|...`, v1; tetto 200, rotazione) |
| `report:<id>` | Segnalazione `/report` (`1\|id\|...`, v1; stato `open`/`closed`) |
| `screens_off` (KVP del client) | Preferenza locale maxischermi |
| `ench_core/data/backup-<giorno>.txt` | Copia leggibile di personaggi, depositi (compresi gli armadi `stash:casa:`), conti società, app del telefono, veicoli (`veh:`, `vehicles:`), fatture (`invoice:`, `invoices:`), moderazione (`ban:`, `report:`, `access`, `recent_chars`), case (`house:`), telefono (`messages:`, `contacts:`, `notices:`), registri `ledger`/`actions`, 7 file a rotazione (uno per giorno della settimana), riscritta da `Backup()` (comando `salva`) |

I bauli/cruscotti delle auto create da garage o concessionari si salvano con la targa; noleggi, mezzi di lavoro e traffico sono temporanei (`Stash.Temporary`, non salvati). Dettagli e formati: `docs/DATA_AND_CONFIG.md`.

## Web (NUI)

- `web/index.html` → `web/src/main.tsx`: un unico listener `message` (`onNuiMessage`) smistato per `action`; `web/src/bridge.ts` traduce i messaggi del server negli store degli store (`store/ui.ts`, `store/hud.ts`) e chiama le RPC con `fetchRpc` (`lib/nui.ts`, che in strict mode controlla `response.ok`).
- Moduli React: personaggi, creatore, HUD, momenti, inventario, negozi, telefono (con app interne Messaggi, Rubrica, Notifiche, Banca, Garage, Concessionario, Fatture, Lavoro, Polizia, Soccorso, Casa, Noleggio, Impostazioni, ... e app esterne da `phone:apps`, con badge dei non letti), negozio (`Shop`), abbigliamento con anteprima (`Cloth`), armeria (`Armory`), casa (`Casa` + `CasaPanel` condiviso col telefono), attività (`Attivita`), admin (schede Giocatori, Ban, Segnalazioni, Accessi, Personaggi), modalità, RP, maxischermi. Moduli **Svelte**: `chat/Chat.svelte`, `pause/Pause.svelte`, `jobs/Jobs.svelte` (elenco lavori, menu capo, cassa, colleghi online, emissione fatture); la schermata di caricamento e i maxischermi sono Svelte a parte.
- `web/src/dev/` + `PreviewBar.tsx` + `mocks.ts`: anteprima nel browser senza FiveM (`npm run dev`, `npm run preview:build`); non entra nel pacchetto di gioco.
- Target Chromium `chrome103` (FiveM Legacy): evitare funzionalità CSS/JS più recenti; niente sfocature pesanti (vedi `LEGGIMI.md`).
- I tipi e i testi di oggetti/livelli/aspetto sono **duplicati** tra C# e TypeScript: vedi i mirror in `docs/CONVENTIONS.md`.

## Compatibilità (`[compat]`)

`ench_bridge` (Lua) + `es_extended`, `qb-core`, `qbx_core`: tutti figli di `ench_core`, usano solo gli export pubblici e si attivano con `exec compat.cfg` in `server.cfg`. Il giocatore "esiste" per quegli script solo quando è in Full RP o Semi RP (`nexo:playerLoaded`/`nexo:playerUnloaded`). `ench_inventory "auto"` sceglie il primo inventario esterno acceso; altrimenti gestisce NEXO. Con il database collegato, `ench_bridge/server/veicoli.lua` copia solo andata i veicoli NEXO in `owned_vehicles` e `player_vehicles` (all'ingresso e a ogni evento `nexo:vehicle*`). Stato e limiti: `COMPATIBILITA.md`. Un inventario esterno scrive la convar `ench_inventory_active`, letta da core e NUI.

## Verso FiveM Enhanced

Restano uguali `web/`, `src/Logic/`, i file `.cfg`/`.txt`/`.json`. Da adattare a .NET 10: eventi, tick e chiamate native in `src/Shared`, `src/ShModes` e `src/ench_*/{Client,Server}`; da riconvertire il KVP; da riprovare in gioco i ponti Lua e gli export C# tra risorse; mappe/veicoli in `stream_enhanced`. Elenco completo in `FRAMEWORK.md`.

## Dove sta ogni regola

| Se cerchi... | Guarda |
|---|---|
| prezzi, pesi, effetti oggetti | `src/Logic/Items.cs` (+ testi in `web/src/lib/items.ts`) |
| XP, livelli, classifiche | `src/Logic/Level.cs`, `src/ench_core/Server/ServerMain.Progress.cs` |
| lavori, tappe, paghe, promozioni | `src/Logic/Jobs.cs` + `ench_jobs/config/lavori.cfg` |
| spostamenti borsa/depositi/bauli | `src/Logic/Stash.cs`; permessi e distanze in `ServerMain.Stash.cs` |
| usura armi | `src/Logic/Wear.cs`, `ServerMain.Wear.cs` |
| soldi, tetto orario, salvataggio | `ServerMain.Money.cs` |
| conti e tipi di denaro, saldi società | `src/Logic/Accounts.cs`, `ServerMain.Money.cs`, `ServerMain.Framework.cs` |
| registro movimenti, registro azioni, misura KVP | `src/Logic/Ledger.cs`, `src/Logic/Actions.cs`, `ServerMain.Framework.cs`, `src/Shared/Server/Audit.cs` |
| permessi e gradi (`HasJob`, `HasGrade`, `IsBoss`, `OnDuty`) | `src/Logic/Roles.cs`, `src/Shared/Server/Perms.cs`, `JobsServer.cs` (ruoli da `lavori.cfg`), export in `ServerMain.Framework.cs` |
| app del telefono e notifiche | `src/Logic/PhoneApps.cs`, `ServerMain.Framework.cs`, `NuiServer.cs` (`phone:apps`), `web/src/modules/phone/Phone.tsx` |
| veicoli di proprietà, garage e sequestro | `src/Logic/Vehicles.cs`, `ServerMain.Vehicles.cs`, `src/Shared/Server/Garage.cs`, `server-data/resources/[nexo]/ench_core/data/veicoli.txt` e `garage.txt`, blip in `ench_rp/Client/RpClient.cs`, UI in `web/src/modules/phone/Phone.tsx`, ponte in `[compat]/ench_bridge/server/{veicoli,database}.lua` |
| società, cassa del lavoro, stipendi configurabili, fatture | `src/Logic/Jobs.cs` (config), `src/Logic/Roles.cs`, `src/Logic/Invoices.cs`, `ServerMain.Economy.cs`, `JobsServer.cs`, UI in `web/src/modules/jobs/Jobs.svelte` e `web/src/modules/phone/Phone.tsx` (Fatture) |
| moderazione: ban con scadenza, accessi, ultimi personaggi, segnalazioni `/report`, pannello admin | `src/Logic/Moderation.cs`, `ServerMain.Moderation.cs`, `NuiServer.cs` (chat `/report` + RPC admin), `web/src/modules/admin/Admin.tsx`, comandi `ban`/`unban`/`bans` |
| polizia, arresto, carcere, multe, EMS | `src/Logic/Justice.cs`, `src/Logic/Jobs.cs` (`poteri`, `armi_servizio`, `armatura_servizio`), `src/Logic/Roles.cs` (flag polizia), `ServerMain.Justice.cs`, `JobsServer.cs` (`ems:call`/`ems:heal`, armi di servizio), `NuiServer.cs` (`/soccorso`), `ClientMain.cs` (`OnJail`), `web/src/modules/phone/Phone.tsx` (app Polizia, Soccorso) |
| negozio, abbigliamento, armeria, oggetti nuovi | `src/Logic/Items.cs` (prezzi negozio, oggetti nuovi), `src/Logic/Clothing.cs`, `src/Logic/Armory.cs`, `src/Logic/Look.cs`, `ServerMain.Shop.cs`, `ClientMain.Studio.cs` (anteprima e Dress), `RpModes.cs`/`RpClient.cs` (punti e blip), `web/src/modules/shop/{Shop,Cloth,Armory}.tsx`, `web/src/lib/{look,items}.ts`, dati in `data/abbigliamento.txt` e `data/armeria.txt` |
| abitazioni: affitto, acquisto, istanza, armadio | `src/Logic/Houses.cs` (`HouseBook`, `HouseContract`, `HouseRules`), `ServerMain.Houses.cs`, `RpClient.cs` (blip/marker porte), `web/src/modules/casa/{Casa,CasaPanel}.tsx`, `web/src/modules/phone/Phone.tsx` (app Casa), dati in `data/case.txt` |
| telefono: messaggi, rubrica, notifiche, chiamate | `src/Logic/Phone.cs` (`MessageBook`, `ContactBook`, `NoticeBook`, `MessageRules`), `ServerMain.Phone.cs`, `ServerMain.Framework.cs` (`PushNotice`), `web/src/modules/phone/Phone.tsx` (app Messaggi/Rubrica/Notifiche), `NuiClient.cs` (`stats` con i badge) |
| criminalità e attività: raccolta, ricette, mercato nero | `src/Logic/Crime.cs` (`ActivityBook`, `CraftRules`, `HarvestRules`), `ServerMain.Crime.cs`, `RpClient.cs` (blip/marker `ench_activity`), `web/src/modules/crim/Attivita.tsx`, `web/src/lib/items.ts` (canapa, bustina), dati in `ench_core/data/attivita.txt` |
| personaggi, nomi, aspetto | `ServerMain.Characters.cs`, `src/Logic/Look.cs` |
| modalità, bucket, morte, premi | `ServerMain.cs`, `src/ShModes/*` |
| RPC NUI, staff e permessi | `src/ench_nui/Server/NuiServer.cs`, `src/Shared/Server/Perms.cs`, `src/Logic/AdminPerms.cs`, `ServerMain.Staff.cs` (KVP `staff:<licenza>`, State Bag `adminperms`), `ServerMain.*.cs` (`_rpc`), `JobsServer.cs` (`RpcHost`), `web/src/modules/admin/StaffTab.tsx`; strumenti teletrasporto/Torna indietro/noclip in `NuiServer.cs` e `ClientMain.cs`/`ClientMain.Noclip.cs` |
| regole RP (morte, ospedale, negozi, noleggio) | `src/ench_rp/Server/RpModes.cs` |
