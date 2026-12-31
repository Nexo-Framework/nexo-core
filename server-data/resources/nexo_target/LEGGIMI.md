# nexo_target

Pallino sui punti interattivi: vicino all'oggetto compare, inquadrandolo si seleziona e si apre la scheda con il tasto (E, o freccia destra sul controller). Misure e colore di base in `config.lua`.

## Registrare un punto da uno script Lua (client)

```lua
exports.nexo_target:aggiungi({
    id = 'macchinetta', pos = vector3(x, y, z),   -- pos = dove sta il pallino
    testo = 'Compra un caffè', sotto = 'Bar',
    azione = function(id, dati) TriggerServerEvent('mio:caffe') end,
})
exports.nexo_target:togli('macchinetta')
exports.nexo_target:svuota()                        -- tutti quelli di questa risorsa
AddEventHandler('nexo_target:pronto', registra)     -- se nexo_target riparte, registra di nuovo
```

Campi facoltativi: `colore` ('#rrggbb'), `vedi` e `usa` (metri), `alto` (differenza di altezza), `mira` (0-1), `tieni` (ms di pressione), `tasto = false` (solo avviso), `auto = true` (anche in macchina), `fronte` (vector2: si usa solo da quel lato), `evento` e `dati` (evento client al posto di `azione`).
Richiamare `aggiungi` con lo stesso `id` aggiorna il punto. Se la risorsa che l'ha registrato si ferma, i suoi punti spariscono.
Distanze, soldi e permessi li controlla sempre il server dello script, non nexo_target.

Dal C# di Nexo: `Target.Init`, `Target.Set`, `Target.Remove` in `src/Shared/Client/Target.cs`.

La gemma 3D (`img`) si ridisegna con `python web/target/gemma.py <cartella img>`; prende il colore del punto.

La scheda è in Svelte: sorgente in `web/target`, si ricompila con `npm.cmd run build:target` da `web`.

EN: register a point with `exports.nexo_target:aggiungi{...}`; the player looks at the dot and presses the key. Always validate on your own server.
