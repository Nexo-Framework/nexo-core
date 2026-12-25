# Template — nuova modalità di gioco

Checklist per aggiungere una modalità PvP (tutti contro tutti o a squadre). Per un lavoro RP non serve: si modifica `ench_jobs/config/lavori.cfg`. Per una funzione NUI vedi `docs/CONVENTIONS.md` § RPC.

Esempio di riferimento: `src/ench_arena` (FfaMode, solo server) e `src/ench_drift` (ModeBase + client, con comandi e dati propri).

## 1. Scegli la base

| Base | Quando | Cosa fornisci |
|---|---|---|
| `FfaMode` (`src/ShModes/FfaMode.cs`) | Tutti contro tutti con timer, riscaldamento, zone, fine partita e premio al vincitore | `Arms(m)` (kit armi `"WEAPON_X:colpi,..."`), `Score(vittima, uccisore, arma)` (ritorna `true` se ha vinto), facoltativi `Armor`, `ValueOf`, `ResetMember`, `OnNewMatch`, `Rank` |
| `ModeBase` (`src/ShModes/ModeBase.cs`) | Regole tutte tue (Duello, Drift, Gang War) | `OnEnter`, `OnSpawned`, `OnKilled`, facoltativi `OnLeave`, `OnSecond`, `OnEvent`... |

Costruttore: `base(id, label, desc, bucket, max, killPays)` (+ per `FfaMode`: `matchSeconds, prize`). `id` in minuscolo senza spazi (es. `"arena"`), `bucket` scelto e non in conflitto con lobby `500`, Full RP `0`, Semi RP `610`, stanza personaggi `10000+id`, Duello `701+`. `killPays = true` abilita il premio per eliminazione (soggetto a tetto orario).

## 2. Crea la risorsa

```
src/ench_xxx/
  Server/ench_xxx.Server.csproj
  Server/XxxMode.cs
  Client/ench_xxx.Client.csproj      (solo se serve logica lato client)
  Client/XxxClient.cs
    ↓ build.ps1 scrive in
server-data/resources/[nexo]/ench_xxx/
  fxmanifest.lua
  dist/ench_xxx.Server.net.dll
  data/xxx.txt                       (dati della modalità)
```

`Server/ench_xxx.Server.csproj` (per una `ModeBase`/`FfaMode`):

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><Res>ench_xxx</Res><Side>Server</Side></PropertyGroup>
  <ItemGroup><Compile Include="../../ShModes/*.cs" /></ItemGroup>
  <Import Project="../../Side.props" />
</Project>
```

Per il client copia `src/ench_drift/Client/ench_drift.Client.csproj` (`<Side>Client</Side>`, niente `ShModes`).

`fxmanifest.lua`:

```lua
fx_version 'cerulean'
game 'gta5'

name 'ench_xxx'
author 'NEXO'
description '...'
version '1.0.0'

server_script 'dist/ench_xxx.Server.net.dll'
client_script 'dist/ench_xxx.Client.net.dll'   -- solo se c'e' il client

dependency 'ench_core'
```

Se la modalità usa file da scaricare al client o una `ui_page`, aggiungi `files { ... }` come in `ench_nui/fxmanifest.lua`.

## 3. La classe della modalità

```csharp
using System;
using static CitizenFX.Core.Native.API;

namespace Nexo
{
    public sealed class XxxMode : FfaMode // oppure ModeBase
    {
        public XxxMode() : base("xxx", "Nome mostrato", "Descrizione per F5.", 140, 24, true, 600, 200)
        {
            // lettura dati: ReadData("data/xxx.txt") -> righe divise per '|' (già senza commenti)
            //   una riga non valida si logga con Log(...) e si salta
            // eventi dal client: OnServer.Net(EventHandlers, "ench_xxx:server:azione", (p, id, a) => ...)
            // comandi: RegisterCommand("nome", new Action<int, List<object>, string>(OnCmd), false)
        }

        internal override void OnEnter(Member m) { Spawn(m, ..., 3000); Ui.Announce(P(m), "Xxx", "...", 3000, "enter"); }
        internal override void OnSpawned(Member m) { Loadout(m, Arms(m), Armor); }
        // ... OnKilled / Score / OnLeave ...
    }
}
```

Regole da rispettare (vedi `docs/CONVENTIONS.md`):

- Niente `EventHandlers[...] +=`: solo `On.Event` / `OnServer.Net` / `OnServer.Local` / `OnServer.Game`.
- Il client **segnala**, il server **decide**: posizione, distanza, tempo, punteggi vanno verificati (`StillThere`/distanza come in `DriftMode`, tetto punti, partita attiva). Ogni nuovo evento di rete è raggiungibile da un client modificato.
- Auto: solo con `GiveVehicle`/`Garage` (lato server). Helper di `ModeBase`: `Spawn(m, spot, protezioneMs)`, `Loadout(m, armi, armatura)`, `Pay(m, importo, motivo)`, `Xp(m, punti, motivo, vittoria)`, `CheckZone(centro, raggio, dove)`, `AnnounceAll`, `NotifyAll`, `PushAll`, `MatchJson`.
- `ModeBase` si registra da sola al core (`Ev.LRegister` ogni ~5 s) e riceve `Ev.LEnter`/`LLeave`/`LSpawned`/`LKilled` dal core: non serve altro per comparire in F5.
- Alla partenza (`onResourceStop`), chi è dentro torna in lobby: già gestito da `ModeBase`; se usi veicoli tuoi, cancellali.
- I dati stanno in `data/*.txt` (coordinate `x,y,z[,dir]` prese in gioco con F8 → `pos`), non hardcoded, salvo numeri di bilanciamento.

## 4. Attiva e prova

1. Aggiungi in `server-data/server.cfg`, dopo le altre modalità: `ensure ench_xxx`.
2. `powershell -ExecutionPolicy Bypass -File build.ps1` (compila il nuovo `.csproj` e copia il DLL in `dist/`).
3. Avvia il server, controlla in console l'istanza dello script (`Instantiated instance of script Nexo.XxxMode`) e nessuna eccezione.
4. In gioco: F5 deve elencare la modalità; entra, prova le regole, esci, prova `stop ench_xxx` (ritorno in lobby e voce sparita da F5).

## 5. Test e documenti

- Aggiungi prove in `test/sim/exe/Sim.cs` (ingresso, regole, premio, abusi, uscita) e rilancia `test.ps1`.
- Aggiorna: `server-data/server.cfg` (commento), `docs/CHANGELOG.md` (stato, da verificare in gioco), `docs/CHANGELOG.md`, `docs/CHANGELOG.md`; se cambi eventi/RPC, anche `docs/PROTOCOL.md`; se aggiungi convar o file dati, `docs/DATA_AND_CONFIG.md`. Per i nomi dei file dati, segui la tabella in `docs/DATA_AND_CONFIG.md`.
