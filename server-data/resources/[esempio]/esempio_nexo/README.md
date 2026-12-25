# esempio_nexo — risorsa di esempio

Risorsa minimale che usa NEXO **da fuori**, senza toccare `src/`: export di `ench_core`, un avviso pubblico `nexo:*` e una RPC della NUI (app del telefono). Serve come punto di partenza per chi scrive script suoi.

## Come provarla

1. In `server-data/server.cfg` togli il cancelletto alla riga:

   ```
   ensure esempio_nexo
   ```

2. Avvia (o riavvia) il server e controlla la console: deve comparire `[esempio_nexo] app "esempio" registrata: true`, senza errori.
3. Entra in **Full RP** o **Semi RP** con un personaggio: arriva la notifica di benvenuto da `esempio_nexo` (avviso `nexo:playerLoaded`).
4. Apri il telefono (`F3`) e tocca l'app **Esempio**: compare una schermata con nome, lavoro, contanti, banca e bottiglie d'acqua, letti con `exports.ench_core:GetPlayer` / `GetItemCount` dalla RPC `esempio:scheda`.
5. Dalla console del server scrivi `esempio <id>` (per esempio `esempio 1`): stampa i dati del personaggio, gli dà una bottiglia d'acqua con `AddItem` e scrive `esempio:regalo` nel registro azioni (`azioni` in console o `GetActions`).

Per spegnerla: rimetti il cancelletto in `server.cfg` e `stop esempio_nexo` in console. NEXO non dipende da questa risorsa.

## Cosa usa

| Pezzo di NEXO | Dove | A cosa serve |
|---|---|---|
| `exports.ench_core:RegisterPhoneApp` | `server/main.lua` § 1 | aggiunge l'app "Esempio" al telefono (KVP `phone:esempio`, GlobalState `ench_phone_apps`) |
| `ench_nui:l:rpcAdd` (token `ench_token`) | § 2 | mette la RPC `esempio:scheda` in whitelist in `ench_nui` |
| `ench_nui:l:rpcCall` → `ench_nui:client:rpc` | § 3 | risponde alla NUI con JSON `{title, text, rows}` |
| avviso `nexo:playerLoaded` | § 4 | saluta il giocatore quando entra in città |
| `GetPlayer`, `GetItemCount`, `AddItem`, `Notify`, `LogAction` | § 3–5 | dati e azioni del personaggio, sempre dal server |

## File

- `fxmanifest.lua` — dipende da `ench_core` e `ench_nui`.
- `server/main.lua` — tutto il codice, commentato.

## Guide collegate

- `FRAMEWORK.md` — elenco completo di export, avvisi, State Bag e GlobalState.
- `docs/templates/NUOVO_SISTEMA.md` — come scrivere una risorsa esterna.
- `docs/templates/NUOVA_APP.md` — come fare un'app del telefono con schermata generica.
- `docs/templates/NUOVO_LAVORO.md` — come aggiungere un lavoro RP in `lavori.cfg`.

**Da verificare in gioco**: l'esempio è stato controllato solo per sintassi e struttura (non c'è ancora un client FiveM nella macchina di sviluppo); la prova in gioco segue la checklist `docs/TESTING.md`.
