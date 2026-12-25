-- Exports di Qbox lato server. Nomi e parametri dalla documentazione pubblica (docs.qbox.re), il codice e' nostro.
local Bridge, F = exports.ench_bridge, QB.Functions

--- Chi: id del server, codice personaggio, oppure la scheda stessa. Vale anche per personaggi non in gioco.
local function find(who, offline)
    if type(who) == 'table' then return who end
    if tonumber(who) then return F.GetPlayer(tonumber(who)) end
    return F.GetPlayerByCitizenId(who) or offline and F.GetOfflinePlayerByCitizenId(who) or nil
end
local function idOf(who) local p = find(who) return p and p.PlayerData.source end
local function fail(code, msg) return false, { code = code, message = msg } end

exports('GetPlayer', function(who) return find(who) end)
exports('GetPlayerByCitizenId', function(cid) return F.GetPlayerByCitizenId(cid) end)
exports('GetPlayerByUserId', function() return nil end)
exports('GetPlayerByPhone', function(n) return F.GetPlayerByPhone(n) end)
exports('GetQBPlayers', function() return F.GetQBPlayers() end)
exports('GetOfflinePlayer', function(cid) return F.GetOfflinePlayerByCitizenId(cid) end)
exports('GetPlayersData', function() local o = {} for _, p in pairs(F.GetQBPlayers()) do o[#o + 1] = p.PlayerData end return o end)
exports('GetSource', function(i) return F.GetSource(i) end)
exports('GetUserId', function() return 0 end)
exports('SearchPlayers', function(filter)
    local o = {}
    for _, p in pairs(F.GetQBPlayers()) do
        local d, ok = p.PlayerData, true
        if filter then
            if filter.license and filter.license ~= d.license then ok = false end
            if filter.job and not InGroup(PrimaryGroups(d), filter.job) then ok = false end
            if filter.gang and not InGroup(PrimaryGroups(d), filter.gang) then ok = false end
        end
        if ok then o[#o + 1] = d end
    end
    return o
end)

-- ------------------------------------------------------------------ dati
local function setData(who, key, value) local p = find(who, true) if p then p.Functions.SetPlayerData(key, value) end end
exports('SetPlayerData', setData)
exports('UpdatePlayerData', function(who) local p = find(who) if p then p.Functions.UpdatePlayerData() end end)
exports('SetMetadata', function(who, key, value) local p = find(who, true) if p then p.Functions.SetMetaData(key, value) end end)
exports('GetMetadata', function(who, key) local p = find(who, true) if p then return p.Functions.GetMetaData(key) end end)
exports('SetCharInfo', function(who, key, value) local p = find(who) if p then p.Functions.SetInfo(key, value) end end)
exports('Save', function(id) Bridge:Save(tonumber(id)) end)
exports('SaveOffline', function() end) -- le modifiche a chi non e' in gioco vengono gia' scritte subito
exports('Login', function() return false end)
exports('Logout', function(id) QB.Player.Logout(tonumber(id)) end)
exports('DeleteCharacter', function() return false end)

-- ------------------------------------------------------------------ soldi: identifier, tipo, quantita', motivo
exports('GetMoney', function(who, kind) local p = find(who, true) return p and p.Functions.GetMoney(kind) or false end)
exports('AddMoney', function(who, kind, n, why) local p = find(who, true) return p ~= nil and p.Functions.AddMoney(kind, n, why) end)
exports('RemoveMoney', function(who, kind, n, why) local p = find(who, true) return p ~= nil and p.Functions.RemoveMoney(kind, n, why) end)
exports('SetMoney', function(who, kind, n, why) local p = find(who, true) return p ~= nil and p.Functions.SetMoney(kind, n, why) end)

-- ------------------------------------------------------------------ lavori e bande
local function primary(kind)
    return function(who, name, grade)
        local p = find(who, true)
        if not p then return fail('player_not_found', NX.t('giocatore non trovato', 'player not found')) end
        if kind == 'job' and p.Functions.SetJob(name, grade) or kind == 'gang' and p.Functions.SetGang(name, grade) then return true end
        return fail(kind .. '_not_found', (NX.t('%s non esiste con quel grado', '%s does not exist with that grade')):format(tostring(name)))
    end
end
exports('SetJob', primary('job'))
exports('SetGang', primary('gang'))
exports('SetJobDuty', function(who, on) local id = idOf(who) return id and Bridge:SetDuty(id, on == true) end)

local function member(kind)
    return function(who, name, grade)
        local id = idOf(who)
        if not id then return fail('player_not_found', NX.t('giocatore non in gioco', 'player not in game')) end
        if Bridge:SetMember(id, kind, name, grade) then return true end
        return fail(kind .. '_not_found', (NX.t('%s non esiste con quel grado', '%s does not exist with that grade')):format(tostring(name)))
    end
end
local addJob, addGang = member('job'), member('gang')
exports('AddPlayerToJob', function(cid, name, grade) return addJob(cid, name, tonumber(grade) or 0) end)
exports('AddPlayerToGang', function(cid, name, grade) return addGang(cid, name, tonumber(grade) or 0) end)
exports('RemovePlayerFromJob', function(cid, name) return addJob(cid, name, nil) end)
exports('RemovePlayerFromGang', function(cid, name) return addGang(cid, name, nil) end)
exports('SetPlayerPrimaryJob', function(cid, name) local id = idOf(cid) if id and Bridge:SetPrimaryJob(id, name) then return true end return fail('player_not_in_job', tostring(name)) end)
exports('SetPlayerPrimaryGang', function(cid, name)
    local p = find(cid)
    if not p then return fail('player_not_found', tostring(cid)) end
    if name ~= 'none' and p.PlayerData.gangs[name] == nil then return fail('player_not_in_gang', tostring(name)) end
    return Bridge:SetGang(p.PlayerData.source, name, name == 'none' and 0 or p.PlayerData.gangs[name])
end)

exports('HasPrimaryGroup', function(who, filter) local p = find(who) return p ~= nil and InGroup(PrimaryGroups(p.PlayerData), filter) end)
exports('HasGroup', function(who, filter) local p = find(who) return p ~= nil and InGroup(AllGroups(p.PlayerData), filter) end)
exports('GetGroups', function(who) local p = find(who) return p and AllGroups(p.PlayerData) or {} end)
exports('IsGradeBoss', function(group, grade)
    local g = QB.Shared.Jobs[group] or QB.Shared.Gangs[group]
    g = g and g.grades[tostring(grade)]
    return g ~= nil and g.isboss == true
end)
exports('GetGroupMembers', function(group)
    local o = {}
    for _, p in pairs(F.GetQBPlayers()) do local g = AllGroups(p.PlayerData)[group] if g then o[#o + 1] = { citizenid = p.PlayerData.citizenid, grade = g } end end
    return o
end)
local function duty(test)
    return function(what)
        local n, list = 0, {}
        for id, p in pairs(F.GetQBPlayers()) do local j = p.PlayerData.job if j[test] == what and j.onduty then n = n + 1 list[#list + 1] = id end end
        return n, list
    end
end
exports('GetDutyCountJob', duty('name'))
exports('GetDutyCountType', duty('type'))

local function many(add) return function(list) for n, v in pairs(list or {}) do Bridge[add](Bridge, n, v) end return true, 'success' end end
exports('CreateJob', function(n, v) return Bridge:AddJob(n, v) end)
exports('CreateJobs', many('AddJob'))
exports('CreateGangs', many('AddGang'))
exports('RemoveJob', function(n) return Bridge:RemoveJob(n), 'success' end)
exports('RemoveGang', function(n) return Bridge:RemoveGang(n), 'success' end)
local function upsert(kind, read, add)
    return function(name, data)
        local g = NX.copy((Bridge[read](Bridge) or {})[name] or { grades = { [0] = { name = 'Base', payment = 0 } } })
        for k, v in pairs(data or {}) do if k ~= 'grades' then g[k] = v end end
        return Bridge[add](Bridge, name, g)
    end, function(name, grade, data)
        local g = NX.copy((Bridge[read](Bridge) or {})[name])
        if not g then return false end
        local new = g.grades[tonumber(grade)] or {}
        for k, v in pairs(data or {}) do new[k] = v end
        g.grades[tonumber(grade)] = data and new or nil
        return Bridge[add](Bridge, name, g)
    end
end
local jobData, jobGrade = upsert('job', 'GetJobs', 'AddJob')
local gangData, gangGrade = upsert('gang', 'GetGangs', 'AddGang')
exports('UpsertJobData', jobData) exports('UpsertJobGrade', jobGrade) exports('RemoveJobGrade', function(n, g) return jobGrade(n, g, nil) end)
exports('UpsertGangData', gangData) exports('UpsertGangGrade', gangGrade) exports('RemoveGangGrade', function(n, g) return gangGrade(n, g, nil) end)

-- ------------------------------------------------------------------ oggetti
local usable = {}
exports('CreateUseableItem', function(name, data)
    local f = type(data) == 'table' and not NX.callable(data) and (data.callback or data.cb or data.func) or data
    usable[name] = f
    Bridge:RegisterUsable(name, 'qb', f)
end)
exports('CanUseItem', function(name) return usable[name] or (F.CanUseItem(name) or {}).func end)

-- ------------------------------------------------------------------ permessi, mondi separati, varie
for _, n in ipairs({ 'HasPermission', 'GetPermission', 'AddPermission', 'RemovePermission', 'IsOptin', 'ToggleOptin', 'IsWhitelisted', 'IsLicenseInUse', 'GetBucketObjects', 'SetPlayerBucket', 'SetEntityBucket', 'GetPlayersInBucket', 'GetEntitiesInBucket', 'ExploitBan' }) do
    exports(n, function(...) return F[n](...) end)
end
exports('Notify', function(id, text, kind, ms, sub) TriggerClientEvent('qbx_core:nx:notify', id, text, kind, ms, sub) end)
exports('GetCoreVersion', function() return GetResourceMetadata('qbx_core', 'version', 0) end)
exports('GenerateUniqueIdentifier', function(kind)
    if kind == 'PhoneNumber' then return F.CreatePhoneNumber() elseif kind == 'AccountNumber' then return F.CreateAccountNumber() elseif kind == 'citizenid' then return NX.random('any', 3) .. NX.random('num', 5) end
    return NX.random('any', 12)
end)
local sessions = {}
exports('CreateSessionId', function(e)
    local s = Entity(e).state
    if s.sessionId then return s.sessionId end
    local id repeat id = math.random(1, 2147483646) until not sessions[id]
    sessions[id] = true
    s:set('sessionId', id, true)
    return id
end)
exports('DeleteVehicle', function(v) if DoesEntityExist(v) then DeleteEntity(v) end return not DoesEntityExist(v) end)
exports('EnablePersistence', function(v) Entity(v).state:set('persisted', true, true) end)
exports('DisablePersistence', function(v) Entity(v).state:set('persisted', nil, true) end)
exports('GetVehicleClass', function(model)
    for id in pairs(F.GetQBPlayers()) do return F.TriggerClientCallback('qbx_core:nx:class', id, model) end
    return nil
end)

-- Stesso avviso di QBCore, con la firma di Qbox: (nome, lavoro) quando un lavoro viene creato o cambiato.
AddEventHandler('ench_bridge:groups', function(kind, name)
    if not name then return end
    local list = kind == 'job' and Bridge:GetJobs() or Bridge:GetGangs()
    local ev = kind == 'job' and 'onJobUpdate' or 'onGangUpdate'
    TriggerEvent('qbx_core:server:' .. ev, name, list[name])
    TriggerClientEvent('qbx_core:client:' .. ev, -1, name, list[name])
end)
