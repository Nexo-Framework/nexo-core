-- Funzioni QBCore del client: dati del giocatore, callback, avvisi, testo a schermo.
local F = QBCore.Functions

function F.GetPlayerData(cb) if cb then cb(QBCore.PlayerData) return end return QBCore.PlayerData end
function F.GetCoords(e) local c = GetEntityCoords(e) return vector4(c.x, c.y, c.z, GetEntityHeading(e)) end
function F.HasItem(names, amount)
    local have = {}
    for _, i in pairs(QBCore.PlayerData.items or {}) do if i.name then have[i.name] = (have[i.name] or 0) + (i.amount or i.count or 0) end end
    local ok = true
    NX.each(names, function(n, c) if (have[n] or 0) < (c or tonumber(amount) or 1) then ok = false end end)
    return ok
end
function F.Notify(text, kind, length)
    if type(text) == 'table' then text = (text.text or '') .. (text.caption and (': ' .. text.caption) or '') end
    NX.notify(text, kind)
end

local function net(name, f) RegisterNetEvent(name, function(...) if source ~= '' then f(...) end end) end

-- ------------------------------------------------------------------ callback
local waiting, ticket = {}, 0
--- Con una funzione come secondo argomento risponde li', altrimenti aspetta e restituisce.
function F.TriggerCallback(name, ...)
    local args = table.pack(...)
    local wait = not NX.callable(args[1])
    ticket = ticket + 1
    local p = wait and promise.new()
    waiting[ticket] = wait and function(...) p:resolve(table.pack(...)) end or args[1]
    TriggerServerEvent('qb-core:nx:cb', name, ticket, table.unpack(args, wait and 1 or 2, args.n))
    if wait then local r = Citizen.Await(p) return table.unpack(r, 1, r.n) end
end
net('qb-core:nx:cbReply', function(id, ...)
    local f = waiting[id]
    waiting[id] = nil
    if f then f(...) end
end)
function F.CreateClientCallback(name, f) QBCore.ClientCallbacks[name] = f end
net('qb-core:nx:clientCb', function(name, id, ...)
    local f = QBCore.ClientCallbacks[name]
    if f then f(function(...) TriggerServerEvent('qb-core:nx:clientCbReply', id, ...) end, ...) end
end)
F.TriggerClientCallback = function(name, cb, ...) local f = QBCore.ClientCallbacks[name] if f then f(cb, ...) end end

-- ------------------------------------------------------------------ dati del giocatore
net('QBCore:Client:OnPlayerUnload', function() QBCore.PlayerData = {} end)
RegisterNetEvent('QBCore:Player:SetPlayerData', function(data)
    local last = QBCore.PlayerData
    QBCore.PlayerData = data
    -- Un avviso per ogni campo cambiato, come nelle versioni recenti di QBCore.
    for _, k in ipairs({ 'money', 'job', 'gang', 'metadata', 'items', 'charinfo' }) do
        if last.citizenid == data.citizenid and json.encode(last[k]) ~= json.encode(data[k]) then TriggerEvent('QBCore:Client:OnPlayerUpdated', k, data[k]) end
    end
end)
RegisterNetEvent('QBCore:Player:UpdatePlayerData', function() end)
RegisterNetEvent('QBCore:Notify', function(...) F.Notify(...) end)

net('QBCore:Client:SharedUpdate', function(t) for k, v in pairs(t) do QBShared[k] = v end TriggerEvent('QBCore:Client:UpdateObject') end)
net('QBCore:Client:OnSharedUpdate', function(t, k, v) QBShared[t][k] = v TriggerEvent('QBCore:Client:UpdateObject') end)
net('QBCore:Client:OnSharedUpdateMultiple', function(t, list) for k, v in pairs(list) do QBShared[t][k] = v end TriggerEvent('QBCore:Client:UpdateObject') end)

-- Se questo ponte viene riavviato a partita aperta.
RegisterNetEvent('QBCore:Client:OnPlayerLoaded', function() SetTimeout(0, function() TriggerEvent('QBCore:Client:UpdateObject') end) end)

-- ------------------------------------------------------------------ testo a schermo: exports['qb-core']:DrawText('[E] Apri', 'left')
local function show(text) NX.showText(text) end
exports('DrawText', show)
exports('ChangeText', show)
exports('HideText', NX.hideText)
local function pressed() SetTimeout(500, NX.hideText) end
exports('KeyPressed', pressed)
RegisterNetEvent('qb-core:client:DrawText', show)
RegisterNetEvent('qb-core:client:ChangeText', show)
RegisterNetEvent('qb-core:client:HideText', function() NX.hideText() end)
RegisterNetEvent('qb-core:client:KeyPressed', pressed)
function F.DrawText(x, y, w, h, scale, r, g, b, a, text) NX.text2d(x + (w or 0) / 2, y + (h or 0) / 2, scale, text, r, g, b, a) end
function F.DrawText3D(x, y, z, text) local on, sx, sy = World3dToScreen2d(x, y, z) if on then NX.text2d(sx, sy, 0.35, text) end end

--- Barra di avanzamento. Se c'e' progressbar (qb) si usa quella, altrimenti la nostra.
function F.Progressbar(name, label, duration, dead, cancel, disable, anim, prop, prop2, finish, abort)
    disable, anim = disable or {}, anim or {}
    if GetResourceState('progressbar') == 'started' then
        exports['progressbar']:Progress({ name = name:lower(), duration = duration, label = label, useWhileDead = dead, canCancel = cancel, controlDisables = disable, animation = anim, prop = prop or {}, propTwo = prop2 or {} }, function(cancelled)
            if not cancelled then if finish then finish() end elseif abort then abort() end
        end)
        return
    end
    CreateThread(function()
        local done = NX.progress({ label = label, duration = duration, dead = dead, cancel = cancel, anim = { dict = anim.animDict, clip = anim.anim, flags = anim.flags, scenario = anim.task },
            disable = { movement = disable.disableMovement, car = disable.disableCarMovement, mouse = disable.disableMouse, combat = disable.disableCombat }, props = { prop, prop2 } })
        if done then if finish then finish() end elseif abort then abort() end
    end)
end
