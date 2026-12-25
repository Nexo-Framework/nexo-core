-- Un solo giocatore per tutti: soldi, lavoro e oggetti stanno in ench_core, qui si aggiunge cio' che gli altri script si aspettano
-- (telefono, conto, banda, metadata, soldi sporchi...) e si avvisano i tre ponti quando qualcosa cambia.
-- Un giocatore "esiste" per gli script solo mentre e' in citta' (Full RP o Semi RP): cosi' non disturbano Arena, Drift e le altre modalita'.
Players = {}
local CORE_ACCOUNT = { cash = true, bank = true }
local ACCOUNTS = { black_money = true, crypto = true }
local SALARY_MS = 600000

local function decode(text)
    if type(text) ~= 'string' or text == '' then return {} end
    local ok, t = pcall(json.decode, text)
    return ok and type(t) == 'table' and t or {}
end

local function emit(name, ...) TriggerEvent('ench_bridge:' .. name, ...) end
--- Gia' annunciato agli script. Mentre si legge il database i cambi non si annunciano: nessuno conosce ancora il giocatore.
local function live(p) return p._ready and not p._loading end

-- ------------------------------------------------------------------ scheda del giocatore
local function licences(m)
    m.licences = type(m.licences) == 'table' and m.licences or { driver = true, business = false, weapon = false }
end

local function build(c)
    local x = decode(c.extra)
    local p = {
        id = c.id, cid = c.cid, license = c.license, character = (c.character or 0) + 1, name = c.name, first = c.first, last = c.last, female = c.female == true,
        cash = c.cash, bank = c.bank, hunger = c.food, thirst = c.water, alive = c.alive == true,
        acc = type(x.acc) == 'table' and x.acc or {}, meta = type(x.meta) == 'table' and x.meta or {}, info = type(x.info) == 'table' and x.info or {},
        jobs = type(x.jobs) == 'table' and x.jobs or {}, gangs = type(x.gangs) == 'table' and x.gangs or {},
    }
    for a in pairs(ACCOUNTS) do p.acc[a] = tonumber(p.acc[a]) or 0 end
    p.info.phone = p.info.phone or ('3' .. NX.random('num', 9))
    p.info.account = p.info.account or ('IT' .. NX.random('num', 2) .. 'NEXO' .. NX.random('num', 10))
    p.info.birthdate = p.info.birthdate or '1995-01-01'
    p.info.nationality = p.info.nationality or NX.t('Italia', 'Italy')
    p.info.height = tonumber(p.info.height) or 175
    licences(p.meta)
    p.job = NX.card(Jobs, NX.scriptName(c.job), c.grade, c.duty)
    local g = type(x.gang) == 'table' and x.gang or {}
    p.gang = NX.card(Gangs, g.name or 'none', tonumber(g.grade) or 0)
    if p.job.name ~= 'unemployed' then p.jobs[p.job.name] = p.job.grade end
    if p.gang.name ~= 'none' then p.gangs[p.gang.name] = p.gang.grade end
    return p
end

local function extra(p)
    return json.encode({ acc = p.acc, meta = p.meta, info = p.info, jobs = next(p.jobs) and p.jobs or nil, gangs = next(p.gangs) and p.gangs or nil, gang = { name = p.gang.name, grade = p.gang.grade } })
end

--- Solo dati, senza funzioni: e' una copia, modificarla non cambia niente.
local function view(p)
    if not p then return nil end
    local v = {}
    for k, val in pairs(p) do if k:sub(1, 1) ~= '_' then v[k] = val end end
    v.online = p.id ~= nil
    return v
end

function NX.player(id) local p = Players[tonumber(id) or -1] return p and p._ready and p or nil end

function NX.save(p, leaving)
    if p._dirty or leaving then
        p._dirty = false
        if not Core:SetExtra(p.id, extra(p)) then NX.log((NX.t('dati di %s troppo grandi: non salvati', 'data of %s is too large: not saved')):format(p.name)) end
    end
    NX.dbSave(p)
end

local function touch(p) p._dirty = true end

-- ------------------------------------------------------------------ ingresso e uscita
function NX.load(id)
    local c = Core:GetPlayer(id)
    if not c or not c.city or Players[id] then return end
    local p = build(c)
    Players[id] = p
    NX.dbLoad(p) -- puo' aspettare il database: nel frattempo il giocatore potrebbe uscire
    if Players[id] ~= p then return end
    NX.inventoryLoad(p)
    if Players[id] ~= p then return end
    p._ready = true
    touch(p)
    emit('loaded', id)
end

AddEventHandler('nexo:playerLoaded', function(id) CreateThread(function() NX.load(id) end) end)

AddEventHandler('nexo:playerUnloaded', function(id, dropped)
    local p = Players[id]
    if not p then return end
    if p._ready then
        local ped = GetPlayerPed(id)
        if ped and ped ~= 0 then p._pos = GetEntityCoords(ped) end
        emit('unloading', id, dropped == true) -- i dati sono ancora leggibili
        NX.inventoryUnload(p)
        NX.save(p, true)
    end
    Players[id] = nil
    emit('unloaded', id, dropped == true)
end)

AddEventHandler('nexo:characterDeleted', function(cid) NX.dbDelete(cid) end)

-- ------------------------------------------------------------------ soldi
local function whole(n)
    n = tonumber(n)
    if not n or n ~= n or n == math.huge or n == -math.huge then return nil end
    return math.floor(n + 0.5)
end

AddEventHandler('nexo:moneyChanged', function(id, account, delta, now, reason)
    local p = Players[id]
    if not p then return end
    p[account] = now
    if not live(p) then return end
    NX.inventoryMoney(p, account)
    emit('money', id, account, delta, now, reason ~= '' and reason or NX.t('sconosciuto', 'unknown'), p._setting == true)
end)

--- delta negativo toglie. false se i soldi non bastano: in quel caso non cambia niente.
function NX.money(id, account, delta, reason, isSet)
    local p = NX.player(id)
    delta = whole(delta)
    if not p or not delta then return false end
    if delta == 0 then return CORE_ACCOUNT[account] or ACCOUNTS[account] or false end
    reason = reason and tostring(reason) or ''
    if CORE_ACCOUNT[account] then
        p._setting = isSet
        local ok
        if delta > 0 then ok = Core:AddMoney(p.id, account, delta, reason) else ok = Core:RemoveMoney(p.id, account, -delta, reason) end
        p._setting = nil
        return ok == true
    end
    if not ACCOUNTS[account] or p.acc[account] + delta < 0 then return false end
    p.acc[account] = p.acc[account] + delta
    touch(p)
    if not live(p) then return true end
    NX.inventoryMoney(p, account)
    emit('money', p.id, account, delta, p.acc[account], reason ~= '' and reason or NX.t('sconosciuto', 'unknown'), isSet == true)
    return true
end

function NX.balance(p, account) return CORE_ACCOUNT[account] and p[account] or p.acc[account] end

function NX.setMoney(id, account, value, reason)
    local p = NX.player(id)
    value = whole(value)
    local now = p and NX.balance(p, account)
    if not now or not value or value < 0 then return false end
    return NX.money(id, account, value - now, reason, true)
end

-- ------------------------------------------------------------------ lavoro, turno e banda
local function setDutyValue(p, on)
    if p.job.duty == on then return end
    p.job.duty = on
    if live(p) then emit('duty', p.id, on) end
end

AddEventHandler('nexo:jobChanged', function(id, home, grade)
    local p = Players[id]
    if not p then return end
    local last = p.job
    local name = NX.scriptName(home)
    p.job = NX.card(Jobs, name, grade, false)
    if last.name ~= 'unemployed' and last.name ~= name and not p._keepJob then p.jobs[last.name] = nil end
    if name ~= 'unemployed' then p.jobs[name] = p.job.grade end
    touch(p)
    local def = Jobs[name]
    -- I lavori di altri script partono in turno se il loro file lo prevede; quelli di casa dal pulsante del telefono.
    if def and not def.home and def.defaultDuty and name ~= 'unemployed' then p.job.duty = Core:SetDuty(id, true) == true end
    if live(p) then emit('job', id, last) end
end)

AddStateBagChangeHandler('duty', nil, function(bag, _, value)
    local p = Players[tonumber(bag:match('^player:(%d+)$') or '')]
    local def = p and Jobs[p.job.name]
    -- Solo i lavori di casa: per gli altri il turno passa da NX.setDuty, cosi' un giocatore non puo' mettersi in turno (e in paga) da solo.
    if def and def.home then setDutyValue(p, value == true) end
end)

function NX.setJob(id, name, grade)
    local p = NX.player(id)
    name = type(name) == 'string' and name:lower() or 'unemployed'
    grade = whole(grade or 0)
    local def = Jobs[name]
    if not p or not def or not grade or not def.grades[grade] then return false end
    return Core:SetJob(p.id, NX.homeName(name), grade) == true
end

function NX.setDuty(id, on)
    local p = NX.player(id)
    if not p then return false end
    local def = Jobs[p.job.name]
    if not def or def.home or p.job.name == 'unemployed' then return false end
    if Core:SetDuty(p.id, on == true) ~= true then return false end
    setDutyValue(p, on == true)
    return true
end

function NX.setGang(id, name, grade)
    local p = NX.player(id)
    name = type(name) == 'string' and name:lower() or 'none'
    grade = whole(grade or 0)
    if not p or not Gangs[name] or not grade or not Gangs[name].grades[grade] then return false end
    local last = p.gang
    p.gang = NX.card(Gangs, name, grade)
    if last.name ~= 'none' and last.name ~= name then p.gangs[last.name] = nil end
    if name ~= 'none' then p.gangs[name] = grade end
    touch(p)
    emit('gang', p.id, last)
    return true
end

--- Qbox permette piu' lavori insieme: quello "principale" e' l'unico che conta per ESX, QBCore e NEXO.
function NX.memberOf(id, kind, name, grade)
    local p = NX.player(id)
    local list, defs = kind == 'gang' and p and p.gangs or p and p.jobs, kind == 'gang' and Gangs or Jobs
    if not p or not defs[name] then return false end
    if grade == nil then
        if not list[name] then return true end
        list[name] = nil
        touch(p)
        if kind == 'gang' and p.gang.name == name then NX.setGang(id, 'none', 0) elseif kind == 'job' and p.job.name == name then NX.setJob(id, 'unemployed', 0) end
    else
        if not defs[name].grades[grade] then return false end
        list[name] = grade
        touch(p)
        if kind == 'gang' and p.gang.name == name then NX.setGang(id, name, grade) elseif kind == 'job' and p.job.name == name then NX.setJob(id, name, grade) end
    end
    emit('member', p.id, kind, name, grade)
    return true
end

function NX.primaryJob(id, name)
    local p = NX.player(id)
    if not p or (name ~= 'unemployed' and not p.jobs[name]) then return false end
    p._keepJob = true
    local ok = NX.setJob(id, name, p.jobs[name] or 0)
    p._keepJob = nil
    return ok
end

-- ------------------------------------------------------------------ metadata, dati anagrafici, bisogni
local NEEDS = { hunger = true, thirst = true }
local function clamp(v) return math.max(0, math.min(100, whole(v) or 0)) end

function NX.setMeta(id, key, value)
    local p = NX.player(id)
    if not p or type(key) ~= 'string' then return false end
    if NEEDS[key] then
        value = clamp(value)
        return Core:SetNeeds(p.id, key == 'hunger' and value or nil, key == 'thirst' and value or nil) == true
    end
    local last = p.meta[key]
    p.meta[key] = value
    touch(p)
    emit('meta', p.id, key, value, last)
    return true
end

AddEventHandler('nexo:needsChanged', function(id, food, water)
    local p = Players[id]
    if not p or (p.hunger == food and p.thirst == water) then return end
    p.hunger, p.thirst = food, water
    if p._ready then emit('needs', id, food, water) end
end)

local INFO = { birthdate = true, nationality = true, phone = true, account = true, height = true, backstory = true, card = true }
function NX.setInfo(id, key, value)
    local p = NX.player(id)
    if not p then return false end
    if key == 'firstname' or key == 'lastname' then
        if not Core:SetName(p.id, key == 'firstname' and value or p.first, key == 'lastname' and value or p.last) then return false end
        local c = Core:GetPlayer(p.id)
        p.name, p.first, p.last = c.name, c.first, c.last
    elseif INFO[key] then p.info[key] = value
    else return false end
    touch(p)
    emit('info', p.id, key)
    return true
end

AddEventHandler('nexo:playerDown', function(id, killer, weapon)
    local p = Players[id]
    if not p then return end
    p.alive = false
    if not p._ready then return end
    NX.setMeta(id, 'isdead', true)
    emit('down', id, killer, weapon)
end)

AddEventHandler('nexo:playerUp', function(id)
    local p = Players[id]
    if not p then return end
    p.alive = true
    if not p._ready then return end
    NX.setMeta(id, 'isdead', false)
    NX.setMeta(id, 'inlaststand', false)
    emit('up', id)
end)

-- ------------------------------------------------------------------ chi non e' collegato
function NX.offline(cid)
    for _, p in pairs(Players) do if p.cid == cid and p._ready then return p end end
    local c = Core:GetCharacter(cid)
    return c and not c.online and build(c) or nil
end

function NX.offlineMoney(cid, account, delta)
    delta = whole(delta)
    if not delta then return false end
    if CORE_ACCOUNT[account] then
        if Core:AddMoneyOffline(cid, account, delta) ~= true then return false end
    else
        local p = NX.offline(cid)
        if not p or p.id or not ACCOUNTS[account] or p.acc[account] + delta < 0 then return false end
        p.acc[account] = p.acc[account] + delta
        if Core:SetExtraOffline(cid, extra(p)) ~= true then return false end
    end
    NX.dbSave(NX.offline(cid))
    return true
end

function NX.offlineJob(cid, name, grade)
    grade = whole(grade or 0)
    if not Jobs[name] or not grade or not Jobs[name].grades[grade] or Core:SetJobOffline(cid, NX.homeName(name), grade) ~= true then return false end
    NX.dbSave(NX.offline(cid))
    return true
end

function NX.offlineEdit(cid, change)
    local p = NX.offline(cid)
    if not p or p.id then return false end
    change(p)
    if Core:SetExtraOffline(cid, extra(p)) ~= true then return false end
    NX.dbSave(p)
    return true
end

-- ------------------------------------------------------------------ stipendi dei lavori di altri script, salvataggi
local function salaries()
    for id, p in pairs(Players) do
        local def = Jobs[p.job.name]
        -- I lavori di casa li paga ench_jobs.
        if p._ready and def and not def.home and p.job.payment > 0 and (p.job.duty or def.offDutyPay) and NX.money(id, 'bank', p.job.payment, 'stipendio') then
            TriggerClientEvent('ench_nui:client:push', id, json.encode({ action = 'notify', kind = 'money', text = (NX.t('+$%d  Stipendio: %s', '+$%d  Salary: %s')):format(p.job.payment, p.job.label) }))
        end
    end
end

function NX.startLoops()
    CreateThread(function() while true do Wait(SALARY_MS) salaries() end end)
    CreateThread(function()
        while true do
            Wait(30000)
            for _, p in pairs(Players) do if p._ready then NX.save(p) end end
        end
    end)
end

-- ------------------------------------------------------------------ funzioni per i ponti
exports('Get', function(id) return view(NX.player(id)) end)
exports('List', function() local l = {} for id, p in pairs(Players) do if p._ready then l[#l + 1] = id end end table.sort(l) return l end)
exports('GetByCid', function(cid) for id, p in pairs(Players) do if p._ready and p.cid == cid then return id end end end)
exports('GetOffline', function(cid) return view(NX.offline(cid)) end)
exports('Money', function(id, account, delta, reason) return NX.money(id, account, delta, reason) end)
exports('SetMoney', NX.setMoney)
exports('SetJob', NX.setJob)
exports('SetDuty', NX.setDuty)
exports('SetGang', NX.setGang)
exports('SetMember', NX.memberOf)
exports('SetPrimaryJob', NX.primaryJob)
exports('SetMeta', NX.setMeta)
exports('SetInfo', NX.setInfo)
exports('Save', function(id) local p = NX.player(id) if not p then return false end touch(p) NX.save(p) Core:Save(p.id) return true end)
exports('OfflineMoney', NX.offlineMoney)
exports('OfflineJob', NX.offlineJob)
exports('OfflineMeta', function(cid, key, value) return NX.offlineEdit(cid, function(p) p.meta[key] = value end) end)
exports('OfflineGang', function(cid, name, grade)
    grade = whole(grade or 0)
    if not Gangs[name] or not grade or not Gangs[name].grades[grade] then return false end
    return NX.offlineEdit(cid, function(p) p.gang = NX.card(Gangs, name, grade) if name ~= 'none' then p.gangs[name] = grade end end)
end)
exports('GetJobs', function() return Jobs end)
exports('GetGangs', function() return Gangs end)
exports('AddJob', function(name, job) return NX.addJob(name, job) end)
exports('AddGang', function(name, gang) return NX.addGang(name, gang) end)
exports('RemoveJob', function(name) if name == 'unemployed' or not Jobs[name] or Jobs[name].home then return false end Jobs[name] = nil emit('groups', 'job', name) return true end)
exports('RemoveGang', function(name) if name == 'none' or not Gangs[name] then return false end Gangs[name] = nil emit('groups', 'gang', name) return true end)
exports('IsAdmin', function(id) return IsPlayerAceAllowed(tostring(id), 'ench.admin') and true or false end)
