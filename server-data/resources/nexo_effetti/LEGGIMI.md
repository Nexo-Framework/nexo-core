# Nexo Effetti

`stream/nexo_noclip.ypt` è fatto con Catalyst e contiene due effetti usati dal noclip:

- `noclip_via`: anelli azzurri salgono dai piedi alla testa e il personaggio si scioglie in scintille
- `noclip_arrivo`: le scintille tornano al centro, un lampo, poi un'onda sul terreno

Per cambiarli: apri `progetti/catalyst/nexo_noclip.ctlst` con Catalyst, oppure modifica i numeri in `progetti/catalyst/costruisci.py` e lancialo con `py -3.14 costruisci.py` (riscrive il progetto da capo). In Catalyst apri **tutte e due** le schede degli effetti prima di esportare (altrimenti Catalyst si chiude), poi File, Export YPT, Legacy. Lancia `py -3.14 controlla.py nexo_noclip_legacy.ypt`: deve dire 0 errori, perché senza Target Domain il gioco si chiude. Infine copia `nexo_noclip_legacy.ypt` qui in `stream/` con il nome `nexo_noclip.ypt` e riavvia il server.

**EN:** Catalyst effects used by noclip: `noclip_via` (vanish) and `noclip_arrivo` (appear). Edit `progetti/catalyst/nexo_noclip.ctlst` in Catalyst, or the numbers in `costruisci.py` and run it. Open both effect tabs before exporting as Legacy (Catalyst crashes otherwise), run `controlla.py` on the file (0 errors: a missing Target Domain crashes the game), copy here as `nexo_noclip.ypt`, restart the server.
