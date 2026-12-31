# Ricetta txAdmin di NEXO Core Legacy

Questa cartella contiene la ricetta per il **Server Deployer** di txAdmin. Nota: il deploy vero con txAdmin è ancora da provare.

## File

| File | A cosa serve |
|---|---|
| `recipe.yaml` | Metadati e passi del deployer: scarica `NEXO-<VERSION>.zip`, lo scompatta, copia `txadmin/server.cfg` e crea `secrets.cfg` da `secrets.cfg.example` |
| `server.cfg` | `server.cfg` per txAdmin: contiene i segnaposto `{{svLicense}}`, `{{serverEndpoints}}`, `{{maxClients}}`, `{{addPrincipalsMaster}}` che riempie il deployer; tutto il resto è uguale a `server-data/server.cfg` (lingua, accessi, impostazioni NEXO, ACE, modalità) |

La release pulita si crea con `prepara_release.ps1` nella radice del repository: produce `release/NEXO-<VERSION>.zip` (e `.sha256`) con dentro `server.cfg`, `sicurezza.cfg`, `compat.cfg`, `secrets.cfg.example`, `LEGGIMI-RELEASE.md`, `VERSION` e `resources/[nexo]`, `[compat]`, `[esempio]`, senza segreti né dati dei giocatori.

## Cosa fare prima di pubblicarla

1. **Repository pubblico** con licenza e release GitHub `v<versione>` a cui allegare `NEXO-<versione>.zip` e `NEXO-<versione>.zip.sha256` (es. tag `v0.1.0-beta.1`, file `NEXO-0.1.0-beta.1.zip`).
2. In `recipe.yaml` sostituisci **`Nexo-Framework/nexo-core`** con il repository pubblico (es. `NEXO/nexo-legacy` o `tuo-utente/nexo-legacy`) e controlla che `version`, URL della release e nome dello zip siano quelli di `VERSION`.
3. Carica `txadmin/server.cfg` nel repository (il percorso usato dalla ricetta è `raw.githubusercontent.com/Nexo-Framework/nexo-core/main/txadmin/server.cfg`).
4. Controlla il YAML con il **Recipe Validator** di txAdmin e poi prova un deploy vero su un FXServer Legacy pulito, con txAdmin, in una cartella vuota.
5. Solo dopo, se vuoi entrare nell'elenco **Popular Recipes**: fork di `citizenfx/txAdmin-recipes`, aggiunta della voce in `indexv5.json` e della cartella della ricetta secondo le linee guida del repository, pull request. L'inserimento è curato da txAdmin/Cfx.re e non è garantito; la ricetta resta comunque utilizzabile da URL (Remote URL Template) o incollando il YAML (Custom Template).

## Come funziona il deploy

1. `download_file` scarica la release pulita in `./tmp/NEXO-<versione>.zip`.
2. `unzip` la scompatta e `copy_path` copia il contenuto nella cartella del server (`server.cfg`, `sicurezza.cfg`, `compat.cfg`, `secrets.cfg.example`, `LEGGIMI-RELEASE.md`, `resources/`); `remove_path` cancella `./tmp`.
3. `download_file` mette `txadmin/server.cfg` come `server.cfg` definitivo (lo sovrascrive).
4. `copy_path` copia `secrets.cfg.example` in `secrets.cfg` (senza segreti attivi: la chiave la mette txAdmin in `server.cfg`).
5. Alla fine il deployer sostituisce i segnaposto: chiave Cfx.re (`{{svLicense}}`), endpoint (`{{serverEndpoints}}`), posti massimi (`{{maxClients}}`) e admin master (`{{addPrincipalsMaster}}`, che riceve `group.admin` → ACE `ench.admin` e i comandi di NEXO).

Nessun database: NEXO salva tutto in KVP. `compat.cfg` (script ESX/QBCore/Qbox con MySQL) resta commentato e si accende dopo, a mano.

## Da verificare in gioco / in txAdmin

- Deploy da zero con licenza Cfx.re vera: la cartella contiene `server.cfg`, `secrets.cfg` e `resources/`, i placeholder sono stati sostituiti, il server parte senza errori e il master admin di txAdmin apre F10 con tutti i permessi.
- Avvio su Linux (la ricetta non usa script `.bat`/PowerShell; NEXO è in C# e non dipende da Windows, ma la prova su Linux non è ancora stata fatta).
- Rinnovo a ogni nuova versione: `VERSION`, `recipe.yaml` (`version`, URL, nome zip) e release GitHub.
