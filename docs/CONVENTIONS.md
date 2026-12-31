# Convenzioni di lavoro

Regole di stile e di struttura del repository. Sono il riassunto di come è già scritto il codice: prima di aggiungere qualcosa, guarda un file simile e imitalo.

## Lingua

- **Italiano** per: commenti, messaggi di errore mostrati al giocatore, testi dell'interfaccia, documenti, nomi dei file di dati e dei contenuti di gioco (`lavori.cfg`, `bauli.txt`, `citta.txt`).
- **Inglese** per: nomi dei tipi, dei metodi, dei campi C#/TypeScript (PascalCase/camelCase), nomi delle cartelle di codice (`src/ench_core/Server/...`), nomi di eventi e RPC (schema fisso sotto).
- I documenti in `docs/` sono in italiano; i file di codice sono UTF-8 (senza BOM nei file nuovi). Gli script PowerShell `build.ps1` / `test.ps1` sono in ASCII (PowerShell 5.1 legge i file senza BOM come ANSI).

**Testi visibili (D33).** Si scrivono in italiano e si traducono in inglese nella stessa modifica:

| Dove | Come si scrive | Dove va l'inglese |
|---|---|---|
| C# | `L.T("Hai comprato: {0}", nome)` | `src/Logic/Lang.En.cs` |
| NUI | `tr('Hai comprato: {0}', nome)` | `web/src/lib/en.ts` |
| Ponti Lua | `NX.t('Banca', 'Bank')` | sul posto |
| `ench_bridge/dati/*.lua` | `T('Polizia', 'Police')` | sul posto |

- La frase va scritta intera, con i segnaposti `{0}`: spezzarla impedisce di cambiare l'ordine delle parole.
- I codici salvati o confrontati (`accesso:approva`, `raccolta`...) restano in italiano; si traducono solo quando si mostrano.
- Un comando nuovo si registra con `Cmd.Add("italiano|inglese", ...)` e vuole le due righe `add_ace` in `server.cfg`.
- Nella NUI la lingua si sceglie in `main.tsx` prima di caricare il resto: `tr` si può usare anche fuori dai componenti.

## C# (Legacy, Mono)

- **Target**: `net452`, `LangVersion 12`, `Nullable` disattivato, build deterministica, `TreatWarningsAsErrors` (`src/Directory.Build.props`). Warning = errore.
- **Namespace**: `Nexo` per tutto. Niente nuovi namespace annidati senza motivo.
- **Nomi**: tipi e metodi `PascalCase`, campi privati `_camelCase`, costanti `SCREAMING` solo se davvero costanti (`Level.Max`, `Stash.MaxSlots`). Un file per area: in `ench_core/Server` c'è `partial class ServerMain` divisa in `ServerMain.Characters.cs`, `ServerMain.Inventory.cs`, `ServerMain.Stash.cs`, `ServerMain.Wear.cs`, `ServerMain.Money.cs`, `ServerMain.Progress.cs`, `ServerMain.Shop.cs`, `ServerMain.Jobs.cs`, `ServerMain.Api.cs`, `ServerMain.Framework.cs` (M1: conti società, registri, app telefono, misura KVP), `ServerMain.Vehicles.cs` (M2: veicoli di proprietà, garage, sequestro), `ServerMain.Economy.cs` (M3: cassa del lavoro, fatture/multe), `ServerMain.Moderation.cs` (M9: ban, accessi, segnalazioni), `ServerMain.Justice.cs` (M4: polizia, arresto, carcere, multe), `ServerMain.Shop.cs` (M5: negozio generale, abbigliamento con anteprima, armeria), `ServerMain.Houses.cs` (M6: abitazioni, affitto/acquisto, armadio), `ServerMain.Phone.cs` (M7: messaggi, rubrica, centro notifiche, squillo), `ServerMain.Crime.cs` (M8: raccolta, preparazione, mercato nero). Nuova area → nuovo `ServerMain.<Area>.cs`, non un file gigante.
- **Stile**: codice compatto, molte istruzioni su una riga quando sono ovvie (`if (...) return;`, inizializzatori); niente `var` dove il tipo non è ovvio; graffe sempre presenti per i blocchi su più righe. Segui il file che stai modificando.
- **Cosa sta dove**:

| Livello | Cartella | Può usare | Non può usare |
|---|---|---|---|
| Regole pure | `src/Logic/` | solo .NET, `System.Globalization` | CitizenFX, reflection, JSON esterno, I/O di rete |
| Condiviso | `src/Shared/` (+ `Shared/Server/`) | CitizenFX, `Logic` | stato globale del gioco |
| Server di una risorsa | `src/ench_*/Server/` | `Shared`, `Logic`, CitizenFX server | chiamate native client |
| Client di una risorsa | `src/ench_*/Client/` | `Shared`, CitizenFX client | decisioni di gioco (soldi, premi, oggetti) |
| Modalità | `src/ShModes/`, `src/ench_arena|gungame|duel|drift|gangwar/Server/` | `ModeBase`/`FfaMode`, `Shared`, `Logic` | eventi diretti `EventHandlers[...] +=` |

- `src/Side.props` include automaticamente `Logic/*.cs` e `Shared/*.cs` (+ `Shared/Server/*.cs` lato server) in **ogni** progetto: i file in `Logic/` e `Shared/` devono restare compatibili con tutti (niente dipendenze circolari, niente `using` che solo un progetto ha). L'assembly si chiama `$(Res).$(Side).net` e finisce in `server-data/resources/[nexo]/$(Res)/dist/`.
- **`Logic` deve compilare anche su `net10.0`** (`test/logic/logic.csproj`): niente API solo-Mono o solo-Windows. Usa `CultureInfo.InvariantCulture` per numeri e date.
- **JSON** solo con `Json.Obj/Arr/Raw` (`src/Logic/Json.cs`): niente `System.Text.Json`, niente `Newtonsoft`. Le stringhe si proteggono con `Json.Esc`/`Items.Esc` quando finiscono nei formati testuali.
- **Errori**: lato server si lancia `UserError("messaggio per il giocatore")` (in `ServerMain` e in `RpcHost`) solo per errori attesi; per il resto si scrive nel log (`Log(...)`) e si risponde con "Errore del server". Un gestore di evento **non deve mai lanciare**.
- **Eventi**: sempre con gli helper:
  - `On.Event(EventHandlers, nome, args => ...)` per client e giochi,
  - `OnServer.Net(EventHandlers, nome, (p, id, a) => ...)` per gli eventi di rete (filtra giocatori non validi),
  - `OnServer.Local(EventHandlers, nome, (a) => ...)` per gli eventi tra risorse: il primo argomento è sempre `Token.Get()` lato mittente; `OnServer.Local` controlla il token e lo toglie dagli argomenti passati al gestore,
  - `OnServer.Game(EventHandlers, nome, a => ...)` per eventi di gioco (`weaponDamageEvent`).
  - **Mai** `EventHandlers[nome] += ...` o `AddEventHandler`: in Legacy un gestore che lancia viene rimosso per sempre.
  - Gli argomenti si leggono solo con `Args` (`a.Str(i)`, `a.Int(i)`, `a.Float(i)`, `a.Bool(i)`, `a.Hash(i)`): non lanciano mai. Numeri da StateBag/rete: `Conv.Long(...)`.
- **Eventi tra risorse**: nome `ench_core:l:<verbo>` (o `ench_rp:l:`, `ench_nui:l:`), costante in `Ev.cs`; il mittente fa `TriggerEvent(Ev.X, Token.Get(), ...)`; il destinatario registra con `OnServer.Local`. Il token nasce in `ench_core` all'avvio (`ServerMain.cs` → `Token.Create()`); se manca, nessun evento locale viene accettato.
- **Export**: solo lato server, dichiarati in `ServerMain.Api.cs` dentro il gate che rifiuta le chiamate con `src` (client). Un export nuovo va anche documentato in `FRAMEWORK.md` (firma e comportamento).
- **Mailbox**: le richieste dei client (RPC, eventi) non eseguono il lavoro nel gestore: si accoda con `Ask(id, ...)` e si esegue nel tick del server, dopo i controlli (`StillThere`, distanza, tempo). Segui il pattern di `ServerMain.Stash.cs` / `ServerMain.Inventory.cs`.
- **Tick**: il server lavora a tick (`ServerMain.Tick`), con scritture KVP differite e `FlushResourceKvp` periodico; non aggiungere timer `System.Threading` che toccano lo stato di gioco.

## Nomi di eventi, RPC e stato

| Cosa | Schema | Esempi |
|---|---|---|
| Evento di rete client → server | `ench_<risorsa>:server:<azione>` | `ench_core:server:ready`, `ench_nui:server:rpc`, `ench_jobs:server:duty` |
| Evento server → client | `ench_<risorsa>:client:<azione>` (costante `Ev.C*`) | `ench_core:client:spawn` |
| Evento locale server | `ench_<risorsa>:l:<azione>` (costante `Ev.L*`) | `ench_core:l:setMode` |
| RPC NUI | `dominio:azione` in minuscolo, verbo all'infinito | `modes:set`, `inv:put`, `jobs:take`, `admin:goto` |
| Chiave State Bag | minuscolo, senza prefisso | `cash`, `gamemode`, `jobgrade` |
| Chiave KVP | `tipo:chiave` | `char:<license>:<slot>`, `stash:<id>` |
| Convar | `ench_<nome>` | `ench_hour_cap`, `ench_deposit_kg` |
| Avviso pubblico | `nexo:<evento>` | `nexo:playerLoaded` |

I nomi condivisi stanno in `src/Logic/Ev.cs`: se aggiungi un evento o una chiave di stato, aggiungila lì e aggiorna `docs/PROTOCOL.md`.

## RPC NUI

- Una RPC esiste solo se è **in whitelist** in `src/ench_nui/Server/NuiServer.cs` (con cooldown in ms e `admin: true` se serve `ench.admin`). Il server non accetta nomi arbitrari.
- Le RPC di dominio stanno nella risorsa che possiede i dati: `ench_core` le registra con `_rpc["nome"] = ...` (in `ServerMain.Characters.cs`), `ench_jobs` con `RpcHost.Add(...)`. `NuiServer` non contiene regole di gioco.
- La risposta è sempre `(ok: bool, risultato: stringa)`: `{}` o JSON valido per il successo, messaggio in italiano per `UserError`. Il client web chiama `fetchRpc(nome, testo, numero)` da `web/src/lib/nui.ts` e **controlla `response.ok`** (in strict mode un 403 non lancia).
- Cooldown: 150 ms per le richieste "di lettura" (inventario), 300–500 ms per le azioni normali, 1000–1500 ms per cambi di stato pesanti (cambio personaggio, modalità, lavoro, noleggio). Non abbassarli senza motivo: sono la difesa contro lo spam.
- Nuova RPC per una risorsa esterna: `RpcHost` + `Announce()` periodica. Non si possono sovrascrivere le RPC di casa.

## Salvataggi e formati testuali

- I formati in KVP sono **versionati** e retrocompatibili: si aggiungono campi in coda e si alza il numero di versione; `Unpack` legge tutte le versioni precedenti. Mai riordinare o togliere campi (vedi `docs/DATA_AND_CONFIG.md`).
- I separatori sono `|` (campi principali), `;` (pezzi), `.` (parti di un pezzo), `,` (coordinate/aspetto). Testi liberi sempre con `Items.Esc`/`Json.Esc`.
- Una scrittura KVP per personaggio avviene tramite `Save(s, false)` (differita) o `true` (immediata). Un contenitore vuoto cancella la sua chiave.

## TypeScript / NUI (`web/`)

- React 19 + TypeScript per la maggior parte delle schermate, **Svelte 5** per `chat/Chat.svelte`, `pause/Pause.svelte`, `jobs/Jobs.svelte`, schermata di caricamento e maxischermi. Nuovo modulo: segui lo stile del modulo vicino; non mischiare React e Svelte nello stesso albero senza motivo.
- Tailwind 4; target **Chromium 103** (`vite.config.ts`): niente CSS/JS più recenti, niente `backdrop-filter` pesanti né animazioni costose (vedi `LEGGIMI.md` § "Se il PC fatica"). Le prestazioni contano: il client FiveM condivide la CPU con il gioco.
- La pagina parla con il gioco solo tramite: `onNuiMessage` (unico listener globale in `web/src/main.tsx` → `web/src/bridge.ts`, smistamento per `action`) e `fetchRpc` (`web/src/lib/nui.ts`). Niente `fetch` diretti sparsi nei componenti.
- `web/src/bridge.ts` traduce i messaggi in store (`web/src/store/`) e chiama le RPC; gli store non conoscono il gioco.
- I testi sono in italiano, brevi e con tono coerente con il resto dell'interfaccia.
- Anteprima: `web/src/dev/` + `PreviewBar.tsx` + `mocks.ts` permettono di vedere le schermate nel browser (`npm.cmd run dev`). Non importare `web/src/dev/` nel codice di gioco.
- Tre bundle: `web/vite.config.ts` → `[nexo]/ench_nui/ui`, `web/vite.screen.config.ts` → `[nexo]/ench_nui/ui/screen`, `web/vite.loading.config.ts` → `[nexo]/ench_loading/ui`. Non aggiungere output senza aggiornare `build.ps1`/`build.sh` e `fxmanifest.lua`.

### Mirror C# ↔ TypeScript (da tenere allineati a mano)

Non c'è generazione automatica: chi cambia un lato deve cambiare l'altro e ricompilare entrambi.

| C# (fonte) | TypeScript | Cosa duplica |
|---|---|---|
| `src/Logic/Items.cs` (`All`, grammi, prezzi, etichette) | `web/src/lib/items.ts` | oggetti, etichette, descrizioni, icone, colori, prezzi |
| `src/Logic/Level.cs` | `web/src/lib/level.ts` | soglie XP/livelli |
| `src/Logic/Look.cs` (90 valori) e `src/Logic/Tattoos.cs` | `web/src/lib/look.ts` e `web/src/lib/tattoos.ts` | limiti del creatore aspetto |
| JSON di `Ui.Push`, risposte RPC, `Ev.cs` (modalità, lavori, stato) | `web/src/lib/types.ts` | tipi dei messaggi e delle risposte |
| `Ev.cs` / `Ui.cs` (azioni e campi) | `web/src/bridge.ts` | traduzione messaggi → store |
| chiavi locali (`localStorage`/preferenze) | `web/src/lib/prefs.ts` | preferenze grafiche |

Quando aggiungi un oggetto: `Items.cs` + `items.ts` + icona in `server-data/resources/[nexo]/ench_nui/oggetti/`. Quando cambi un'etichetta di modalità o un lavoro, viene dal server: non duplicarla nel web.

## Dati e configurazione

- File di dati in `server-data/resources/[nexo]/<risorsa>/data/`: righe `#` commento, campi con `|`, coordinate `x,y,z[,dir]`. Una riga sbagliata si segnala in console e si salta: non bloccare il caricamento per una riga.
- Convar e nomi: vedi `docs/DATA_AND_CONFIG.md`. Nuova convar → documentala lì e in `server.cfg` con commento in italiano (e **senza `;`** nel commento in linea: FXServer lo interpreta come comando).
- I dati di gioco vanno in `data/`, non hardcoded nel C# (eccezione: i valori di bilanciamento in `src/Logic/`, come i prezzi degli oggetti o i requisiti XP).

## File generati e file intoccabili

- **Non si modificano a mano**: `server-data/resources/[nexo]/<risorsa>/dist/*.dll` (li scrive `build.ps1`/`build.sh`), `ench_nui/ui/**`, `ench_nui/ui/screen/**`, `ench_loading/ui/**` (li scrive `npm run build`), `preview/`, `test/out/`, `web/node_modules/`, `.tools/`.
- **Non si versionano né si condividono**: `server-data/secrets.cfg`, `backups/`, `server/`, `server-data/db/`, `server-data/cache/`, eventuali `*.log`/`crash`.
- `fxmanifest.lua` delle risorse si scrive a mano e elenca esplicitamente i DLL (`client_script 'dist/<Risorsa>.Client.net.dll'`, `server_script 'dist/<Risorsa>.Server.net.dll'`); va modificato solo se cambia l'elenco degli script, dei dati scaricati al client (`files`, es. `ench_nui/fxmanifest.lua`) o la `ui_page`. I percorsi in `dist/` non cambiano con la build.

## Test

- Regole pure → `test/logic/Prova.cs` (una funzione `Ok(condizione, "descrizione")` per prova, messaggi in italiano).
- Comportamento del server (ingresso, soldi, modalità, abusi, bauli, usura, lavori, RPC, salvataggi) → `test/sim/exe/Sim.cs`, che carica i DLL veri da `server-data/resources/[nexo]` e simula i client con lo stub in `test/sim/stub/`. Dopo aver cambiato il server, **ricompila** (`build.ps1`) e poi lancia `test.ps1`.
- Ponti ESX/QBCore/Qbox/inventari → `test/lua/prova.lua` con il FiveM finto in Lua 5.4 (`fivem.lua`, `core_finto.lua`).
- Database → `test/lua/prova_sql.lua` + `sql.py`: su Windows si lancia `test-sql.ps1` (MariaDB 11.4.5 + Python 3.12 portatili in `.tools`, relay su file, TCP 3307, 308 prove = 294 ponti + 14 DB); su Linux/WSL resta FIFO/socket (vedi `docs/TESTING.md`).
- Ogni correzione di bug aggiunge una prova che falliva prima; una funzione nuova aggiunge almeno una prova in `Sim.cs` o in `Prova.cs`.

## Documentazione e registro

- Una modifica finita aggiorna: il codice, i test, `docs/CHANGELOG.md` (voce datata), `docs/CHANGELOG.md` se cambia lo stato/le verifiche, `docs/CHANGELOG.md` se chiude una voce, `docs/DECISIONS.md` se introduce una decisione. I doc di riferimento (`ARCHITECTURE`, `PROTOCOL`, `DATA_AND_CONFIG`) si aggiornano nella stessa modifica se cambia un contratto.
- Una voce di changelog dice **cosa** cambia per chi usa o sviluppa il progetto, non solo "fix".
- Niente segreti, license, password o contenuti di `secrets.cfg` in documenti, commit, screenshot o chat.
- **Definition of Done**: vedi `AGENTS.md`.
