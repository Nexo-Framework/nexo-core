# Mappe di altri autori

Queste parti di Nexo sono nostre, ma lavorano dentro mappe fatte da altri. Le mappe non sono in questo progetto: si prendono dal loro autore. Senza la mappa lascia spenta la parte che la usa.

| Mappa | Autore | Dove si trova | Cosa accende |
|---|---|---|---|
| Cyber Bar V2 | Patoche (Patoche-Mapping) | [forum Cfx.re](https://forum.cfx.re/t/mlo-cyber-bar-v2/4769478), [GTA5-Mods](https://www.gta5-mods.com/maps/mlo-cyber-bar-fivem-sp) | `nexo_cyber` (schermi e ingressi delle modalità), `nexo_cyberbar` (bancone, frigo, lavoro) |
| Internet Coffee 1.0 | Moreo Design (Moreo TM) | [GTA5-Mods](https://www.gta5-mods.com/maps/gta-v-internet-coffee-mlo-fivem-sp) | `nexo_internetcafe` (cartelli animati sulla facciata) |
| RB Ring | probabilmente LMtrs, da un circuito di Assetto Corsa (Kunos Simulazioni) | [Patreon](https://www.patreon.com/posts/red-bull-ring-sp-87372308), a pagamento | gara a RB Ring in iPower e Moto Sprint, `nexo_rbring` (cartelloni animati) |

Grazie agli autori. Le loro pagine non indicano una licenza che permetta di ripubblicare i file: non aggiungerli a una copia di questo progetto. Se sei uno degli autori e vuoi cambiare o togliere una citazione, apri una segnalazione.

## Come si accendono

1. Scarica la mappa e mettila in `server-data/resources` (nel pacchetto della release: `resources`). Il nome della cartella deve essere `patoche_cyberbar_map`, `moreo_coffeenet` o `rbring`.
2. In `moduli.cfg` togli `#` davanti alla mappa e alle risorse che la usano.
3. Per la Cyber Bar togli `#` anche davanti alle righe di `[cyber]` in `[nexo]/ench_jobs/config/lavori.cfg`.
4. Zone verdi e luoghi sulla mappa: togli `--` davanti a Cyber Bar e Internet Coffee in `nexo_zone/config.lua` e `nexo_mappa/config.lua`.
5. Riavvia il server.

Le posizioni sono state prese dalle copie usate da noi: con un'altra versione della mappa un cartello può risultare spostato. Con la Cyber Bar originale le quattro TV restano spente (la nostra copia ha schermi modificati), ma l'ingresso alla modalità funziona lo stesso. Le due moto della sala giochi aprono Moto Sprint e Moto Cross.

EN: these parts of Nexo work inside maps made by other people. The maps are not included: get them from their authors (table above), use the folder names listed in step 1, then uncomment their lines in `moduli.cfg`, `lavori.cfg`, `nexo_zone/config.lua` and `nexo_mappa/config.lua`. The RB Ring author is our best match, not confirmed. The authors' pages state no licence that allows redistribution, so do not add their files to a copy of this project. With the original Cyber Bar the four TVs stay dark, but they still let you enter a mode.
