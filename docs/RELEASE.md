# Release pulita e ricetta txAdmin

NEXO si può distribuire in due modi, con lo stesso pacchetto di base:

- **release pulita** (`release/NEXO-<VERSION>.zip`): solo la parte del server (risorse compilate + configurazioni), senza segreti, dati, strumenti di sviluppo né FXServer;
- **ricetta txAdmin** (`txadmin/`): manifest del Server Deployer che scarica quella release, mette `server.cfg` con i segnaposto di txAdmin e crea `secrets.cfg` da `secrets.cfg.example`.

Licenza: GPL-3.0 (`LICENSE`), componenti di terzi in `LICENZE_TERZI.md`. Il deploy vero con txAdmin è ancora da provare.

## `prepara_release.ps1`

```powershell
powershell -ExecutionPolicy Bypass -File prepara_release.ps1             # build + release
powershell -ExecutionPolicy Bypass -File prepara_release.ps1 -SkipBuild  # usa i DLL/bundle già compilati
powershell -ExecutionPolicy Bypass -File prepara_release.ps1 -OutDir C:\NEXO-release
```

Cosa fa:

1. legge `VERSION` (es. `0.1.0-beta.1`) e controlla che `txadmin/server.cfg` abbia i quattro segnaposto richiesti da txAdmin;
2. se non c'è `-SkipBuild`, lancia `build.ps1` (C# + NUI) e poi verifica che i DLL/bundle essenziali esistano;
3. crea `release\NEXO-<VERSION>\` e vi copia:
   - `server.cfg`, `sicurezza.cfg`, `compat.cfg`, `secrets.cfg.example` da `server-data\`;
   - `VERSION` e `LEGGIMI-RELEASE.md` (da `docs/templates/RELEASE_README.md`);
   - `resources\[nexo]`, `resources\[compat]`, `resources\[esempio]`, saltando `obj`, `bin`, `node_modules`, `cache`, `db`, `backups`, `secrets.cfg`, `backup-*.txt`, `note_giocatori.csv`, log, `.pdb` e file temporanei;
4. rifiuta la release se trova file vietati o se `server.cfg` contiene `sv_licenseKey`;
5. crea `release\NEXO-<VERSION>.zip` con percorsi `/` (scompattabile anche su Linux) e `release\NEXO-<VERSION>.zip.sha256`;
6. avvisa se `txadmin/recipe.yaml` cita ancora `Nexo-Framework/nexo-core` o non contiene la versione/lo zip correnti.

`release/` è in `.gitignore`: si rigenera, non si committa. La cartella `server-data\secrets.cfg`, `backups\`, `server\` non vengono mai lette né copiate.

Contenuto tipico (versione 0.1.0-beta.1): 143 file, ~6,7 MB, zip ~2,5 MB.

## `txadmin/`

| File | Ruolo |
|---|---|
| `recipe.yaml` | Ricetta txAdmin (`$engine: 3`, `$minFxVersion: 38435`, `$onesync: on`): scarica `NEXO-<VERSION>.zip` dalla GitHub Release, lo scompatta, copia il contenuto nella cartella del server, scarica `txadmin/server.cfg` come `server.cfg` e copia `secrets.cfg.example` in `secrets.cfg` |
| `server.cfg` | `server-data/server.cfg` adattato a txAdmin: `sv_licenseKey "{{svLicense}}"`, `{{serverEndpoints}}`, `sv_maxclients {{maxClients}}`, `{{addPrincipalsMaster}}`; niente `sv_hostname`/`sv_projectName`/`locale` (si mettono nel Cfx Portal); stessi ACE, impostazioni e `ensure` di NEXO |
| `README.md` | Istruzioni, segnaposto da sostituire, prova con txAdmin e proposta per l'elenco ufficiale |

La ricetta **non usa database**: NEXO salva in KVP; `compat.cfg` resta commentato. `secrets.cfg` viene creato dall'esempio (nessun segreto attivo) e serve per token Discord/MySQL futuri.

### Pubblicare una nuova versione

1. Aggiornare la versione in `VERSION`, `fxmanifest.lua` delle risorse, `web/package.json` (e dove indicato in `docs/DEV_SETUP.md`) e in `txadmin/recipe.yaml` (`version`, URL, tag, nome zip).
2. `build.ps1` e `test.ps1` verdi.
3. `prepara_release.ps1`: controllare gli avvisi su `Nexo-Framework/nexo-core` / versione.
4. Creare su GitHub la release con tag `v<versione>` e allegare `NEXO-<versione>.zip` e `.sha256`.
5. Sostituire `Nexo-Framework/nexo-core` in `txadmin/recipe.yaml` (una volta sola, quando il repository pubblico esiste) e provare il deploy in una cartella vuota con txAdmin e FXServer Legacy pulito.

### Proporre la ricetta nell'elenco ufficiale

Si può usare subito come **Remote URL Template** (URL raw di `recipe.yaml`) o **Custom Template**. Per l'elenco **Popular Recipes** servono: release GitHub pubblica, ricetta che funziona senza modifiche dell'utente, server.cfg con i quattro segnaposto, nessun database obbligatorio, prova su cartella vuota. La proposta si fa con una pull request a `citizenfx/txAdmin-recipes` (`indexv5.json` + cartella della ricetta, secondo il README del repository). L'inserimento è deciso da txAdmin/Cfx.re e non è garantito.

## Prima di aprire il repository

- [ ] Scegliere una licenza e aggiungere `LICENSE` (oggi non c'è).
- [ ] Controllare che nel repository e nella cronologia git non siano mai finiti `secrets.cfg`, `backups/`, `db/`, `cache/`, chiavi o dati personali (sono in `.gitignore`, ma va verificato prima di pubblicare).
- [ ] Provare la release in una cartella pulita con FXServer Legacy e txAdmin veri: deploy, avvio senza errori, accesso con il master admin, F10 con permessi, secondo account senza ACE che non apre F10 e riceve i permessi dalla scheda Permessi.
- [ ] Provare anche senza txAdmin: copiare `secrets.cfg.example` in `secrets.cfg`, mettere la chiave, avviare `FXServer.exe +exec server.cfg` dalla cartella della release e aggiungere la propria licenza come `add_principal`.
- [ ] Se serve, aggiornare `$minFxVersion` (oggi 38435, la build provata in locale) e verificare Linux.
