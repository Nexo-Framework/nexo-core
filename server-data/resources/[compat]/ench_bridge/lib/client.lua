-- Funzioni di gioco comuni ai ponti ESX e QBCore: entita' vicine, modelli, veicoli, avvisi, barra di avanzamento.
NX = NX or {}

function NX.notify(text, kind) TriggerEvent('ench_nui:client:push', NX.notice(text, kind)) end

local function wait(ready, ask, ms)
    if ready() then return true end
    local limit = GetGameTimer() + (ms or 10000)
    ask()
    while not ready() do
        if GetGameTimer() > limit then return false end
        Wait(0)
    end
    return true
end

function NX.hash(m) return type(m) == 'number' and m or joaat(m) end
function NX.loadModel(m, ms)
    m = NX.hash(m)
    if not IsModelInCdimage(m) then return false end
    return wait(function() return HasModelLoaded(m) end, function() RequestModel(m) end, ms)
end
function NX.loadAnim(d, ms) return DoesAnimDictExist(d) and wait(function() return HasAnimDictLoaded(d) end, function() RequestAnimDict(d) end, ms) end
function NX.loadSet(s, ms) return wait(function() return HasAnimSetLoaded(s) end, function() RequestAnimSet(s) end, ms) end
function NX.loadPtfx(d, ms) return wait(function() return HasNamedPtfxAssetLoaded(d) end, function() RequestNamedPtfxAsset(d) end, ms) end
function NX.loadTexture(d, ms) return wait(function() return HasStreamedTextureDictLoaded(d) end, function() RequestStreamedTextureDict(d, true) end, ms) end
function NX.loadWeapon(w, ms) w = NX.hash(w) return wait(function() return HasWeaponAssetLoaded(w) end, function() RequestWeaponAsset(w, 31, 0) end, ms) end

function NX.vec(c)
    if not c then return GetEntityCoords(PlayerPedId()) end
    return vector3(c.x + 0.0, c.y + 0.0, c.z + 0.0)
end

--- Il piu' vicino di un elenco. keep(e) decide chi vale.
function NX.closest(list, coords, keep)
    coords = NX.vec(coords)
    local best, dist = -1, -1
    for _, e in ipairs(list) do
        if not keep or keep(e) then
            local d = #(GetEntityCoords(e) - coords)
            if dist == -1 or d < dist then best, dist = e, d end
        end
    end
    return best, dist
end

--- Giocatori visibili, esclusi noi: elenco di { id del client, distanza }.
function NX.players(coords, radius)
    coords = NX.vec(coords)
    local out, me = {}, PlayerId()
    for _, p in ipairs(GetActivePlayers()) do
        local d = #(GetEntityCoords(GetPlayerPed(p)) - coords)
        if p ~= me and (not radius or d <= radius) then out[#out + 1] = { p, d } end
    end
    table.sort(out, function(a, b) return a[2] < b[2] end)
    return out
end

function NX.plate(veh) return veh and veh ~= 0 and DoesEntityExist(veh) and NX.trim(GetVehicleNumberPlateText(veh)) or nil end

function NX.spawnVehicle(model, coords, heading, networked)
    if not NX.loadModel(model) then return nil end
    local veh = CreateVehicle(NX.hash(model), coords.x + 0.0, coords.y + 0.0, coords.z + 0.0, (heading or coords.w or coords.h or coords.heading or 0) + 0.0, networked ~= false, false)
    if veh == 0 then return nil end
    if networked ~= false then
        local id = NetworkGetNetworkIdFromEntity(veh)
        SetNetworkIdCanMigrate(id, true)
        SetEntityAsMissionEntity(veh, true, true)
    end
    SetVehicleHasBeenOwnedByPlayer(veh, true)
    SetVehicleNeedsToBeHotwired(veh, false)
    SetVehRadioStation(veh, 'OFF')
    SetModelAsNoLongerNeeded(NX.hash(model))
    local limit = GetGameTimer() + 3000
    RequestCollisionAtCoord(coords.x, coords.y, coords.z)
    while not HasCollisionLoadedAroundEntity(veh) and GetGameTimer() < limit do Wait(0) end
    return veh
end

function NX.delete(e)
    if not e or e == 0 or not DoesEntityExist(e) then return end
    local limit = GetGameTimer() + 1000
    while not NetworkHasControlOfEntity(e) and GetGameTimer() < limit do NetworkRequestControlOfEntity(e) Wait(0) end
    SetEntityAsMissionEntity(e, true, true)
    DeleteEntity(e)
end

-- ------------------------------------------------------------------ aspetto dei veicoli
-- Stessi nomi di campo usati da ESX, QBCore e ox_lib: cosi' un'auto salvata da uno script si carica con un altro.
local MODS = { modSpoilers = 0, modFrontBumper = 1, modRearBumper = 2, modSideSkirt = 3, modExhaust = 4, modFrame = 5, modGrille = 6, modHood = 7, modFender = 8, modRightFender = 9, modRoof = 10, modEngine = 11, modBrakes = 12, modTransmission = 13, modHorns = 14, modSuspension = 15, modArmor = 16, modFrontWheels = 23, modBackWheels = 24, modPlateHolder = 25, modVanityPlate = 26, modTrimA = 27, modOrnaments = 28, modDashboard = 29, modDial = 30, modDoorSpeaker = 31, modSeats = 32, modSteeringWheel = 33, modShifterLeavers = 34, modAPlate = 35, modSpeakers = 36, modTrunk = 37, modHydrolic = 38, modEngineBlock = 39, modAirFilter = 40, modStruts = 41, modArchCover = 42, modAerials = 43, modTrimB = 44, modTank = 45, modWindows = 46, modLightbar = 49 }
local TOGGLES = { modTurbo = 18, modSmokeEnabled = 20, modXenon = 22 }

function NX.getProps(veh)
    if not veh or not DoesEntityExist(veh) then return nil end
    local c1, c2 = GetVehicleColours(veh)
    local pearl, wheel = GetVehicleExtraColours(veh)
    if GetIsVehiclePrimaryColourCustom(veh) then c1 = { GetVehicleCustomPrimaryColour(veh) } end
    if GetIsVehicleSecondaryColourCustom(veh) then c2 = { GetVehicleCustomSecondaryColour(veh) } end
    local extras, windows, doors, tyres = {}, {}, {}, {}
    for i = 1, 15 do if DoesExtraExist(veh, i) then extras[tostring(i)] = IsVehicleExtraTurnedOn(veh, i) and true or false end end
    for i = 0, 7 do windows[tostring(i)] = not IsVehicleWindowIntact(veh, i) end
    for i = 0, GetNumberOfVehicleDoors(veh) do doors[tostring(i)] = IsVehicleDoorDamaged(veh, i) and true or false end
    for i = 0, 7 do if IsVehicleTyreBurst(veh, i, false) then tyres[tostring(i)] = IsVehicleTyreBurst(veh, i, true) and 2 or 1 end end
    local neon = {}
    for i = 0, 3 do neon[i + 1] = IsVehicleNeonLightEnabled(veh, i) and true or false end
    local p = {
        model = GetEntityModel(veh), plate = NX.plate(veh), plateIndex = GetVehicleNumberPlateTextIndex(veh),
        bodyHealth = NX.round(GetVehicleBodyHealth(veh), 1), engineHealth = NX.round(GetVehicleEngineHealth(veh), 1), tankHealth = NX.round(GetVehiclePetrolTankHealth(veh), 1),
        fuelLevel = NX.round(GetVehicleFuelLevel(veh), 1), oilLevel = NX.round(GetVehicleOilLevel(veh), 1), dirtLevel = NX.round(GetVehicleDirtLevel(veh), 1),
        color1 = c1, color2 = c2, pearlescentColor = pearl, wheelColor = wheel, interiorColor = GetVehicleInteriorColour(veh), dashboardColor = GetVehicleDashboardColour(veh),
        wheels = GetVehicleWheelType(veh), windowTint = GetVehicleWindowTint(veh), xenonColor = GetVehicleXenonLightsColor(veh),
        neonEnabled = neon, neonColor = { GetVehicleNeonLightsColour(veh) }, tyreSmokeColor = { GetVehicleTyreSmokeColor(veh) },
        extras = extras, windowsBroken = windows, doorsBroken = doors, tyreBurst = tyres, modLivery = GetVehicleMod(veh, 48),
        modCustomTiresF = GetVehicleModVariation(veh, 23) and true or false, modCustomTiresR = GetVehicleModVariation(veh, 24) and true or false, bulletProofTyres = not GetVehicleTyresCanBurst(veh),
    }
    if p.modLivery == -1 then p.modLivery = GetVehicleLivery(veh) end
    for name, i in pairs(MODS) do p[name] = GetVehicleMod(veh, i) end
    for name, i in pairs(TOGGLES) do p[name] = IsToggleModOn(veh, i) and true or false end
    return p
end

function NX.setProps(veh, p)
    if not veh or not DoesEntityExist(veh) or type(p) ~= 'table' then return false end
    local yes = function(v) return v == true or v == 1 end
    SetVehicleModKit(veh, 0)
    if p.plate then SetVehicleNumberPlateText(veh, p.plate) end
    if p.plateIndex then SetVehicleNumberPlateTextIndex(veh, p.plateIndex) end
    if p.bodyHealth then SetVehicleBodyHealth(veh, p.bodyHealth + 0.0) end
    if p.engineHealth then SetVehicleEngineHealth(veh, p.engineHealth + 0.0) end
    if p.tankHealth then SetVehiclePetrolTankHealth(veh, p.tankHealth + 0.0) end
    if p.fuelLevel then SetVehicleFuelLevel(veh, p.fuelLevel + 0.0) end
    if p.oilLevel then SetVehicleOilLevel(veh, p.oilLevel + 0.0) end
    if p.dirtLevel then SetVehicleDirtLevel(veh, p.dirtLevel + 0.0) end
    local c1, c2 = GetVehicleColours(veh)
    local pearl, wheel = GetVehicleExtraColours(veh)
    if p.customPrimaryColor then SetVehicleCustomPrimaryColour(veh, table.unpack(p.customPrimaryColor)) end
    if p.customSecondaryColor then SetVehicleCustomSecondaryColour(veh, table.unpack(p.customSecondaryColor)) end
    if type(p.color1) == 'number' then ClearVehicleCustomPrimaryColour(veh) SetVehicleColours(veh, p.color1, type(p.color2) == 'number' and p.color2 or c2)
    elseif type(p.color1) == 'table' then SetVehicleCustomPrimaryColour(veh, p.color1[1], p.color1[2], p.color1[3]) end
    if type(p.color2) == 'number' then ClearVehicleCustomSecondaryColour(veh) SetVehicleColours(veh, type(p.color1) == 'number' and p.color1 or c1, p.color2)
    elseif type(p.color2) == 'table' then SetVehicleCustomSecondaryColour(veh, p.color2[1], p.color2[2], p.color2[3]) end
    if p.pearlescentColor or p.wheelColor then SetVehicleExtraColours(veh, p.pearlescentColor or pearl, p.wheelColor or wheel) end
    if p.interiorColor then SetVehicleInteriorColor(veh, p.interiorColor) end
    if p.dashboardColor then SetVehicleDashboardColor(veh, p.dashboardColor) end
    if p.wheels then SetVehicleWheelType(veh, p.wheels) end
    if p.windowTint then SetVehicleWindowTint(veh, p.windowTint) end
    if p.neonEnabled then for i = 0, 3 do SetVehicleNeonLightEnabled(veh, i, yes(p.neonEnabled[i + 1])) end end
    if p.neonColor then SetVehicleNeonLightsColour(veh, p.neonColor[1], p.neonColor[2], p.neonColor[3]) end
    for name, i in pairs(TOGGLES) do if p[name] ~= nil then ToggleVehicleMod(veh, i, yes(p[name])) end end
    if p.xenonColor then SetVehicleXenonLightsColor(veh, p.xenonColor) end
    if p.tyreSmokeColor then SetVehicleTyreSmokeColor(veh, p.tyreSmokeColor[1], p.tyreSmokeColor[2], p.tyreSmokeColor[3]) end
    for name, i in pairs(MODS) do
        if p[name] then SetVehicleMod(veh, i, p[name], i == 23 and yes(p.modCustomTiresF) or i == 24 and yes(p.modCustomTiresR) or false) end
    end
    if p.modLivery then SetVehicleMod(veh, 48, p.modLivery, false) SetVehicleLivery(veh, p.modLivery) end
    for i, on in pairs(p.extras or {}) do SetVehicleExtra(veh, tonumber(i), not yes(on)) end -- 0 = acceso: il gioco ragiona al contrario
    for i, broken in pairs(p.windowsBroken or {}) do if yes(broken) then RemoveVehicleWindow(veh, tonumber(i)) end end
    for i, broken in pairs(p.doorsBroken or {}) do if yes(broken) then SetVehicleDoorBroken(veh, tonumber(i), true) end end
    for i, state in pairs(p.tyreBurst or {}) do if state then SetVehicleTyreBurst(veh, tonumber(i), state == 2, 1000.0) end end
    if p.bulletProofTyres ~= nil then SetVehicleTyresCanBurst(veh, not p.bulletProofTyres) end
    return true
end

-- ------------------------------------------------------------------ scritte e barra di avanzamento, disegnate dal gioco (nessuna pagina web in piu')
function NX.text2d(x, y, scale, text, r, g, b, a)
    SetTextFont(4) SetTextScale(scale, scale) SetTextColour(r or 255, g or 255, b or 255, a or 230) SetTextCentre(true) SetTextOutline()
    BeginTextCommandDisplayText('STRING') AddTextComponentSubstringPlayerName(text) EndTextCommandDisplayText(x, y)
end

local hint
function NX.showText(text)
    local running = hint ~= nil
    hint = NX.plain(text)
    if running then return end
    CreateThread(function() while hint do NX.text2d(0.5, 0.9, 0.42, hint) Wait(0) end end)
end
function NX.hideText() hint = nil end

local busy, stop = false, false
function NX.busy() return busy end
function NX.cancelProgress() stop = true end

local function attach(ped, prop)
    if type(prop) ~= 'table' or not prop.model or not NX.loadModel(prop.model, 5000) then return nil end
    local c, r = prop.coords or prop.pos or {}, prop.rotation or prop.rot or {}
    local o = CreateObject(NX.hash(prop.model), GetEntityCoords(ped), true, true, false)
    AttachEntityToEntity(o, ped, GetPedBoneIndex(ped, prop.bone or 60309), c.x or 0.0, c.y or 0.0, c.z or 0.0, r.x or 0.0, r.y or 0.0, r.z or 0.0, true, true, false, true, 0, true)
    return o
end

--- o = { label, duration, dead, cancel, disable = {movement, car, combat, mouse}, anim = {dict, clip, flags, scenario}, props = {..} }. Vera se finita.
function NX.progress(o)
    if busy then return false end
    busy, stop = true, false
    local ped, start = PlayerPedId(), GetGameTimer()
    local a, props = o.anim or {}, {}
    if a.scenario then TaskStartScenarioInPlace(ped, a.scenario, 0, true)
    elseif a.dict and a.clip and NX.loadAnim(a.dict, 5000) then TaskPlayAnim(ped, a.dict, a.clip, 3.0, 3.0, -1, a.flags or 1, 0, false, false, false) end
    for _, p in ipairs(o.props or {}) do props[#props + 1] = attach(ped, p) end
    local d, done = o.disable or {}, false
    while true do
        local t = (GetGameTimer() - start) / math.max(1, o.duration)
        if t >= 1 then done = true break end
        if stop or (not o.dead and IsEntityDead(ped)) then break end
        if o.cancel then
            DisableControlAction(0, 200, true)
            if IsDisabledControlJustPressed(0, 200) or IsControlJustPressed(0, 73) then break end -- ESC o X
        end
        if d.movement then for _, c in ipairs({ 21, 22, 30, 31, 36 }) do DisableControlAction(0, c, true) end end
        if d.car then for _, c in ipairs({ 59, 63, 64, 71, 72, 75 }) do DisableControlAction(0, c, true) end end
        if d.mouse then for _, c in ipairs({ 1, 2, 106 }) do DisableControlAction(0, c, true) end end
        if d.combat then DisablePlayerFiring(PlayerId(), true) for _, c in ipairs({ 24, 25, 37, 44, 140, 141, 142 }) do DisableControlAction(0, c, true) end end
        DrawRect(0.5, 0.93, 0.2, 0.012, 10, 14, 24, 200)
        DrawRect(0.4 + 0.1 * t, 0.93, 0.2 * t, 0.012, 56, 189, 248, 230)
        NX.text2d(0.5, 0.895, 0.36, NX.plain(o.label) .. (o.cancel and NX.t('  [X per annullare]', '  [X to cancel]') or ''))
        Wait(0)
    end
    if a.scenario then ClearPedTasks(ped) elseif a.dict and a.clip then StopAnimTask(ped, a.dict, a.clip, 1.0) end
    for _, p in ipairs(props) do DeleteEntity(p) end
    busy = false
    return done
end

--- Tasto della tastiera assegnato a un comando, da mostrare nei suggerimenti.
function NX.commandKey(name)
    local h = joaat('+' .. name)
    return ('~INPUT_%s~'):format((('%08X'):format(h & 0xffffffff)))
end
