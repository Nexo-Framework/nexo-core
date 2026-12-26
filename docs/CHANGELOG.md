# Changelog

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
