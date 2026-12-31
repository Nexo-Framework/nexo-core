# nexo_cyberbar

La Cyber Bar di Patoche diventa un lavoro NEXO: niente ESX, niente SQL, niente risorse di altri.

- **Lavoro `cyber`** in `[nexo]/ench_jobs/config/lavori.cfg`: Barman, Ballerina, Vicecapo, Capo; su invito, cassa, stipendio e deposito.
- **Bancone** (`config.lua`, `Config.bancone`): con E si apre il bancone, con l'aspetto dell'inventario: 9 bibite NEXO 6 con icona, dettagli, quantità e la tua borsa accanto. La pagina è in `ui/`, il sorgente in `web/bancone` (`npm.cmd run build:bancone`); le icone sono quelle di `ench_nui/oggetti/`. Soldi (prima contanti poi banca), posto nell'inventario e distanza li controlla il server; l'incasso va nella cassa `society:cyber`.
- **Frigo** (`Config.frigo`): solo per i dipendenti in turno; apre il deposito condiviso `cyber_fridge` (30 posti, 50 kg).
- Le bibite sono oggetti di `Items.cs` (`nexo_lager`, `nexo_classic`, `nexo_ipa`, `nexo_sunrise`, `nexo_power`, `nexo_ice`, `nexo_milk`, `nexo_energy`, `nexo_juice`) con icona in `ench_nui/oggetti/` e prop in mano in `nexo_consumi`. I prop sono i `boisson_*` della mappa; senza la mappa si vede solo il gesto.
- `nexo_consumi` fa vedere a schermo l'animazione di mangiare/bere quando l'inventario usa cibo o bevande (`ench_core:client:consumed`).
- Per spegnere il bancone/frigo: `#` davanti a `ensure nexo_cyberbar` in `moduli.cfg`.

EN: NEXO-native Cyber Bar job (no ESX/SQL): `cyber` job in `lavori.cfg`, drink menu at the counter, shared staff fridge, NEXO 6 drink items and consumption animations. Server validates money, distance, carry space and job duty.
