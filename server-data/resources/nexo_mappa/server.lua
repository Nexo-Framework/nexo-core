-- Manda i luoghi a chi apre la mappa e tiene le zone di emergenza. Chi puo' crearle, dove e quante le decide solo il server.
-- EN: serves the places and owns the emergency zones; permissions and limits are checked here.
local EN = GetConvar('ench_lang', 'it') == 'en'
local function tr(it, en) return EN and en or it end
local luoghi, letti = nil, -1e9
local zone, prossimo = {}, 1 -- { id, n, ente, x, y, r, c, fine, chi, lavoro }
local ultima = {}

local function rp(id) local g = Player(id) return g ~= nil and (g.state.gamemode == 'rpfull' or g.state.gamemode == 'rpsemi') end

--- L'organizzazione in servizio del giocatore, o nil.
local function enteDi(id)
    if not rp(id) then return nil end
    local ok, p = pcall(function() return exports.ench_core:GetPlayer(id) end)
    if not ok or type(p) ~= 'table' or p.duty ~= true or not p.job then return nil end
    return Config.Enti[p.job], p.job
end

local function perModo(modo)
    local t = {}
    for _, z in ipairs(zone) do if z.modo == modo then t[#t + 1] = { id = z.id, n = z.n, ente = z.ente, x = z.x, y = z.y, r = z.r, c = z.c } end end
    return t
end

local function avvisaTutti(modo, testo)
    for _, id in ipairs(GetPlayers()) do
        if Player(id).state.gamemode == modo then
            TriggerClientEvent('nexo_mappa:emergenze', id, perModo(modo))
            if testo then TriggerClientEvent('ench_nui:client:push', id, json.encode({ action = 'notify', kind = 'warn', text = testo })) end
        end
    end
end

RegisterNetEvent('nexo_mappa:chiede')
AddEventHandler('nexo_mappa:chiede', function(giaLetti)
    local src, ora = source, GetGameTimer()
    if ultima[src] and ora - ultima[src] < 400 then return end
    ultima[src] = ora
    if ora - letti > 60000 then luoghi, letti = LeggiLuoghi(), ora end
    TriggerLatentClientEvent('nexo_mappa:dati', src, 500000, giaLetti ~= letti and luoghi, letti, rp(src) and perModo(Player(src).state.gamemode) or {}, (enteDi(src)))
end)

local function numero(v, minimo, massimo)
    v = tonumber(v)
    if not v or v ~= v then return nil end
    return math.max(minimo, math.min(massimo, v))
end

RegisterNetEvent('nexo_mappa:zonaNuova')
AddEventHandler('nexo_mappa:zonaNuova', function(chiesta, d)
    local src = source
    local function dico(ok, testo) TriggerClientEvent('nexo_mappa:esito', src, chiesta, { ok = ok, testo = testo }) end
    local ente, lavoro = enteDi(src)
    if not ente then return dico(false, tr('Devi essere in servizio con un ente autorizzato.', 'You must be on duty with an authorised service.')) end
    if type(d) ~= 'table' then return end
    local x, y = numero(d.x, -10000, 10000), numero(d.y, -10000, 10000)
    local r, min = numero(d.r, Config.Zone.raggio[1], Config.Zone.raggio[2]), numero(d.minuti, Config.Zone.minuti[1], Config.Zone.minuti[2])
    local n = tostring(d.nome or ''):gsub('[%c<>~^]', ''):match('^%s*(.-)%s*$')
    local colore = tostring(d.c or ''):match('^#%x%x%x%x%x%x$') or '#ef4444'
    if not (x and y and r and min) then return end
    if utf8.len(n) == nil or utf8.len(n) < 3 or utf8.len(n) > 32 then return dico(false, tr('Scrivi un nome da 3 a 32 lettere.', 'Type a name of 3 to 32 letters.')) end
    local mie = 0
    for _, z in ipairs(zone) do if z.chi == src then mie = mie + 1 end end
    if #zone >= Config.Zone.massimo or mie >= Config.Zone.perPersona then return dico(false, tr('Ci sono già troppe zone: toglietene una.', 'Too many zones already: remove one.')) end
    local modo = Player(src).state.gamemode
    zone[#zone + 1] = { id = prossimo, n = n, ente = ente, x = x, y = y, r = r, c = colore, fine = GetGameTimer() + min * 60000, chi = src, lavoro = lavoro, modo = modo }
    prossimo = prossimo + 1
    dico(true)
    avvisaTutti(modo, tr(('%s: zona di emergenza "%s". La vedi sulla mappa (M)'):format(ente, n), ('%s: emergency zone "%s". See it on the map (M)'):format(ente, n)))
end)

RegisterNetEvent('nexo_mappa:zonaVia')
AddEventHandler('nexo_mappa:zonaVia', function(id)
    local ente, lavoro = enteDi(source)
    if not ente then return end
    for i, z in ipairs(zone) do
        if z.id == id and z.lavoro == lavoro then table.remove(zone, i) avvisaTutti(z.modo) return end
    end
end)

CreateThread(function()
    while true do
        Wait(5000)
        local ora, modi = GetGameTimer(), {}
        for i = #zone, 1, -1 do if ora >= zone[i].fine then modi[zone[i].modo] = true table.remove(zone, i) end end
        for modo in pairs(modi) do avvisaTutti(modo) end
    end
end)

AddEventHandler('playerDropped', function() ultima[source] = nil end)
