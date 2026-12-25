-- ESX.Game, ESX.Streaming, ESX.Scaleform e gli avvisi di salita e discesa dai veicoli.
ESX.Game, ESX.Streaming, ESX.Scaleform = { Utils = {} }, {}, { Utils = {} }
local G, S = ESX.Game, ESX.Streaming

local function loader(f) return function(name, cb) local ok = f(name) if cb then cb(ok) end return ok and name or nil end end
S.RequestModel, S.RequestAnimDict, S.RequestAnimSet = loader(NX.loadModel), loader(NX.loadAnim), loader(NX.loadSet)
S.RequestNamedPtfxAsset, S.RequestStreamedTextureDict, S.RequestWeaponAsset = loader(NX.loadPtfx), loader(NX.loadTexture), loader(NX.loadWeapon)

-- ------------------------------------------------------------------ entita' vicine
local function set(list) local o = {} for k, v in pairs(list or {}) do o[type(v) == 'boolean' and k or v] = true end return o end
local function byModel(filter)
    if not filter then return nil end
    local want = {}
    for _, m in ipairs(filter) do want[NX.hash(m)] = true end
    return function(e) return want[GetEntityModel(e)] == true end
end

function G.GetVehicles() return GetGamePool('CVehicle') end
function G.GetObjects() return GetGamePool('CObject') end
function G.GetPeds(onlyOthers) return ESX.Table.Filter(GetGamePool('CPed'), function(p) return not (onlyOthers and IsPedAPlayer(p)) end) end
function G.GetClosestVehicle(coords, filter) return NX.closest(G.GetVehicles(), coords, byModel(filter)) end
function G.GetClosestObject(coords, filter) return NX.closest(G.GetObjects(), coords, byModel(filter)) end
function G.GetClosestPed(coords, filter) return NX.closest(G.GetPeds(true), coords, byModel(filter)) end
function G.GetClosestEntity(list, players, coords, filter)
    if players then local p = NX.players(coords)[1] return p and p[1] or -1, p and p[2] or -1 end
    return NX.closest(list, coords, byModel(filter))
end
function G.GetPlayers(onlyOthers, asKeys, asPeds)
    local out, me = {}, PlayerId()
    for _, p in ipairs(GetActivePlayers()) do
        if not onlyOthers or p ~= me then
            local v = asPeds and GetPlayerPed(p) or p
            if asKeys then out[p] = GetPlayerPed(p) else out[#out + 1] = v end
        end
    end
    return out
end
function G.GetClosestPlayer(coords) local p = NX.players(coords)[1] return p and p[1] or -1, p and p[2] or -1 end
function G.GetPlayersInArea(coords, radius) return ESX.Table.Map(NX.players(coords, radius), function(p) return p[1] end) end
function G.GetVehiclesInArea(coords, radius)
    coords = NX.vec(coords)
    return ESX.Table.Filter(G.GetVehicles(), function(v) return #(GetEntityCoords(v) - coords) <= radius end)
end
function G.IsSpawnPointClear(coords, radius) return #G.GetVehiclesInArea(coords, radius) == 0 end

local function ahead()
    local ped = PlayerPedId()
    local from, to = GetEntityCoords(ped), GetOffsetFromEntityInWorldCoords(ped, 0.0, 5.0, 0.0)
    local ray = StartExpensiveSynchronousShapeTestLosProbe(from.x, from.y, from.z, to.x, to.y, to.z, 10, ped, 0)
    local _, hit, at, _, entity = GetShapeTestResult(ray)
    return (hit == 1 or hit == true) and entity or nil, at
end
function G.GetVehicleInDirection()
    local e, at = ahead()
    if e and GetEntityType(e) == 2 then return e, GetEntityCoords(e) end
    return nil, at
end

-- ------------------------------------------------------------------ creare, spostare, cancellare
local function async(cb, f)
    if cb then CreateThread(function() cb(f()) end) return end
    return f()
end
function G.SpawnVehicle(model, coords, heading, cb, networked) return async(cb, function() return NX.spawnVehicle(model, coords, heading, networked) end) end
function G.SpawnLocalVehicle(model, coords, heading, cb) return G.SpawnVehicle(model, coords, heading, cb, false) end
function G.SpawnObject(model, coords, cb, networked)
    return async(cb, function()
        if not NX.loadModel(model) then return nil end
        local o = CreateObject(NX.hash(model), coords.x, coords.y, coords.z, networked ~= false, false, true)
        SetModelAsNoLongerNeeded(NX.hash(model))
        return o
    end)
end
function G.SpawnLocalObject(model, coords, cb) return G.SpawnObject(model, coords, cb, false) end
function G.DeleteVehicle(v) NX.delete(v) end
function G.DeleteObject(o) NX.delete(o) end
function G.Teleport(entity, coords, cb)
    if DoesEntityExist(entity) then
        local c = NX.vec(coords)
        RequestCollisionAtCoord(c.x, c.y, c.z)
        local limit = GetGameTimer() + 5000
        SetEntityCoords(entity, c.x, c.y, c.z, false, false, false, true)
        while not HasCollisionLoadedAroundEntity(entity) and GetGameTimer() < limit do Wait(0) end
        local h = type(coords) == 'vector4' and coords.w or type(coords) == 'table' and (coords.w or coords.heading)
        if h then SetEntityHeading(entity, h + 0.0) end
    end
    if cb then cb() end
end
function G.GetPedMugshot(ped, transparent)
    if not DoesEntityExist(ped) then return end
    local m = transparent and RegisterPedheadshotTransparent(ped) or RegisterPedheadshot(ped)
    local limit = GetGameTimer() + 5000
    while not IsPedheadshotReady(m) and GetGameTimer() < limit do Wait(0) end
    return m, GetPedheadshotTxdString(m)
end

G.GetVehicleProperties, G.SetVehicleProperties = NX.getProps, NX.setProps
AddStateBagChangeHandler('VehicleProperties', nil, function(bag, _, value)
    if not value then return end
    CreateThread(function()
        local net = tonumber(bag:match('^entity:(%d+)$') or '')
        if not net then return end
        for _ = 1, 60 do if NetworkDoesNetworkIdExist(net) then break end Wait(50) end
        local veh = NetworkDoesNetworkIdExist(net) and NetworkGetEntityFromNetworkId(net) or 0
        if veh ~= 0 and NetworkGetEntityOwner(veh) == PlayerId() then NX.setProps(veh, value) end
    end)
end)

function ESX.GetVehicleTypeClient(model)
    model = NX.hash(model)
    if not IsModelInCdimage(model) then return false end
    if IsThisModelAPlane(model) then return 'plane' elseif IsThisModelAHeli(model) then return 'heli' elseif IsThisModelABoat(model) then return 'boat'
    elseif IsThisModelATrain(model) then return 'train' elseif IsThisModelABike(model) or IsThisModelABicycle(model) then return 'bike' end
    local class = GetVehicleClassFromName(model)
    return class == 14 and 'boat' or class == 15 and 'heli' or class == 16 and 'plane' or model == joaat('submersible') and 'submarine' or 'automobile'
end
ESX.GetVehicleType = ESX.GetVehicleTypeClient

function G.Utils.DrawText3D(coords, text, size, font)
    local on, x, y = World3dToScreen2d(coords.x, coords.y, coords.z)
    if on then NX.text2d(x, y, 0.35 * (size or 1), text) end
end
ESX.Game.GetShapeTestResultSync = function(shape) local a, b, c, d, e = GetShapeTestResult(shape) return b, c, d, e, a end

-- ------------------------------------------------------------------ scritte grandi di GTA
function ESX.Scaleform.Utils.RequestScaleformMovie(name)
    local s = RequestScaleformMovie(name)
    local limit = GetGameTimer() + 5000
    while not HasScaleformMovieLoaded(s) and GetGameTimer() < limit do Wait(0) end
    return s
end
function ESX.Scaleform.ShowFreemodeMessage(title, msg, sec)
    local s = ESX.Scaleform.Utils.RequestScaleformMovie('MP_BIG_MESSAGE_FREEMODE')
    BeginScaleformMovieMethod(s, 'SHOW_SHARD_WASTED_MP_MESSAGE')
    PushScaleformMovieMethodParameterString(title)
    PushScaleformMovieMethodParameterString(msg)
    EndScaleformMovieMethod()
    local limit = GetGameTimer() + sec * 1000
    while GetGameTimer() < limit do DrawScaleformMovieFullscreen(s, 255, 255, 255, 255, 0) Wait(0) end
    SetScaleformMovieAsNoLongerNeeded(s)
end

-- ------------------------------------------------------------------ salire e scendere dai veicoli
local function seatOf(ped, veh)
    for i = -1, GetVehicleModelNumberOfSeats(GetEntityModel(veh)) - 2 do if GetPedInVehicleSeat(veh, i) == ped then return i end end
    return -1
end
local function tell(name, veh, seat, model)
    local plate, net = NX.plate(veh) or '', NetworkGetEntityIsNetworked(veh) and VehToNet(veh) or 0
    if model then
        TriggerEvent(name, veh, plate, seat, model, net)
        TriggerServerEvent(name, plate, seat, model, net)
    else
        TriggerEvent(name, veh, plate, seat, net)
        TriggerServerEvent(name, plate, seat, net)
    end
end

CreateThread(function()
    local inside, entering, seat, model, paused = nil, nil, -1, '', false
    while true do
        Wait(250)
        if ESX.PlayerLoaded then
            local ped = PlayerPedId()
            if ped ~= ESX.PlayerData.ped then ESX.PlayerData.ped = ped TriggerEvent('esx:playerPedChanged', ped) end
            local veh, going = GetVehiclePedIsIn(ped, false), GetVehiclePedIsTryingToEnter(ped)
            if veh ~= 0 and veh ~= inside then
                if inside then tell('esx:exitedVehicle', inside, seat, model) end
                inside, entering, seat, model = veh, nil, seatOf(ped, veh), GetDisplayNameFromVehicleModel(GetEntityModel(veh))
                tell('esx:enteredVehicle', inside, seat, model)
            elseif veh == 0 and inside then
                tell('esx:exitedVehicle', inside, seat, model)
                inside = nil
            elseif veh == 0 and going ~= 0 and going ~= entering then
                entering = going
                tell('esx:enteringVehicle', going, GetSeatPedIsTryingToEnter(ped))
            elseif veh == 0 and going == 0 and entering then
                entering = nil
                TriggerEvent('esx:enteringVehicleAborted')
                TriggerServerEvent('esx:enteringVehicleAborted')
            end
            local p = IsPauseMenuActive() and true or false
            if p ~= paused then paused = p TriggerEvent('esx:pauseMenuActive', p) end
        else inside, entering = nil, nil end
    end
end)
