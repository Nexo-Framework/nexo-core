-- Funzioni QBCore del server. Nomi e parametri vengono dalla documentazione pubblica (qbcore.org/docs), il codice e' nostro.
local F, Players = QBCore.Functions, QBCore.Players

local function num(id) return tonumber(id) or -1 end
local function ped(id) return GetPlayerPed(id) end

-- ------------------------------------------------------------------ giocatori
function F.GetIdentifier(id, kind) return GetPlayerIdentifierByType(tostring(id), kind or 'license') end
function F.GetSource(identifier)
    for id, p in pairs(Players) do if p.PlayerData.license == identifier or p.PlayerData.citizenid == identifier then return id end end
    for _, id in ipairs(GetPlayers()) do for _, i in ipairs(GetPlayerIdentifiers(id)) do if i == identifier then return tonumber(id) end end end
    return 0
end
function F.GetPlayer(id)
    if tonumber(id) then return Players[tonumber(id)] end
    return type(id) == 'string' and Players[F.GetSource(id)] or nil
end
local function find(test) for _, p in pairs(Players) do if test(p.PlayerData) then return p end end end
function F.GetPlayerByCitizenId(cid) return find(function(d) return d.citizenid == cid end) end
function F.GetPlayerByLicense(l) return find(function(d) return d.license == l end) end
function F.GetPlayerByPhone(n) return find(function(d) return tostring(d.charinfo.phone) == tostring(n) end) end
function F.GetPlayerByAccount(a) return find(function(d) return d.charinfo.account == a end) end
function F.GetPlayerByCharInfo(key, v) return find(function(d) return d.charinfo[key] == v end) end
function F.GetOfflinePlayerByCitizenId(cid)
    local on = F.GetPlayerByCitizenId(cid)
    if on then return on end
    local p = Bridge:GetOffline(cid)
    return p and CreatePlayer(p, true) or nil
end
function F.GetPlayers() local o = {} for id in pairs(Players) do o[#o + 1] = id end return o end
function F.GetQBPlayers() return Players end
function F.GetPlayersByJob(job, onDuty)
    local o = {}
    for id, p in pairs(Players) do local j = p.PlayerData.job if (j.name == job or j.type == job) and (not onDuty or j.onduty) then o[#o + 1] = id end end
    return o, #o
end
function F.GetPlayersOnDuty(job) return F.GetPlayersByJob(job, true) end
function F.GetDutyCount(job) local _, n = F.GetPlayersByJob(job, true) return n end
function F.AddPlayerMethod(ids, name, f) for id, p in pairs(Players) do if ids == -1 or ids == id or type(ids) == 'table' and NX.contains(ids, id) then p.Functions[name] = f end end end
function F.AddPlayerField(ids, name, v) for id, p in pairs(Players) do if ids == -1 or ids == id or type(ids) == 'table' and NX.contains(ids, id) then p[name] = v end end end

-- ------------------------------------------------------------------ mondo
function F.GetCoords(e) local c = GetEntityCoords(e) return vector4(c.x, c.y, c.z, GetEntityHeading(e)) end
local function closest(list, id, coords, skip)
    local me = coords and vector3(coords.x, coords.y, coords.z) or GetEntityCoords(ped(id))
    local best, dist = -1, -1
    for _, e in ipairs(list) do
        local d = not skip(e) and #(GetEntityCoords(e) - me)
        if d and (dist == -1 or d < dist) then best, dist = e, d end
    end
    return best, dist
end
local function isPlayer(e) return IsPedAPlayer(e) end
function F.GetClosestObject(id, c) return closest(GetAllObjects(), id, c, function() return false end) end
function F.GetClosestVehicle(id, c) return closest(GetAllVehicles(), id, c, function() return false end) end
function F.GetClosestPed(id, c) return closest(GetAllPeds(), id, c, isPlayer) end
function F.GetClosestPlayer(id, c)
    local list, byPed = {}, {}
    for o in pairs(Players) do if o ~= num(id) then list[#list + 1] = ped(o) byPed[ped(o)] = o end end
    local e, d = closest(list, id, c, function() return false end)
    return byPed[e] or -1, d
end

local function spawn(id, model, kind, coords, warp)
    local h = type(model) == 'number' and model or joaat(model)
    local c = coords or F.GetCoords(ped(id))
    local veh = CreateVehicleServerSetter(h, kind, c.x + 0.0, c.y + 0.0, c.z + 0.0, (c.w or 0) + 0.0)
    for _ = 1, 100 do if DoesEntityExist(veh) then break end Wait(10) end
    if not DoesEntityExist(veh) then return 0 end
    -- Lo stesso "mondo" di chi l'ha chiesto: nel Semi RP altrimenti non lo vedrebbe.
    if id and num(id) > 0 then SetEntityRoutingBucket(veh, GetPlayerRoutingBucket(tostring(id))) end
    if warp and id then TaskWarpPedIntoVehicle(ped(id), veh, -1) end
    return veh
end
local function kindOf(model) local v = type(model) == 'string' and QBShared.Vehicles[model:lower()] or QBShared.VehicleHashes[model] return v and v.type or 'automobile' end
function F.SpawnVehicle(id, model, coords, warp) return spawn(id, model, kindOf(model), coords, warp) end
function F.CreateAutomobile(id, model, coords, warp) return spawn(id, model, 'automobile', coords, warp) end
function F.CreateVehicle(id, model, kind, coords, warp) return spawn(id, model, kind or kindOf(model), coords, warp) end

local buckets = { players = {}, entities = {} }
function F.GetBucketObjects() return buckets.players, buckets.entities end
function F.SetPlayerBucket(id, b)
    if not id or not b then return false end
    SetPlayerRoutingBucket(tostring(id), b)
    buckets.players[num(id)] = { id = num(id), bucket = b }
    return true
end
function F.SetEntityBucket(e, b) if not e or not b then return false end SetEntityRoutingBucket(e, b) buckets.entities[e] = { id = e, bucket = b } return true end
function F.GetPlayersInBucket(b) local o = {} for id in pairs(Players) do if GetPlayerRoutingBucket(tostring(id)) == b then o[#o + 1] = id end end return o end
function F.GetEntitiesInBucket(b) local o = {} for e, v in pairs(buckets.entities) do if v.bucket == b then o[#o + 1] = e end end return o end

-- ------------------------------------------------------------------ callback
local waiting, ticket = {}, 0
function F.CreateCallback(name, f) QBCore.ServerCallbacks[name] = f end
RegisterNetEvent('qb-core:nx:cb', function(name, id, ...)
    local src = source
    local f = type(name) == 'string' and QBCore.ServerCallbacks[name]
    if not f then print((NX.t('[qb-core] callback "%s" non registrata', '[qb-core] callback "%s" is not registered')):format(tostring(name))) return end
    local ok, err = pcall(f, src, function(...) TriggerClientEvent('qb-core:nx:cbReply', src, id, ...) end, ...)
    if not ok then print(('[qb-core] callback "%s": %s'):format(name, tostring(err))) end
end)
--- Con una funzione come terzo argomento risponde li', altrimenti aspetta e restituisce.
function F.TriggerClientCallback(name, id, ...)
    local args = table.pack(...)
    local cb = args[1]
    local wait = not NX.callable(cb)
    ticket = ticket + 1
    local p = wait and promise.new()
    waiting[ticket] = { player = num(id), run = wait and function(...) p:resolve(table.pack(...)) end or cb }
    TriggerClientEvent('qb-core:nx:clientCb', id, name, ticket, table.unpack(args, wait and 1 or 2, args.n))
    if wait then local r = Citizen.Await(p) return table.unpack(r, 1, r.n) end
end
RegisterNetEvent('qb-core:nx:clientCbReply', function(id, ...)
    local w = waiting[id]
    if not w or w.player ~= source then return end
    waiting[id] = nil
    w.run(...)
end)

-- ------------------------------------------------------------------ oggetti
function F.CreateUseableItem(name, data)
    local f = type(data) == 'table' and not NX.callable(data) and (data.callback or data.cb or data.func) or data
    QBCore.UsableItems[name] = { func = f, resource = GetInvokingResource() }
    Bridge:RegisterUsable(name, 'qb', f)
end
function F.CanUseItem(name) return QBCore.UsableItems[name] end
function F.UseItem(id, item) if item then Bridge:Use(id, item.name or item, item, item.slot) end end
--- names: un nome, un elenco (amount di ognuno) oppure { nome = quantita' }
function F.HasItem(id, names, amount)
    if not Players[num(id)] then return false end
    local ok = true
    NX.each(names, function(n, c) if Bridge:CountItem(id, n) < (c or tonumber(amount) or 1) then ok = false end end)
    return ok
end

-- ------------------------------------------------------------------ permessi: contano solo quelli scritti in secrets.cfg
local optin = {}
function F.HasPermission(id, perm)
    if num(id) == 0 then return true end
    for _, p in ipairs(type(perm) == 'table' and perm or { perm }) do
        if p == 'user' or IsPlayerAceAllowed(tostring(id), p) or ((p == 'admin' or p == 'god' or p == 'mod') and Bridge:IsAdmin(id)) then return true end
    end
    return false
end
function F.GetPermission(id)
    local o = {}
    for _, p in ipairs(QBConfig.Server.Permissions) do if F.HasPermission(id, p) then o[p] = true end end
    return o
end
function F.AddPermission(id, perm) if perm and tostring(perm):match('^[%w_]+$') and GetPlayerName(id) then ExecuteCommand(('add_principal player.%d group.%s'):format(num(id), perm)) end end
function F.RemovePermission(id, perm)
    for _, p in ipairs(perm and { perm } or QBConfig.Server.Permissions) do if tostring(p):match('^[%w_]+$') then ExecuteCommand(('remove_principal player.%d group.%s'):format(num(id), p)) end end
end
function F.IsOptin(id) return F.HasPermission(id, 'admin') and optin[num(id)] ~= false end
function F.ToggleOptin(id) if F.HasPermission(id, 'admin') then optin[num(id)] = optin[num(id)] == false end end
function F.IsWhitelisted() return true end
function F.IsPlayerBanned() return false, '' end
function F.IsLicenseInUse(l) for _, id in ipairs(GetPlayers()) do if F.GetIdentifier(id) == l then return true end end return false end
function F.GetDatabaseInfo() return { exists = Bridge:HasDatabase(), database = '' } end
function F.Notify(id, text, kind, length) TriggerClientEvent('QBCore:Notify', id, text, kind, length) end
function F.Kick(id, reason, setReason, deferrals)
    if setReason and NX.callable(setReason) then setReason(reason) end
    if deferrals then deferrals.done(reason) elseif id then DropPlayer(tostring(id), tostring(reason or '')) end
end
function F.PrepForSQL(_, data, pattern) return tostring(data):match(pattern) ~= nil end
function F.CreatePhoneNumber() return '3' .. NX.random('num', 9) end
function F.CreateAccountNumber() return 'IT' .. NX.random('num', 2) .. 'NEXO' .. NX.random('num', 10) end

-- ------------------------------------------------------------------ comandi
local C = QBCore.Commands
function C.Add(name, help, args, required, f, permission, ...)
    local perms = { permission or 'user', ... }
    if type(permission) == 'table' then perms = permission end
    name = name:lower()
    C.List[name] = { name = name, permission = perms, help = help, arguments = args, argsrequired = required, callback = f }
    RegisterCommand(name, function(src, given, raw)
        if src ~= 0 and not F.HasPermission(src, perms) then F.Notify(src, NX.t('Non hai i permessi', 'You do not have permission'), 'error') return end
        if required and #(args or {}) > 0 and #given < #args then
            if src ~= 0 then F.Notify(src, (NX.t('Uso: /%s, mancano dei dati', 'Usage: /%s, some values are missing')):format(name), 'error') end
            return
        end
        f(src, given, raw)
    end, false)
end
function C.Refresh(id) for n, c in pairs(C.List) do if F.HasPermission(id, c.permission) then TriggerClientEvent('chat:addSuggestion', id, '/' .. n, c.help, c.arguments) end end end
RegisterNetEvent('QBCore:CallCommand', function(name, args)
    local src = source
    local c = type(name) == 'string' and C.List[name:lower()]
    if c and Players[src] and F.HasPermission(src, c.permission) and (not c.argsrequired or type(args) == 'table' and #args >= #(c.arguments or {})) then c.callback(src, type(args) == 'table' and args or {}) end
end)

-- ------------------------------------------------------------------ ingresso e uscita
function QBCore.Player.GetOfflinePlayer(cid) return F.GetOfflinePlayerByCitizenId(cid) end
function QBCore.Player.Save(id) return Bridge:Save(id) end
function QBCore.Player.CreateCitizenId() return NX.random('any', 3) .. NX.random('num', 5) end
function QBCore.Player.CreateSerialNumber() return NX.random('num', 8) end
--- Il personaggio si sceglie dalla schermata di NEXO: da qui si torna solo alla lobby.
function QBCore.Player.Logout(id) if Players[num(id)] then F.Notify(id, NX.t('Per cambiare personaggio torna alla lobby (F5) e usa il telefono', 'To switch character go back to the lobby (F5) and use the phone'), 'primary', 6000) end end
function QBCore.Player.Login() return false end
function QBCore.Player.DeleteCharacter() return false end

local function loaded(id)
    local p = Bridge:Get(id)
    if not p or Players[id] then return end
    local pl = CreatePlayer(p)
    Players[id] = pl
    Player(id).state:set('isLoggedIn', true, true)
    Player(id).state:set('loadInventory', true, true)
    TriggerEvent('QBCore:Server:PlayerLoaded', pl)
    TriggerClientEvent('QBCore:Client:SharedUpdate', id, { Items = QBShared.Items, Jobs = QBShared.Jobs, Gangs = QBShared.Gangs })
    TriggerClientEvent('QBCore:Player:SetPlayerData', id, pl.PlayerData)
    TriggerClientEvent('QBCore:Client:OnPlayerLoaded', id)
    TriggerEvent('QBCore:Server:OnPlayerLoaded', id)
    C.Refresh(id)
end

AddEventHandler('ench_bridge:loaded', loaded)
AddEventHandler('ench_bridge:unloading', function(id, dropped)
    local p = Players[id]
    if not p then return end
    local now = Bridge:Get(id)
    if now then p.PlayerData = BuildPlayerData(now) end
    TriggerEvent('QBCore:Server:OnPlayerUnload', id)
    TriggerEvent('qbx_core:server:playerLoggedOut', id)
    if dropped then TriggerEvent('QBCore:Server:PlayerDropped', p) return end
    Player(id).state:set('isLoggedIn', false, true)
    Player(id).state:set('loadInventory', nil, true)
    TriggerClientEvent('QBCore:Client:OnPlayerUnload', id)
    TriggerClientEvent('qbx_core:client:playerLoggedOut', id)
end)
AddEventHandler('ench_bridge:unloaded', function(id) Players[id], optin[id], buckets.players[id] = nil, nil, nil end)

-- ------------------------------------------------------------------ avvisi
--- Aggiorna una parte di PlayerData, avvisa, e restituisce il giocatore.
local function update(id, change)
    local pl, p = Players[id], Bridge:Get(id)
    if not pl or not p then return nil end
    change(pl.PlayerData, p)
    pl.Functions.UpdatePlayerData()
    return pl
end
local function both(name, id, ...) TriggerEvent(name:format('Server'), id, ...) TriggerClientEvent(name:format('Client'), id, ...) end

AddEventHandler('ench_bridge:money', function(id, account, delta, now, reason, isSet)
    if account == 'black_money' or not update(id, function(d) d.money[account] = now end) then return end
    local n = math.abs(delta)
    both('QBCore:%s:OnMoneyChange', id, account, isSet and now or n, isSet and 'set' or delta > 0 and 'add' or 'remove', reason)
    TriggerClientEvent('hud:client:OnMoneyChange', id, account, n, delta < 0)
    if account == 'bank' and delta < 0 then TriggerClientEvent('qb-phone:client:RemoveBankMoney', id, n) end
end)

AddEventHandler('ench_bridge:job', function(id, last)
    local pl = update(id, function(d, p) d.job, d.jobs = NX.qbJob(p.job), p.jobs end)
    if not pl then return end
    local j = pl.PlayerData.job
    both('QBCore:%s:OnJobUpdate', id, j)
    if last and last.name ~= j.name and last.name ~= 'unemployed' and not pl.PlayerData.jobs[last.name] then
        TriggerEvent('qbx_core:server:onGroupUpdate', id, last.name)
        TriggerClientEvent('qbx_core:client:onGroupUpdate', id, last.name)
    end
    TriggerEvent('qbx_core:server:onGroupUpdate', id, j.name, j.grade.level)
    TriggerClientEvent('qbx_core:client:onGroupUpdate', id, j.name, j.grade.level)
end)
AddEventHandler('ench_bridge:duty', function(id, on)
    if Players[id] and Players[id].PlayerData.job.onduty == on then return end
    local pl = update(id, function(d) d.job.onduty = on end)
    if not pl then return end
    both('QBCore:%s:SetDuty', id, on)
    both('QBCore:%s:OnJobUpdate', id, pl.PlayerData.job)
end)
AddEventHandler('ench_bridge:gang', function(id, last)
    local pl = update(id, function(d, p) d.gang, d.gangs = NX.qbGang(p.gang), p.gangs end)
    if not pl then return end
    local g = pl.PlayerData.gang
    both('QBCore:%s:OnGangUpdate', id, g)
    if last and last.name ~= g.name and last.name ~= 'none' then
        TriggerEvent('qbx_core:server:onGroupUpdate', id, last.name)
        TriggerClientEvent('qbx_core:client:onGroupUpdate', id, last.name)
    end
    TriggerEvent('qbx_core:server:onGroupUpdate', id, g.name, g.grade.level)
    TriggerClientEvent('qbx_core:client:onGroupUpdate', id, g.name, g.grade.level)
end)
AddEventHandler('ench_bridge:member', function(id) update(id, function(d, p) d.jobs, d.gangs = p.jobs, p.gangs end) end)
AddEventHandler('ench_bridge:meta', function(id, key, value, last)
    if not update(id, function(d) d.metadata[key] = value end) then return end
    TriggerEvent('qbx_core:server:onSetMetaData', key, last, value, id)
    TriggerClientEvent('qbx_core:client:onSetMetaData', id, key, last, value)
end)
AddEventHandler('ench_bridge:needs', function(id, food, water)
    if update(id, function(d) d.metadata.hunger, d.metadata.thirst = food, water end) then TriggerClientEvent('hud:client:UpdateNeeds', id, food, water) end
end)
AddEventHandler('ench_bridge:info', function(id) update(id, function(d, p) d.charinfo = NX.charinfo(p) end) end)
AddEventHandler('ench_bridge:bag', function(id) update(id, function(d) d.items = BuildPlayerData(Bridge:Get(id)).items end) end)
AddEventHandler('ench_bridge:item', function(id, name, _, delta)
    local d = QBShared.Items[name] or { name = name, label = name }
    -- Gli inventari alla QBCore mostrano da soli il riquadro "ricevuto / tolto"; con il nostro lo mostra la nostra notifica.
    if GetConvar('ench_inventory_active', 'nexo') ~= 'nexo' and Players[id] and type((Bridge:Get(id) or {}).blob) ~= 'table' then update(id, function(pd) pd.items = BuildPlayerData(Bridge:Get(id)).items end) end
    TriggerEvent('qb-core:nx:item', id, d.name, delta)
end)

RegisterNetEvent('QBCore:ToggleDuty', function()
    local src = source
    local p = Players[src]
    if not p then return end
    local on = not p.PlayerData.job.onduty
    if Bridge:SetDuty(src, on) then F.Notify(src, on and NX.t('Sei in turno', 'You are on duty') or NX.t('Sei fuori turno', 'You are off duty')) else F.Notify(src, NX.t('Il turno di questo lavoro si apre dal telefono (F3)', 'Shifts for this job are started from the phone (F3)'), 'error') end
end)

-- ------------------------------------------------------------------ elenchi condivisi: lavori, bande, oggetti
local function shared(kind, name, value)
    QBShared[kind][name] = value
    TriggerClientEvent('QBCore:Client:OnSharedUpdate', -1, kind, name, value)
    TriggerEvent('QBCore:Server:UpdateObject')
end
local function refreshGroups(kind, name)
    local list = (kind == 'job' and Bridge:GetJobs() or Bridge:GetGangs()) or {}
    local into = kind == 'job' and 'Jobs' or 'Gangs'
    if name then shared(into, name, list[name] and GroupForQb(list[name], true) or nil) return end
    for n, g in pairs(list) do QBShared[into][n] = GroupForQb(g, true) end
end
AddEventHandler('ench_bridge:groups', refreshGroups)
AddEventHandler('ench_bridge:itemDef', function(name)
    if name then shared('Items', name, Bridge:ItemDef(name)) return end
    local list = Bridge:ItemDefs() or {}
    for k, v in pairs(list) do QBShared.Items[k] = v end
    TriggerClientEvent('QBCore:Client:OnSharedUpdateMultiple', -1, 'Items', list)
    TriggerEvent('QBCore:Server:UpdateObject')
end)

local function add(kind, exists, name, value)
    if type(name) ~= 'string' then return false, 'invalid_' .. kind .. '_name' end
    if QBShared[exists][name] then return false, kind .. '_exists' end
    local ok = kind == 'job' and Bridge:AddJob(name, value) or kind == 'gang' and Bridge:AddGang(name, value) or kind == 'item' and Bridge:DefineItem(name, value)
    return ok == true, ok and 'success' or 'invalid'
end
local function addMany(kind, exists) return function(list) for n, v in pairs(list or {}) do local ok, why = add(kind, exists, n, v) if not ok then return false, why, v end end return true, 'success' end end
F.AddJob = function(n, v) return add('job', 'Jobs', n, v) end
F.AddGang = function(n, v) return add('gang', 'Gangs', n, v) end
F.AddItem = function(n, v) return add('item', 'Items', n, v) end
F.AddJobs, F.AddGangs, F.AddItems = addMany('job', 'Jobs'), addMany('gang', 'Gangs'), addMany('item', 'Items')
F.UpdateJob = function(n, v) if not QBShared.Jobs[n] then return false, 'job_not_exists' end return Bridge:AddJob(n, v), 'success' end
F.UpdateGang = function(n, v) if not QBShared.Gangs[n] then return false, 'gang_not_exists' end return Bridge:AddGang(n, v), 'success' end
F.UpdateItem = function(n, v) if not QBShared.Items[n] then return false, 'item_not_exists' end return Bridge:DefineItem(n, v), 'success' end
F.RemoveJob = function(n) return Bridge:RemoveJob(n), 'success' end
F.RemoveGang = function(n) return Bridge:RemoveGang(n), 'success' end
F.RemoveItem = function(n) shared('Items', n, nil) return true, 'success' end
F.SetMethod = function(n, f) QBCore.Functions[n] = f TriggerEvent('QBCore:Server:UpdateObject') return true, 'success' end
F.SetField = function(n, v) QBCore[n] = v TriggerEvent('QBCore:Server:UpdateObject') return true, 'success' end
F.GetCoreVersion = function() return GetResourceMetadata(GetCurrentResourceName(), 'version', 0) end
F.ExploitBan = function(id, origin) print((NX.t('[qb-core] %s espulso: %s', '[qb-core] %s kicked: %s')):format(GetPlayerName(id) or id, tostring(origin))) DropPlayer(tostring(id), NX.t('Comportamento non consentito', 'Behavior not allowed')) end

-- Dalla versione 1.3 di QBCore ogni funzione e' anche un export: exports['qb-core']:GetPlayer(source)
for name, f in pairs(F) do exports(name, f) end

local function start()
    refreshGroups('job')
    refreshGroups('gang')
    for k, v in pairs(Bridge:ItemDefs() or {}) do QBShared.Items[k] = v end
    for _, id in ipairs(Bridge:List() or {}) do loaded(id) end
end
if Bridge:Ready() then start() else AddEventHandler('ench_bridge:ready', start) end
