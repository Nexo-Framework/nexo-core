# Nexo Effetti Gara

`stream/nexo_gara.ypt` è fatto con Catalyst: `gara_via` (partenza), `gara_passo` (checkpoint), `gara_scia` (scia della moto), `gara_arrivo` (traguardo), `gara_rientro` (ritorno in moto). Li accende `src/ench_moto/Client/RaceEffects.cs`, solo sulla RB Ring. `nos_fiamma`, `nos_plasma` e `nos_scintille` sono del NOS nel Drift (`src/ench_drift/Client/NosEffects.cs`): si scelgono da F1, con grandezza e colore.

`stream/nexo_uccisioni.ypt`: `uccisione_cenere`, `uccisione_fulmine`, `uccisione_anima`, `uccisione_cristalli` e `morte_killer` (segno su chi ti ha ucciso) della Gang War (`src/ench_gangwar/Client/KillShow.cs`). Si scelgono o si spengono da F1 nella Gang War; i numeri sono in `progetti/catalyst/costruisci_uccisioni.py`.

Spegnerli: `/effetti_gara` in chat (ognuno per sé) oppure `#` davanti a `ensure nexo_effetti_gara` in `moduli.cfg`.
Cambiarli: numeri in `progetti/catalyst/costruisci_gara.py`, `py -3.14 costruisci_gara.py`, in Catalyst aprire **tutte** le schede, esportare per Legacy, `py -3.14 controlla.py file.ypt` (0 errori), copiare qui e riavviare il server.

**EN:** Catalyst race effects, RB Ring only. `/effetti_gara` toggles them for you; comment out the ensure line in `moduli.cfg` to disable them for everyone.
