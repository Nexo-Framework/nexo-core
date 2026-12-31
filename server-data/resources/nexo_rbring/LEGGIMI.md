# nexo_rbring

Cartelloni **Nexo 6** luminosi e animati sulla pista RB Ring e immagini dei checkpoint.

- `cartelli.lua`: i 38 lati dei cartelloni e il disegno di ognuno (`onda`, `corsa`, `corto`, `giri`, `breve`). `ui/banner.js`: le animazioni.
- `stream/nexo_cancelli.ytd`: insegna, montanti e frecce dei checkpoint di Moto Sprint, Moto Cross e iPower (`src/Logic/RaceGate.cs`, `src/Shared/Client/GateDraw.cs`).
- Spegnere: `#` davanti a `ensure nexo_rbring` in `server-data/moduli.cfg` (i checkpoint restano, con i soli montanti).
- Ha una cartella `stream`: dopo una modifica alle immagini serve il riavvio completo del server.

EN: animated Nexo 6 billboards for the RB Ring track and the checkpoint images. Turn it off with `#` in `moduli.cfg`.
