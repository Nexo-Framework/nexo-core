# Mappa sul tablet (`nexo_mappa`)

Si apre con **M** in tutte le modalità; M oppure ESC, una volta, la chiude. Si chiude da sola se vieni colpito, muori o cambi modalità.

- **Luoghi**: quello che c'è nella modalità in cui sei, con distanza e pulsante "Portami qui". Dal menu a tendina si guardano anche le altre modalità. I luoghi sono letti dai file delle modalità (`[nexo]/<risorsa>/data`): se sposti una zona lì, la mappa si aggiorna entro un minuto.
- **Livelli**: 9 stili di nomi, 2 stili per autostrade, vie urbane e sterrate, codici postali, categorie da accendere o spegnere.
- **Zone** (solo Full RP e Semi RP, in servizio): zone di emergenza con nome, raggio, durata e colore. Chi può crearle è in `config.lua`, `Config.Enti`.
- **Aspetto**: 6 temi, colori, suoni. Ogni giocatore ha i suoi.

File: `config.lua` (tasto, locali, enti, tablet in mano), `luoghi.lua` (lettura dei luoghi), `server.lua`, `client.lua`; la pagina è in `web/mappa` (`npm.cmd run build:mappa`), prova in `test/mappa/prova.py`.
Foto satellitari: vedi `ui/foto/FONTE.txt`. Mappa disegnata e codici postali: fatti da noi, `progetti/mappa`.

EN: map tablet on the M key. Places come from each mode's own data files; emergency zones are limited to the on-duty jobs listed in `Config.Enti`.
