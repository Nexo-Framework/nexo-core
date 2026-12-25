# Template - nuova app del telefono

Le app esterne compaiono nel telefono di NEXO **senza toccare `src/` né `web/`**: si registra l'app con un export e si risponde a una RPC in whitelist con una schermata generica (titolo, testo, righe etichetta/valore). Per una schermata dedicata serve invece modifica in `web/src/modules/phone/` (vedi `docs/CONVENTIONS.md`).

Esempio completo e funzionante: `server-data/resources/[esempio]/esempio_nexo/server/main.lua`.

## 1. Registrare l'app

Dal server:

```lua
exports.ench_core:RegisterPhoneApp('mio_id', 'Mio nome', 'job', 'sky', 'miaapp:scheda', 'rpfull,rpsemi')
```

- `id`: minuscolo, lettere/numeri/trattino basso, max 24 caratteri; non può usare un id di un'app interna (`bank`, `shop`, `garage`, `jobs`, `police`, ...).
- `icona`: una dei token disponibili (`car`, `bank`, `shop`, `job`, `stats`, `board`, `settings`, `server`, `phone`); altro valore → `phone`.
- `colore`: `emerald`, `rose`, `sky`, `amber`, `violet`, `slate`; altro valore → `slate`.
- `rpc`: il nome della richiesta NUI che il telefono chiama quando si tocca l'app.
- `modalità`: elenco separato da virgole (`rpfull,rpsemi`, `lobby,drift`, vuoto = tutte).
- `UnregisterPhoneApp('mio_id')` toglie l'app.
- L'app è salvata in KVP `phone:<id>` e pubblicata in GlobalState `ench_phone_apps`; il telefono la legge con la RPC `phone:apps`.

## 2. Mettere la RPC in whitelist

`ench_nui` accetta solo RPC conosciute. Una risorsa Lua registra la sua con l'evento locale **con token** `ench_nui:l:rpcAdd`:

```lua
local TOKEN = GetConvar('ench_token', '')

local function annuncia()
    TriggerEvent('ench_nui:l:rpcAdd', TOKEN, 'miaapp:scheda', 1000) -- nome, cooldown in millisecondi
end

annuncia()
CreateThread(function() while true do Wait(5000) annuncia() end end) -- se ench_nui si riavvia, i nomi tornano
```

Il cooldown è per giocatore (due richieste più vicine del cooldown vengono rifiutate da `ench_nui`). Una risorsa C# può usare `RpcHost` (`src/Shared/Server/RpcHost.cs`, come `ench_jobs`): `Add(nome, cooldownMs, run)` e `Announce()` ogni pochi secondi.

## 3. Rispondere alla richiesta

Quando un giocatore tocca l'app, `ench_nui` controlla cooldown e giocatore e gira la chiamata a tutte le risorse con:

```
ench_nui:l:rpcCall  (token, idGiocatore, richiestaNui, nomeRpc, testo, numero)
```

La risposta va inviata **subito**, in modo sincrono, con `TriggerClientEvent('ench_nui:client:rpc', id, richiestaNui, ok, json)`:

```lua
AddEventHandler('ench_nui:l:rpcCall', function(token, id, request, name, text, num)
    if token ~= TOKEN or name ~= 'miaapp:scheda' then return end
    local p = exports.ench_core:GetPlayer(id)
    if not p then
        TriggerClientEvent('ench_nui:client:rpc', id, request, false, 'Personaggio non trovato')
        return
    end
    local ok, body = pcall(json.encode, {
        title = 'Mia app',
        text = 'Ciao ' .. p.name .. '!',
        rows = {
            { label = 'Lavoro', value = p.job .. ' (grado ' .. p.grade .. ')' },
            { label = 'Contanti', value = '$ ' .. p.cash },
            { label = 'Banca', value = '$ ' .. p.bank },
        },
    })
    if ok then TriggerClientEvent('ench_nui:client:rpc', id, request, true, body)
    else TriggerClientEvent('ench_nui:client:rpc', id, request, false, 'Errore del server') end
end)
```

Formato della risposta (tutti campi facoltativi, `rows` può essere vuoto):

```json
{ "title": "Titolo", "text": "Testo", "rows": [ { "label": "Etichetta", "value": "Valore" } ] }
```

- `ok = false` con un testo mostra il testo come errore (es. "Non hai i permessi").
- Niente `|` non protetti nei testi destinati al KVP: per l'app si usa JSON, quindi vanno bene; se scrivi in un registro usa `LogAction`.
- Non usare nomi di RPC già interni (es. `inv:*`, `shop:*`, `garage:*`): `ench_nui` non lascia sostituire le RPC di casa.

## 4. Esempio di risposta da C#

```csharp
_host.Add("miaapp:scheda", 1000, (id, text, num) =>
{
    var p = Info(Find(id));
    if (p == null) throw new RpcHost.UserError("Personaggio non trovato");
    return Json.Obj(("title", "Mia app"), ("text", "Ciao!"), ("rows", Json.Arr(Json.Obj(("label", "Lavoro"), ("value", p.Job)))));
});
```

`_host.Announce()` va chiamato all'avvio e ogni pochi secondi (vedi `ench_jobs`).

## 5. Prova

1. Metti `ensure mia_risorsa` in `server.cfg` (o in `compat.cfg` se è uno script di compatibilità) e riavvia.
2. In console non devono comparire errori; in gioco apri il telefono (`F3`) in RP: l'app c'è.
3. Toccandola compare la schermata; se il dato è sbagliato controlla:
   - il nome della RPC combacia in `RegisterPhoneApp` e in `rpcAdd`/`Add`;
   - l'annuncio della RPC è stato fatto **dopo** l'avvio di `ench_nui`;
   - il formato della risposta è JSON valido.
4. `test.ps1` resta valido: l'app esterna non tocca i test automatici. Se scrivi logica nuova, aggiungi prove in `test/lua` (vedi `NUOVO_SISTEMA.md`).
