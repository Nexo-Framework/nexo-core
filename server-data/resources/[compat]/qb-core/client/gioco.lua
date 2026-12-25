-- Entita', veicoli, animazioni ed effetti: la parte "di gioco" delle funzioni QBCore.
local F = QBCore.Functions

function F.GetVehicles() return GetGamePool('CVehicle') end
function F.GetObjects() return GetGamePool('CObject') end
function F.GetPlayers() return GetActivePlayers() end
local function skip(list) local o = {} for _, p in ipairs(list or {}) do o[p] = true end return o end
function F.GetPeds(ignore)
    local s, o = skip(ignore), {}
    for _, p in ipairs(GetGamePool('CPed')) do if not s[p] then o[#o + 1] = p end end
    return o
end
function F.GetClosestPed(coords, ignore) local s = skip(ignore) return NX.closest(GetGamePool('CPed'), coords, function(p) return not s[p] and not IsPedAPlayer(p) end) end
function F.GetClosestVehicle(coords) return NX.closest(GetGamePool('CVehicle'), coords) end
function F.GetClosestObject(coords) return NX.closest(GetGamePool('CObject'), coords) end
function F.GetClosestPlayer(coords) local p = NX.players(coords)[1] return p and p[1] or -1, p and p[2] or -1 end
function F.GetPlayersFromCoords(coords, distance)
    local o = {}
    coords = NX.vec(coords)
    for _, p in ipairs(GetActivePlayers()) do if #(GetEntityCoords(GetPlayerPed(p)) - coords) <= (distance or 5) then o[#o + 1] = p end end
    return o
end
function F.IsWearingGloves()
    local ped = PlayerPedId()
    local bare = GetEntityModel(ped) == joaat('mp_m_freemode_01') and QBShared.MaleNoGloves or QBShared.FemaleNoGloves
    return not bare[GetPedDrawableVariation(ped, 3)]
end

function F.LoadModel(m) return NX.loadModel(m) end
function F.RequestAnimDict(d) return NX.loadAnim(d) end
function F.LoadAnimSet(s) return NX.loadSet(s) end
function F.LoadParticleDictionary(d) return NX.loadPtfx(d) end
function F.PlayAnim(ped, dict, clip, upper, duration)
    CreateThread(function() if NX.loadAnim(dict) then TaskPlayAnim(ped, dict, clip, 8.0, 1.0, duration or -1, upper and 49 or 0, 0, false, false, false) RemoveAnimDict(dict) end end)
end
function F.LookAtEntity(e, timeout, speed)
    if not DoesEntityExist(e) then return end
    local ped, limit = PlayerPedId(), GetGameTimer() + math.min(tonumber(timeout) or 2000, 5000)
    CreateThread(function()
        while GetGameTimer() < limit and DoesEntityExist(e) do
            local d = GetEntityCoords(e) - GetEntityCoords(ped)
            local want = GetHeadingFromVector_2d(d.x, d.y)
            local diff = (want - GetEntityHeading(ped) + 180) % 360 - 180
            if math.abs(diff) < 3 then break end
            SetEntityHeading(ped, GetEntityHeading(ped) + diff * 0.05 * (tonumber(speed) or 1.0))
            Wait(0)
        end
    end)
end
function F.AttachProp(ped, model, bone, x, y, z, rx, ry, rz, vertex)
    if not NX.loadModel(model) then return 0 end
    local o = CreateObject(NX.hash(model), 1.0, 1.0, 1.0, true, true, false)
    AttachEntityToEntity(o, ped, GetPedBoneIndex(ped, bone), x, y, z, rx, ry, rz, true, true, false, true, vertex or 1, true)
    SetModelAsNoLongerNeeded(NX.hash(model))
    return o
end

-- ------------------------------------------------------------------ veicoli
function F.SpawnVehicle(model, cb, coords, networked, inside)
    if type(coords) == 'table' then coords = vector4(coords.x, coords.y, coords.z, coords.w or coords.h or GetEntityHeading(PlayerPedId())) end
    coords = coords or F.GetCoords(PlayerPedId())
    CreateThread(function()
        local veh = NX.spawnVehicle(model, coords, nil, networked)
        if not veh then return end
        if inside then TaskWarpPedIntoVehicle(PlayerPedId(), veh, -1) end
        if cb then cb(veh) end
    end)
end
function F.DeleteVehicle(v) NX.delete(v) end
function F.GetPlate(v) return v ~= 0 and NX.plate(v) or nil end
F.GetVehicleProperties, F.SetVehicleProperties = NX.getProps, NX.setProps
function F.GetVehicleLabel(v) if not v or v == 0 then return end return GetLabelText(GetDisplayNameFromVehicleModel(GetEntityModel(v))) end
function F.SpawnClear(coords, radius)
    coords = NX.vec(coords)
    for _, v in ipairs(GetGamePool('CVehicle')) do if #(GetEntityCoords(v) - coords) <= radius then return false end end
    return true
end
function F.GetClosestBone(e, list)
    local me, bone, pos, dist = GetEntityCoords(PlayerPedId()), nil, nil, nil
    for _, b in pairs(list) do
        local id = type(b) == 'table' and b.id or b
        local c = GetWorldPositionOfEntityBone(e, id)
        local d = #(me - c)
        if not dist or d < dist then bone, pos, dist = b, c, d end
    end
    return bone, pos, dist
end
function F.GetBoneDistance(e, kind, bone)
    local i = kind == 1 and GetPedBoneIndex(e, bone) or GetEntityBoneIndexByName(e, bone)
    return #(GetWorldPositionOfEntityBone(e, i) - GetEntityCoords(PlayerPedId()))
end

-- ------------------------------------------------------------------ luoghi e ora
function F.GetStreetNametAtCoords(c) local a, b = GetStreetNameAtCoord(c.x, c.y, c.z) return { main = GetStreetNameFromHashKey(a), cross = GetStreetNameFromHashKey(b) } end
F.GetStreetNameAtCoords = F.GetStreetNametAtCoords
function F.GetZoneAtCoords(c) return GetLabelText(GetNameOfZone(c.x, c.y, c.z)) end
function F.GetCardinalDirection(e)
    e = e and DoesEntityExist(e) and e or PlayerPedId()
    return ({ 'North', 'West', 'South', 'East' })[math.floor((GetEntityHeading(e) + 45) % 360 / 90) + 1]
end
function F.GetCurrentTime()
    local h, m = GetClockHours(), GetClockMinutes()
    return { min = m, hour = h, ampm = h >= 12 and 'PM' or 'AM', formattedMin = ('%02d'):format(m), formattedHour = ('%02d'):format(h % 12 == 0 and 12 or h % 12) }
end
function F.GetGroundZCoord(c)
    if not c then return nil end
    local ok, z = GetGroundZFor_3dCoord(c.x, c.y, c.z, false)
    return ok and vector3(c.x, c.y, z) or c
end
function F.GetGroundHash(e)
    local c = GetEntityCoords(e)
    local ray = StartShapeTestCapsule(c.x, c.y, c.z + 4.0, c.x, c.y, c.z - 2.0, 1.0, 1, e, 7)
    local _, hit, at, normal, material, entity = GetShapeTestResultIncludingMaterial(ray)
    return material, entity, at, normal, hit
end

function F.StartParticleAtCoord(dict, name, looped, c, rot, scale, alpha, color, duration)
    c, rot, scale = c or GetEntityCoords(PlayerPedId()), rot or vector3(0, 0, 0), (scale or 1.0) + 0.0
    if not NX.loadPtfx(dict) then return end
    UseParticleFxAssetNextCall(dict)
    SetPtfxAssetNextCall(dict)
    if looped then
        local p = StartParticleFxLoopedAtCoord(name, c.x, c.y, c.z, rot.x, rot.y, rot.z, scale, false, false, false, false)
        if color then SetParticleFxLoopedColour(p, color.r, color.g, color.b, false) end
        SetParticleFxLoopedAlpha(p, (alpha or 10.0) + 0.0)
        if duration then SetTimeout(duration, function() StopParticleFxLooped(p, false) end) end
        return p
    end
    SetParticleFxNonLoopedAlpha((alpha or 10.0) + 0.0)
    if color then SetParticleFxNonLoopedColour(color.r, color.g, color.b) end
    StartParticleFxNonLoopedAtCoord(name, c.x, c.y, c.z, rot.x, rot.y, rot.z, scale, false, false, false)
end
function F.StartParticleOnEntity(dict, name, looped, e, bone, off, rot, scale, alpha, color, evolution, duration)
    off, rot, scale = off or vector3(0, 0, 0), rot or vector3(0, 0, 0), (scale or 1.0) + 0.0
    if not NX.loadPtfx(dict) then return end
    UseParticleFxAssetNextCall(dict)
    local i = bone and (IsEntityAPed(e) and GetPedBoneIndex(e, bone) or GetEntityBoneIndexByName(e, bone))
    if looped then
        local p = i and StartParticleFxLoopedOnEntityBone(name, e, off.x, off.y, off.z, rot.x, rot.y, rot.z, i, scale, false, false, false) or StartParticleFxLoopedOnEntity(name, e, off.x, off.y, off.z, rot.x, rot.y, rot.z, scale, false, false, false)
        if evolution then SetParticleFxLoopedEvolution(p, evolution.name, evolution.amount, false) end
        if color then SetParticleFxLoopedColour(p, color.r, color.g, color.b, false) end
        if alpha then SetParticleFxLoopedAlpha(p, alpha + 0.0) end
        if duration then SetTimeout(duration, function() StopParticleFxLooped(p, false) end) end
        return p
    end
    if color then SetParticleFxNonLoopedColour(color.r, color.g, color.b) end
    if alpha then SetParticleFxNonLoopedAlpha(alpha + 0.0) end
    if i and IsEntityAPed(e) then StartParticleFxNonLoopedOnPedBone(name, e, off.x, off.y, off.z, rot.x, rot.y, rot.z, i, scale, false, false, false) else StartParticleFxNonLoopedOnEntity(name, e, off.x, off.y, off.z, rot.x, rot.y, rot.z, scale, false, false, false) end
end

-- Ogni funzione e' anche un export: exports['qb-core']:Notify('testo')
for name, f in pairs(F) do if name ~= 'DrawText' then exports(name, f) end end
F.SetMethod = function(n, f) QBCore.Functions[n] = f return true, 'success' end
exports('SetMethod', F.SetMethod)
exports('SetField', function(n, v) QBCore[n] = v return true, 'success' end)
