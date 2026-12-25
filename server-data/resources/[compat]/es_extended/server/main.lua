-- Funzioni ESX del server. Nomi e parametri vengono dalla documentazione pubblica (docs.esx-framework.org), il codice e' nostro.
ESX.Players, ESX.Items, ESX.Jobs = {}, {}, {}

local function online(id) return XPlayers[tonumber(id) or -1] end

-- ------------------------------------------------------------------ giocatori
function ESX.GetPlayerFromId(id) return online(id) end
function ESX.GetPlayerFromIdentifier(identifier) return XByIdentifier[identifier] end
function ESX.IsPlayerLoaded(id) return online(id) ~= nil end
function ESX.GetPlayerIdFromIdentifier(identifier) return XByIdentifier[identifier] and XByIdentifier[identifier].source end
function ESX.GetPlayers() local o = {} for id in pairs(XPlayers) do o[#o + 1] = id end return o end

local function field(x, key)
    if key == 'job' then return x.job.name elseif key == 'group' then return x.group elseif key == 'admin' then return x.admin end
    return x[key]
end

--- Con un elenco di valori restituisce { valore = { xPlayer, ... } }, altrimenti un solo elenco.
function ESX.GetExtendedPlayers(key, value)
    if type(value) == 'table' then
        local o = {}
        for _, v in ipairs(value) do o[v] = ESX.GetExtendedPlayers(key, v) end
        return o
    end
    local o = {}
    for _, x in pairs(XPlayers) do if key == nil or field(x, key) == value then o[#o + 1] = x end end
    return o
end

function ESX.GetNumPlayers(key, value)
    if key == nil then return #ESX.GetPlayers() end
    if type(value) == 'table' then
        local o = {}
        for _, v in ipairs(value) do o[v] = #ESX.GetExtendedPlayers(key, v) end
        return o
    end
    return #ESX.GetExtendedPlayers(key, value)
end

--- Il codice del personaggio quando e' in citta', altrimenti la license.
function ESX.GetIdentifier(id)
    local x = online(id)
    if x then return x.identifier end
    local l = GetPlayerIdentifierByType(tostring(id), 'license')
    return l and l:gsub('^license:', '') or nil
end

local function staticPlayer(src)
    if type(src) == 'table' then return src end
    return online(src) or ESX.GetPlayerFromIdentifier(src)
end
exports('Player', staticPlayer)
ESX.Player, ESX.ExtendedPlayers = staticPlayer, ESX.GetExtendedPlayers

-- ------------------------------------------------------------------ callback
local Callbacks, waiting, ticket = {}, {}, 0

function ESX.RegisterServerCallback(name, f) Callbacks[name] = { run = f, from = GetInvokingResource() } end
function ESX.DoesServerCallbackExist(name) return Callbacks[name] ~= nil end
AddEventHandler('onResourceStop', function(r) for n, c in pairs(Callbacks) do if c.from == r then Callbacks[n] = nil end end end)

RegisterNetEvent('es_extended:cb', function(name, id, ...)
    local src = source
    local c = type(name) == 'string' and Callbacks[name]
    if not c then print((NX.t('[es_extended] callback "%s" chiesta da %s ma non registrata', '[es_extended] callback "%s" requested by %s but not registered')):format(tostring(name), tostring(src))) return end
    local ok, err = pcall(c.run, src, function(...) TriggerClientEvent('es_extended:cbReply', src, id, ...) end, ...)
    if not ok then print(('[es_extended] callback "%s": %s'):format(name, tostring(err))) end
end)

function ESX.TriggerClientCallback(player, name, f, ...)
    ticket = ticket + 1
    waiting[ticket] = { run = f, player = tonumber(player) }
    TriggerClientEvent('es_extended:clientCb', player, name, ticket, ...)
end

RegisterNetEvent('es_extended:clientCbReply', function(id, ...)
    local w = waiting[id]
    if not w or w.player ~= source then return end
    waiting[id] = nil
    w.run(...)
end)

function ESX.AwaitClientCallback(player, name, ...)
    local p = promise.new()
    ESX.TriggerClientCallback(player, name, function(...) p:resolve(table.pack(...)) end, ...)
    SetTimeout(15000, function() if p.state == 0 or p.state == nil then p:resolve({ n = 0 }) end end)
    local r = Citizen.Await(p)
    return table.unpack(r, 1, r.n)
end

-- ------------------------------------------------------------------ comandi
local function convert(kind, value, src)
    if kind == 'number' then return tonumber(value)
    elseif kind == 'player' or kind == 'playerId' then
        local id = value == 'me' and src or tonumber(value)
        local x = online(id)
        if not x then return nil, NX.t('Giocatore non in città', 'Player not in the city') end
        return kind == 'player' and x or id
    elseif kind == 'item' then return ESX.Items[value] and value or nil, NX.t('Oggetto sconosciuto', 'Unknown item')
    elseif kind == 'weapon' then return tostring(value):upper()
    elseif kind == 'coordinate' then return tonumber((tostring(value):gsub(',', ''))) end
    return value
end

function ESX.RegisterCommand(name, group, f, console, suggestion)
    if type(name) == 'table' then for _, n in ipairs(name) do ESX.RegisterCommand(n, group, f, console, suggestion) end return end
    local spec = suggestion and suggestion.arguments or {}
    RegisterCommand(name, function(src, args)
        local x = online(src)
        if src == 0 and not console then print(NX.t('Questo comando si usa solo in gioco', 'This command can only be used in game')) return end
        if src ~= 0 and not x then return end
        if src ~= 0 and group ~= nil and group ~= 'user' then
            local groups, allowed = type(group) == 'table' and group or { group }, x.isAdmin()
            for _, g in ipairs(groups) do if g == 'user' or g == x.group then allowed = true end end
            if not allowed then x.showNotification(NX.t('Non hai i permessi', 'You do not have permission'), 'error') return end
        end
        local function fail(msg) if src == 0 then print(msg) else x.showNotification(msg, 'error') end end
        local named = {}
        if #spec > 0 then
            for i, a in ipairs(spec) do
                local raw = args[i]
                if a.type == 'merge' then raw = table.concat(args, ' ', i) if raw == '' then raw = nil end end
                if raw == nil then
                    if (suggestion.validate or suggestion.validate == nil) and a.validate ~= false then fail((NX.t('Uso: /%s, manca "%s"', 'Usage: /%s, "%s" is missing')):format(name, a.name)) return end
                else
                    local v, why = convert(a.type, raw, src)
                    if v == nil and a.validate ~= false then fail(why or (NX.t('Valore non valido per "%s"', 'Invalid value for "%s"')):format(a.name)) return end
                    named[a.name] = v
                end
            end
            args = named
        end
        f(x or false, args, fail)
    end, false)
    if suggestion then
        local params = {}
        for i, a in ipairs(spec) do params[i] = { name = a.name, help = a.help or '' } end
        TriggerClientEvent('chat:addSuggestion', -1, '/' .. name, suggestion.help or '', params)
    end
end

-- ------------------------------------------------------------------ oggetti e lavori
function ESX.RegisterUsableItem(name, f) Bridge:RegisterUsable(name, 'esx', f) end
function ESX.UseItem(id, name, data) return Bridge:Use(id, name, data) end
function ESX.GetUsableItems() local o = {} for n, d in pairs(ESX.Items) do if d.useable then o[n] = true end end return o end
function ESX.GetItemLabel(name) return ESX.Items[name] and ESX.Items[name].label or nil end
function ESX.GetItems() return ESX.Items end

local function esxJob(j, whitelisted)
    local o = { name = j.name, label = j.label, type = j.type, whitelisted = whitelisted == true, grades = {} }
    for level, g in pairs(j.grades) do
        o.grades[tostring(level)] = { job_name = j.name, grade = level, name = g.key, label = g.name, salary = g.payment, skin_male = '{}', skin_female = '{}' }
    end
    return o
end

function ESX.RefreshJobs()
    local o = {}
    for name, j in pairs(Bridge:GetJobs() or {}) do o[name] = esxJob(j) end
    for k in pairs(ESX.Jobs) do if not o[k] then ESX.Jobs[k] = nil end end
    for k, v in pairs(o) do ESX.Jobs[k] = v end
end
function ESX.GetJobs() return ESX.Jobs end
function ESX.DoesJobExist(name, grade) return ESX.Jobs[name] ~= nil and ESX.Jobs[name].grades[tostring(grade)] ~= nil end
function ESX.CreateJob(name, label, grades)
    local list = {}
    for _, g in pairs(grades or {}) do list[tostring(g.grade)] = { name = g.label or g.name, key = g.name, payment = g.salary, isboss = g.name == 'boss' } end
    return Bridge:AddJob(name, { label = label, defaultDuty = true, grades = list })
end

-- ------------------------------------------------------------------ varie
function ESX.Trace(msg) if Config.EnableDebug then print('[es_extended] ' .. tostring(msg)) end end
function ESX.TriggerClientEvent(name, ids, ...) for _, id in ipairs(type(ids) == 'table' and ids or { ids }) do TriggerClientEvent(name, id, ...) end end
function ESX.SavePlayer(x, cb) if x then Bridge:Save(x.source) end if cb then cb() end end
function ESX.SavePlayers(cb) for id in pairs(XPlayers) do Bridge:Save(id) end if cb then cb() end end
function ESX.DiscordLog() end
function ESX.DiscordLogFields() end
function ESX.IsPlayerAdmin(id) return Bridge:IsAdmin(id) end

-- ------------------------------------------------------------------ cosa succede al giocatore
local function loaded(id)
    local p = Bridge:Get(id)
    if not p or XPlayers[id] then return end
    local x = CreateXPlayer(p)
    XPlayers[id], ESX.Players[id], XByIdentifier[x.identifier] = x, x, x
    RefreshInventory(x)
    local _, max = Bridge:Weight(id)
    x.maxWeight = max or x.maxWeight
    Player(id).state:set('identifier', x.identifier, true)
    if GetConvar('ench_inventory_active', 'nexo') == 'ox_inventory' and GetConvar('inventory:framework', 'esx') == 'esx' then
        exports.ox_inventory:setPlayerInventory(x)
        Bridge:SyncCash(id)
    end
    TriggerEvent('esx:playerLoaded', id, x, false)
    TriggerClientEvent('esx:playerLoaded', id, XData(x), false, nil)
end

AddEventHandler('ench_bridge:loaded', loaded)

AddEventHandler('ench_bridge:unloading', function(id, dropped)
    if not XPlayers[id] then return end
    if dropped then TriggerEvent('esx:playerDropped', id, 'uscito')
    else
        TriggerEvent('esx:playerLogout', id)
        TriggerEvent('esx:playerDropped', id, 'logout') -- e' il nome che ascoltano ox_inventory e molti altri per salvare
        TriggerClientEvent('esx:onPlayerLogout', id)
    end
end)

AddEventHandler('ench_bridge:unloaded', function(id)
    local x = XPlayers[id]
    if not x then return end
    XPlayers[id], ESX.Players[id], XByIdentifier[x.identifier] = nil, nil, nil
end)

AddEventHandler('ench_bridge:money', function(id, account, delta, now, reason, isSet)
    local x, name = XPlayers[id], ACCOUNT_OF[account]
    if not x or not name then return end
    local a = x.getAccount(name)
    a.money = now
    TriggerClientEvent('esx:setAccountMoney', id, a)
    if isSet then TriggerEvent('esx:setAccountMoney', id, name, now, reason)
    elseif delta > 0 then TriggerEvent('esx:addAccountMoney', id, name, delta, reason)
    else TriggerEvent('esx:removeAccountMoney', id, name, -delta, reason) end
end)

AddEventHandler('ench_bridge:job', function(id)
    local x, p = XPlayers[id], Bridge:Get(id)
    if not x or not p then return end
    local last = x.job
    x.job = JobForEsx(p.job)
    TriggerEvent('esx:setJob', id, x.job, last)
    TriggerClientEvent('esx:setJob', id, x.job, last)
end)

AddEventHandler('ench_bridge:duty', function(id, on)
    local x = XPlayers[id]
    if not x or x.job.onDuty == on then return end
    local last = NX.copy(x.job)
    x.job.onDuty = on
    TriggerEvent('esx:setJob', id, x.job, last)
    TriggerClientEvent('esx:setJob', id, x.job, last)
end)

AddEventHandler('ench_bridge:item', function(id, name, count, delta)
    local x = XPlayers[id]
    if not x then return end
    if GetConvar('ench_inventory_active', 'nexo') ~= 'ox_inventory' then RefreshInventory(x) end
    TriggerEvent(delta > 0 and 'esx:onAddInventoryItem' or 'esx:onRemoveInventoryItem', id, name, count)
    TriggerClientEvent(delta > 0 and 'esx:addInventoryItem' or 'esx:removeInventoryItem', id, name, count)
end)

AddEventHandler('ench_bridge:meta', function(id, key, value)
    local x = XPlayers[id]
    if not x then return end
    x.metadata[key] = value
    TriggerClientEvent('esx:updatePlayerData', id, 'metadata', x.metadata)
end)

AddEventHandler('ench_bridge:info', function(id)
    local x, p = XPlayers[id], Bridge:Get(id)
    if not x or not p then return end
    x.name, x.firstName, x.lastName = p.name, p.first, p.last
    TriggerClientEvent('esx:updatePlayerData', id, 'name', x.name)
end)

AddEventHandler('ench_bridge:needs', function(id, food, water)
    TriggerClientEvent('esx_status:onTick', id, { { name = 'hunger', val = food * 10000, percent = food }, { name = 'thirst', val = water * 10000, percent = water } })
end)

AddEventHandler('ench_bridge:down', function(id, killer, weapon)
    local x = XPlayers[id]
    if not x then return end
    x.dead = true
    local me = GetEntityCoords(GetPlayerPed(id))
    local data = { victimCoords = { x = me.x, y = me.y, z = me.z }, killedByPlayer = killer ~= 0, deathCause = weapon }
    if killer ~= 0 then
        local k = GetEntityCoords(GetPlayerPed(killer))
        data.killerServerId, data.killerCoords, data.distance = killer, { x = k.x, y = k.y, z = k.z }, NX.round(#(me - k), 1)
    end
    TriggerEvent('esx:onPlayerDeath', data)
    TriggerClientEvent('es_extended:down', id, data)
end)

AddEventHandler('ench_bridge:up', function(id)
    if not XPlayers[id] then return end
    XPlayers[id].dead = false
    TriggerClientEvent('es_extended:up', id)
end)

-- Cibo e bevande degli script ESX: arrivano dal client, quindi si accettano solo aumenti credibili e non piu' di uno al secondo.
local lastMeal = {}
RegisterNetEvent('es_extended:status', function(name, value)
    local src = source
    local p = (name == 'hunger' or name == 'thirst') and tonumber(value) and Bridge:Get(src)
    if not p or os.time() - (lastMeal[src] or 0) < 1 then return end
    lastMeal[src] = os.time()
    Bridge:SetMeta(src, name, p[name] + math.max(-100, math.min(50, value / 10000)))
end)
AddEventHandler('playerDropped', function() lastMeal[source] = nil end)

AddEventHandler('ench_bridge:itemDef', function()
    local defs = Bridge:ItemDefs() or {}
    for k, v in pairs(defs) do ESX.Items[k] = v end
end)

AddEventHandler('ench_bridge:groups', function(kind)
    if kind ~= 'job' then return end
    ESX.RefreshJobs()
    TriggerEvent('esx:jobsRefreshed')
end)

-- Il vecchio modo di chiedere l'oggetto ESX: lo usano ancora molti script.
AddEventHandler('esx:getSharedObject', function(cb) if cb then cb(ESX) end end)

local function start()
    for k, v in pairs(Bridge:ItemDefs() or {}) do ESX.Items[k] = v end
    ESX.RefreshJobs()
    for _, id in ipairs(Bridge:List() or {}) do loaded(id) end
end
if Bridge:Ready() then start() else AddEventHandler('ench_bridge:ready', start) end
