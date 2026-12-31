-- Chi puo' entrare nel PvP con le sue mod e chi ha il mirino. Il blocco all'ingresso lo applica ench_core leggendo lo State Bag "bloccomodo".
-- Il controllo confronta i valori letti dal gioco di ogni giocatore con quelli di un gioco di riferimento. FiveM non dice al server
-- quali file ha cambiato un giocatore: chi usa un programma esterno per barare puo' nasconderlo.
-- EN: decides who may enter PvP with mods and who keeps the crosshair, by comparing each game's values with a reference game.
local TOKEN = GetConvar('ench_token', '')
local EN = GetConvar('ench_lang', 'it') == 'en'
local function T(it, en) return EN and en or it end
local function log(testo) print('[nexo_regole_pvp] ' .. testo) end
local PERMESSO, RIFERIMENTO = 'giocatore:', 'riferimento'
local RPC = { ['regole:list'] = 300, ['regole:set'] = 200, ['regole:riferimento'] = 1000 }

local impronte = {} -- id -> { armi, grafica }
local riferimento = json.decode(GetResourceKvpString(RIFERIMENTO) or 'null')

if CorrezioneScatti then SetConvarReplicated('game_usePedNetworkVelocity', 'true') end

-- ------------------------------------------------------------------ giocatori
local function licenza(id) return GetPlayerIdentifierByType(id, 'license') end

local function permessi(lic)
    local p = json.decode(lic and GetResourceKvpString(PERMESSO .. lic) or 'null')
    return type(p) == 'table' and p or {}
end

--- Scelta fatta in F10 per questo giocatore, altrimenti la regola di config.lua.
local function conMirino(p)
    if p.mirino == nil then return not SenzaMirino end
    return p.mirino == true
end

local function admin(id)
    if IsPlayerAceAllowed(id, 'ench.admin') then return true end
    for uno in tostring(Player(id).state.adminperms or ''):gmatch('[^,%s]+') do if uno == '*' or uno == 'server' then return true end end
    return false
end

local function armi()
    local t, viste = {}, {}
    local function metti(nome) if nome ~= '' and not viste[nome] then viste[nome] = true t[#t + 1] = nome end end
    for _, nome in ipairs(Armi) do metti(nome) end
    for voce in GetConvar('ench_arena_armi', ''):gmatch('[^,]+') do metti(voce:match('^%s*([%w_]+)') or '') end
    return t
end

-- ------------------------------------------------------------------ confronto
--- Solo le voci presenti in tutti e due i giochi: un'arma o un effetto in piu' non e' una mod del giocatore.
local function diverse(a, b)
    local t = {}
    for nome, valore in pairs(a or {}) do if b and b[nome] and b[nome] ~= valore then t[#t + 1] = nome end end
    table.sort(t)
    return t
end

--- esito: 'nessuno' (manca il riferimento), 'attesa', 'ok', 'mod'
local function esame(id)
    if not riferimento then return 'nessuno', '' end
    local mia = impronte[id]
    if not mia then return 'attesa', '' end
    local parti = {}
    local a = Controlla.armi and diverse(riferimento.armi, mia.armi) or {}
    local g = Controlla.grafica and diverse(riferimento.grafica, mia.grafica) or {}
    if #a > 0 then parti[#parti + 1] = T('armi', 'weapons') .. ': ' .. table.concat(a, ', ', 1, math.min(#a, 4)):gsub('WEAPON_', '') .. (#a > 4 and ' +' .. (#a - 4) or '') end
    if #g > 0 then parti[#parti + 1] = T('grafica', 'graphics') .. ': ' .. #g end
    return #parti > 0 and 'mod' or 'ok', table.concat(parti, '; ')
end

--- Scrive cosa puo' fare il giocatore: lo leggono ench_core (ingresso) e il suo client (mirino).
local function applica(id)
    if not GetPlayerName(id) then return end
    local p, esito, motivo = permessi(licenza(id)), esame(id), nil
    if not p.mod then
        if esito == 'attesa' then motivo = T('Controllo dei file del gioco in corso: riprova tra qualche secondo', 'Checking your game files: try again in a few seconds')
        elseif esito == 'mod' then motivo = T('Per il PvP servono i file originali del gioco: togli le mod o chiedi il permesso a un admin', 'PvP needs original game files: remove your mods or ask an admin for permission') end
    end
    local stato = Player(id).state
    stato:set('bloccomodo', motivo and (table.concat(Modalita, ',') .. '|' .. motivo) or nil, false)
    stato:set('pvpmirino', conMirino(p), true)
end

local function applicaTutti() for _, id in ipairs(GetPlayers()) do applica(tonumber(id)) end end

-- ------------------------------------------------------------------ impronta del gioco
local function pulita(t, massimo)
    local r, n = {}, 0
    if type(t) ~= 'table' then return r end
    for k, v in pairs(t) do
        if type(k) ~= 'string' or type(v) ~= 'string' or #k > 80 or #v > 120 then return {} end
        n = n + 1
        if n > massimo then return {} end
        r[k] = v
    end
    return r
end

RegisterNetEvent('nexo_regole_pvp:pronto', function()
    applica(source)
    TriggerClientEvent('nexo_regole_pvp:leggi', source, armi(), Controlla.grafica)
end)

local function salvaRiferimento(id, lic)
    riferimento = { chi = lic, nome = GetPlayerName(id), quando = os.time(), armi = impronte[id].armi, grafica = impronte[id].grafica }
    SetResourceKvp(RIFERIMENTO, json.encode(riferimento))
end

RegisterNetEvent('nexo_regole_pvp:impronta', function(a, g)
    local id = source
    a, g = pulita(a, 200), pulita(g, 5000)
    -- Vuota o quasi: il gioco non ha risposto, resta "in attesa".
    if not next(a) or (Controlla.grafica and not next(g)) then return end
    impronte[id] = { armi = a, grafica = g }
    -- Il gioco di riferimento si aggiorna da solo quando rientra il suo proprietario: cosi' un aggiornamento delle armi non blocca tutti.
    if riferimento and riferimento.chi == licenza(id) then salvaRiferimento(id, riferimento.chi) return applicaTutti() end
    applica(id)
    local esito, dettaglio = esame(id)
    if esito == 'mod' then log(('%s (id %s): %s'):format(GetPlayerName(id) or '?', id, dettaglio)) end
end)

local scritto = {} -- una riga ogni 10 secondi a testa, anche se il client ne manda di piu'
RegisterNetEvent('nexo_regole_pvp:veloce', function(v, mira)
    local id, ora = source, GetGameTimer()
    if type(v) ~= 'number' or v ~= v or ora < (scritto[id] or 0) then return end
    scritto[id] = ora + 9000
    log(('%s (id %s): %.1f m/s %s, rallentato'):format(GetPlayerName(id) or '?', id, v, mira == true and 'mentre mira' or 'a piedi'))
end)

AddEventHandler('playerDropped', function() impronte[source], scritto[source] = nil, nil end)

-- ------------------------------------------------------------------ F10 > Regole PvP
local function elenco()
    local lista, visti = {}, {}
    for _, uno in ipairs(GetPlayers()) do
        local id = tonumber(uno)
        local lic = licenza(id)
        if lic then
            local p, esito, dettaglio = permessi(lic), esame(id)
            visti[lic] = true
            lista[#lista + 1] = { chi = lic, id = id, nome = GetPlayerName(id), mirino = conMirino(p), mod = p.mod == true, esito = esito, dettaglio = dettaglio }
        end
    end
    table.sort(lista, function(x, y) return x.nome:lower() < y.nome:lower() end)
    -- Chi ha un permesso ma non e' collegato: si puo' togliere anche adesso.
    local cerca = StartFindKvp(PERMESSO)
    while true do
        local chiave = FindKvp(cerca)
        if not chiave then break end
        local lic = chiave:sub(#PERMESSO + 1)
        if not visti[lic] then
            local p = permessi(lic)
            lista[#lista + 1] = { chi = lic, id = 0, nome = p.nome or '?', mirino = conMirino(p), mod = p.mod == true, esito = 'fuori', dettaglio = '' }
        end
    end
    EndFindKvp(cerca)
    return { senzaMirino = SenzaMirino, riferimento = riferimento and { nome = riferimento.nome, quando = riferimento.quando } or nil, giocatori = lista }
end

local azioni = {}
azioni['regole:list'] = function() end

--- testo: licenza|mirino o mod|1 o 0
azioni['regole:set'] = function(id, testo)
    local lic, cosa, si = tostring(testo):match('^(license:%x+)|(%a+)|([01])$')
    if not lic or (cosa ~= 'mirino' and cosa ~= 'mod') then error({ T('Richiesta non valida', 'Invalid request') }) end
    local p, dentro = permessi(lic), nil
    for _, uno in ipairs(GetPlayers()) do if licenza(uno) == lic then dentro = tonumber(uno) end end
    if cosa == 'mod' then p.mod = si == '1' or nil
    else
        p.mirino = si == '1'
        if p.mirino == not SenzaMirino then p.mirino = nil end -- come tutti gli altri: niente da ricordare
    end
    p.nome = dentro and GetPlayerName(dentro) or p.nome
    if p.mirino ~= nil or p.mod then SetResourceKvp(PERMESSO .. lic, json.encode(p)) else DeleteResourceKvp(PERMESSO .. lic) end
    if dentro then applica(dentro) end
    log(('%s: %s %s %s'):format(GetPlayerName(id) or '?', p.nome or lic, cosa, si == '1' and 'si' or 'no'))
end

--- numero: id del giocatore il cui gioco fa da riferimento, 0 = nessuno (controllo spento)
azioni['regole:riferimento'] = function(id, _, quale)
    quale = tonumber(quale) or 0
    if quale == 0 then
        riferimento = nil
        DeleteResourceKvp(RIFERIMENTO)
    else
        if not GetPlayerName(quale) or not impronte[quale] then error({ T('Il gioco di questo giocatore non è ancora stato letto', 'This player\'s game has not been read yet') }) end
        salvaRiferimento(quale, licenza(quale))
    end
    log(('%s: riferimento %s'):format(GetPlayerName(id) or '?', riferimento and riferimento.nome or 'nessuno'))
    applicaTutti()
end

AddEventHandler('ench_nui:l:rpcCall', function(token, id, richiesta, nome, testo, numero)
    if token ~= TOKEN or not RPC[nome] then return end
    if not admin(id) then return TriggerClientEvent('ench_nui:client:rpc', id, richiesta, false, T('Non hai i permessi', 'You do not have permission')) end
    local ok, err = pcall(azioni[nome], id, testo, numero)
    if ok then return TriggerClientEvent('ench_nui:client:rpc', id, richiesta, true, json.encode(elenco())) end
    if type(err) ~= 'table' then log(tostring(err)) end
    TriggerClientEvent('ench_nui:client:rpc', id, richiesta, false, type(err) == 'table' and err[1] or T('Errore del server', 'Server error'))
end)

CreateThread(function()
    applicaTutti()
    while true do
        for nome, pausa in pairs(RPC) do TriggerEvent('ench_nui:l:rpcAdd', TOKEN, nome, pausa) end
        Wait(5000)
    end
end)

-- Modulo spento: nessuno resta bloccato.
AddEventHandler('onResourceStop', function(nome)
    if nome ~= GetCurrentResourceName() then return end
    for _, id in ipairs(GetPlayers()) do Player(id).state:set('bloccomodo', nil, false) end
end)
