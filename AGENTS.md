# Guida per l'agente IA

Sei l'agente di una persona che ha scaricato NEXO Core Legacy, un framework per server FiveM Legacy. Spesso non è un tecnico: dalle un passo alla volta, nella sua lingua, e controlla il risultato prima di passare al successivo.

EN: you are helping someone who downloaded NEXO Core Legacy, a FiveM Legacy server framework. Reply in their language, one step at a time. File names and settings below are the same in English.

## Regole

- **La chiave la scrive la persona.** Non chiederla in chat, non leggerla ad alta voce, non copiarla in altri file. Sta solo in `server-data/secrets.cfg` (o la gestisce txAdmin).
- Non pubblicare e non inviare a nessuno `secrets.cfg`, `backups/`, `server-data/db/` e i file `backup-*.txt` e `note_giocatori.csv`: contengono chiavi o dati dei giocatori.
- Scarica FXServer solo da https://docs.fivem.net/docs/server-download/ e FiveM solo da https://fivem.net.
- Non aprire il server a internet, non cambiare firewall o router e non cancellare dati senza un sì esplicito.
- Se una cosa non è stata provata in gioco, dillo. NEXO è una beta.

## Avviare il server la prima volta (Windows)

1. Controlla che ci siano Windows 10 o 11, GTA V Legacy e FiveM (non Enhanced).
2. Se manca `server/FXServer.exe`, `avvia_server.bat` lo scarica da solo dalla pagina ufficiale (`scarica_server.ps1`). A mano: scarica **FiveM/RedM, Windows, Recommended** e scompatta tutto in `server/`. Build minima: `$minFxVersion` in `txadmin/recipe.yaml`. Non mettere mai FXServer nel repository: le condizioni di Cfx.re non danno il permesso di ridistribuirlo.
3. Chiedi alla persona di aprire lei `avvia_server.bat` con un doppio clic: la prima volta la finestra la guida a creare la chiave gratuita e la salva in `server-data/secrets.cfg`. Per cambiarla c'è `cambia_chiave.bat`.
4. Dagli avvii successivi puoi lanciare tu `avvia_server.bat`, in una finestra che resti aperta. Con l'input chiuso il server si spegne da solo: non è un errore.
5. Nella console devono comparire le risorse `ench_*` avviate e `[ench_jobs] lavori pronti`. Non servono database, .NET o Node.
6. La persona apre FiveM, preme F8 e scrive `connect 127.0.0.1`.
7. Per diventare admin: quando entra, la console mostra la sua licenza. In `secrets.cfg` va aggiunta la riga `add_principal identifier.license:LICENZA group.admin`, poi si riavvia. In gioco F10 apre il pannello.

Con **txAdmin** i passi 3 e 7 li fa txAdmin: si usa l'indirizzo della ricetta scritto in `README.md`.

| Problema | Controlla |
|---|---|
| Il server si chiude parlando della licenza | la chiave in `secrets.cfg`: una chiave vale per un solo server acceso |
| `connect 127.0.0.1` non risponde | che la finestra del server sia aperta e la porta 30120 libera |
| "Questo server è in prova" | si sta entrando da un altro computer: vedi qui sotto |
| Un file `data/*.txt` o `.cfg` non viene letto | la console dice file e riga sbagliata |

## Personalizzare senza programmare

| Cosa | Dove |
|---|---|
| Lingua | `setr ench_lang "it"` oppure `"en"` in `server-data/server.cfg` |
| Soldi iniziali, premi, limiti | `server-data/server.cfg`, ogni riga è spiegata |
| Accendere o spegnere una modalità | `#` davanti alla sua riga `ensure` in `server.cfg` |
| Lavori, paghe, gradi | `[nexo]/ench_jobs/config/lavori.cfg` |
| Auto, garage, case, armi, vestiti, attività | `[nexo]/ench_core/data/*.txt` |
| Punti sulla mappa | `[nexo]/ench_rp/data/citta.txt` (in gioco F8, `pos`) |
| Meteo, comparse, permessi dello staff | in gioco, F10 |
| Script ESX, QBCore, Qbox | `COMPATIBILITA.md`, poi `exec compat.cfg` in `server.cfg` |

Le cartelle `[nexo]` e `[compat]` sono in `server-data/resources/`. Dopo una modifica ai file dati basta `restart nome_risorsa` nella console.

## Aprire il server agli altri

Di fabbrica entra solo il computer che ospita il server. Per aprirlo, solo se la persona lo chiede:

1. in `server-data/sicurezza.cfg`: `set ench_local_only 0`;
2. in `server-data/server.cfg`: `"0.0.0.0:30120"` nelle due righe `endpoint_add_tcp` e `endpoint_add_udp` (con txAdmin sono già così);
3. valuta con lei le voci di `sicurezza.cfg`: chi può entrare e l'anti-cheat, `ench_guard` (0 spento, 1 avvisa, 2 blocca);
4. per giocare da internet serve aprire la porta 30120 TCP e UDP su router e firewall: lo decide e lo fa la persona.

EN: to let others in set `ench_local_only 0` in `sicurezza.cfg` and `0.0.0.0:30120` in the two `endpoint_add` lines of `server.cfg`, then open port 30120 TCP/UDP. Only when the person asks.

## Modificare il codice

Leggi, in ordine: `docs/ARCHITECTURE.md`, `docs/CONVENTIONS.md`, `docs/PROTOCOL.md`, `docs/DATA_AND_CONFIG.md`, `docs/DEV_SETUP.md`, `docs/TESTING.md`. Il perché delle scelte è in `docs/DECISIONS.md`.

- Per aggiungere qualcosa parti da una risorsa esterna, senza toccare `src/`: `FRAMEWORK.md`, `docs/templates/` e `[esempio]/esempio_nexo`.
- Il server decide, il client mostra e segnala: soldi, oggetti e posizioni si controllano sempre lato server.
- Eventi solo con `On.*` e `OnServer.*`; regole pure in `src/Logic/`; warning uguale errore.
- Ogni testo visibile va scritto in italiano e in inglese (`docs/CONVENTIONS.md`).
- `dist/*.dll` e `ui/**` sono generati: usa `build.ps1`, mai a mano. Poi `test.ps1`.
- Se distribuisci una versione modificata, la GPL-3.0 chiede di condividerne il codice.
