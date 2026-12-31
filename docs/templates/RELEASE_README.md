# NEXO Core Legacy — server pronto (FiveM Legacy)

Questa cartella contiene la parte pronta da avviare di NEXO Core Legacy: risorse `[nexo]`, ponti `[compat]` (ESX, QBCore, Qbox) e risorsa di esempio `[esempio]`, piu' i file di configurazione. Non contiene segreti (`secrets.cfg`), dati dei giocatori, `cache`, `db` ne' il programma FXServer.

EN: this folder is the ready-to-run part of NEXO Core Legacy: `[nexo]` resources, `[compat]` bridges and sample resource, configuration files, and no secrets/player data/cache/database/FXServer binary.

## Con txAdmin (consigliato)

1. Avvia txAdmin con un FXServer Legacy aggiornato (build minima: vedi `txadmin/recipe.yaml` nel repository).
2. Nel **Server Deployer** scegli **Remote URL Template** e incolla l'URL di `recipe.yaml` di NEXO (oppure incolla il contenuto YAML in **Custom Template**).
3. txAdmin chiede la chiave Cfx.re e riempie da solo `sv_licenseKey`, endpoint, posti massimi e il tuo account come admin master (`group.admin`, che ha `ench.admin`).
4. Premi **Next**: la ricetta scarica questa release, mette `server.cfg` e crea `secrets.cfg` da `secrets.cfg.example`. Nessun database richiesto.

EN: in txAdmin Server Deployer use Remote URL Template or Custom Template with NEXO's `recipe.yaml`; txAdmin fills license, endpoints, max clients and adds your account as master admin. No database needed.

## A mano (senza txAdmin)

1. Copia il contenuto di questa cartella nella cartella dati del tuo FXServer Legacy (quella con `server.cfg` e `resources/`).
2. Copia `secrets.cfg.example` in `secrets.cfg` e metti la tua `sv_licenseKey` (chiave gratuita su https://portal.cfx.re).
3. Avvia FXServer da questa cartella con `+exec server.cfg`, entra una volta con il tuo account e copia dalla console la riga `... e' entrato - license:...`.
4. Aggiungi in `secrets.cfg`, senza cancelletto: `add_principal identifier.license:LA_TUA_LICENSE group.admin`, poi riavvia. Da li' premi **F10** in gioco per il pannello admin.

EN: copy the folder as FXServer data folder, copy `secrets.cfg.example` to `secrets.cfg`, set `sv_licenseKey`, start with `+exec server.cfg`, join once, copy your `license:...` from the console into `secrets.cfg` as `add_principal identifier.license:... group.admin` and restart. Press F10 in game for the admin panel.

## Dopo il primo avvio

- **Lingua**: `setr ench_lang "it"` in `server.cfg` (metti `"en"` per l'inglese).
- **Chi entra e anti-cheat**: `sicurezza.cfg` (Steam/Discord/lista approvati/guardia). Di fabbrica entra solo il computer che ospita il server: per aprirlo agli altri metti `set ench_local_only 0` e, se installi a mano, `"0.0.0.0:30120"` nelle due righe `endpoint_add` di `server.cfg`. EN: only the hosting computer can join by default; set `ench_local_only 0` to let others in (manual install: also `"0.0.0.0:30120"` in the two `endpoint_add` lines).
- **Staff e permessi**: il proprietario (ACE `ench.admin` in `group.admin`) apre F10 > **Permessi** e da' a chi vuole il ruolo **Tutto** oppure solo alcuni permessi (teletrasporto, noclip, ban, risorse, server...). I membri dello staff con permessi entrano anche con la lista approvati chiusa.
- **Personalizzazione**: F10 > **Server** per meteo e punti di spawn; F10 > **Comandi** per soldi, oggetti, lavori, ban e tutti gli altri comandi; F10 > **Risorse** per avviare, fermare o riavviare le risorse.
- **Script ESX / QBCore / Qbox**: togli il cancelletto davanti a `exec compat.cfg` in `server.cfg` e leggi `COMPATIBILITA.md` nel repository. Per Discord bot o MySQL copia quei valori in `secrets.cfg`.
- **Dati**: NEXO salva tutto in KVP dentro la cartella del server; `salva` e i backup automatici stanno nella vostra installazione. Non condividere `secrets.cfg` ne' i backup.

EN: language, access rules, staff permissions (F10 > Permissions), weather/spawn (F10 > Server), commands and resources are all managed from F10; ESX/QBCore/Qbox scripts need `exec compat.cfg` and the docs in the repository.

## Licenza

GPL-3.0: vedi `LICENSE`. Componenti di terzi: `LICENZE_TERZI.md`. EN: GPL-3.0, see `LICENSE`; third-party components in `LICENZE_TERZI.md`.

## Bisogno di aiuto?

Documenti e codice: repository del progetto (vedi `AGENTS.md` / `LEGGIMI.md`). Versione in `VERSION`.
