# Template - nuova risorsa o sistema esterno

Per aggiungere una funzione **senza modificare `src/`**: una risorsa Lua (o C#) accanto alle altre in `server-data/resources/[script]` che usa gli export di `ench_core`, ascolta gli avvisi pubblici `nexo:*`, legge State Bag/GlobalState e, se serve, risponde alla NUI con una RPC in whitelist. Il server resta l'unico che decide: il client chiede e mostra.

Esempio completo e commentato da copiare: `server-data/resources/[esempio]/esempio_nexo/` (`README.md`, `server/main.lua`).

## 1. Struttura minima (Lua)

```
server-data/resources/[script]/mia_risorsa/
  fxmanifest.lua
  server/main.lua
```

```lua
fx_version 'cerulean'
game 'gta5'
lua54 'yes'
name 'mia_risorsa'
version '1.0.0'

server_scripts { 'server/main.lua' }
dependency 'ench_core'            -- aggiungi 'ench_nui' se rispondi a una RPC della NUI
```

In `server.cfg` (dopo `ensure ench_core`/`ensure ench_nui`): `ensure mia_risorsa`. Se è uno script di compatibilità ESX/QB, va invece in `compat.cfg` (vedi `COMPATIBILITA.md`).

## 2. Cosa si può usare (senza token)

### Export di `ench_core` (solo dal server)

Tutti gli export di `ench_core` sono documentati in `FRAMEWORK.md` (tabella in "Usarlo da un altro script" e sezioni per M1–M8): giocatori e personaggi (`GetPlayer`, `GetPlayers`, `GetCharacter`, `SetName`, `SetNeeds`, `Save`, `SetExtra`), soldi e società (`AddMoney`, `RemoveMoney`, `SetMoney`, `GetMoney`, `GetMoneyOffline`, `AddMoneyOffline`, `GetSocietyMoney`), lavori e permessi (`SetJob`, `SetDuty`, `HasJob`, `HasGrade`, `IsBoss`, `OnDuty`, `IsAdmin`, `IsPolice`, `SetJobOffline`), oggetti e depositi (`GetItems`, `GetItemCount`, `AddItem`, `RemoveItem`, `CanCarry`, `RegisterItem`, `SetUsable`, `OpenStash`, `RegisterStash`, `AddToStash`, ...), veicoli (`GetVehicles`, `GetVehicle`, `GetGarages`), fatture (`CreateInvoice`, `GetInvoice`, `GetInvoices`, `PayInvoice`), moderazione (`BanLicense`, `UnbanLicense`, `GetBan`, `GetBans`, ...), carcere (`GetJail`), case (`GetHouse`, `GetHouses`), notifiche e registri (`Notify`, `LogAction`, `GetLedger`, `GetActions`, `GetStorageStats`), app del telefono (`RegisterPhoneApp`, `UnregisterPhoneApp`).

```lua
local p = exports.ench_core:GetPlayer(source)          -- nil se non ha scelto il personaggio
if p and p.job == 'corriere' then
    exports.ench_core:AddMoney(source, 'cash', 50, 'Mancia')
    exports.ench_core:Notify(source, 'ok', 'Hai ricevuto 50 $')
end
```

- Non esistono export "da client": tutte le chiamate agli export partono dal server. Il client usa la NUI o gli eventi pubblicati dal tuo server.
- `GetPlayer(id)` restituisce anche `jailed`, `extra` (il testo tuo salvato con `SetExtra`), `cid`, `name`, `job`, `grade`, `duty`, `cash`, `bank`, `level`, `mode`.

### Avvisi pubblici `nexo:*` (da ascoltare con `AddEventHandler`)

Sono elencati in `FRAMEWORK.md` ("Avvisi sul server"): `nexo:playerLoaded(id)`, `nexo:playerUnloaded(id, uscito)`, `nexo:moneyChanged(id, conto, differenza, adesso, motivo)`, `nexo:jobChanged(id, lavoro, grado)`, `nexo:itemChanged(id, oggetto, quantità, differenza)`, `nexo:needsChanged(id, fame, sete)`, `nexo:stashMoved(id, codice, oggetto, quantità)`, `nexo:playerDown(id, uccisore, arma)`, `nexo:playerUp(id)`, `nexo:useItem(id, oggetto, posto, datiJson)`, `nexo:characterDeleted(codice)`, `nexo:vehicleBought`/`vehicleSold`/`vehicleSummoned`/`vehicleParked`/`vehicleImpounded`/`vehicleReleased`, `nexo:invoiceCreated`/`invoicePaid`, `nexo:reportCreated`, `nexo:playerJailed`/`playerReleased`/`playerRevived`, `nexo:phoneCall(daCodice, aCodice, nomeChiamante)`.

```lua
AddEventHandler('nexo:playerLoaded', function(id)
    local p = exports.ench_core:GetPlayer(id)
    if p then exports.ench_core:Notify(id, 'info', 'Benvenuto in città, ' .. p.name) end
end)
```

Non modificare né riemettere gli avvisi `nexo:*`: sono di `ench_core`. I tuoi eventi usano un prefisso tuo (es. `mia:...`).

### State Bag e GlobalState (in sola lettura)

- `LocalPlayer.state.<nome>` sul client e `GetStateBagValue('player:' .. id, '<nome>')` sul server: `cash`, `bank`, `job`, `jobgrade`, `duty`, `jail`, `gamemode`, `charname`, `xp`, `food`, `water`, `msgunread`, `noticesunread`, più i contatori. Tabella completa in `FRAMEWORK.md`.
- `GlobalState.<nome>` / `GetStateBagValue('global', '<nome>')`: `ench_modes`, `ench_jobs`, `ench_jobroles`, `ench_garages`, `ench_shops`, `ench_deposits`, `ench_cloth`, `ench_armories`, `ench_houses`, `ench_activity`, `ench_phone_apps`, `ench_screens`, `ench_boards`. Tabella completa in `FRAMEWORK.md`.

### RPC della NUI

Solo le RPC in whitelist in `ench_nui` funzionano (le tue vanno registrate con token: vedi `docs/templates/NUOVA_APP.md` § 2–3 e `RpcHost` in C#). La NUI chiama `fetchRpc(nome, testo, numero)` e riceve JSON; non aggiungere RPC direttamente in `src/` se puoi usare una risorsa esterna.

## 3. Eventi tuoi: client → server e server → client

- Registra **solo** gli eventi che un client deve poter mandare con `RegisterNetEvent('mia:azione', ...)`; gli altri (locali tra risorse) restano con `AddEventHandler` e primo argomento il **token** `GetConvar('ench_token', '')` verificato all'arrivo.
- Controlla sempre `source`: il resto arriva dal client e non è affidabile. Verifica distanza, lavoro, soldi, tempo e permessi sul server.
- Per mandare dati a un giocatore: `TriggerClientEvent('mia:risultato', id, ...)`; il client riceve con `RegisterNetEvent('mia:risultato', function(...) ... end)` e aggiorna solo la UI.
- Non chiamare gli eventi interni di NEXO (`ench_core:l:*`, `ench_nui:l:*`, `ench_rp:l:*`, `ench_jobs:l:*`): sono riservati e protetti dal token. Per i soldi, gli oggetti, i lavori e le notifiche usa gli export.

## 4. Testare senza client in gioco

- Logica pura (se scrivi regole in Lua/JS non c'è, ma puoi provare la risorsa con `test/lua/fivem.lua`, il FiveM in miniatura: vedi `test/lua/prova.lua` e `core_finto.lua`). Aggiungi una prova in `test/lua/prova.lua` quando la risorsa è stabile: `test.ps1 -SkipLogic -SkipSim` esegue solo Lua.
- In gioco: `ensure mia_risorsa`, controlla la console (nessun errore) e prova il flusso con la checklist di `docs/TESTING.md`. Segna in `docs/CHANGELOG.md` cosa resta "da verificare in gioco".

## 5. Checklist finale

- [ ] `fxmanifest.lua` con `dependency 'ench_core'` (e `'ench_nui'` se serve una RPC).
- [ ] Nessuna modifica a `src/` necessaria (se serve, meglio una decisione in `docs/DECISIONS.md`).
- [ ] Export usati solo dal server; dati del client mai fidati; eventi client→server registrati con `RegisterNetEvent` e controlli su `source`.
- [ ] Eventi locali tra risorse con token; eventi tuoi con prefisso proprio.
- [ ] Nessun nome di RPC interno sovrascritto; la tua RPC è annunciata ogni 5 s con `ench_nui:l:rpcAdd` (token) e risponde con `ench_nui:client:rpc`.
- [ ] Nessun dato personale o segreto nei log / nessun accesso a file vietati.
- [ ] Aggiornati `docs/CHANGELOG.md` e `docs/CHANGELOG.md` se la risorsa entra nel progetto.
