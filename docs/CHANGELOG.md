# Changelog

## 0.2.0-beta.1

### Modalità, menu e strumenti nuovi

- Novità: PvP Mappe e PvP Squadre, Moto Sprint e Moto Cross, inventario nuovo con laboratorio, mappa sul tablet (M), HUD da F7, zone verdi, danno delle armi, regole PvP, effetti di gare, NOS e uccisioni, icone delle modalità, orario da F10, telecamera che si libera da sola, script più leggeri.
- PvP Mappe usa luoghi di GTA; PvP Squadre usa luoghi di GTA. Cyber Bar, Internet Coffee e RB Ring: le nostre parti ci sono, le mappe si prendono dai loro autori (`docs/MAPPE.md`).
- Le gare usano auto e moto di GTA con la livrea Nexo 6 (`nexo_livree`): Bati, Sanchez, Massacro, Jester, Dominator, Gauntlet e Buffalo da gara. Moto Sprint ha anche Hakuchou, FCR 1000, Hakuchou Drag e Shotaro.
- `backup.bat` non cancella più le copie fatte a mano.


Grafica nuova (da ENCH 2, l'altro progetto NEXO), otto modalità in più e telefono tenuto davvero in mano.

- Aspetto diverso per ogni modalità (HUD, pausa, menu): temi in `web/src/themes.css`, scelta in `web/src/lib/theme.ts`.
- F5 con foto e filtri, notifiche e menu pausa di ENCH 2, tachimetro Drift con angolo e freno a mano, suoni dei menu.
- Creatore del personaggio: 567 tatuaggi del gioco (fino a 64), punti del viso da trascinare, tutti i 13 dettagli di pelle e corpo, orecchini, orologio e bracciale (anche in negozio), zoom con la rotellina, Ctrl+Z e Ctrl+Y. I personaggi già creati restano validi.
- Drift: NOS con Shift, turbo e temperatura delle gomme nel tachimetro; gare a checkpoint con `/gara` (giri, tempi, classifica), percorso modificabile da F10 > Server > Drift.
- Colpi alla testa nell'elenco delle uccisioni; riquadri di Gungame (livello e prossima arma) e Duello (punteggio, round, avversario).
- Sport (calcio), GTA alle origini, telecamere e prima persona (`ench_camera`), pannello F10 Visuali.
- Selfie: viso e braccio seguono la telecamera. Torcia del telefono (pulsante o tasto L), visibile agli altri; tasto destro per muoverla, rotella per lo zoom.
- Telefono: GPS, Fotocamera, Galleria, Mirino. Controller nei menu e ruota dei menu.
- Il telefono di un altro script può prendere il posto del nostro solo in Full RP e Semi RP: F3 apre quello, F9 le app di NEXO (eventi `phoneOutside`, `phoneOutsideOpen`, `phoneKey` in `docs/PROTOCOL.md`).
- Concessionario visitabile: interno caricato, auto esposte e acquisto sul posto (`data/concessionario.txt`). Interni mancanti di GTA in `data/interni.txt`; monolocale e attico hanno un interno vero.
- `nexo_telefono`: il personaggio tiene in mano il telefono, con le app sul suo schermo, visibile anche agli altri. Modello 3D originale (`tools/telefono-3d`).
- `nexo_sporgenza`: in Arena ci si sporge con Q / E mentre si mira; riparo sul tasto sopra TAB.
- Le tue risorse si accendono in `server-data/moduli.cfg`, che gli aggiornamenti non toccano.
- Modalità nuove da ENCH 2: Aim Lab, Rush District, iPower (sfide in auto, anche contro i bot), Extraction, Battle Royale e Zombie. Le ultime due in ENCH 2 erano solo annunciate.
- Radio in auto: tocca Q per accenderla, tienilo per scegliere la stazione; `/radio` apre il pannello. L'elenco `ench_radio/data/stazioni.json` è vuoto: le stazioni le aggiunge chi gestisce il server.
- `/mirino`: mirino personale e reticoli dei fucili di precisione. TAB nelle modalità con le armi apre la ruota. Con il mirino personale acceso quello di GTA non compare più, nemmeno sparando senza mirare. Ora è acceso di fabbrica.
- Una risorsa di armi può dare le sue all'Arena (`ench_arena_armi`) e i nomi alla ruota (`ench_armi_modulo`).
- Chat diversa per modalità: aspetto (`web/src/modules/chat/looks.ts`), distanza e attesa fra i messaggi (`src/Logic/ChatRules.cs`), comandi `/do`, `/try`, `/dices`, `/ooc`, `/v`, parole nascoste in `ench_nui/data/filtro.txt`.
- L'HUD resta quello di NEXO Legacy con le icone animate.
- Aggiornamento automatico all'avvio da `nexo-legacy-aggiornamento.zip` (`aggiorna.ps1`), oppure da solo a server acceso, con un avviso di 10 secondi (`ench_aggiorna`; `set ench_aggiorna_auto 0` per farlo a mano da F10 > Risorse). Le altre risorse si ricaricano con `ench_aggiorna/coda/riavvia.txt`. Riavviare `ench_core` riaccende anche le risorse che ne dipendono e salva chi gioca.
- Il server si chiama Nexo Core Legacy, anche sul Desktop ("Avvia Nexo Core Legacy"): con due server NEXO sullo stesso PC, il secondo aggiunge il nome della sua cartella alle sue due icone.

EN: look and menus come from ENCH 2 (one theme per mode, new F5 page, pause menu, notifications, Drift speedometer); character creator with 567 tattoos, face points to drag and full skin details; Drift NOS, tyre temperature and checkpoint races (/race); headshots in the kill feed; football, top-down GTA, camera editor, GPS, photos and gamepad support; the character holds the phone in hand and can lean with Q / E in Arena; car radio (add your own stations); your own resources load from moduli.cfg. Server features are unchanged.

## 0.1.1-beta.1 (26/12/2026)

Cambia solo l'avvio del server. Le risorse di gioco sono le stesse della 0.1.0-beta.1, quindi txAdmin continua a usare quella release.

- Primo avvio più semplice: `avvia_server.bat` chiede la chiave nella finestra e la salva da solo; `cambia_chiave.bat` la cambia.
- Se manca il server FiveM, `avvia_server.bat` lo scarica da solo dal sito ufficiale di Cfx.re.
- Se la cartella è incompleta, `avvia_server.bat` lo dice subito e spiega cosa fare.
- README: estrarre lo ZIP e icone sul Desktop spiegati passo per passo.

EN: only the server start changes; game resources are the same as 0.1.0-beta.1, so txAdmin keeps using that release. Easier first start: the window asks for the key and saves it; `cambia_chiave.bat` changes it. The FiveM server is downloaded from the official Cfx.re website when missing.

## 0.1.0-beta.1

Prima versione pubblica. Le prove automatiche passano; molte funzioni sono ancora da provare in gioco con più persone.

- Personaggi, inventario, depositi, usura, esperienza, telefono, chat.
- Full RP e Semi RP: lavori, società, fatture, veicoli e garage, polizia e carcere, medici, abbigliamento, armerie, case, attività.
- Arena, Gungame, Duello, Drift, Gang War.
- Pannello admin F10, permessi dello staff, ban, segnalazioni, guida in gioco F1.
- Server in italiano e inglese (`ench_lang`).
- Ponti per script ESX, QBCore e Qbox, spenti di fabbrica.
- Di fabbrica entra solo il computer che ospita il server (`ench_local_only`); controlli Discord, Steam e anti-cheat spenti.

EN: first public release. Automated tests pass; many features still need in-game testing with several players. By default only the hosting computer can join.
