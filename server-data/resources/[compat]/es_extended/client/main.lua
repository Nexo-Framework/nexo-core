-- Funzioni ESX del client: dati del giocatore, callback, avvisi, tasti.
ESX.PlayerData, ESX.PlayerLoaded, ESX.playerId, ESX.serverId = {}, false, PlayerId(), GetPlayerServerId(PlayerId())

function ESX.IsPlayerLoaded() return ESX.PlayerLoaded end
function ESX.GetPlayerData() return ESX.PlayerData end

function ESX.SetPlayerData(key, value)
    local last = ESX.PlayerData[key]
    ESX.PlayerData[key] = value
    if key ~= 'inventory' and key ~= 'loadout' or type(value) == 'table' then TriggerEvent('esx:setPlayerData', key, value, last) end
end

function ESX.GetAccount(name) for _, a in ipairs(ESX.PlayerData.accounts or {}) do if a.name == name then return a end end end

--- Senza "count" le schede degli oggetti, con "count" solo le quantita'. Un nome solo = un valore solo.
function ESX.SearchInventory(items, count)
    local one, out = type(items) == 'string', {}
    for _, name in ipairs(one and { items } or items) do
        for _, i in pairs(ESX.PlayerData.inventory or {}) do
            if i.name == name then
                if count then out[name] = (out[name] or 0) + (i.count or 0) else out[name] = i end
            end
        end
        if count then out[name] = out[name] or 0 end
    end
    if one then return out[items] end
    return out
end

function ESX.SecureNetEvent(name, f) RegisterNetEvent(name, function(...) if source ~= '' then f(...) end end) end
local on = ESX.SecureNetEvent

-- ------------------------------------------------------------------ callback
local waiting, ticket, ours = {}, 0, {}

function ESX.TriggerServerCallback(name, f, ...)
    ticket = ticket + 1
    waiting[ticket] = f
    TriggerServerEvent('es_extended:cb', name, ticket, ...)
end
function ESX.AwaitServerCallback(name, ...)
    local p = promise.new()
    ESX.TriggerServerCallback(name, function(...) p:resolve(table.pack(...)) end, ...)
    local r = Citizen.Await(p)
    return table.unpack(r, 1, r.n)
end
on('es_extended:cbReply', function(id, ...)
    local f = waiting[id]
    waiting[id] = nil
    if f then f(...) end
end)
function ESX.RegisterClientCallback(name, f) ours[name] = f end
function ESX.DoesClientCallbackExist(name) return ours[name] ~= nil end
on('es_extended:clientCb', function(name, id, ...)
    if ours[name] then ours[name](function(...) TriggerServerEvent('es_extended:clientCbReply', id, ...) end, ...) else print((NX.t('[es_extended] callback client "%s" non registrata', '[es_extended] client callback "%s" is not registered')):format(tostring(name))) end
end)
ESX.RegisterClientCallback('es_extended:vehicleType', function(cb, model) cb(ESX.GetVehicleTypeClient(model)) end)

-- ------------------------------------------------------------------ avvisi e scritte
function ESX.ShowNotification(msg, kind, length, title) NX.notify(title and title ~= '' and (title .. ': ' .. tostring(msg)) or msg, kind) end
function ESX.ShowAdvancedNotification(sender, subject, msg) NX.notify(('%s, %s: %s'):format(tostring(sender or ''), tostring(subject or ''), tostring(msg or ''))) end
function ESX.ShowHelpNotification(msg, thisFrame, beep, duration)
    AddTextEntry('esxHelp', msg)
    if thisFrame then DisplayHelpTextThisFrame('esxHelp', false)
    else
        BeginTextCommandDisplayHelp('esxHelp')
        EndTextCommandDisplayHelp(0, false, beep == true, duration or -1)
    end
end
function ESX.ShowFloatingHelpNotification(msg, coords)
    AddTextEntry('esxFloating', msg)
    SetFloatingHelpTextWorldPosition(1, coords.x, coords.y, coords.z)
    SetFloatingHelpTextStyle(1, 1, 2, -1, 3, 0)
    BeginTextCommandDisplayHelp('esxFloating')
    EndTextCommandDisplayHelp(2, false, false, -1)
end
function ESX.DrawMissionText(msg, ms)
    ClearPrints()
    BeginTextCommandPrint('STRING')
    AddTextComponentSubstringPlayerName(msg)
    EndTextCommandPrint(ms, true)
end
function ESX.TextUI(msg) NX.showText(msg) end
function ESX.HideUI() NX.hideText() end
function ESX.Progressbar(msg, length, o)
    o = o or {}
    local a = o.animation or {}
    CreateThread(function()
        local done = NX.progress({ label = msg, duration = length or 3000, cancel = o.onCancel ~= nil, disable = { movement = o.FreezePlayer, car = o.FreezePlayer, combat = true }, anim = { dict = a.dict, clip = a.lib or a.anim, flags = a.flags, scenario = a.type == 'Scenario' and a.Scenario or a.scenario } })
        if done then if o.onFinish then o.onFinish() end elseif o.onCancel then o.onCancel() end
    end)
end
ESX.CancelProgressbar = NX.cancelProgress

on('esx:showNotification', function(...) ESX.ShowNotification(...) end)
on('esx:showAdvancedNotification', function(...) ESX.ShowAdvancedNotification(...) end)
on('esx:showHelpNotification', function(...) ESX.ShowHelpNotification(...) end)
on('esx:executeCommand', function(c) ExecuteCommand(c) end)

-- Menu a comparsa di ESX: se la risorsa ufficiale c'e' la si usa.
local function forward(res, name) return function(...) if GetResourceState(res) == 'started' then return exports[res][name](exports[res], ...) end print((NX.t('[es_extended] serve la risorsa %s', '[es_extended] the resource %s is required')):format(res)) end end
ESX.OpenContext, ESX.PreviewContext, ESX.CloseContext, ESX.RefreshContext = forward('esx_context', 'Open'), forward('esx_context', 'Preview'), forward('esx_context', 'Close'), forward('esx_context', 'Refresh')

-- ------------------------------------------------------------------ tasti
function ESX.HashString(name) return NX.commandKey(name) end
function ESX.RegisterInput(name, label, group, key, press, release)
    RegisterCommand(release and '+' .. name or name, function() press() end, false)
    if release then RegisterCommand('-' .. name, function() release() end, false) end
    RegisterKeyMapping(release and '+' .. name or name, label or '', group or 'keyboard', key or '')
end

-- ------------------------------------------------------------------ ESX.UI.Menu: registro dei menu. La grafica la mettono le risorse esx_menu_* ufficiali.
ESX.UI = { Menu = { RegisteredTypes = {}, Opened = {} }, HUD = { SetDisplay = function() end, RegisterElement = function() end, RemoveElement = function() end, UpdateElement = function() end, Reset = function() end } }
local M = ESX.UI.Menu
function M.RegisterType(kind, open, close) M.RegisteredTypes[kind] = { open = open, close = close } end
function M.Open(kind, namespace, name, data, submit, cancel, change, close)
    local menu = { type = kind, namespace = namespace, resourceName = GetInvokingResource() or 'es_extended', name = name, data = data, submit = submit, cancel = cancel, change = change }
    function menu.close()
        local t = M.RegisteredTypes[kind]
        if t then t.close(namespace, name) end
        for i = #M.Opened, 1, -1 do local m = M.Opened[i] if m.type == kind and m.namespace == namespace and m.name == name then table.remove(M.Opened, i) end end
        if close then close() end
    end
    function menu.update(query, new)
        for _, e in ipairs(menu.data.elements or {}) do
            local match = true
            for k, v in pairs(query) do if e[k] ~= v then match = false end end
            if match then for k, v in pairs(new) do e[k] = v end end
        end
    end
    function menu.refresh() local t = M.RegisteredTypes[kind] if t then t.open(namespace, name, menu.data) end end
    function menu.setElement(i, k, v) menu.data.elements[i][k] = v end
    function menu.setElements(e) menu.data.elements = e end
    function menu.setTitle(v) menu.data.title = v end
    function menu.removeElement(query)
        for i = #(menu.data.elements or {}), 1, -1 do for k, v in pairs(query) do if menu.data.elements[i] and menu.data.elements[i][k] == v then table.remove(menu.data.elements, i) break end end end
    end
    if not M.RegisteredTypes[kind] then print((NX.t('[es_extended] per i menu "%s" serve la risorsa esx_menu_%s', '[es_extended] menus of type "%s" need the resource esx_menu_%s')):format(kind, kind)) return menu end
    M.Opened[#M.Opened + 1] = menu
    M.RegisteredTypes[kind].open(namespace, name, data)
    return menu
end
function M.GetOpened(kind, namespace, name) for _, m in ipairs(M.Opened) do if m.type == kind and m.namespace == namespace and m.name == name then return m end end end
function M.IsOpen(kind, namespace, name) return M.GetOpened(kind, namespace, name) ~= nil end
function M.Close(kind, namespace, name) local m = M.GetOpened(kind, namespace, name) if m then m.close() end end
function M.GetOpenedMenus() return M.Opened end
function M.CloseAll() for i = #M.Opened, 1, -1 do if M.Opened[i] then M.Opened[i].close() end end end
function ESX.UI.ShowInventoryItemNotification(add, item, count) NX.notify(('%s%s %s'):format(add and '+' or '-', tostring(count), tostring(item))) end
function ESX.ShowInventory() ExecuteCommand('ench_inventario') end

-- ------------------------------------------------------------------ dati del giocatore
on('esx:playerLoaded', function(data)
    ESX.PlayerData = data
    ESX.PlayerData.ped = PlayerPedId()
    ESX.PlayerLoaded = true
    TriggerEvent('esx:onPlayerSpawn')
end)
on('esx:onPlayerLogout', function() ESX.PlayerLoaded, ESX.PlayerData = false, {} end)
on('esx:setAccountMoney', function(account)
    for i, a in ipairs(ESX.PlayerData.accounts or {}) do if a.name == account.name then ESX.PlayerData.accounts[i] = account end end
    if account.name == 'money' then ESX.PlayerData.money = account.money end
    ESX.SetPlayerData('accounts', ESX.PlayerData.accounts)
end)
on('esx:setJob', function(job) ESX.SetPlayerData('job', job) end)
on('esx:setGroup', function(group) ESX.SetPlayerData('group', group) end)
on('esx:updatePlayerData', function(key, value) ESX.SetPlayerData(key, value) end)
on('esx:setInventory', function(items, weight, max)
    ESX.PlayerData.weight, ESX.PlayerData.maxWeight = weight, max
    ESX.SetPlayerData('inventory', items)
end)
local function count(name, n)
    for _, i in pairs(ESX.PlayerData.inventory or {}) do if i.name == name then i.count = n return end end
    if ESX.PlayerData.inventory then table.insert(ESX.PlayerData.inventory, { name = name, count = n, label = name, weight = 0, usable = false, rare = false, canRemove = true }) end
end
on('esx:addInventoryItem', function(name, n) count(name, n) end)
on('esx:removeInventoryItem', function(name, n) count(name, n) end)

local dead = false
on('es_extended:down', function(data)
    dead = true
    ESX.SetPlayerData('dead', true)
    data.killerClientId = data.killerServerId and GetPlayerFromServerId(data.killerServerId) or nil
    TriggerEvent('esx:onPlayerDeath', data)
end)
on('es_extended:up', function()
    if not dead then return end
    dead = false
    ESX.SetPlayerData('dead', false)
    TriggerEvent('esx:onPlayerSpawn')
end)

-- Fame e sete con i nomi di esx_status, se quella risorsa non c'e': i valori vanno da 0 a 1.000.000.
local status = {}
on('esx_status:onTick', function(list)
    for _, s in ipairs(list) do status[s.name] = s end
    TriggerEvent('esx_status:loaded', list)
end)
local function change(sign) return function(name, value) if GetResourceState('esx_status') ~= 'started' then TriggerServerEvent('es_extended:status', name, sign * (tonumber(value) or 0)) end end end
RegisterNetEvent('esx_status:add', change(1))
RegisterNetEvent('esx_status:remove', change(-1))
AddEventHandler('esx_status:getStatus', function(name, cb)
    if GetResourceState('esx_status') == 'started' or not cb then return end
    local s = status[name] or { name = name, val = 1000000, percent = 100 }
    cb({ name = name, val = s.val, percent = s.percent, getPercent = function() return s.percent end })
end)

AddEventHandler('esx:getSharedObject', function(cb) if cb then cb(ESX) end end)
