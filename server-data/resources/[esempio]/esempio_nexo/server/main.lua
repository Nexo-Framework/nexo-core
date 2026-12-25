-- Risorsa di esempio di NEXO (M10.2). Tutto quello che serve sta in FRAMEWORK.md e in docs/templates/.
-- Cosa mostra:
--   1. RegisterPhoneApp: un'app "Esempio" nel telefono (solo Full RP e Semi RP)
--   2. una RPC NUI esterna (esempio:scheda) registrata con il token e annunciata ogni 5 secondi
--   3. un avviso pubblico (nexo:playerLoaded) per salutare chi entra in città
--   4. un comando console che legge e scrive con gli export di ench_core (Notify, AddItem, LogAction)
-- Si può cancellare o spegnere quando vuoi: NEXO non dipende da questa risorsa.

-- Lingua del server: "setr ench_lang" in server.cfg.
local INGLESE = GetConvar('ench_lang', 'it'):lower():match('^%s*en') ~= nil
local function T(it, en) return INGLESE and en or it end

local TOKEN = GetConvar('ench_token', '')
local RPC = 'esempio:scheda'
local APP = 'esempio'

-- 1) App del telefono: la schermata generica mostra titolo, testo e righe etichetta/valore.
local function registraApp()
    local ok = exports.ench_core:RegisterPhoneApp(APP, T('Esempio', 'Example'), 'job', 'sky', RPC, 'rpfull,rpsemi')
    print((T('[esempio_nexo] app "%s" registrata: %s', '[esempio_nexo] app "%s" registered: %s')):format(APP, tostring(ok)))
end

-- 2) RPC in whitelist: va annunciata a ench_nui con il token (convar non replicata, solo server).
--    Si ripete ogni pochi secondi perché se ench_nui si riavvia non ricorda i nomi delle RPC esterne.
local function annunciaRpc()
    TriggerEvent('ench_nui:l:rpcAdd', TOKEN, RPC, 1000) -- nome, cooldown per giocatore in millisecondi
end

-- 3) La NUI chiede la RPC: ench_nui la gira qui solo dopo aver controllato giocatore e cooldown.
--    Argomenti: token, id giocatore, richiesta NUI, nome RPC, testo, numero.
AddEventHandler('ench_nui:l:rpcCall', function(token, id, request, name, text, num)
    if token ~= TOKEN or name ~= RPC then return end
    local p = exports.ench_core:GetPlayer(id) -- solo dal server; nil se non ha scelto il personaggio
    if not p then
        TriggerClientEvent('ench_nui:client:rpc', id, request, false, T('Personaggio non trovato', 'Character not found'))
        return
    end
    local acqua = exports.ench_core:GetItemCount(id, 'water')
    local ok, body = pcall(json.encode, {
        title = T('Esempio NEXO', 'NEXO example'),
        text = T('Dati letti con gli export di ench_core.', 'Data read with the ench_core exports.'),
        rows = {
            { label = T('Nome', 'Name'), value = p.name },
            { label = T('Lavoro', 'Job'), value = tostring(p.job) .. T(' (grado ', ' (grade ') .. tostring(p.grade) .. ')' },
            { label = T('Contanti', 'Cash'), value = '$ ' .. tostring(p.cash) },
            { label = T('Banca', 'Bank'), value = '$ ' .. tostring(p.bank) },
            { label = T('Bottiglie d\'acqua', 'Water bottles'), value = tostring(acqua or 0) },
        },
    })
    if ok then
        TriggerClientEvent('ench_nui:client:rpc', id, request, true, body)
    else
        TriggerClientEvent('ench_nui:client:rpc', id, request, false, T('Errore nel preparare la risposta', 'Could not prepare the answer'))
    end
end)

-- 4) Avviso pubblico: arriva quando il personaggio entra in città.
AddEventHandler('nexo:playerLoaded', function(id)
    local p = exports.ench_core:GetPlayer(id)
    if not p then return end
    exports.ench_core:Notify(id, 'ok', (T('Benvenuto da esempio_nexo, %s!', 'Welcome from esempio_nexo, %s!')):format(p.name))
end)

-- 5) Comando console:  esempio <id>
--    Legge i dati del giocatore, prova a dargli una bottiglia d'acqua e scrive nel registro azioni.
RegisterCommand('esempio', function(source, args)
    local id = tonumber(args[1] or '')
    if not id then print(T('[esempio_nexo] uso: esempio <id>', '[esempio_nexo] usage: esempio <id>')) return end
    local p = exports.ench_core:GetPlayer(id)
    if not p then print((T('[esempio_nexo] giocatore %s senza personaggio', '[esempio_nexo] player %s has no character')):format(tostring(args[1]))) return end
    local dato = exports.ench_core:AddItem(id, 'water', 1)
    exports.ench_core:LogAction('esempio_nexo', 'esempio:regalo', (T('bottiglia a %s (%s)', 'bottle to %s (%s)')):format(p.name, id))
    print((T('[esempio_nexo] %s (%s): lavoro %s, contanti %s, banca %s; acqua data: %s', '[esempio_nexo] %s (%s): job %s, cash %s, bank %s; water given: %s')):format(
        tostring(p.name), tostring(p.cid), tostring(p.job), tostring(p.cash), tostring(p.bank), tostring(dato)))
    exports.ench_core:Notify(id, dato and 'ok' or 'warn',
        dato and T('Una bottiglia d\'acqua in regalo da esempio_nexo', 'A free water bottle from esempio_nexo') or T('Borsa piena: niente acqua', 'Bag full: no water'))
end, false)

-- Avvio della risorsa
registraApp()
annunciaRpc()
CreateThread(function()
    while true do
        Wait(5000)
        annunciaRpc()
    end
end)
