# Dati e configurazione

Tutto ciò che si può cambiare senza toccare il C#. Dopo una modifica a un file in `server-data/resources/[nexo]/...` basta `restart <risorsa>` dalla console del server (per `ench_core`, `ench_nui` ed `ench_camera` `aggiorna <risorsa>`, che riaccende anche chi ne dipende); dopo `server.cfg` o `compat.cfg` serve un riavvio del server.

## `server-data/server.cfg`

| Voce | Default | Chi la legge | Note |
|---|---|---|---|
| `exec secrets.cfg` | — | FiveM | Chiave, admin, MySQL. **Mai** in git né nei documenti |
| `endpoint_add_tcp/udp "0.0.0.0:30120"` | — | FiveM | Porta del server |
| `sv_hostname`, `sets sv_projectName/Desc`, `sets locale "it-IT"`, `sv_maxclients 32` | — | FiveM | Presentazione |
| `setr sv_stateBagStrictMode true` (in `sicurezza.cfg`) | true | FiveM | Tenerlo `true`; `false` solo se uno script esterno lo chiede (`compat.cfg`) |
| `sv_scriptHookAllowed 0` | 0 | FiveM | |
| `setr sv_showBusySpinnerOnLoadingScreen false` | false | FiveM | |
| `ench_lang` | it | tutte | Lingua del server: `it` o `en`. Va scritta con `setr`, perché la leggono anche i client. Dopo la modifica si riavvia il server |
| `ench_traffic` | 0 | `ench_core` | `1` = traffico e passanti nella lobby (pesa) |
| `ench_hud_ms` | 66 | `ench_nui` client | Intervallo HUD in ms; minimo 33, più basso = più fluido |
| `ench_start_cash` | 500 | `ench_core` | Contanti di un personaggio nuovo |
| `ench_start_bank` | 500 | `ench_core` | Banca di un personaggio nuovo |
| `ench_kill_pay` | 10 | `ench_core` | Premio per eliminazione (con tetto orario) |
| `ench_hour_cap` | 300 | `ench_core` | Tetto dei premi PvP per ora |
| `ench_screens` | 1 | `ench_nui` client | `0` = maxischermi spenti per tutti |
| `ench_rp_traffic` | 0 | `ench_core` | `1` = traffico e passanti nell'RP (`compat.cfg` lo mette a 1) |
| `ench_food_minutes` / `ench_water_minutes` | 90 / 60 | `ench_core` | Minuti per passare da sazio ad affamato / da dissetato a assetato |
| `ench_deposit_slots` / `ench_deposit_kg` | 40 / 100 | `ench_core` | Deposito personale nell'RP (posti e kg) |
| `ench_ground_minutes` | 20 | `ench_core` | Minuti prima che un oggetto a terra sparisca (Full RP e Semi RP, massimo 200 insieme) |
| `ench_wear` | 1 | `ench_core` | Usura armi: `0` spenta, `2` doppia (anche decimali: è letta come numero) |
| `ench_xp_kill` | 100 | `ench_core` | XP per eliminazione |
| `ench_xp_kill_repeat` | 20 | `ench_core` | XP se la stessa vittima entro 5 minuti |
| `ench_level_pay` | 10 | `ench_core` | Premio di livello = importo × livello raggiunto |
| `ench_ledger_cap` | 200 | `ench_core` | Righe conservate nel registro movimenti `ledger` (min 10, max 1000; le più vecchie ruotano via) |
| `ench_log_cap` | 300 | `ench_core` | Righe conservate nel registro azioni `actions` (min 10, max 1000) |
| `ench_garage_slots` | 4 | `ench_core` | Veicoli di proprietà per personaggio (1..20) |
| `ench_resale_percent` | 60 | `ench_core` | Percentuale del prezzo d'acquisto restituita rivendendo un veicolo (0..100) |
| `ench_impound_fee` | 50 | `ench_core` | Costo di uscita dal sequestro se non ci sono punti `sequestro` in `data/garage.txt` |
| `ench_impound_destroyed` | 1 | `ench_core` | `1` = un veicolo distrutto va al sequestro; `0` = torna automaticamente in garage |
| `ench_impound_abandoned` | 1 | `ench_core` | `1` = un veicolo lasciato fuori tornando in lobby va al sequestro; `0` = torna in garage. Chi si disconnette lo ritrova sempre in garage |
| `ench_invoice_days` | 7 | `ench_core` | Giorni di scadenza predefiniti di una fattura (1..365), usati quando non specificati |
| `ench_ban_days` | 7 | `ench_core` | Giorni di ban predefiniti per comando e pannello (`0` = permanente; max 3650) |
| `ench_access_cap` | 300 | `ench_core` | Righe conservate nello storico accessi `access` (min 10, max 1000; le più vecchie ruotano via) |
| `ench_feedback_cap` | 2000 | `ench_core` | Note dei giocatori conservate (min 100, max 5000); oltre il tetto escono prima quelle fatte, poi gli esiti buoni senza testo, poi le più vecchie |
| `ench_access_steam`, `ench_access_discord`, `ench_access_list` | 0 | `ench_core` | `sicurezza.cfg`: 1 = obbligatorio (Steam vuole anche `sv_enforceSteamAuth true`) |
| `ench_access_guild`, `ench_access_roles` | vuoti | `ench_core` | `sicurezza.cfg`: ID del server Discord e dei ruoli ammessi; servono il bot e `ench_discord_token` |
| `ench_access_help` | vuoto | `ench_core` | `sicurezza.cfg`: frase aggiunta ai messaggi di rifiuto (max 200) |
| `ench_discord_token` | — | `ench_core` | **Segreto**, solo in `secrets.cfg` con `set` (mai `setr`/`sets`) |
| `ench_guard` | 1 | tutte | `sicurezza.cfg`: 0 spenta, 1 avvisa, 2 blocca |
| `ench_guard_events`, `ench_guard_entities`, `ench_guard_models` | 30, 40, elenco | tutte, `ench_core` | `sicurezza.cfg`: messaggi al secondo per risorsa, entità in 10 s, modelli vietati |
| `ench_arena_armi` | vuoto | `ench_arena` | Le scrive un modulo di armi: `WEAPON_X:colpi,WEAPON_Y:colpi`. Se c'è, l'Arena dà queste invece dei kit |
| `ench_armi_modulo` | vuoto | `ench_core`, `ench_nui` client | `WEAPON_X\|icona\|Nome;...`: nomi delle armi di un modulo per ruota (TAB) e uccisioni |
| `ench_jail_seconds` | 300 | `ench_core` | Secondi di cella predefiniti per un arresto (10..3600) |
| `ench_jail_spot` | `402.9,-996.8,-99.0,180` | `ench_core` | Cella (x,y,z,direzione): ogni carcerato sta in un'istanza dedicata (`bucket 8000 + id`) in questo punto |
| `ench_fine_max` | 1000 | `ench_core` | Importo massimo di una multa emessa dalla polizia (1..1.000.000) |
| `ench_gun_license` | `no` | `ench_core` | Porto d'armi in armeria (M5): `no` = tutti possono comprare armi; `polizia`/`police`/`1`/`si` = solo lavori con `poteri = polizia` (munizioni e kit restano liberi) |
| `ench_house_rent_days` | 7 | `ench_core` | Giorni di un periodo di affitto quando la casa in `case.txt` non indica `giorni` (1..365; M6) |
| `ench_house_slots` | 30 | `ench_core` | Posti nell'armadio di casa (1..200; M6) |
| `ench_house_kg` | 80 | `ench_core` | Peso massimo dell'armadio di casa in kg (1..10000; M6) |
| `ench_msg_cap` | 50 | `ench_core` | Messaggi conservati nello storico di ogni personaggio (10..500, rotazione; M7) |
| `ench_notice_cap` | 30 | `ench_core` | Notifiche conservate nel centro notifiche di ogni personaggio (5..200, rotazione; M7) |
| `ench_studio` | `402.9,-996.8,-99.0,180` | `ench_core` | Stanza di scelta/creazione personaggio (x,y,z,direzione) |
| `ench_lobby_spawn` | `-1037.7,-2737.8,20.2,327` | `ench_core` | Comparsa in lobby |
| `add_ace group.admin ench.admin allow` | — | `ench_nui`, `ench_core` | Permesso per F10, RPC admin, comandi `command.*`; usato anche dall'helper `Perms.IsAdmin`/export `IsAdmin` |
| `command.soldi|dai|xp|lavoro|schermo|salva|stato|movimenti|azioni|kvp|ban|unban|bans|scarcera` | — | `ench_*` | Comandi registrati con `restricted = true` (solo admin) |
| `ensure ench_loading|ench_core|ench_nui|...` | — | FiveM | Per spegnere una modalità: `#` davanti alla riga |
| `# exec compat.cfg` | commentato | FiveM | Togliere `#` per accendere i ponti ESX/QBCore/Qbox |

Regole di sintassi: una voce per riga; niente `;` nei commenti in linea (FXServer può interpretarlo come separatore e stampare "No such command ...": è il motivo per cui il commento di `ench_screens` usa la virgola). `set onesync on` non serve su Legacy (OneSync è sempre attivo e la convar è interna).

Comandi del server (tutti riservati agli admin via ACE `command.*`; console o chat/F8 secondo i casi): `soldi <id> <importo>`, `dai <id> <oggetto> [quantità]`, `xp <id> <punti>`, `lavoro <id> <lavoro|nessuno> [grado]`, `schermo <larghezza>|via`, `salva`, `stato`, `movimenti [filtro] [righe]` (registro movimenti di denaro), `azioni [filtro] [righe]` (registro azioni/moderazione), `kvp` (misura chiavi, caratteri e tempi del KVP), `ban <id|licenza> [giorni, 0 = permanente] <motivo>`, `unban <licenza>`, `bans` (elenco ban attivi), `scarcera <id>` (libera subito un carcerato). In chat: `/report <testo>` manda una segnalazione agli admin, `/soccorso` chiama i medici in turno (non sono messaggi pubblici) e `/skin` (nella lobby) riapre il creatore completo sul personaggio attuale, tenendo soldi, oggetti e progressi. Comandi dello staff in chat: `/tp` o `/tpm` (teletrasporto al segnaposto sulla mappa, permesso Teletrasporto), `/back` o `/torna` (ritorno al punto precedente, permesso Teletrasporto), `/noclip` o `/nc` (volo attraverso i muri, permesso Noclip). Comandi in gioco: `pos` (F8, stampa la posizione), `/auto <modello>` e `/gara [giri|esci|stop]` (Drift; `stop` chiede il permesso Comandi).

Dal pannello F10: **Permessi** (permesso Staff e permessi) mostra giocatori online e membri dello staff e permette di dare o togliere i 12 permessi (Giocatori; Soldi, oggetti e lavori; Teletrasporto; Noclip; Ban e scarcerazione; Segnalazioni; Accessi e approvati; Note dei giocatori; Comandi e registri; Risorse; Server; Staff e permessi) con le scorciatoie Tutto (`*`), Moderatore, Supporto e Nessuno (`admin:staff`, `admin:staffSet`, `admin:staffRemove`); il proprietario (ACE `ench.admin` in `secrets.cfg`) ha sempre tutto e lo staff con permessi passa sempre dai controlli d'ingresso. In alto gli strumenti **Vai al segnaposto** (`admin:tp`, `/tp`), **Torna indietro** (`admin:back`, `/back`, `/torna`) e **Noclip** (`admin:noclip`, `/noclip`, `/nc`). **Risorse** elenca le risorse e permette Avvia/Ferma/Riavvia (`admin:resources`, `admin:resource`, `ench_core` ed `ench_nui` protette). **Comandi** è diviso in moduli con elenchi e pulsanti (giocatore, soldi, oggetto con lista oggetti e quantità, esperienza, lavoro con elenco lavori e grado, maxischermo, `/skin`, `/soccorso`, `/auto`, `/report`, ban con durata e motivi pronti, revoca ban, scarcerazione, lista approvati, console/registri, risorse) più un comando libero avanzato; mostra solo i moduli permessi e ogni comando chiede il permesso del suo modulo (`AdminPerms.CommandPerm`); i comandi di NEXO li esegue la risorsa che li possiede, con la risposta nel pannello; in console vanno solo `start`/`stop`/`restart`/`ensure`/`refresh` (permesso Risorse), con i permessi `add_ace resource.ench_nui command.*` di `server.cfg` (`resource.ench_core` per riavviare le modalità dopo un punto di spawn), e sul giocatore admin i comandi della chat `/skin`, `/report`, `/soccorso`, `/auto`, `/back`, `/noclip` e `schermo` (`admin:command`, solo elenco bianco); **Server** gestisce meteo e punti di spawn (`admin:server`, `admin:weather`, `admin:spawn`). Ogni scheda e ogni RPC chiedono il permesso corrispondente (`admin:me` dice allo staff quali ha); il pannello si adatta a quelli. Il meteo è salvato in KVP `server_weather` (tipi GTA V: `EXTRASUNNY`, `CLEAR`, `NEUTRAL`, `SMOG`, `FOGGY`, `OVERCAST`, `CLOUDS`, `CLEARING`, `RAIN`, `THUNDER`, `SNOW`, `BLIZZARD`, `SNOWLIGHT`, `XMAS`, `HALLOWEEN`). Lobby e stanza personaggi si salvano in KVP `server_spawn_lobby`/`server_spawn_studio` (`x,y,z,h`); gli altri punti riscrivono i file `data/*.txt` e riavviano la risorsa: `ench_rp` (`arrivo`, `ospedale`), `ench_arena`/`ench_gungame` (`arene.txt`), `ench_duel` (`campi.txt`), `ench_drift` (`partenze.txt`), `ench_gangwar` (`zone.txt`, basi).

## `server-data/compat.cfg` e `secrets.cfg`

- `compat.cfg`: `ench_rp_lockdown` (`"inactive"` per permettere agli script esterni di creare auto/oggetti), `ench_rp_traffic 1`, `ench_rp_death 1` (`0` = morte gestita dallo script medico esterno), `ench_hud_show 1` (`0` = nasconde il nostro HUD), `ench_inventory "auto"` (`auto | nexo | qs-inventory | ox_inventory | qb-inventory | ps-inventory | lj-inventory | codem-inventory | core_inventory | jaksam_inventory`), `ensure` di librerie (`oxmysql`, `ox_lib`), ponti (`ench_bridge`, `es_extended`, `qb-core`, `qbx_core`), inventario, script. Dettagli e limiti: `COMPATIBILITA.md`.
- `secrets.cfg` (creato da `secrets.cfg.example`, **non** versionato, copiato anche in `backups/`): `sv_licenseKey "..."`, righe `add_principal identifier.license:XXXX group.admin`, `set mysql_connection_string "mysql://UTENTE:PASSWORD@localhost/nexo?charset=utf8mb4"`. Non incollare mai il contenuto in chat, documenti o commit.

## File di dati nelle risorse

Tutti stanno in `server-data/resources/[nexo]/<risorsa>/data/` (o `config/`) e accettano righe di commento che iniziano con `#`. Le coordinate sono `x,y,z` oppure `x,y,z,direzione` (in gioco: `F8`, scrivi `pos`, copia la riga). Una riga sbagliata viene segnalata in console e saltata.

| File | Sintassi | Chi lo legge |
|---|---|---|
| `ench_arena/data/arene.txt`, `ench_gungame/data/arene.txt` | `arena|Nome|centro x,y,z|raggio` poi `spawn|x,y,z,dir` | `FfaMode` / `ArenaMode` / `GungameMode` |
| `ench_duel/data/campi.txt` | `campo|Nome|spawn 1|spawn 2` | `DuelMode` (un campo = due punti di comparsa) |
| `ench_drift/data/partenze.txt` | `spawn|x,y,z,dir`, `checkpoint|x,y,z,0` (gara, nell'ordine; l'ultimo è il traguardo) | `DriftMode` |
| `ench_gangwar/data/zone.txt` | due righe `base|Nome squadra|spawn` (una per squadra), poi `zona|Nome|centro|raggio|Ballas` (Ballas facoltativo, da 1 a 10) | `GangWarMode` |
| `ench_pvp/data/mappe.txt` | `mappa|id|nome|categoria|spawn squadra 1|spawn squadra 2|confine|minZ|maxZ` (spawn `x,y,z,dir` separati da `;`, confine come vertici `x,y` separati da `;`); nel Core sono luoghi di GTA | `PvpMode` (mappe, punti di comparsa e confini delle partite) |
| `ench_pvpsquadre/data/mappe.txt` | `mappa|id|nome|risorsa|spawn squadra A|spawn squadra B|confine|minZ|maxZ` (spawn `x,y,z,dir` separati da `;`, max 5 per squadra; confine come vertici `x,y` separati da `;`); ordine = rotazione; una mappa la cui `risorsa` non è avviata viene saltata | `PvpSquadreMode` (mappe, rotazione, voti, punti di comparsa e confini delle partite) |
| `ench_rp/data/citta.txt` | `arrivo|x,y,z,dir` (prima comparsa), `ospedale|x,y,z,dir` (risveglio), `negozio|x,y,z`, `deposito|x,y,z`, `abbigliamento|x,y,z` (M5), `armeria|x,y,z` (M5) | `RpModes` (pubblica i punti in GlobalState; li leggono `RpClient` per blip/tasto E e `ench_core` per la distanza) |
| `ench_core/data/bauli.txt` | `modello | posti | kg | posti cruscotto | kg cruscotto`; `0` posti = niente. Senza riga propria vale il tipo: `automobile`, `bike`, `boat`, `heli`, `plane`, `trailer`, `submarine`, `train` | `ServerMain.Stash` (dopo una modifica riavviare il server) |
| `ench_core/data/veicoli.txt` | `modello | nome | marca | prezzo | categoria | tipo | colore1 | colore2` (catalogo concessionario; `tipo` default `automobile`, colori GTA 0..159 facoltativi, prezzo 0 = non in vendita) | `ServerMain.Vehicles` (dopo una modifica riavviare il server) |
| `ench_core/data/concessionario.txt` | `consegna | id | x,y,z,dir` e `posto | id | modello | x,y,z,dir` (auto esposte, solo modelli in vendita) | `Showroom` (server), `ShowroomClient` |
| `ench_core/data/interni.txt` | `ipl | nome`, `arredo | x,y,z | nome,-nome` | `ClientMain.Interiors` |
| `ench_core/data/garage.txt` | `tipo | id | nome | x,y,z,dir | valore`: `garage` (posti 1..50), `sequestro` (costo di uscita 0..1.000.000), `concessionario` (solo punto mappa, valore ignorato) | `ServerMain.Vehicles` e blip in `RpClient` (dopo una modifica riavviare il server) |
| `ench_core/data/abbigliamento.txt` | `tipo|prezzo_semi|prezzo_full` (M5): `tipo` = `maglia`, `sotto`, `braccia`, `pantaloni`, `scarpe`, `collane`, `cappello`, `occhiali`, `orecchini`, `orologio`, `bracciale`; `0` = non venduto in quella modalità, tipo senza riga = prezzo predefinito in `Clothing.cs` | `ServerMain.Shop` (`ClothingBook`, dopo una modifica riavviare il server) |
| `ench_core/data/borsa.txt` | `modalità \| scoperta si/no \| kg delle Tasche`: regole dell'inventario per modalità, tutte spente di fabbrica; vale dove l'inventario si apre con TAB |
| `ench_core/data/armeria.txt` | `oggetto|prezzo_semi|prezzo_full` (M5): solo armi, munizioni e kit di riparazione di `Items.cs` (`0` = non venduto); senza file valgono i prezzi predefiniti degli oggetti | `ServerMain.Shop` (`ArmoryBook`, dopo una modifica riavviare il server) |
| `ench_core/data/case.txt` | `id\|nome\|ingresso x,y,z,dir\|interno x,y,z,dir\|affitto\|acquisto\|giorni` (M6): `affitto`/`acquisto` 0 = non disponibile, `giorni` facoltativo (default `ench_house_rent_days`) | `ServerMain.Houses` (`HouseBook`, dopo una modifica riavviare il server) |
| `ench_core/data/attivita.txt` | righe di cinque tipi (M8): `raccolta\|id\|nome\|oggetto\|quantita\|cooldown\|tetto_ora\|x,y,z,dir`, `stazione\|id\|tipo\|nome\|x,y,z,dir`, `ricetta\|id\|stazione\|nome\|ingredienti\|risultato\|secondi\|costo`, `mercato\|id\|nome\|x,y,z,dir`, `prezzo\|oggetto\|prezzo` | `ServerMain.Crime` (`ActivityBook`, dopo una modifica riavviare il server) |
| `ench_nui/data/schermi.txt` | `modalita|x,y,z,dir|larghezza metri|altezza da terra` (`modalita` = `lobby`, `arena`, `drift`, ...) | `ScreenServer` |
| `ench_nui/data/pausa.json` | `{"discord": "...", "telecamera": {"vista": "figura" (o "primopiano", "aereo", "nessuna"), "transizioneMs": 600, "sfocatura": true}, "regole": [{"titolo": "...", "righe": ["...", ...]}]}` | `Pause.svelte` |
| `ench_loading/ui/config.js` (sorgente `web/loading/public/config.js`) | `window.NEXO = { logo3d: true/false }` | schermata di caricamento |
| `ench_jobs/config/lavori.cfg` | vedi sotto | `src/Logic/Jobs.cs` (`JobBook.Parse`) |

### `lavori.cfg` in breve

Chiavi e valori si possono scrivere anche in inglese (`name`, `type = deliveries`, `hiring = open`, `grade`...): l'elenco è in testa al file e in `src/Logic/Lang.cs`. Lo stesso vale per la prima colonna dei `data/*.txt`.

Il file è autodocumentato (commenti in testa). In sintesi:

- `[generale]`: `centro_impiego = x,y,z`, `paghe_rpfull = 1`, `paghe_rpsemi = 1` (moltiplicatori di tutte le paghe), `stipendi_ogni = 600` (secondi tra due stipendi automatici, 60..3600; default 600).
- Una sezione `[id_lavoro]` per lavoro (es. `[corriere]`, `[tassista]`, `[meccanico]`, `[medico]`, `[police]`):
  - `tipo = consegne | corse | interventi | libero`;
  - `assunzione = libera | invito` (`invito`: assume solo il capo o un admin; l'ultimo grado può assunzioni/promozioni/licenziamenti);
  - `cassa = si | no` (default `si`): cassa del lavoro (conto `society:<lavoro>`) gestita dall'app Lavori; `grado_cassa = N | nome grado` (default ultimo grado): chi da quel grado in su vede saldo/movimenti, preleva ed emette fatture; `stipendio = si | no` (default `si`): stipendio automatico per chi è in turno; `stipendi_ogni = secondi` (override facoltativo, 60..3600);
  - `poteri = polizia | no` (default `no`): abilita arresto, multa e scarcerazione anticipata (app Polizia, M4); `armi_servizio = NOME_ARMA:colpi, ...` e `armatura_servizio = 0..100` (default 0): equipaggiamento dato all'inizio del turno e tolto a fine turno; nel file di casa `[police]` ha `poteri = polizia`, `armi_servizio = WEAPON_PISTOL:48,WEAPON_NIGHTSTICK:1`, `armatura_servizio = 50` e 3 gradi (Agente, Ispettore, Commissario);
  - `sede`, `posto_auto`, `auto` (modello), `icona` (numero blip), `colore` (numero blip);
  - `tappe` (per `consegne`), `durata` (minuti per compito), `compito` (nome mostrato), `gesto` (animazione), `scena = auto | ferito`, `rianima = si` (solo medico);
  - `paga_compito`, `paga_fine_giro` (consegne), `paga_km` (corse);
  - `punti = <nome elenco>` (riferimento a `[punti: nome]`) oppure righe `punto = x,y,z` nella sezione;
  - `grado = Nome | paga ogni 10 minuti | aumento % sui compiti | compiti per promuovere` (oppure `nomina` per l'ultimo grado; il primo grado ha 0 compiti);
  - `deposito = posti | kg | grado minimo` (deposito comune ai colleghi, si apre in sede dal menu lavori; senza riga: 50 | 200 | 0).
- Sezioni `[punti: nome]` con righe `punto = x,y,z`.

Un errore in un lavoro lo fa saltare solo a lui e viene stampato in console con il nome della sezione; `test/logic` (`test.ps1`) verifica che il `lavori.cfg` di casa si legga senza errori e abbia 7 lavori.

## Formati salvati (KVP di `ench_core`)

Regola d'oro: **si aggiungono campi in coda e si alza il numero di versione**; `Unpack` deve continuare a leggere le versioni vecchie. Non si riordinano e non si tolgono campi. I testi con caratteri speciali si proteggono con `Items.Esc` (`%`, `|`, `;`, `.`, CR, LF → `%25`, `%7C`, `%3B`, `%2E`, `%0D`, `%0A`).

### Personaggio — `char:<license>:<slot>`

Formato attuale (`Pack`): stringa con `|`:

```
4|CharName|Cash|Bank|Kills|Deaths|Bag|Look|Food|Water|Xp|Wins|DriftBest|PlaceRPFull|PlaceRPSemi|Job|Grade|JobDone|Cid|FirstLen|Extra
```

| # | Campo | Note |
|---|---|---|
| 0 | versione | `4` |
| 1 | `CharName` | "Nome Cognome" |
| 2, 3 | `Cash`, `Bank` | interi (max 1.000.000.000) |
| 4, 5 | `Kills`, `Deaths` | statistiche del personaggio |
| 6 | `Bag` | vedi sotto (`Items.Pack`) |
| 7 | `Look` | 90 numeri separati da virgola (`src/Logic/Look.cs`, `Length = 90`) più, in fondo, da 0 a 64 numeri di tatuaggi (`src/Logic/Tattoos.cs`); i vecchi aspetti da 69 numeri si leggono ancora. `Look.Parse` restituisce `null` se fuori range |
| 8–14 | `Food`, `Water`, `Xp`, `Wins`, `DriftBest`, `PlaceRPFull`, `PlaceRPSemi` | aggiunti in v2; nelle v1 valgono 100, 100, 0, 0, 0, "" |
| 15–17 | `Job`, `Grade`, `JobDone` | aggiunti in v3 |
| 18–20 | `Cid`, `FirstLen`, `Extra` | aggiunti in v4. `Cid`: 3 lettere + 5 cifre (stile QBCore), stabile e non riusato; se mancava (personaggi v1–v3) è derivato dalla chiave. `FirstLen`: lunghezza del nome dentro `CharName`. `Extra`: JSON libero degli altri script (max 60.000 caratteri, `SetExtra`/`GetPlayer(id).extra`), protetto con `Esc` |

Versioni: v1 = campi 0–7 (8 campi); v2 = +8–14 (15 campi); v3 = +15–17 (18 campi); v4 = +18–20 (21 campi). `Unpack`: `< 8` campi = null (posto vuoto); `>= 15` = v2; `>= 18` = v3; `>= 21` = v4.

Per aggiungere un campo: aggiungi la proprietà a `CharData` (`ServerMain.cs`), leggi `p[21]` se `p.Length >= 22` in `Unpack`, aggiungi `|valore` in coda a `Pack` e porta la versione a `5`; aggiorna `FRAMEWORK.md` se è visibile negli export e aggiungi un test in `test/logic` o `test/sim`.

### Borsa e contenitori

- `Items.Pack`: pezzi uniti da `;`, ognuno `posto.nome.quantità[.dati]` (posto 0-based, `dati` = JSON del pezzo protetto con `Esc`); es. `0.phone.1;1.water.3`.
- `Stash.Pack`: `1|posti|grammi|nome|oggetti` (versione 1; `Stash.Unpack` rifiuta tutto se i campi non sono 5 o la versione non è `1`). `posti` max 200, `grammi` max 100.000.000. Id validi: `Stash.ValidId` (max 100 caratteri ASCII stampabili senza `|` né spazi ai bordi). Id usati: `cid:<Cid>` (deposito personale), `job:<idLavoro>`, `veh:<TARGA>` (baule), `glove:<TARGA>` (cruscotto), più quelli di altri script (`RegisterStash`/`AddToStash`/...).
- Usura: dentro `dati` del pezzo, JSON `{"durability":87.5}` (0–100; si legge anche `quality` per compatibilità). `Wear.Write` tocca solo `durability` e lascia intatti gli altri campi del JSON; `null` = nessun dato; `<= 0` = rotto (`Wear.Broken`). `Wear.Write(null, ...)` crea `{"durability":...}`. Valori strani (fuori range o non numerici) vengono ignorati (`Wear.Read` → `null`).
- Chiavi KVP: `char:<license>:<slot>`, `deleted:char:<license>:<slot>` (copia del personaggio eliminato), `stash:<id>`. Un deposito vuoto cancella la sua chiave.

### Conti società, registri e app del telefono (M1)

Chiavi nuove in KVP di `ench_core`, tutte versionate con la stessa regola (campi in coda, versione in testa):

| Chiave | Formato | Note |
|---|---|---|
| `account:society:<lavoro>` | `1\|saldo` | Conto società del lavoro (condiviso): saldo intero `0..1.000.000.000`. Creato al primo movimento; saldo `0` cancella la chiave. Contanti e banca restano dentro `char` (campi 2 e 3), formato v4 invariato |
| `ledger` | `1\|ultimaSequenza\|numeroVoci\|voce;voce;...` | Registro movimenti di denaro. `voce` = `sequenza\|quandoUnix\|chi\|conto\|importo\|saldoDopo\|motivo\|controparte`; testi protetti con `Items.Esc`. Tetto `ench_ledger_cap` (default 200); superato il tetto si scartano le voci più vecchie. `chi` = codice personaggio (`Cid`) o `sistema`; `conto` = `cash`, `bank` o `society:<lavoro>`; `controparte` facoltativa (es. `bank` in un versamento, lavoro, oggetto) |
| `actions` | `1\|ultimaSequenza\|numeroVoci\|voce;voce;...` | Registro azioni/moderazione. `voce` = `sequenza\|quandoUnix\|chi\|azione\|dettaglio` (testi con `Items.Esc`; dettaglio max 240 caratteri, azione max 48). Tetto `ench_log_cap` (default 300). Scrivono: helper `Audit.Log`, export `LogAction`, RPC admin di `ench_nui`, comandi admin, acquisti, noleggi, cambi lavoro, creazione/eliminazione personaggi, `lavoro:staff` |
| `phone:<id>` | `1\|id\|nome\|icona\|colore\|rpc\|modalità` | App del telefono registrata con `RegisterPhoneApp` (`id` = `[a-z0-9_]{1,24}`, nome con `Items.Esc`, icona/colore token `[a-z0-9_-]{1,16}`, `rpc` = `dominio:azione`, modalità separate da virgola). Max 32 app; `UnregisterPhoneApp` cancella la chiave |

- Movimenti registrati: contanti/banca del personaggio (`AddMoney`, `RemoveMoney`, `SetMoney`, `AddMoneyOffline`, stipendi e paghe di lavoro, premi, ospedale, acquisti, noleggi, versamenti/prelievi, comando `soldi`, `admin:cash`) e conto società (`society:<lavoro>`). Ogni riga di `ledger` corrisponde a un movimento reale di un conto (un versamento banca produce due righe, una per contanti e una per banca).
- Consultazione: comandi `movimenti [filtro] [righe]` e `azioni [filtro] [righe]`, RPC admin `admin:ledger`/`admin:log`, export `GetLedger`/`GetActions`.
- Nuova misura KVP: comando `kvp` ed export `GetStorageStats` (non modifica dati veri: scrive, legge e cancella la chiave di prova `probe:kvp`).

### Veicoli di proprietà (M2)

| Chiave | Formato | Note |
|---|---|---|
| `veh:<TARGA>` | `1\|targa\|modello\|proprietario\|stato\|garage\|colore1\|colore2\|acquisto\|motivo\|prezzo\|tariffa` | Veicolo di proprietà (`OwnedVehicle.Pack`). `targa` = `NX` + 6 caratteri (8 in tutto, unica); `proprietario` = codice personaggio (`Cid`); `stato` = `parked` (in garage), `out` (fuori), `impounded` (sequestrato); `garage` = id da `data/garage.txt`; `colore1`/`colore2` 0..159; `acquisto` = secondi Unix; `motivo` = `distrutta` o `abbandonata` (solo sequestrato); `prezzo` = prezzo pagato; `tariffa` = costo di uscita dal sequestro. Venduto = chiave cancellata. Al riavvio del server gli stati `out` tornano `parked` |
| `handposes` | `codice=posa\|...` | Oggetti in mano cambiati dallo staff (`HandPose.PackAll`) |
| `vehicles:<cid>` | `1\|targa;targa;...` | Indice per personaggio delle targhe possedute (`VehicleRules.IndexPack`); aggiornato a ogni acquisto/vendita e riscritto al caricamento. Il collegamento completo è anche ricostruito da `veh:*` all'avvio |

- Un solo veicolo `out` per personaggio; i garage hanno capienza (`posti` in `data/garage.txt`) contata su tutti i veicoli assegnati; l'acquisto sceglie il garage libero più vicino, il richiamo richiede di essere entro 15 m dal garage del veicolo, il parcheggio entro 15 m da un garage, con l'auto entro 20 m dallo stesso garage.
- Sequestro: auto distrutta (entità sparita) o abbandonata (ritorno in lobby; con una disconnessione torna invece in garage senza multa) va in `impounded` con la tariffa del punto `sequestro` più vicino (o `ench_impound_fee`); il riscatto scala prima i contanti e poi la banca e riporta l'auto in garage. Regole disattivabili con `ench_impound_destroyed 0` / `ench_impound_abandoned 0` (torna in garage).
- Baule e cruscotto usano già `stash:veh:<TARGA>` e `stash:glove:<TARGA>`: il veicolo di proprietà viene creato con la sua targa e non è temporaneo, quindi il contenuto si ritrova. Noleggi, mezzi di lavoro e traffico restano provvisori.

### Fatture e multe (M3)

| Chiave | Formato | Note |
|---|---|---|
| `invoice:<id>` | `1\|id\|debitore\|lavoroEmittente\|emittente\|importo\|motivo\|creata\|scadenza\|stato\|pagataIl\|pagataDa` | Fattura/multa (`Invoice.Pack`). `id` intero positivo progressivo; `debitore` = codice personaggio (`Cid`); `lavoroEmittente` = id lavoro o vuoto (sistema/script); `emittente` = `Cid` di chi l'ha emessa o vuoto; `importo` 1..1.000.000.000; `motivo` con `Items.Esc` (max 80, senza `|` né caratteri di controllo); `creata`/`scadenza` secondi Unix (`scadenza` 0 = nessuna scadenza); `stato` salvato `open` o `paid` (lo stato `expired` si calcola quando `open` e `now > scadenza`); `pagataIl` secondi Unix (0 se aperta); `pagataDa` = `Cid` di chi ha pagato |
| `invoices:<cid>` | `1\|id;id;...` | Indice delle fatture del debitore (`InvoiceRules.IndexPack`); riscritto al caricamento e a ogni emissione |

- Pagamento: solo il debitore, una volta sola; scala prima i contanti e poi la banca; se la fattura ha un `lavoroEmittente` valido accredita `society:<lavoro>`; lascia righe in `ledger` (motivo `Pagamento fattura`) e in `actions` (`fattura:pagata`, `fattura:emessa`). Una fattura scaduta resta pagabile finché non viene pagata; le conseguenze del mancato pagamento sono rimandate a M4.4.
- Emissione da script: export `CreateInvoice(codiceDebitore, lavoroEmittente, importo, motivo, giorniScadenza)` (0 se i dati non vanno bene); da lavoro: RPC `invoice:create` dal grado `>= grado_cassa` verso un giocatore online, vivo, nello stesso modo ed entro 10 m.

### Moderazione: ban, accessi, personaggi e segnalazioni (M9)

| Chiave | Formato | Note |
|---|---|---|
| `ban:<licenza>` | `1\|licenza\|motivo\|creato\|scadenza\|admin` | Ban per licenza (`license:...`) con `BanEntry.Pack`; `scadenza` secondi Unix, `0` = permanente; `creato` secondi Unix; `admin` = `Cid` dell'admin, `console` o `sistema`. Un ban scaduto viene cancellato al controllo d'ingresso e dalla pulizia ogni 60 s (azione `ban:scaduto` in `actions`) |
| `ban:<licenza>` (v2) | `2\|licenza\|motivo\|creato\|scadenza\|admin\|id,id` | Come sopra, con in coda gli altri account collegati (max 12); si scrive solo se ce ne sono |
| `allow:<id>` | `1\|id\|nome\|creato\|da` | Persona approvata (`AllowEntry`); vale solo con `ench_access_list 1` |
| `staff:<licenza>` | `1\|licenza\|nome\|permessi\|dal\|da` | Membro dello staff (`StaffEntry`, solo licenze Rockstar `license:...`); `permessi` = `*` (tutti) oppure id validi separati da virgola (`giocatori`, `economia`, `teletrasporto`, `noclip`, `moderazione`, `segnalazioni`, `accessi`, `note`, `comandi`, `risorse`, `server`, `permessi`); pubblicati nella State Bag `adminperms` del giocatore online (`ServerMain.Staff.cs`); le voci con licenza o permessi non validi si ignorano all'avvio |
| `access` | `1\|seq\|count\|seq\|time\|license\|name\|result\|detail;...` | Storico accessi (`AccessBook`): `result` = `ok`, `banned`, `denied`; tetto `ench_access_cap` (default 300, min 10, max 1000) con rotazione; testi con `Items.Esc` |
| `recent_chars` | `1\|seq\|count\|seq\|time\|cid\|name\|license\|slot;...` | Ultimi personaggi giocati (`RecentBook`, aggiornato quando si sceglie/entra un personaggio), tetto 200 con rotazione |
| `report:<id>` | `1\|id\|reporterCid\|reporterName\|testo\|creato\|stato\|chiusoDa\|chiusoIl\|nota` | Segnalazione `/report` (`Report.Pack`); `stato` = `open` o `closed`; `testo` 1..200 con `Items.Esc`; `nota` facoltativa alla chiusura |
| `feedback:<id>` | `1\|id\|cid\|nome\|tipo\|argomento\|testo\|creato\|stato\|fattoDa\|fattoIl` | Nota della guida (`Feedback.Pack`); `tipo` = `ok`, `no`, `idea`; `stato` = `open` o `done`; al massimo 200 aperte per personaggio. Copia leggibile in `ench_core/data/note_giocatori.csv` (separatore `;`, con le segnalazioni) |
| `feedback_import` | `1` | Le prove del vecchio registro azioni sono già state copiate |

- I ban si consultano e gestiscono dal pannello F10 (scheda Ban) o dai comandi `ban`/`unban`/`bans`; le RPC admin `admin:bans`/`ban`/`unban`/`history`/`characters`/`reports`/`reportClose` chiedono i permessi delle loro schede (Ban e scarcerazione, Accessi e approvati, Segnalazioni), mentre il proprietario ACE `ench.admin` li ha sempre tutti.

### Criminalità e attività (M8)

- **Nessuna chiave KVP nuova**: il registro di raccolta (cooldown e tetto orario per personaggio) e la preparazione in corso stanno in memoria/sessione e si azzerano al riavvio; `char v4` e `stash v1` invariati.
- Dati in `ench_core/data/attivita.txt`: punti di `raccolta` (oggetto, quantità 1..20, cooldown 5..3600 s, tetto orario quantità..1000), `stazione` (tipo), `ricetta` (fino a 4 ingredienti, risultato, secondi 1..300, costo 0..1.000.000), `mercato` e `prezzo` (1..1.000.000). Nel file di casa: 2 piantagioni di `canapa` (3 pezzi, 45 s, 15/ora), 2 laboratori, ricetta `bustina` (3 canapa + 10 $, 10 s), 1 mercato nero che compra `bustina` a 75 $. Coordinate di partenza da verificare in gioco.
- Oggetti nuovi: `canapa` (50 g, max 40) e `bustina` (20 g, max 20), non in vendita al negozio né in armeria.
- Registri: `ledger` (`Preparazione`, `Rimborso preparazione`, `Mercato nero`); `actions` (`raccolta`, `preparazione:avvio`, `preparazione:pronta`, `mercato:nero`).

### Telefono: messaggi, rubrica, notifiche (M7)

| Chiave | Formato | Note |
|---|---|---|
| `messages:<cid>` | `1\|ultimaSequenza\|numeroVoci;seq\|quandoUnix\|da\|a\|letto(0/1)\|testo;...` | Storico dei messaggi del personaggio (`MessageBook`, M7.2): contiene sia inviati sia ricevuti; `da`/`a` = codici personaggio; testo 1..160 con `Items.Esc`; tetto `ench_msg_cap` (default 50, 10..500) con rotazione dei più vecchi. Alla cancellazione del personaggio la chiave resta (come gli altri registri) |
| `contacts:<cid>` | `1\|numero;codice\|nome;...` | Rubrica del personaggio (`ContactBook`, M7.3): max 50 contatti, `nome` con `Items.Esc`; quando si toglie l'ultimo contatto la chiave viene cancellata |
| `notices:<cid>` | `1\|ultimaSequenza\|numeroVoci;seq\|quandoUnix\|tipo\|letta(0/1)\|testo;...` | Centro notifiche del personaggio (`NoticeBook`, M7.3): `tipo` = `info`, `ok`, `warn`, `error`, `money`; testo 1..200 con `Items.Esc`; tetto `ench_notice_cap` (default 30, 5..200) con rotazione |

- Il **numero** di un personaggio è il suo codice (`Cid`): non esiste una chiave di mappatura. Le notifiche le scrive il server con `PushNotice` (messaggi, squilli, fatture/multe, stipendi e paghe, sequestri auto, fine affitto, export `Notify`). I contatori non letti stanno in State Bag `msgunread` e `noticesunread`. `salva` include `messages:`, `contacts:` e `notices:` nel backup insieme agli altri prefissi.

### Abitazioni (M6)

| Chiave | Formato | Note |
|---|---|---|
| `house:<cid>` | `1\|cid\|idCasa\|stato\|dal\|fino` | Contratto della casa del personaggio (`HouseContract.Pack`, M6): `stato` = `rented` (affitto, `fino` = scadenza in secondi Unix, `fino > dal`) o `owned` (proprietà, `fino = 0`). Un personaggio ha una sola casa e una casa un solo inquilino/proprietario; alla scadenza dell'affitto la chiave viene cancellata (azione `casa:fine`) |
| `stash:casa:<cid>` | `Stash v1` (invariato) | Armadio della casa (posti `ench_house_slots` 30, kg `ench_house_kg` 80): si apre solo da dentro casa (`casa:armadio`); **non viene mai svuotato** alla fine dell'affitto, chi torna lo ritrova |

- Ingresso in un'istanza dedicata per casa (`bucket 20000 + indice` in `case.txt`), solo dalla porta e con contratto attivo; uscita con `casa:esci` (o per morte/cambio modalità/disconnessione) verso la porta o il bucket della modalità. La posizione dentro casa non viene mai salvata come posto in città.
- Registri `actions`: `casa:affitto`, `casa:rinnovo`, `casa:acquisto`, `casa:fine`; movimenti in `ledger` (`Affitto casa`, `Rinnovo affitto`, `Acquisto casa`). `salva` include `house:` e gli armadi (`stash:casa:<cid>`) nel backup.

### Abbigliamento, armerie e oggetti (M5)

- **Nessuna chiave KVP nuova**: i capi comprati aggiornano `Look` dentro `char v4`; le coordinate di negozi di abbigliamento e armerie sono in `citta.txt` (di partenza, da verificare in gioco con `pos`).
- Prezzi: `ench_core/data/abbigliamento.txt` (per tipo di capo) e `ench_core/data/armeria.txt` (per oggetto); il negozio generale continua a usare i prezzi di `Items.cs` (in RP non vende armi, munizioni e kit di riparazione).
- Oggetti nuovi in `Items.cs`: `bandage` (benda: cura 25, 100 g, prezzo 30/30/50), `smg` (WEAPON_SMG, usura 2 per caricatore), `ammo_smg` (30 colpi), `shotgun` (WEAPON_PUMP_SHOTGUN, usura 2,5 per caricatore), `ammo_shotgun` (8 cartucce). In `actions`: `acquisto` (negozio), `abbigliamento`, `abbigliamento:completo`, `armeria`.

### Carcere e multe (M4)

- **Pena rimasta**: KVP `jail:<cid>` = `1|secondi rimasti|totale|grado di chi ha arrestato|codice di chi ha arrestato|motivo|x,y,z,h del ritorno` (`JailRecord` in `src/Logic/Justice.cs`), scritta all'arresto, ogni 10 secondi e all'uscita, cancellata al rilascio o eliminando il personaggio, compresa nella copia di sicurezza. Il tempo scorre solo in cella: fuori dal gioco è fermo e riprende al rientro in Full RP o Semi RP; `char v4` e `stash v1` restano invariati.
- Le multe (`police:fine`) sono normali fatture `invoice:<id>` con `lavoroEmittente = <lavoro dell'agente>` (di casa `police`): si pagano dall'app Fatture e accreditano `society:<lavoro>`. Se non pagate restano un debito aperto (nessuna conseguenza automatica oltre alla scadenza).
- In `actions` finiscono `carcere:arresto`, `carcere:rilascio` e `multa:emessa`.

### Backup e ripristino

- `backup.bat` copia `server-data` in `backups\<data-ora>` (esclusi `cache`, `crashes`, `logs`), tiene i 15 più recenti. **Contiene `secrets.cfg`**: non va condiviso né versionato.
- Il comando `salva` (e il salvataggio periodico) scrive in `ench_core/data/backup-<0..6>.txt` (giorno della settimana) una copia testuale leggibile delle chiavi `char:`, `stash:`, `account:`, `phone:`, `veh:`, `vehicles:`, `invoice:`, `invoices:`, `ban:`, `report:`, `feedback:`, `house:`, `messages:`, `contacts:`, `notices:` e delle chiavi `ledger`, `actions`, `access`, `recent_chars` in righe `chiave=valore`; 7 file a rotazione. Si può ripristinare una chiave da lì in emergenza.
- Personaggi eliminati: restano in `deleted:char:<license>:<slot>` finché non se ne elimina un altro nello stesso posto (i file di backup restano finché non ruotano).

## Aggiungere un oggetto

1. `src/Logic/Items.cs` → array `All`: nome (solo `a-z0-9_-`), etichetta, grammi, `Max` (default 20), effetti (`Heal`, `Food`, `Water`, `ExtraGrams`), `Usable`, `Keep` (non si può lasciare in un deposito, es. telefono), prezzi (`Price` lobby/Drift, `SemiPrice`, `FullPrice`), campi arma (`Weapon`, `Ammo`, `WearHit`, `WearLoad`, `Repairs`).
2. `web/src/lib/items.ts` → nome, etichetta, descrizione, icona (mirror obbligatorio: gli oggetti di casa usano le icone Lucide di `items.ts`, i PNG in `oggetti/` servono per quelli aggiunti da altri script).
3. Icona in `server-data/resources/[nexo]/ench_nui/oggetti/<nome>.png` (le icone animate Rive si rigenerano con `node rive/build.mjs`, vedi `LEGGIMI.md`).
4. `build.ps1` e `test.ps1`. Gli oggetti si danno da console (`dai <id> <oggetto> [quantità]`), da F10 o dal negozio.

Per gli oggetti di altri script: `exports.ench_core:RegisterItem(...)` (runtime) oppure `ench_bridge/dati/oggetti.lua` (vedi `COMPATIBILITA.md`).
