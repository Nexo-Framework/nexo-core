# Nexo Telefono in mano

Quando apri il telefono di Nexo (F3) il personaggio lo tira fuori e lo tiene in mano, con le app disegnate sul suo schermo: il pollice segue il cursore e tocca dove clicchi. Puoi camminare e guidare mentre lo usi, e gli altri giocatori lo vedono. Serve Nexo Legacy.

**Installazione:** copia `nexo_telefono` in `server-data/resources`, aggiungi `ensure nexo_telefono` in fondo a `server.cfg` (o in `moduli.cfg`, se c'è) e riavvia il server.

| Comando | Cosa fa |
|---|---|
| F3 | apre e chiude il telefono |
| V con il telefono aperto | cambia visuale: dietro la spalla, prima persona, di fronte |
| `/telefono spalla`, `occhi` o `classica` | sceglie la visuale |
| `/telefono modello <nome>` | sceglie il telefono tra quelli di `config.lua`: `nexo` ha lo schermo vero, quelli di GTA mostrano le app in un pannello |

**Zoom:** tieni il tasto destro e gira la rotella; lasciato il tasto lo zoom resta e il telefono si usa. Con la risorsa `nexo_telefono_anim` si sceglie l'animazione dal pannello a sinistra (frecce su e giù, freccia destra per rivederla): il personaggio la fa vedere da davanti, poi le app tornano sullo schermo. `/animazioni_telefono` a telefono chiuso apre lo stesso pannello.

Con la **torcia** accesa (pulsante nel telefono) il personaggio tiene il telefono davanti a sé anche dopo averlo chiuso: il braccio e la luce seguono dove guardi.

In moto, in acqua e mentre miri il telefono resta solo a schermo. Mentre scrivi un messaggio il personaggio sta fermo.

**EN:** opening the Nexo phone (F3) makes your character hold it, with the apps drawn on its real screen; you can walk and drive, and other players see it. Requires Nexo Legacy. Copy the folder into `server-data/resources`, add `ensure nexo_telefono` at the end of `server.cfg`, restart. V changes the view. Hold the right mouse button and scroll to zoom; let go and the zoom stays while you use the phone. With `nexo_telefono_anim` you pick the animation (arrow keys). With the torch on (button in the phone) the character holds the phone out and the arm follows where you look. Settings are in `config.lua`.

Tutti i diritti riservati. All rights reserved.
