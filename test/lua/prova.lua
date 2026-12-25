-- Prova dei ponti: lua5.4 prova.lua [dettagli]     (da test/lua, oppure con sh test/run.sh)
W_DIR = (arg[0]:match('^(.*)/[^/]*$') or '.')
local R = W_DIR .. '/../../server-data/resources'
local COMPAT = R .. '/[compat]/'
local passed, failed = 0, 0
local W
local Covered = {} -- chiamate agli export di ench_core accumulate in tutti i mondi di prova (M10.4)
local function same(a, b) return a == b or type(a) == 'table' and type(b) == 'table' and W.json.encode(a) == W.json.encode(b) end
local function check(what, got, want)
    if want == nil then want = true end
    if same(got, want) then passed = passed + 1 if arg[1] then print('  ok ' .. what) end
    else failed = failed + 1 print(('  NO %s: %s invece di %s'):format(what, type(got) == 'table' and W.json.encode(got) or tostring(got), type(want) == 'table' and W.json.encode(want) or tostring(want))) end
end
local function clean(where)
    for _, e in ipairs(W.errors) do failed = failed + 1 print('  ERRORE ' .. where .. ': ' .. e) end
    W.errors = {}
end
local function heard(name, to) local n, last = 0, nil for _, s in ipairs(W.sent) do if s[1] == name and (not to or s[2] == to) then n, last = n + 1, s[3] end end return n, last end

local function manifest(o) return ("fx_version 'cerulean'\ngame 'gta5'\nlua54 'yes'\nversion '1.0.0'\n%s"):format(o) end
local function world(convars, before)
    if W and W.res and W.res.ench_core and W.res.ench_core.server then
        for k, v in pairs(W.res.ench_core.server.CoreCalls or {}) do Covered[k] = (Covered[k] or 0) + v end
    end
    W = dofile(W_DIR .. '/fivem.lua')
    W.verbose = arg[1] == 'log'
    for k, v in pairs(convars or {}) do W.convars[k] = v end
    local ped = function(side, pid, id) return 1000 + (side == 'client' and pid or tonumber(id) or 0) end
    W.returns = {
        GetPlayerPed = ped, PlayerPedId = function(_, pid) return 1000 + pid end, PlayerId = function(_, pid) return pid end, GetPlayerServerId = function(_, _, p) return p end, GetPlayerFromServerId = function(_, _, p) return p end,
        GetActivePlayers = function() return { table.unpack(W.clients) } end, GetPlayerName = function(_, _, id) return 'Nome' .. id end,
        GetPlayerIdentifierByType = function(_, _, id) return 'license:lic' .. id end,
        GetEntityCoords = function(_, _, e) return W['e' .. e] and W['e' .. e].c or W.vec(3, e - 1000, 0, 30) end,
        DoesEntityExist = function() return true end, IsPlayerAceAllowed = function(_, _, id, ace) return tostring(id) == '1' and (ace == 'ench.admin') end,
        CreateVehicleServerSetter = function(_, _, m, kind, x, y, z) return W.entity(W.vec(3, x, y, z), m) end, CreateVehicle = function(_, _, m, x, y, z) return W.entity(W.vec(3, x, y, z), m) end,
        NetworkGetNetworkIdFromEntity = function(_, _, e) return e + 5000 end, GetPlayerRoutingBucket = function() return 610 end, SetEntityRoutingBucket = function(_, _, e, b) W['e' .. e].b = b end,
        IsModelInCdimage = function() return true end, HasModelLoaded = function() return true end, DoesAnimDictExist = function() return true end, HasAnimDictLoaded = function() return true end, HasNamedPtfxAssetLoaded = function() return true end, HasCollisionLoadedAroundEntity = function() return true end,
        NetworkHasControlOfEntity = function() return true end, GetGamePool = function() return W.entities end, GetAllVehicles = function() return W.entities end, GetEntityModel = function(_, _, e) return W['e' .. e] and W['e' .. e].m or 0 end,
        GetVehicleNumberPlateText = function() return ' NEXO 1 ' end, IsPedAPlayer = function() return false end, GetNumberOfVehicleDoors = function() return 4 end, GetWorldPositionOfEntityBone = function() return W.vec(3, 0, 0, 0) end,
    }
    W.start('ench_core', nil, { ['fxmanifest.lua'] = manifest "server_script 'core.lua'", ['core.lua'] = io.open(W_DIR .. '/core_finto.lua'):read('a') })
    W.start('ench_jobs', nil, { ['fxmanifest.lua'] = manifest '', ['config/lavori.cfg'] = io.open(R .. '/[nexo]/ench_jobs/config/lavori.cfg'):read('a') })
    if before then before() end
    W.start('ench_bridge', COMPAT .. 'ench_bridge')
    W.start('es_extended', COMPAT .. 'es_extended')
    W.start('qb-core', COMPAT .. 'qb-core')
    W.start('qbx_core', COMPAT .. 'qbx_core')
    W.run(1000)
end
local function enter(pid, cid, name) W.on('ench_core', nil, function(e) e.Enter(pid, cid, name) end) W.run(500) end
local function exit(pid, dropped) W.on('ench_core', nil, function(e) e.Exit(pid, dropped or false) end) W.run(500) end

-- ------------------------------------------------------------------ tre script di esempio, scritti come quelli che si comprano
local ESX_FILES = {
    ['fxmanifest.lua'] = manifest "shared_script '@es_extended/imports.lua'\nserver_script 's.lua'\nclient_script 'c.lua'",
    ['s.lua'] = [[
        Seen = {}
        ESX.RegisterUsableItem('pane', function(src, name, item)
            local x = ESX.GetPlayerFromId(src)
            x.removeInventoryItem('pane', 1)
            Seen.used = { src, name, item.slot }
        end)
        ESX.RegisterServerCallback('negozio:compra', function(src, cb, item, n)
            local x = ESX.GetPlayerFromId(src)
            if x.getMoney() < 10 * n or not x.canCarryItem(item, n) then cb(false, 'no') return end
            x.removeMoney(10 * n, 'negozio')
            x.addInventoryItem(item, n)
            cb(true, x.getMoney())
        end)
        RegisterNetEvent('esx:playerLoaded', function(id, x) Seen.loaded = { id, x.getName(), x.getAccount('bank').money } end)
        AddEventHandler('esx:setJob', function(id, job, last) Seen.job = { id, job.name, job.grade_name, last.name } end)
        AddEventHandler('esx:playerDropped', function(id, why) Seen.dropped = why end)
        AddEventHandler('esx:onAddInventoryItem', function(id, name, n) Seen.item = { name, n } end)
        TriggerEvent('esx:getSharedObject', function(o) Seen.old = o.GetPlayerFromId ~= nil end)
    ]],
    ['c.lua'] = [[
        Seen = {}
        RegisterNetEvent('esx:setJob', function(job) Seen.job = job.name end)
        AddEventHandler('esx:onPlayerDeath', function(d) Seen.death = d.killedByPlayer end)
        function Buy(item, n) local ok, left = ESX.AwaitServerCallback('negozio:compra', item, n) return ok, left end
    ]],
}
local QB_FILES = {
    ['fxmanifest.lua'] = manifest "shared_script '@qb-core/shared/locale.lua'\nserver_script 's.lua'\nclient_script 'c.lua'",
    ['s.lua'] = [[
        local QBCore = exports['qb-core']:GetCoreObject()
        Seen = {}
        local Lang = Locale:new({ phrases = { errore = { soldi = 'Ti mancano %{n} dollari' } } })
        Seen.text = Lang:t('errore.soldi', { n = 5 })
        QBCore.Functions.CreateUseableItem('grimaldello', function(src, item) Seen.used = { src, item.name, item.info.uso } end)
        QBCore.Functions.CreateCallback('banca:preleva', function(src, cb, n)
            local P = QBCore.Functions.GetPlayer(src)
            if P.Functions.RemoveMoney('bank', n, 'prelievo') then P.Functions.AddMoney('cash', n, 'prelievo') cb(true, P.PlayerData.citizenid) else cb(false) end
        end)
        AddEventHandler('QBCore:Server:PlayerLoaded', function(P) Seen.loaded = { P.PlayerData.source, P.PlayerData.citizenid } end)
        AddEventHandler('QBCore:Server:OnMoneyChange', function(src, kind, n, what, why) Seen.money = { src, kind, n, what, why } end)
        AddEventHandler('QBCore:Server:OnJobUpdate', function(src, job) Seen.job = { src, job.name, job.grade.level, job.onduty } end)
        AddEventHandler('QBCore:Server:OnPlayerUnload', function(src) Seen.unload = src end)
        QBCore.Commands.Add('cura', 'Cura', { { name = 'id', help = 'id' } }, true, function(src, args) Seen.command = { src, args[1] } end, 'admin')
        function F() return QBCore.Functions end
        function Core() return QBCore end
    ]],
    ['c.lua'] = [[
        local QBCore = exports['qb-core']:GetCoreObject()
        Seen = {}
        RegisterNetEvent('QBCore:Client:OnPlayerLoaded', function() Seen.loaded = QBCore.Functions.GetPlayerData().citizenid end)
        RegisterNetEvent('QBCore:Client:OnJobUpdate', function(job) Seen.job = job.label end)
        RegisterNetEvent('QBCore:Player:SetPlayerData', function(d) Data = d end)
        function Get(n) local p = promise.new() QBCore.Functions.TriggerCallback('banca:preleva', function(ok, cid) p:resolve({ ok, cid }) end, n) return Citizen.Await(p) end
        function F() return QBCore.Functions end
    ]],
}
local QBX_FILES = {
    ['fxmanifest.lua'] = manifest "shared_script '@qbx_core/modules/lib.lua'\nclient_script '@qbx_core/modules/playerdata.lua'\nserver_script 's.lua'\nclient_script 'c.lua'",
    ['s.lua'] = [[
        Seen = { groups = {} }
        AddEventHandler('qbx_core:server:onGroupUpdate', function(src, name, grade) Seen.groups[#Seen.groups + 1] = name .. ':' .. tostring(grade) end)
        AddEventHandler('qbx_core:server:playerLoggedOut', function(src) Seen.out = src end)
        AddEventHandler('qbx_core:server:onSetMetaData', function(key, old, new, src) Seen.meta = { key, new, src } end)
        X = exports.qbx_core
    ]],
    ['c.lua'] = [[ X = exports.qbx_core ]],
}
local function scripts()
    W.start('negozio_esx', nil, ESX_FILES)
    W.start('banca_qb', nil, QB_FILES)
    W.start('officina_qbx', nil, QBX_FILES)
    W.run(200)
end
local function seen(res, pid) return (pid and W.res[res].clients[pid] or W.res[res].server).Seen end

local function common(bagName)
    W.join(1) W.join(2)
    scripts()
    enter(1, 'ABC12345', 'Mario Rossi')
    enter(2, 'DEF67890', 'Anna Verdi')
    clean('ingresso')
    check('ESX: giocatore annunciato', seen('negozio_esx').loaded, { 2, 'Anna Verdi', 5000 })
    check('ESX: getSharedObject vecchio stile', seen('negozio_esx').old)
    check('QB: giocatore annunciato', seen('banca_qb').loaded, { 2, 'DEF67890' })
    check('QB: client annunciato con i dati gia\' pronti', seen('banca_qb', 1).loaded, 'ABC12345')
    check('stato isLoggedIn', W.bags['player:1'].isLoggedIn)
    check('traduzioni QBCore', seen('banca_qb').text, 'Ti mancano 5 dollari')

    -- soldi: tre porte, un solo portafoglio
    W.on('negozio_esx', nil, function(e) e.ESX.GetPlayerFromId(1).addMoney(100, 'regalo') end)
    check('QB vede i soldi dati da ESX', W.on('banca_qb', nil, function(e) return e.F().GetPlayer(1).PlayerData.money.cash end), 600)
    check('QB: avviso di soldi', seen('banca_qb').money, { 1, 'cash', 100, 'add', 'regalo' })
    check('QB: callback client -> server', W.on('banca_qb', 1, function(e) return e.Get(1000) end), { true, 'ABC12345' })
    check('Qbox: GetMoney', W.on('officina_qbx', nil, function(e) return e.X:GetMoney('ABC12345', 'cash') end), 1600)
    check('ESX: soldi dopo il prelievo', W.on('negozio_esx', nil, function(e) local x = e.ESX.GetPlayerFromId(1) return { x.getMoney(), x.getAccount('bank').money } end), { 1600, 4000 })
    check('client ESX aggiornato', W.on('negozio_esx', 1, function(e) for _, a in ipairs(e.ESX.GetPlayerData().accounts) do if a.name == 'bank' then return a.money end end end), 4000)
    check('non si va sotto zero', W.on('officina_qbx', nil, function(e) return e.X:RemoveMoney(1, 'cash', 999999, 'x') end), false)
    check('SetMoney di QB', W.on('banca_qb', nil, function(e) return e.F().GetPlayer(1).Functions.SetMoney('cash', 1000, 'admin') end))
    check('SetMoney avvisa con "set"', seen('banca_qb').money, { 1, 'cash', 1000, 'set', 'admin' })
    check('soldi sporchi solo ESX', W.on('negozio_esx', nil, function(e) local x = e.ESX.GetPlayerFromId(1) x.addAccountMoney('black_money', 50) return e.ESX.GetPlayerFromId(1).getAccount('black_money').money end), 50)
    check('importi negativi rifiutati', W.on('banca_qb', nil, function(e) return e.F().GetPlayer(1).Functions.AddMoney('cash', -50) end), false)

    -- lavori
    check('ESX: setJob', W.on('negozio_esx', nil, function(e) return e.ESX.GetPlayerFromId(1).setJob('police', 1) end))
    check('ESX: avviso lavoro', seen('negozio_esx').job[2], 'police')
    check('QB: stesso lavoro', W.on('banca_qb', nil, function(e) local j = e.F().GetPlayer(1).PlayerData.job return { j.name, j.grade.level } end), { 'police', 1 })
    check('client ESX: avviso lavoro', seen('negozio_esx', 1).job, 'police')
    check('client QB: avviso lavoro', seen('banca_qb', 1).job ~= nil)
    check('client Qbox: dati sempre aggiornati', W.on('officina_qbx', 1, function(e) return e.QBX.PlayerData.job.name end), 'police')
    check('client Qbox: HasGroup con grado', W.on('officina_qbx', 1, function(e) return { e.X:HasGroup({ police = 1 }), e.X:HasGroup({ police = 2 }), e.X:HasGroup('police') } end), { true, false, true })
    check('Qbox: secondo lavoro', W.on('officina_qbx', nil, function(e) return (e.X:AddPlayerToJob('ABC12345', 'ambulance', 0)) end))
    check('Qbox: gruppi', W.on('officina_qbx', nil, function(e) return e.X:GetGroups(1) end), { police = 1, ambulance = 0 })
    check('Qbox: cambio di lavoro principale', W.on('officina_qbx', nil, function(e) return (e.X:SetPlayerPrimaryJob('ABC12345', 'ambulance')) end))
    check('Qbox: il lavoro di prima resta', W.on('officina_qbx', nil, function(e) return e.X:GetGroups(1) end), { police = 1, ambulance = 0 })
    check('lavoro inesistente rifiutato', W.on('officina_qbx', nil, function(e) local ok, why = e.X:SetJob(1, 'nonesiste', 0) return { ok, why.code } end), { false, 'job_not_found' })
    W.on('banca_qb', nil, function(e) e.F().GetPlayer(1).Functions.SetJob('police', '0') end)
    check('QB: grado scritto come testo', W.on('banca_qb', nil, function(e) return e.F().GetPlayer(1).PlayerData.job.grade.level end), 0)
    W.on('banca_qb', nil, function(e) e.F().GetPlayer(1).Functions.SetJobDuty(true) end)
    check('QB: in turno', W.on('banca_qb', nil, function(e) local _, n = e.F().GetPlayersOnDuty('police') return n end), 1)
    check('Qbox: conteggio turno', W.on('officina_qbx', nil, function(e) return (e.X:GetDutyCountJob('police')) end), 1)
    check('ESX: turno', W.on('negozio_esx', nil, function(e) return e.ESX.GetPlayerFromId(1).getJob().onDuty end))
    W.fromClient(1, 'QBCore:ToggleDuty') W.run(100)
    check('QB: fine turno dal client', W.on('banca_qb', nil, function(e) return e.F().GetDutyCount('police') end), 0)
    check('ESX: elenco per lavoro', W.on('negozio_esx', nil, function(e) return #e.ESX.GetExtendedPlayers('job', 'police') end), 1)

    W.setBag('player:1', 'duty', true) W.run(50)
    check('turno falso scritto dal client ignorato', W.on('banca_qb', nil, function(e) return e.F().GetDutyCount('police') end), 0)

    -- bande, metadata, dati
    check('QB: banda', W.on('banca_qb', nil, function(e) return e.F().GetPlayer(1).Functions.SetGang('ballas', 1) end))
    check('Qbox: banda', W.on('officina_qbx', nil, function(e) return e.X:HasPrimaryGroup(1, { ballas = 1 }) end))
    W.on('banca_qb', nil, function(e) e.F().GetPlayer(1).Functions.SetMetaData('stress', 40) end)
    check('metadata: Qbox', W.on('officina_qbx', nil, function(e) return e.X:GetMetadata(1, 'stress') end), 40)
    check('metadata: avviso Qbox', seen('officina_qbx').meta, { 'stress', 40, 1 })
    check('metadata: ESX', W.on('negozio_esx', nil, function(e) return e.ESX.GetPlayerFromId(1).getMeta('stress') end), 40)
    W.on('banca_qb', nil, function(e) e.F().GetPlayer(1).Functions.SetMetaData('hunger', 55) end)
    check('fame uguale per tutti', W.on('ench_core', nil, function(e) return e.exports.ench_core:GetPlayer(1).food end), 55)
    check('QB: giocatore dal telefono', W.on('banca_qb', nil, function(e) local ph = e.F().GetPlayer(2).PlayerData.charinfo.phone return e.F().GetPlayerByPhone(ph).PlayerData.citizenid end), 'DEF67890')
    check('QB: export singoli', W.on('banca_qb', nil, function(e) return e.exports['qb-core']:GetPlayer(2).PlayerData.charinfo.firstname end), 'Anna')
    check('QB: filtri di GetCoreObject', W.on('banca_qb', nil, function(e) local c = e.exports['qb-core']:GetCoreObject({ 'Functions' }) return { c.Functions ~= nil, c.Shared == nil } end), { true, true })
    clean('dati')

    -- oggetti
    check('nome inventario', W.on('ench_bridge', nil, function(e) return e.exports.ench_bridge:InventoryName() end), bagName)
    check('ESX: acquisto', W.on('negozio_esx', 1, function(e) local a, b = e.Buy('pane', 3) return { a, b } end), { true, 970 })
    check('QB: vede gli oggetti dati da ESX', W.on('banca_qb', nil, function(e) return e.F().HasItem(1, 'pane', 3) end))
    check('QB: elenco di oggetti', W.on('banca_qb', nil, function(e) return { e.F().HasItem(1, { 'pane' }, 1), e.F().HasItem(1, { pane = 4 }) } end), { true, false })
    check('QB: aggiunta con dati', W.on('banca_qb', nil, function(e) return e.F().GetPlayer(1).Functions.AddItem('grimaldello', 1, false, { uso = 7 }) end))
    check('QB: oggetto con dati', W.on('banca_qb', nil, function(e) local i = e.F().GetPlayer(1).Functions.GetItemByName('grimaldello') return { i.amount, i.info.uso } end), { 1, 7 })
    check('ESX: stesso oggetto', W.on('negozio_esx', nil, function(e) return e.ESX.GetPlayerFromId(1).getInventoryItem('grimaldello').count end), 1)
    check('client QB: HasItem', W.on('banca_qb', 1, function(e) return e.F().HasItem('grimaldello') end))
    check('toglierne troppi non toglie niente', W.on('negozio_esx', nil, function(e) local x = e.ESX.GetPlayerFromId(1) return { x.removeInventoryItem('pane', 50), x.getInventoryItem('pane').count } end), { false, 3 })
    check('arma come oggetto', W.on('negozio_esx', nil, function(e) local x = e.ESX.GetPlayerFromId(1) x.addWeapon('WEAPON_PISTOL', 20) return { x.hasWeapon('WEAPON_PISTOL'), #x.getLoadout() } end), { true, 1 })
    clean('oggetti')
end

-- ------------------------------------------------------------------ 1. inventario nostro
print('Ponti con il nostro inventario')
world({})
common('nexo')
W.trigger('nexo:useItem', 1, 'pane', 1) W.run(100)
check('ESX: oggetto usato', seen('negozio_esx').used, { 1, 'pane', 1 })
W.trigger('nexo:useItem', 1, 'grimaldello', 2) W.run(100)
check('QB: oggetto usato con i suoi dati', seen('banca_qb').used, { 1, 'grimaldello', 7 })
check('ESX: pane consumato', W.on('negozio_esx', nil, function(e) return e.ESX.GetPlayerFromId(1).getInventoryItem('pane').count end), 2)
check('client ESX: SearchInventory', W.on('negozio_esx', 1, function(e) return e.ESX.SearchInventory('pane', true) end), 2)
check('oggetto nuovo da script', W.on('banca_qb', nil, function(e) return (e.exports['qb-core']:AddItem('chiave_x', { label = 'Chiave X', weight = 10, unique = true })) end))
check('oggetto nuovo visto da ESX', W.on('negozio_esx', nil, function(e) return e.ESX.GetItemLabel('chiave_x') end), 'Chiave X')
check('oggetto nuovo sul client', W.on('banca_qb', 1, function(e) return e.exports['qb-core']:GetShared('Items', 'chiave_x').label end), 'Chiave X')
check('lavoro nuovo da script', W.on('officina_qbx', nil, function(e) return e.X:CreateJob('pescatore', { label = 'Pescatore', grades = { [0] = { name = 'Mozzo', payment = 10 } } }) end))
check('lavoro nuovo visto da tutti', W.on('negozio_esx', nil, function(e) return { e.ESX.DoesJobExist('pescatore', 0), e.X == nil } end), { true, true })
check('Qbox: gradi numerici', W.on('officina_qbx', nil, function(e) return e.X:GetJob('pescatore').grades[0].name end), 'Mozzo')
check('QB: gradi testuali', W.on('banca_qb', nil, function(e) return e.exports['qb-core']:GetShared('Jobs', 'pescatore').grades['0'].name end), 'Mozzo')
check('lavori di casa presenti', W.on('negozio_esx', nil, function(e) return e.ESX.GetJobs().ambulance ~= nil and e.ESX.GetJobs().mechanic ~= nil end))
W.commands['server:cura'].f(2, { '1' }, '') W.run(50)
check('comando admin rifiutato', seen('banca_qb').command == nil)
W.commands['server:cura'].f(1, { '1' }, '') W.run(50)
check('comando admin accettato', seen('banca_qb').command, { 1, '1' })
check('QB: veicolo nella stessa istanza', W.on('banca_qb', nil, function(e) local v = e.F().CreateVehicle(1, 'sultan', nil, e.vector4(1, 2, 3, 4), true) return W['e' .. v].b end), 610)
check('Qbox: veicolo', W.on('officina_qbx', nil, function(e) local net, v = e.qbx.spawnVehicle({ model = 'sultan', spawnSource = e.vector4(1, 2, 3, 4), props = { plate = 'AA' }, bucket = 7 }) return { net == v + 5000, W['e' .. v].b } end), { true, 7 })
check('Qbox: targa', W.on('officina_qbx', nil, function(e) return #e.qbx.generateRandomPlate('11AAA^A1') end), 7)
check('ESX: veicolo dal server', W.on('negozio_esx', nil, function(e) return e.ESX.OneSync.SpawnVehicle('sultan', e.vector3(1, 2, 3), 0, { plate = 'BB' }) end) > 5000)
check('ESX: vicini', W.on('negozio_esx', nil, function(e) return e.ESX.OneSync.GetClosestPlayer(1, 50).id end), 2)
check('QB: vicino', W.on('banca_qb', nil, function(e) return (e.F().GetClosestPlayer(1)) end), 2)

-- client: veicoli, barra, avvisi, tasti
check('client ESX: veicolo', W.on('negozio_esx', 1, function(e) local p = e.promise.new() e.ESX.Game.SpawnVehicle('sultan', e.vector3(1, 2, 3), 90.0, function(v) p:resolve(v) end) return e.Citizen.Await(p) end) > 0)
check('client: proprieta\' del veicolo', W.on('negozio_esx', 1, function(e) local v = W.entities[1] local p = e.ESX.Game.GetVehicleProperties(v) p.color1 = { 1, 2, 3 } p.extras = { ['1'] = true } p.doorsBroken = { ['0'] = true } p.xenonColor = 3 e.ESX.Game.SetVehicleProperties(v, p) return p.plate end), 'NEXO 1')
check('client QB: veicolo', W.on('banca_qb', 1, function(e) local p = e.promise.new() e.F().SpawnVehicle('sultan', function(v) p:resolve(v) end, e.vector4(1, 2, 3, 4), true, true) return e.Citizen.Await(p) end) > 0)
check('client QB: barra', W.on('banca_qb', 1, function(e) local p = e.promise.new() e.F().Progressbar('x', 'Apro', 1000, false, true, { disableMovement = true, disableCombat = true, disableMouse = true, disableCarMovement = true }, { animDict = 'a', anim = 'b', flags = 49 }, { model = 'prop_x', bone = 5, coords = { x = 0.1, y = 0.0, z = 0.0 } }, {}, function() p:resolve('fatta') end, function() p:resolve('annullata') end) return e.Citizen.Await(p) end), 'fatta')
check('client ESX: barra', W.on('negozio_esx', 1, function(e) local p = e.promise.new() e.ESX.Progressbar('Apro', 500, { animation = { type = 'anim', dict = 'a', lib = 'b' }, onFinish = function() p:resolve('fatta') end }) return e.Citizen.Await(p) end), 'fatta')
W.on('negozio_esx', 1, function(e)
    local E = e.ESX
    E.ShowNotification('~r~Ciao', 'error') E.ShowHelpNotification('x') E.ShowHelpNotification('x', true) E.ShowFloatingHelpNotification('x', e.vector3(1, 2, 3)) E.ShowAdvancedNotification('a', 'b', 'c') E.DrawMissionText('x', 100) E.TextUI('a') e.Wait(50) E.HideUI()
    E.RegisterInput('apri', 'Apri', 'keyboard', 'e', function() end, function() end)
    E.Game.GetClosestVehicle(nil) E.Game.GetClosestObject(e.vector3(0, 0, 0), { 'a' }) E.Game.GetPlayersInArea(e.vector3(0, 0, 0), 100) E.Game.GetVehicleInDirection() E.Game.Teleport(1001, { x = 1, y = 2, z = 3, heading = 4 }) E.Game.SpawnObject('a', e.vector3(1, 2, 3), function() end)
    E.Game.Utils.DrawText3D(e.vector3(0, 0, 0), 'x', 1) E.Game.IsSpawnPointClear(e.vector3(900, 0, 0), 2) E.Streaming.RequestAnimDict('a') E.GetVehicleTypeClient('sultan') E.Game.DeleteVehicle(W.entities[1]) E.Game.GetPeds(true) E.Game.GetPlayers(true, true)
end)
W.on('banca_qb', 1, function(e)
    local F = e.F()
    F.Notify({ text = 'a', caption = 'b' }, 'success') F.GetClosestVehicle() F.GetClosestPlayer() F.GetPlayersFromCoords() F.GetVehicleLabel(W.entities[1]) F.GetStreetNametAtCoords(e.vector3(1, 2, 3)) F.GetZoneAtCoords(e.vector3(1, 2, 3)) F.GetCardinalDirection() F.GetCurrentTime() F.GetGroundZCoord(e.vector3(1, 2, 3)) F.GetGroundHash(1001)
    F.StartParticleAtCoord('a', 'b', true, e.vector3(1, 2, 3)) F.StartParticleOnEntity('a', 'b', false, 1001, 5) F.PlayAnim(1001, 'a', 'b', true, 100) F.LookAtEntity(1002, 100) F.AttachProp(1001, 'a', 5, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0) F.IsWearingGloves() F.SpawnClear(e.vector3(1, 2, 3), 5) F.GetClosestBone(W.entities[1], { 1, 2 }) F.GetPlate(W.entities[1]) F.DrawText3D(1.0, 2.0, 3.0, 'x')
    e.exports['qb-core']:DrawText('[E] Apri', 'left') e.Wait(50) e.exports['qb-core']:KeyPressed() e.exports['qb-core']:Notify('ciao')
end)
W.on('officina_qbx', 1, function(e)
    local q = e.qbx
    e.X:Notify('a', 'error', 100, 'b') q.drawText2d({ text = 'a', coords = e.vector2(0.5, 0.5) }) q.drawText3d({ text = 'a', coords = e.vector3(1, 2, 3), scale = 0.4 }) q.getVehicleDisplayName(W.entities[1]) q.getStreetName(e.vector3(1, 2, 3)) q.setVehicleExtras(W.entities[1], { [1] = true }) q.isWearingGloves() q.playAudio({ audioName = 'a', audioRef = 'b' }) q.deleteVehicle(W.entities[1]) q.getCardinalDirection(1001)
end)
check('server: funzioni varie', W.on('banca_qb', nil, function(e) local F = e.F() F.GetClosestVehicle(1) F.GetPermission(1) F.SetPlayerBucket(1, 5) F.GetPlayersInBucket(5) F.Notify(1, 'a', 'error') F.IsPlayerBanned(1) return F.TriggerClientCallback('qbx_core:nx:class', 1, 'sultan') end), 0)
W.run(8000)
clean('client')

-- morte, uscita, rientro
W.trigger('nexo:playerDown', 1, 2, 453432689) W.run(100)
check('ESX client: morte', seen('negozio_esx', 1).death)
check('QB: isdead', W.on('banca_qb', nil, function(e) return e.F().GetPlayer(1).PlayerData.metadata.isdead end))
W.trigger('nexo:playerUp', 1) W.run(100)
check('QB: di nuovo in piedi', W.on('banca_qb', nil, function(e) return e.F().GetPlayer(1).PlayerData.metadata.isdead end), false)
local function fakeMeal(n) W.fromClient(1, 'es_extended:status', 'hunger', n) W.run(50) return W.on('ench_core', nil, function(e) return e.exports.ench_core:GetPlayer(1).food end) end
check('cibo dal client: al massimo +50', fakeMeal(99999999), 100)
exit(1)
check('ESX: uscita annunciata', seen('negozio_esx').dropped, 'logout')
check('QB: uscita annunciata', seen('banca_qb').unload, 1)
check('Qbox: uscita annunciata', seen('officina_qbx').out, 1)
check('fuori dalla citta\' non esiste', W.on('banca_qb', nil, function(e) return e.F().GetPlayer(1) == nil and e.exports.es_extended:getSharedObject().GetPlayerFromId(1) == nil end))
check('client: dati svuotati', W.on('banca_qb', 1, function(e) return e.F().GetPlayerData().citizenid == nil end))
check('fuori gioco: soldi', W.on('banca_qb', nil, function(e) local P = e.F().GetOfflinePlayerByCitizenId('ABC12345') P.Functions.AddMoney('bank', 500) P.Functions.SetMetaData('stress', 5) return P.PlayerData.charinfo.lastname end), 'Rossi')
enter(1, 'ABC12345')
check('rientro: soldi aggiunti da fuori', W.on('officina_qbx', nil, function(e) return e.X:GetMoney(1, 'bank') end), 4500)
check('rientro: metadata, banda, lavori', W.on('officina_qbx', nil, function(e) local d = e.X:GetPlayer(1).PlayerData return { d.metadata.stress, d.gang.name, d.job.name, d.jobs.ambulance == nil } end), { 5, 'ballas', 'police', true })
check('rientro: oggetti', W.on('officina_qbx', nil, function(e) return #e.X:GetPlayer(1).Functions.GetItemsByName('grimaldello') end), 1)
-- depositi del nostro inventario, anche per gli script che chiamano un inventario per nome
local function core(f) return W.on('ench_core', nil, f) end
check('deposito nostro aperto dal ponte', W.on('ench_bridge', nil, function(e) return e.exports.ench_bridge:OpenStash(1, 'casa1', { slots = 20, maxweight = 5000, label = 'Casa' }) end))
check('deposito nostro: misure e nome', W.res.ench_core.server.Opened, { 1, 'casa1', 'Casa', 20, 5000 })
check('come qb-inventory: apre', W.on('banca_qb', nil, function(e) return e.exports['qb-inventory']:OpenInventory(1, 'stash_banda', { label = 'Banda', maxweight = 90000, slots = 40 }) end))
check('come qb-inventory: aggiunge al deposito', W.on('banca_qb', nil, function(e) local q = e.exports['qb-inventory'] return { q:AddItem('stash_banda', 'pane', 5, false, false), q:AddItem('stash_banda', 'nonesiste', 1), q:RemoveItem('stash_banda', 'pane', 9), q:RemoveItem('stash_banda', 'pane', 2) } end), { true, false, false, true })
check('come qb-inventory: contenuto', W.on('banca_qb', nil, function(e) local i = e.exports['qb-inventory']:GetInventory('stash_banda').items[1] return { i.name, i.amount } end), { 'pane', 3 })
check('come qb-inventory: borsa del giocatore', W.on('banca_qb', nil, function(e) local q = e.exports['qb-inventory'] return { q:HasItem(1, 'grimaldello', 1), q:HasItem(1, { pane = 999 }) } end), { true, false })
check('come qs-inventory: apre', W.on('banca_qb', nil, function(e) return e.exports['qs-inventory']:RegisterStash(1, 'garage', 10, 20000) and W.res.ench_core.server.Opened[2] end), 'garage')
check('come ox: deposito personale', W.on('negozio_esx', nil, function(e) local o = e.exports.ox_inventory o:RegisterStash('armadio', 'Armadio', 10, 5000, true) o:forceOpenInventory(1, 'stash', 'armadio') return W.res.ench_core.server.Opened[2] end), 'armadio:ABC12345')
check('come ox: mai registrato, non si apre', W.on('negozio_esx', nil, function(e) return e.exports.ox_inventory:forceOpenInventory(1, 'stash', 'segreto') end), false)
check('come ox: oggetti', W.on('negozio_esx', nil, function(e) local o = e.exports.ox_inventory return { o:AddItem('armadio2', 'pane', 2, { a = 1 }), o:GetItemCount('armadio2', 'pane'), o:GetInventoryItems('armadio2')[1].metadata.a } end), { true, 2, 1 })
-- copertura export usati dal ponte (M10.4): anche quelli che i flussi di prova normali non toccavano
check('M10: Save del ponte', W.on('ench_bridge', nil, function(e) return e.exports.ench_bridge:Save(1) end))
check('M10: SetName (ESX setName)', W.on('negozio_esx', nil, function(e) local x = e.ESX.GetPlayerFromId(1) x.setName('Mario Bianchi') return x.getName() end), 'Mario Bianchi')
check('M10: SetItemMeta e ClearItems del ponte', W.on('ench_bridge', nil, function(e) local B = e.exports.ench_bridge B:AddItem(1, 'pane', 2) local slot = B:Items(1)[1] and B:Items(1)[1].slot local ok = B:SetItemMeta(1, slot, '{"durata":5}') local meta = B:Items(1)[1].meta local cleared = B:ClearItems(1, 'acqua') return { ok, meta and meta.durata, cleared } end), { true, 5, true })
check('M10: CreateInventory e ClearStash (stand-in qb-inventory)', W.on('banca_qb', nil, function(e) local q = e.exports['qb-inventory'] local made = q:CreateInventory('casa_m10', { label = 'Casa M10', slots = 10, maxweight = 5000 }) local added = q:AddItem('casa_m10', 'pane', 2) local cleared = q:ClearStash('casa_m10') return { made, added, cleared } end), { true, true, true })
enter(2, 'OFF00001', 'Offline Uno') exit(2)
check('M10: SetJobOffline (QB offline)', W.on('banca_qb', nil, function(e) local P = e.F().GetOfflinePlayerByCitizenId('OFF00001') return P ~= nil and P.Functions.SetJob('taxi', 1) == true end))
check('M10: GetVehicles usato dal ponte veicoli', W.on('ench_core', nil, function(e) e.Veh['ABC12345'] = { { plate = 'NXAAA111', model = 'asea' } } return e.exports.ench_core:GetVehicles('ABC12345')[1].plate end), 'NXAAA111')
clean('depositi')
W.stop('negozio_esx') W.run(100)
W.trigger('nexo:useItem', 1, 'pane', 1) W.run(100)
check('script fermato: nessun errore', #W.errors, 0)
W.convars['x'] = 1
W.run(700000)
check('stipendio del lavoro di altri', W.on('officina_qbx', nil, function(e) return e.X:GetMoney(1, 'bank') end) >= 4500)
clean('uscita e rientro')

-- ------------------------------------------------------------------ 2. inventari di altri (finti, con le stesse funzioni pubbliche)
local QS = [[
    local bags, defs = {}, { pane = { name = 'pane', label = 'Pane', weight = 100 }, grimaldello = { name = 'grimaldello', label = 'Grimaldello', weight = 100 }, weapon_pistol = { name = 'weapon_pistol', label = 'Pistola', weight = 1000 } }
    local function bag(id) bags[id] = bags[id] or {} return bags[id] end
    exports('GetItemList', function() return defs end)
    exports('GetInventory', function(id) return bag(id) end)
    exports('GetItemTotalAmount', function(id, n) local c = 0 for _, i in pairs(bag(id)) do if i.name == n then c = c + i.amount end end return c end)
    exports('AddItem', function(id, n, c, slot, info) if not defs[n] then return false end for s = 1, 40 do local i = bag(id)[s] if not i then bag(id)[s] = { name = n, amount = c, slot = s, info = info or {}, label = defs[n].label, weight = defs[n].weight } return true end end end)
    exports('RemoveItem', function(id, n, c) for s, i in pairs(bag(id)) do if i.name == n and i.amount >= c then i.amount = i.amount - c if i.amount == 0 then bag(id)[s] = nil end return true end end return false end)
    exports('CanCarryItem', function() return true end)
    exports('GetTotalUsedSlots', function() return 0, 1500 end)
    exports('GetPlayerMaxWeight', function() return 120000 end)
    exports('SetItemMetadata', function(id, s, m) bag(id)[s].info = m end)
    exports('RegisterStash', function(id, stash, slots, weight) LastStash = { id, stash, slots, weight } end)
]]
print('Ponti con l\'inventario di Quasar (finto)')
world({}, function() W.start('qs-inventory', nil, { ['fxmanifest.lua'] = manifest "server_script 's.lua'", ['s.lua'] = QS }) end)
common('qs-inventory')
check('ESX.GetConfig: qs', W.on('negozio_esx', nil, function(e) return e.ESX.GetConfig().CustomInventory end), 'qs')
check('deposito aperto con Quasar', W.on('ench_bridge', nil, function(e) e.exports.ench_bridge:OpenStash(1, 'casa1', { slots = 20, maxweight = 5000 }) return W.res['qs-inventory'].server.LastStash end), { 1, 'casa1', 20, 5000 })
check('Quasar usa l\'oggetto dal framework', W.on('banca_qb', nil, function(e) e.F().UseItem(1, { name = 'grimaldello', info = { uso = 7 }, slot = 2 }) return e.Seen.used end), { 1, 'grimaldello', 7 })
check('core: conta con Quasar', W.on('ench_core', nil, function(e) return e.exports.ench_core:GetItemCount(1, 'pane') end), 3)
exit(1) clean('quasar')

local OX = [[
    ESX = nil
    local inv, defs = {}, {}
    for n, w in pairs({ pane = 100, grimaldello = 100, weapon_pistol = 1000, money = 0, black_money = 0 }) do defs[n] = { name = n, label = n, weight = w, stack = true } end
    local function count(id, n) local c = 0 for _, i in pairs(inv[id] and inv[id].items or {}) do if i.name == n then c = c + i.count end end return c end
    local function sync(id)
        local x = inv[id] and inv[id].player
        if x then x.syncInventory(100, 30000, inv[id].items, { money = count(id, 'money'), black_money = count(id, 'black_money') }) end
    end
    exports('setPlayerInventory', function(x) inv[x.source] = { items = {}, player = x } Set = x.source end)
    exports('Items', function(n) if n then return defs[n] end return defs end)
    exports('GetInventory', function(id) return inv[id] and { id = id, items = inv[id].items, weight = 100, maxWeight = 30000 } end)
    exports('GetInventoryItems', function(id) return inv[id] and inv[id].items end)
    exports('GetItemCount', function(id, n) return count(id, n) end)
    exports('AddItem', function(id, n, c, m) if not defs[n] or not inv[id] then return false, 'invalid_item' end local t = inv[id].items for s = 1, 50 do if t[s] and t[s].name == n then t[s].count = t[s].count + c t[s].weight = t[s].count * defs[n].weight sync(id) return true, t[s] end if not t[s] then t[s] = { name = n, label = n, count = c, slot = s, weight = c * defs[n].weight, metadata = m or {} } sync(id) return true, t[s] end end end)
    exports('RemoveItem', function(id, n, c) if count(id, n) < c then return false, 'not_enough_items' end for s, i in pairs(inv[id].items) do if i.name == n then i.count = i.count - c if i.count <= 0 then inv[id].items[s] = nil end sync(id) return true end end end)
    exports('CanCarryItem', function() return true end)
    exports('RegisterStash', function(...) Stash = { ... } end)
    exports('forceOpenInventory', function(...) Opened = { ... } end)
    function Drop(id, n) exports.ox_inventory:RemoveItem(id, 'money', n) end
]]
print('Ponti con ox_inventory (finto)')
world({ ['inventory:framework'] = 'esx' })
W.start('ox_inventory', nil, { ['fxmanifest.lua'] = manifest "server_script 's.lua'", ['s.lua'] = OX })
W.run(4000)
common('ox_inventory')
check('ESX.GetConfig: ox', W.on('negozio_esx', nil, function(e) return e.ESX.GetConfig().CustomInventory end), 'ox')
check('contanti = oggetto money', W.on('ench_core', nil, function(e) return { e.exports.ench_core:GetPlayer(1).cash, e.exports.ox_inventory:GetItemCount(1, 'money') } end), { 970, 970 })
W.on('ox_inventory', nil, function(e) e.Drop(1, 70) end) W.run(100)
check('contanti buttati a terra', W.on('ench_core', nil, function(e) return e.exports.ench_core:GetPlayer(1).cash end), 900)
check('deposito aperto con ox', W.on('ench_bridge', nil, function(e) e.exports.ench_bridge:OpenStash(1, 'casa1', { slots = 20, maxweight = 5000, label = 'Casa' }) return W.res.ox_inventory.server.Opened end), { 1, 'stash', 'casa1' })
exit(1) clean('ox')

local QBI = [[
    local QBCore = exports['qb-core']:GetCoreObject()
    Saved = {}
    local function put(P, items) P.Functions.SetPlayerData('items', items) end
    function Add(id, n, c, slot, info)
        local P = QBCore.Functions.GetPlayer(id)
        local d = exports['qb-core']:GetShared('Items', n:lower())
        if not P or not d or not d.name then return false end
        local items = P.PlayerData.items
        for s = 1, 40 do if not items[s] then items[s] = { name = d.name, amount = c, info = info or {}, label = d.label, weight = d.weight, slot = s, type = d.type } break end end
        put(P, items) return true
    end
    function Take(id, n, c)
        local P = QBCore.Functions.GetPlayer(id)
        for s, i in pairs(P.PlayerData.items) do if i.name == n and i.amount >= c then i.amount = i.amount - c if i.amount == 0 then P.PlayerData.items[s] = nil end put(P, P.PlayerData.items) return true end end
        return false
    end
    exports('AddItem', function(id, n, c, slot, info) return Add(id, n, c, slot, info) end)
    exports('RemoveItem', function(id, n, c) return Take(id, n, c) end)
    exports('CanAddItem', function() return true end)
    exports('LoadInventory', function(id, cid) return Saved[cid] or {} end)
    exports('SaveInventory', function(id) local P = QBCore.Functions.GetPlayer(id) if P then Saved[P.PlayerData.citizenid] = P.PlayerData.items end end)
    exports('OpenInventory', function(...) Opened = { ... } end)
    AddEventHandler('QBCore:Server:PlayerLoaded', function(P)
        QBCore.Functions.AddPlayerMethod(P.PlayerData.source, 'AddItem', function(n, c, slot, info) return Add(P.PlayerData.source, n, c, slot, info) end)
        QBCore.Functions.AddPlayerMethod(P.PlayerData.source, 'RemoveItem', function(n, c, slot) return Take(P.PlayerData.source, n, c) end)
    end)
]]
print('Ponti con qb-inventory (finto)')
local files = { ['fxmanifest.lua'] = manifest "server_script 's.lua'", ['s.lua'] = QBI }
world({ ench_inventory = 'qb-inventory' })
clean('avvio qb')
W.start('qb-inventory', nil, files) W.run(4000)
common('qb-inventory')
exit(1) enter(1, 'ABC12345')
check('qb: borsa salvata e riletta', W.on('banca_qb', nil, function(e) return e.F().HasItem(1, 'pane', 3) end))
clean('qb')

if os.getenv('NEXO_SQL') then assert(load(io.open(W_DIR .. '/prova_sql.lua'):read('a'), '@prova_sql.lua', 't', setmetatable({ get = nil }, { __index = function(_, k) if k == 'W' then return W end return ({ check = check, clean = clean, enter = enter, exit = exit, world = world, scripts = scripts, manifest = manifest })[k] or _G[k] end })))() end

-- ------------------------------------------------------------------ copertura dei ponti (M10.4)
if W and W.res and W.res.ench_core and W.res.ench_core.server then
    for k, v in pairs(W.res.ench_core.server.CoreCalls or {}) do Covered[k] = (Covered[k] or 0) + v end
end
local usedCore = {}
local manifestBridge = io.open(COMPAT .. 'ench_bridge/fxmanifest.lua'):read('a')
local serverBlock = manifestBridge:match('server_scripts%s*(%b{})') or ''
for path in serverBlock:gmatch("'([^']+)'") do
    local f = io.open(COMPAT .. 'ench_bridge/' .. path)
    if f then
        local text = f:read('a')
        f:close()
        for name in text:gmatch('Core:([A-Za-z_][A-Za-z0-9_]*)') do usedCore[name] = true end
    end
end
local definedCore = W and W.res and W.res.ench_core and W.res.ench_core.server.CoreCalls or {}
local notDefined, notTested = {}, {}
for name in pairs(usedCore) do
    if definedCore[name] == nil then notDefined[#notDefined + 1] = name end
    if (Covered[name] or 0) == 0 then notTested[#notTested + 1] = name end
end
table.sort(notDefined); table.sort(notTested)
if #notDefined > 0 then print('  export usati dal ponte e mancanti in core_finto: ' .. table.concat(notDefined, ', ')) end
if #notTested > 0 then print('  export usati dal ponte e mai chiamati nelle prove: ' .. table.concat(notTested, ', ')) end
check('M10: ogni export usato dai ponti esiste in core_finto', #notDefined == 0)
check('M10: ogni export usato dai ponti è stato chiamato da almeno una prova', #notTested == 0)

-- ------------------------------------------------------------------ risorsa di esempio (M10.2)
-- Carica server-data/resources/[esempio]/esempio_nexo con un finto ench_nui: registra l'app,
-- annuncia la RPC col token, risponde con i dati del personaggio, ascolta nexo:playerLoaded e usa il comando console.
world({ ench_token = 'tok_m10' }, function()
    W.start('ench_nui', nil, { ['fxmanifest.lua'] = manifest "provide 'ench_nui'" })
    W.start('nui_prova', nil, { ['fxmanifest.lua'] = manifest "server_script 's.lua'", ['s.lua'] = [[
        AddEventHandler('ench_nui:l:rpcAdd', function(token, name, cd) SeenAdd = { token, name, cd } end)
    ]] })
    W.start('esempio_nexo', R .. '/[esempio]/esempio_nexo')
end)
enter(1, 'EX000001', 'Mario Prova')
clean('esempio: avvio')
check('esempio: app registrata con il formato di NEXO', W.on('ench_core', nil, function(e) local a = e.FakeApps and e.FakeApps.esempio return a and (a.label .. '|' .. a.rpc .. '|' .. a.modes) end), 'Esempio|esempio:scheda|rpfull,rpsemi')
check('esempio: RPC annunciata con token e cooldown', W.on('nui_prova', nil, function(e) return e.SeenAdd end), { 'tok_m10', 'esempio:scheda', 1000 })
check('esempio: benvenuto su nexo:playerLoaded', W.on('ench_core', nil, function(e) return e.FakeNotices and #e.FakeNotices == 1 and e.FakeNotices[1].text end), 'Benvenuto da esempio_nexo, Mario Prova!')
W.trigger('ench_nui:l:rpcCall', 'tok_m10', 1, 77, 'esempio:scheda', '', 0) W.run(50)
local nRpc, lastRpc = heard('ench_nui:client:rpc', 1)
check('esempio: la RPC risponde alla NUI con i dati del personaggio', nRpc == 1 and lastRpc[1] == 77 and lastRpc[2] == true and W.json.decode(lastRpc[3]).title == 'Esempio NEXO' and W.json.decode(lastRpc[3]).rows[1].value == 'Mario Prova' and W.json.decode(lastRpc[3]).rows[5].value == '0', true)
W.trigger('ench_nui:l:rpcCall', 'sbagliato', 1, 78, 'esempio:scheda', '', 0) W.run(50)
check('esempio: RPC con token sbagliato ignorata', heard('ench_nui:client:rpc', 1), 1)
W.commands['server:esempio'].f(0, { '1' }, '') W.run(50)
clean('esempio: comando')
check('esempio: comando console regala acqua, notifica e registra', W.on('ench_core', nil, function(e) return { e.FakeActions[1] and e.FakeActions[1].action, e.FakeNotices[#e.FakeNotices].text, e.exports.ench_core:GetItemCount(1, 'water') } end), { 'esempio:regalo', 'Una bottiglia d\'acqua in regalo da esempio_nexo', 1 })

-- ------------------------------------------------------------------ lingua: gli stessi ponti con setr ench_lang "en"
world({ ench_lang = 'en' }, function()
    W.start('ench_jobs', nil, { ['fxmanifest.lua'] = manifest '', ['config/lavori.cfg'] = '[general]\n[taxi]\nname = Tassista\nhiring = open\ngrade = Principiante | 30 | 0 | 0\n[guide]\nname = Mountain guide\nhiring = invite\ngrade = Rookie | 10 | 0 | 0\ngrade = Chief | 20 | 0 | appointment\n' })
end)
enter(1, 'EN000001', 'John Test')
clean('inglese: avvio')
local en = W.on('qb-core', nil, function(e) return e.QBShared end)
check('inglese: lavoro del ponte', en.Jobs.police.label .. '|' .. en.Jobs.police.grades['4'].name, 'Police|Chief')
check('inglese: lavoro di casa tradotto', en.Jobs.taxi.label .. '|' .. en.Jobs.taxi.grades['0'].name, 'Taxi driver|Beginner')
check('inglese: chiavi inglesi in lavori.cfg', { en.Jobs.guide.label, en.Jobs.guide.grades['1'].name, en.Jobs.guide.grades['1'].isboss }, { 'Mountain guide', 'Chief', true })
check('inglese: oggetti e bande', en.Items.water_bottle.label .. '|' .. en.Gangs.none.label, 'Water bottle|No gang')
check('inglese: conti ESX', W.on('es_extended', nil, function(e) return e.ESX.GetPlayerFromId(1).getAccount('money').label .. '|' .. e.ESX.GetWeaponLabel('WEAPON_BAT') .. '|' .. e.Config.Locale end), 'Cash|Bat|en')

local missing = {}
for k in pairs(W.unheard or {}) do missing[#missing + 1] = k end
if #missing > 0 then print('  eventi inviati al server che nessuno ascolta: ' .. table.concat(missing, ', ')) end
print(('%d prove passate, %d fallite'):format(passed, failed))
os.exit(failed == 0)
