-- ESX.OneSync: creare e cercare veicoli, oggetti e persone dal server.
ESX.OneSync = {}
local O = ESX.OneSync

local function near(source, radius, ignore, closest)
    local me = type(source) == 'number' and GetEntityCoords(GetPlayerPed(source)) or source
    if type(me) == 'table' then me = vector3(me.x, me.y, me.z) end
    local skip, out, best = {}, {}, nil
    for k, v in pairs(ignore or {}) do skip[type(v) == 'boolean' and k or v] = true end
    if type(source) == 'number' then skip[source] = true end
    for id in pairs(XPlayers) do
        if not skip[id] and (type(source) ~= 'number' or GetPlayerRoutingBucket(tostring(id)) == GetPlayerRoutingBucket(tostring(source))) then
            local ped = GetPlayerPed(id)
            local c = GetEntityCoords(ped)
            local d = #(c - me)
            if d <= (radius or 100) then
                local r = { id = id, ped = ped, coords = c, dist = d }
                out[#out + 1] = r
                if not best or d < best.dist then best = r end
            end
        end
    end
    return closest and (best or {}) or out
end
function O.GetPlayersInArea(source, radius, ignore) return near(source, radius, ignore, false) end
function O.GetClosestPlayer(source, radius, ignore) return near(source, radius, ignore, true) end

--- Aspetta che l'entita' esista davvero (al massimo 5 secondi), poi restituisce il suo numero di rete.
local function finish(entity, cb)
    local p = not cb and promise.new()
    CreateThread(function()
        for _ = 1, 100 do if DoesEntityExist(entity) then break end Wait(50) end
        local net = DoesEntityExist(entity) and NetworkGetNetworkIdFromEntity(entity) or nil
        if cb then cb(net) else p:resolve(net) end
    end)
    return p and Citizen.Await(p)
end
local function hash(m) return type(m) == 'number' and m or joaat(m) end

local TYPES = { bmx = 'bike', cruiser = 'bike', fixter = 'bike', scorcher = 'bike', tribike = 'bike', dinghy = 'boat', seashark = 'boat', maverick = 'heli', polmav = 'heli', frogger = 'heli', buzzard = 'heli', dodo = 'plane', luxor = 'plane' }
function ESX.GetVehicleType(model, player, cb)
    if type(player) == 'function' then player, cb = nil, player end
    local known = type(model) == 'string' and TYPES[model:lower()]
    local kind = known or player and ESX.AwaitClientCallback(player, 'es_extended:vehicleType', model) or 'automobile'
    if cb then cb(kind) end
    return kind
end

function O.SpawnVehicle(model, coords, heading, props, cb, kind)
    if type(props) == 'function' then props, cb = nil, props end
    local veh = CreateVehicleServerSetter(hash(model), kind or ESX.GetVehicleType(model), coords.x + 0.0, coords.y + 0.0, coords.z + 0.0, (heading or 0) + 0.0)
    if props then
        Entity(veh).state:set('VehicleProperties', props, true)
        if props.plate then SetVehicleNumberPlateText(veh, props.plate) end
    end
    return finish(veh, cb)
end
function O.SpawnObject(model, coords, heading, cb)
    local o = CreateObjectNoOffset(hash(model), coords.x + 0.0, coords.y + 0.0, coords.z + 0.0, true, true, false)
    SetEntityHeading(o, (heading or 0) + 0.0)
    return finish(o, cb)
end
function O.SpawnPed(model, coords, heading, cb) return finish(CreatePed(0, hash(model), coords.x + 0.0, coords.y + 0.0, coords.z + 0.0, (heading or 0) + 0.0, true, true), cb) end
function O.SpawnPedInVehicle(model, vehicle, seat, cb) return finish(CreatePedInsideVehicle(NetworkGetEntityFromNetworkId(vehicle), 1, hash(model), seat or -1, true, true), cb) end

local function area(list, coords, radius, filter)
    local out, best, dist = {}, nil, nil
    coords = vector3(coords.x, coords.y, coords.z)
    for _, e in ipairs(list) do
        if DoesEntityExist(e) and not (IsPedAPlayer and GetEntityType(e) == 1 and IsPedAPlayer(e)) and (not filter or filter[GetEntityModel(e)]) then
            local d = #(GetEntityCoords(e) - coords)
            if not radius or d <= radius then out[#out + 1] = NetworkGetNetworkIdFromEntity(e) end
            if not dist or d < dist then best, dist = e, d end
        end
    end
    return out, best and NetworkGetNetworkIdFromEntity(best), dist, best and GetEntityCoords(best)
end
for name, get in pairs({ Peds = GetAllPeds, Objects = GetAllObjects, Vehicles = GetAllVehicles }) do
    O['Get' .. name .. 'InArea'] = function(coords, radius, filter) return (area(get(), coords, radius or 100, filter)) end
    O['GetClosest' .. name:sub(1, -2)] = function(coords, filter) local _, net, d, c = area(get(), coords, nil, filter) return net, d, c end
end
