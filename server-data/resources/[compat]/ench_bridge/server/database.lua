-- DATABASE, facoltativo. Senza oxmysql NEXO funziona lo stesso: salva da solo nell'archivio di FiveM.
-- Con oxmysql acceso ogni personaggio viene copiato nelle tabelle "users" (ESX) e "players" (QBCore e Qbox), che molti script leggono
-- senza passare dalle funzioni del framework. Se uno script cambia soldi o lavoro li' dentro mentre il giocatore e' fuori,
-- al rientro il cambio viene applicato. I dati veri restano quelli di ench_core.
local on = false
local COINS = { 'cash', 'bank', 'black_money', 'crypto' }

local function run(kind, sql, params)
    if not on then return nil end
    -- Le versioni _async danno errore invece di restare in attesa per sempre.
    local ok, res = pcall(function() return exports.oxmysql[kind .. '_async'](exports.oxmysql, sql, params or {}) end)
    if ok then return res end
    NX.log('database: ' .. tostring(res))
    return nil, true
end

local function decode(t)
    if type(t) == 'table' then return t end
    if type(t) ~= 'string' then return nil end
    local ok, v = pcall(json.decode, t)
    return ok and type(v) == 'table' and v or nil
end

--- Prima dei giocatori: crea le tabelle che mancano, poi unisce lavori e oggetti in tutte e due le direzioni.
function NX.dbStart()
    if GetConvar('mysql_connection_string', '') == '' or GetResourceState('oxmysql') ~= 'started' then return false end
    on = true
    local sql = (LoadResourceFile(GetCurrentResourceName(), 'sql/nexo.sql') or ''):gsub('%-%-[^\n]*', '')
    for part in sql:gmatch('(.-);') do
        if part:find('%S') then
            local _, failed = run('query', part)
            if failed then on = false NX.log(NX.t('database spento: controlla mysql_connection_string in secrets.cfg', 'database off: check mysql_connection_string in secrets.cfg')) return false end
        end
    end
    -- Tabelle nate con un altro framework: ci serve solo la nostra colonna.
    for _, t in ipairs({ 'users', 'players' }) do run('query', ('ALTER TABLE `%s` ADD COLUMN IF NOT EXISTS `nexo` TEXT NULL'):format(t)) end
    run('query', 'ALTER TABLE `users` ADD COLUMN IF NOT EXISTS `license` VARCHAR(80) NULL')

    -- Lavori aggiunti con gli SQL degli script ESX.
    local grades = {}
    for _, g in ipairs(run('query', 'SELECT job_name, grade, name, label, salary FROM job_grades') or {}) do
        local l = grades[g.job_name] or {}
        grades[g.job_name] = l
        l[tostring(g.grade)] = { name = g.label, key = g.name, payment = g.salary, isboss = g.name == 'boss' }
    end
    local known = {}
    for _, j in ipairs(run('query', 'SELECT name, label, type FROM jobs') or {}) do
        known[j.name] = true
        if not Jobs[j.name] and grades[j.name] then NX.addJob(j.name, { label = j.label, type = j.type, defaultDuty = true, grades = grades[j.name] }) end
    end
    for name, j in pairs(Jobs) do NX.dbJob(name, j) end
    -- Oggetti aggiunti con gli SQL degli script ESX (li' il peso e' spesso 1: si contano come 100 grammi).
    for _, i in ipairs(run('query', 'SELECT * FROM items') or {}) do
        known['item:' .. i.name] = true
        if not Defs[i.name] then NX.defineItem(i.name, { label = i.label, weight = (tonumber(i.weight) or 1) <= 10 and math.max(0, tonumber(i.weight) or 1) * 100 or i.weight, rare = i.rare, can_remove = i.can_remove }) end
    end
    for name, d in pairs(Defs) do
        if not known['item:' .. name] then run('query', 'INSERT IGNORE INTO items (name, label, weight, rare, can_remove) VALUES (?, ?, ?, 0, 1)', { name, d.label, math.floor(d.weight) }) end
    end
    NX.log(NX.t('database collegato', 'database connected'))
    return true
end

--- Scrive un lavoro nelle tabelle ESX solo se manca: chi le modifica a mano non si vede cancellare il lavoro fatto.
function NX.dbJob(name, j)
    if not on or (run('query', 'SELECT name FROM jobs WHERE name = ?', { name }) or {})[1] then return end
    run('query', 'INSERT IGNORE INTO jobs (name, label, type, whitelisted) VALUES (?, ?, ?, ?)', { name, j.label, j.type, j.home and 0 or 1 })
    for level, g in pairs(j.grades) do
        run('query', 'INSERT INTO job_grades (job_name, grade, name, label, salary, skin_male, skin_female) VALUES (?, ?, ?, ?, ?, ?, ?)', { name, level, g.key, g.name, g.payment, '{}', '{}' })
    end
end

-- ------------------------------------------------------------------ personaggi
local function coins(p) return { cash = p.cash, bank = p.bank, black_money = p.acc.black_money, crypto = p.acc.crypto } end

--- Differenze tra la riga di adesso e quella che avevamo scritto noi.
local function foreign(p, now, job, grade, stamp)
    if not stamp then return end
    for _, c in ipairs(COINS) do
        local was, is = tonumber(stamp[c]), tonumber(now[c])
        if was and is and math.floor(is) ~= math.floor(was) then
            local delta = math.floor(is) - math.floor(was)
            p._ready = true -- NX.money lavora solo su chi e' pronto; nessuno e' ancora stato avvisato
            local ok = NX.money(p.id, c, delta, 'database')
            if not ok and delta < 0 then NX.setMoney(p.id, c, 0, 'database') end
            p._ready = false
        end
    end
    if type(job) == 'string' and stamp.job and (job ~= stamp.job or tonumber(grade) ~= tonumber(stamp.grade)) then
        p._ready = true
        NX.setJob(p.id, job, tonumber(grade) or 0)
        p._ready = false
    end
end

--- Veicoli di proprietà di NEXO nelle tabelle che leggono ESX (owned_vehicles) e QBCore/Qbox (player_vehicles).
--- Solo andata: NEXO riscrive le sue auto a ogni ingresso e a ogni cambio (comprata, venduta, ritirata, parcheggiata, sequestrata).
--- Le auto create o modificate direttamente da altri script in quelle tabelle non tornano in NEXO (vedi COMPATIBILITA.md).
function NX.dbVehicles(p)
    if not on or not p or not p.cid then return end
    local list = Core:GetVehicles(p.cid) or {}
    run('query', 'DELETE FROM owned_vehicles WHERE owner = ?', { p.cid })
    run('query', 'DELETE FROM player_vehicles WHERE citizenid = ?', { p.cid })
    for _, v in ipairs(list) do
        local state = tostring(v.state or 'parked')
        local stored = state == 'parked' and 1 or 0
        local fee = math.max(0, tonumber(v.fee) or 0)
        local c1, c2 = math.floor(tonumber(v.color1) or 0), math.floor(tonumber(v.color2) or 0)
        local kind = v.type == 'bike' and 'bike' or 'car'
        local vehicle = json.encode({ model = v.model, plate = v.plate, color1 = c1, color2 = c2 })
        run('query', 'INSERT INTO owned_vehicles (owner, plate, vehicle, type, job, stored, parking, pound) VALUES (?, ?, ?, ?, NULL, ?, ?, ?)', { p.cid, v.plate, vehicle, kind, stored, v.garage or '', state == 'impounded' and tostring(fee) or '' })
        local qbState = state == 'parked' and 1 or (state == 'impounded' and 2 or 0)
        run('query', 'INSERT INTO player_vehicles (license, citizenid, vehicle, hash, mods, plate, garage, state, depotprice) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)', { p.license, p.cid, v.model, joaat(tostring(v.model)), json.encode({ color1 = c1, color2 = c2 }), v.plate, v.garage or '', qbState, state == 'impounded' and fee or 0 })
    end
end

function NX.dbLoad(p)
    if not on then return end
    p._loading = true
    local u = (run('query', 'SELECT accounts, job, job_grade, nexo FROM users WHERE identifier = ?', { p.cid }) or {})[1]
    local q = (run('query', 'SELECT money, job, nexo FROM players WHERE citizenid = ?', { p.cid }) or {})[1]
    if Players[p.id] ~= p then return end
    if u then
        local a = decode(u.accounts) or {}
        foreign(p, { cash = a.money, bank = a.bank, black_money = a.black_money }, u.job, u.job_grade, decode(u.nexo))
    end
    if q then
        local m, j = decode(q.money) or {}, decode(q.job) or {}
        foreign(p, { cash = m.cash, bank = m.bank, crypto = m.crypto }, j.name, type(j.grade) == 'table' and j.grade.level or nil, decode(q.nexo))
    end
    p._loading = false
    Core:Save(p.id)
    NX.dbSave(p, true)
    NX.dbVehicles(p)
end

local function bag(p)
    if NX.inventoryName() ~= 'nexo' or not p.id then return nil, nil end
    local esx, qb = {}, {}
    for _, i in ipairs(Core:GetItems(p.id) or {}) do
        esx[i.name] = (esx[i.name] or 0) + i.count
        qb[#qb + 1] = { name = i.name, amount = i.count, slot = i.slot, info = decode(i.meta) or {}, type = 'item' }
    end
    return next(esx) and json.encode(esx) or '{}', #qb > 0 and json.encode(qb) or '[]'
end

--- wait = true aspetta la fine: serve all'ingresso, quando gli script cercano subito la riga.
function NX.dbSave(p, wait)
    if not on or not p or p._loading then return end
    local c, j, g = coins(p), p.job, p.gang
    local pos = p._pos or (p.id and GetPlayerPed(p.id) ~= 0 and GetEntityCoords(GetPlayerPed(p.id))) or nil
    local where = json.encode(pos and { x = pos.x, y = pos.y, z = pos.z, heading = 0.0 } or { x = 0.0, y = 0.0, z = 0.0, heading = 0.0 })
    local stamp = json.encode({ cash = c.cash, bank = c.bank, black_money = c.black_money, crypto = c.crypto, job = j.name, grade = j.grade })
    local meta = NX.copy(p.meta)
    meta.hunger, meta.thirst = p.hunger, p.thirst
    local esxBag, qbBag = bag(p)
    local license = (p.license or ''):gsub('^license:', '')
    local group = p.id and IsPlayerAceAllowed(tostring(p.id), 'ench.admin') and 'admin' or 'user'
    -- Se la borsa la gestisce un altro inventario la sua colonna si crea vuota e poi non si tocca piu'.
    local keep = esxBag and 'VALUES(inventory)' or 'inventory'
    local jobs = {
        { ([[INSERT INTO users (identifier, license, accounts, `group`, inventory, job, job_grade, loadout, metadata, position, firstname, lastname, dateofbirth, sex, height, is_dead, phone_number, nexo)
            VALUES (?, ?, ?, ?, ?, ?, ?, '[]', ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
            ON DUPLICATE KEY UPDATE accounts = VALUES(accounts), `group` = VALUES(`group`), inventory = %s, job = VALUES(job), job_grade = VALUES(job_grade), metadata = VALUES(metadata),
            position = VALUES(position), firstname = VALUES(firstname), lastname = VALUES(lastname), dateofbirth = VALUES(dateofbirth), sex = VALUES(sex), height = VALUES(height), is_dead = VALUES(is_dead), phone_number = VALUES(phone_number), nexo = VALUES(nexo)]]):format(keep),
            { p.cid, license, json.encode({ money = c.cash, bank = c.bank, black_money = c.black_money }), group, esxBag or '[]', j.name, j.grade, json.encode(meta), where, p.first, p.last, p.info.birthdate,
                p.female and 'f' or 'm', p.info.height, p.meta.isdead and 1 or 0, p.info.phone, stamp } },
        { ([[INSERT INTO players (citizenid, cid, license, name, money, charinfo, job, gang, position, metadata, inventory, phone_number, nexo)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
            ON DUPLICATE KEY UPDATE name = VALUES(name), money = VALUES(money), charinfo = VALUES(charinfo), job = VALUES(job), gang = VALUES(gang), position = VALUES(position), metadata = VALUES(metadata),
            inventory = %s, phone_number = VALUES(phone_number), nexo = VALUES(nexo)]]):format(keep),
            { p.cid, p.character or 1, 'license:' .. license, p.id and GetPlayerName(p.id) or p.name, json.encode({ cash = c.cash, bank = c.bank, crypto = c.crypto }), json.encode(NX.charinfo(p)), json.encode(NX.qbJob(p.job)), json.encode(NX.qbGang(p.gang)),
                where, json.encode(meta), qbBag or '[]', p.info.phone, stamp } },
    }
    local function go() for _, s in ipairs(jobs) do run('query', s[1], s[2]) end end
    if wait then go() else CreateThread(go) end
end

function NX.dbDelete(cid)
    if not on then return end
    CreateThread(function()
        run('query', 'DELETE FROM users WHERE identifier = ?', { cid })
        run('query', 'DELETE FROM players WHERE citizenid = ?', { cid })
        run('query', 'DELETE FROM player_groups WHERE citizenid = ?', { cid })
    end)
end

exports('HasDatabase', function() return on end)
