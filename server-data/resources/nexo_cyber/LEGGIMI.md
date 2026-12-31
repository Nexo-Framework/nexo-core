# nexo_cyber

Le 4 TV, gli 11 computer e i due schermi del cabinato arcade della Cyber Bar mostrano una modalità ciascuno e ne sono l'ingresso (tasto E). Dalla città (Full RP, Semi RP) E va tenuto premuto un secondo. Nella sala giochi, sul cabinato arcade "Radlands Revenge" davanti a cui si passa, ci sono due schermi affiancati: PvP Squadre a sinistra e PvP Mappe a destra.

- Cambiare modalità a uno schermo: in `schermi.lua` scambia `modo` tra due righe, poi `restart nexo_cyber`.
- Spegnere tutto: `#` davanti a `ensure nexo_cyber` in `server-data/moduli.cfg`. Mappa, autore e accensione: `docs/MAPPE.md`.
- Schermi animati: `animati.lua` proietta tre pagine Svelte (`ui/animati`): una con i 15 ingressi (4 TV e 11 computer), una con i due schermi 4:3 del cabinato arcade (PvP Squadre e PvP Mappe) e una con gli 8 loghi Nexo 6 della mappa (insegna, manifesto, targhe, porte). Si muovono solo quelli vicini e inquadrati: al massimo 4 a 30 fotogrammi al secondo e 6 a 15 (`PRIMI` e `ALTRI`).
- Cambiare un'animazione: `web/schermi/scene.ts` (modalità) o `loghi.ts` (loghi), poi `npm.cmd run build:schermi` in `web` e `restart nexo_cyber`.
- Tornare alle immagini ferme: metti `PRIMI, ALTRI = 0, 0` in `animati.lua`. Le immagini ferme di riserva sono in `stream/nexo_schermi.ytd` e `stream/nexo_loghi.ytd`.
- Alcune scene usano le foto di `ench_nui/data/banners`.

Pallino, scheda e tasto sono di `nexo_target`, che deve essere acceso: senza, si entra da F5.

Le due moto da sala giochi sono gli ingressi di Moto Sprint e Moto Cross (`moto.lua`). Al loro posto si vedono, guardando il cabinato, la Mirage a sinistra e la KTM da cross a destra: `mostra = ''` rimette quella della mappa.


EN: the bar's 4 TVs and 11 PCs each show a game mode and let you enter it with E (hold it for a second from the city). In the arcade room, the two screens of the "Radlands Revenge" arcade cabinet show PvP Teams on the left and PvP Maps on the right. Swap `modo` in `schermi.lua` to move a mode.
