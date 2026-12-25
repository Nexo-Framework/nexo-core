-- shared_script '@qbx_core/modules/lib.lua': tabella "qbx" con piccole funzioni di uso comune.
qbx = { string = {}, math = {}, table = {}, array = {}, armsWithoutGloves = { male = {}, female = {} } }
for i = 0, 15 do qbx.armsWithoutGloves.male[i], qbx.armsWithoutGloves.female[i] = true, true end

function qbx.string.trim(s) return (s:gsub('^%s+', ''):gsub('%s+$', '')) end
function qbx.string.capitalize(s) return (s:gsub('^%l', string.upper)) end
function qbx.math.round(n, d) local p = 10 ^ (d or 0) return math.floor(n * p + 0.5) / p end
function qbx.math.isFinite(n) return n == n and n ~= math.huge and n ~= -math.huge end
function qbx.table.size(t) local n = 0 for _ in pairs(t) do n = n + 1 end return n end
function qbx.table.mapBySubfield(t, field)
    local o = {}
    for k, v in pairs(t) do local f = v[field] o[f] = o[f] or {} o[f][k] = v end
    return o
end
function qbx.array.contains(a, x) for _, v in ipairs(a) do if v == x then return true end end return false end

function qbx.getVehiclePlate(veh) if not veh or veh == 0 or not DoesEntityExist(veh) then return end return qbx.string.trim(GetVehicleNumberPlateText(veh)) end
--- 1 = cifra, A = lettera, . = lettera o cifra, ^ = il carattere dopo resta com'e'
function qbx.generateRandomPlate(pattern)
    pattern = pattern or '........'
    local o, i = {}, 1
    local function letter() return string.char(math.random(65, 90)) end
    while i <= #pattern do
        local c = pattern:sub(i, i)
        if c == '^' then i = i + 1 o[#o + 1] = pattern:sub(i, i)
        elseif c == '1' then o[#o + 1] = tostring(math.random(0, 9))
        elseif c == 'A' then o[#o + 1] = letter()
        elseif c == '.' then o[#o + 1] = math.random(2) == 1 and letter() or tostring(math.random(0, 9))
        else o[#o + 1] = c end
        i = i + 1
    end
    return table.concat(o):sub(1, 8)
end
function qbx.getCardinalDirection(e) return ({ 'North', 'West', 'South', 'East' })[math.floor((GetEntityHeading(e) + 45) % 360 / 90) + 1] end

if IsDuplicityVersion() then
    --- { model, spawnSource = ped | coordinate, warp = ped | true, props, bucket } -> netId, veicolo
    function qbx.spawnVehicle(p)
        local at = p.spawnSource
        local isPed = type(at) == 'number'
        local warp = type(p.warp) == 'number' and p.warp or p.warp and isPed and at or nil
        local c = isPed and GetEntityCoords(at) or at
        local heading = isPed and GetEntityHeading(at) or at.w or 0.0
        local model = type(p.model) == 'number' and p.model or joaat(p.model)
        local known = exports.qbx_core:GetVehiclesByHash(model)
        local veh = CreateVehicleServerSetter(model, known and known.type or 'automobile', c.x, c.y, c.z, heading)
        for _ = 1, 200 do if DoesEntityExist(veh) then break end Wait(10) end
        if not DoesEntityExist(veh) then error(GetConvar('ench_lang', 'it'):lower():match('^%s*en') and 'the vehicle was not created' or 'il veicolo non e\' stato creato') end
        if p.bucket then SetEntityRoutingBucket(veh, p.bucket) elseif warp or isPed then SetEntityRoutingBucket(veh, GetEntityRoutingBucket(warp or at)) end
        if warp then for _ = 1, 50 do SetPedIntoVehicle(warp, veh, -1) Wait(50) if GetVehiclePedIsIn(warp, false) == veh then break end end end
        if p.props then
            if p.props.plate then SetVehicleNumberPlateText(veh, p.props.plate) end
            Entity(veh).state:set('ox_lib:setVehicleProperties', p.props, true)
            Entity(veh).state:set('VehicleProperties', p.props, true)
        end
        return NetworkGetNetworkIdFromEntity(veh), veh
    end
    return
end

local function text(p, x, y)
    local scale, c = p.scale or 0.35, p.color or vec4(255, 255, 255, 255)
    SetTextScale(type(scale) == 'number' and scale or scale.x, type(scale) == 'number' and scale or scale.y)
    SetTextFont(p.font or 4)
    SetTextColour(math.floor(c.r or c.x), math.floor(c.g or c.y), math.floor(c.b or c.z), math.floor(c.a or c.w))
    SetTextCentre(true)
    if p.enableOutline ~= false then SetTextOutline() end
    if p.enableDropShadow then SetTextDropShadow() end
    BeginTextCommandDisplayText('STRING')
    AddTextComponentSubstringPlayerName(p.text)
    EndTextCommandDisplayText(x, y)
end
function qbx.drawText2d(p) text(p, p.coords.x, p.coords.y) end
function qbx.drawText3d(p) local on, x, y = World3dToScreen2d(p.coords.x, p.coords.y, p.coords.z) if on then text(p, x, y) end end

function qbx.getEntityAndNetIdFromBagName(bag)
    local net = tonumber((bag:gsub('entity:', '')))
    if not net then return 0, 0 end
    for _ = 1, 100 do if NetworkDoesEntityExistWithNetworkId(net) then return NetworkGetEntityFromNetworkId(net), net end Wait(20) end
    return 0, net
end
function qbx.entityStateHandler(key, cb)
    return AddStateBagChangeHandler(key, '', function(bag, _, value)
        local e, net = qbx.getEntityAndNetIdFromBagName(bag)
        if e ~= 0 then cb(e, net, value, bag) end
    end)
end
function qbx.deleteVehicle(v)
    if not DoesEntityExist(v) then return false end
    SetEntityAsMissionEntity(v, true, true)
    DeleteVehicle(v)
    return not DoesEntityExist(v)
end
function qbx.getVehicleDisplayName(v) return GetLabelText(GetDisplayNameFromVehicleModel(GetEntityModel(v))) end
function qbx.getVehicleMakeName(v) return GetLabelText(GetMakeNameFromVehicleModel(GetEntityModel(v))) end
function qbx.getVehicleModName(v, kind, i) local l = GetModTextLabel(v, kind, i) return l and GetLabelText(l) or '' end
function qbx.getVehicleLiveryName(v, i) local l = GetLiveryName(v, i) return l and GetLabelText(l) or '' end
function qbx.getStreetName(c) local a, b = GetStreetNameAtCoord(c.x, c.y, c.z) return { main = GetStreetNameFromHashKey(a), cross = GetStreetNameFromHashKey(b) } end
function qbx.getZoneName(c) return GetLabelText(GetNameOfZone(c.x, c.y, c.z)) end
function qbx.setVehicleExtra(v, i, on) if DoesExtraExist(v, i) then SetVehicleExtra(v, i, not on) end end
function qbx.resetVehicleExtras(v) for i = 1, 20 do qbx.setVehicleExtra(v, i, false) end end
function qbx.setVehicleExtras(v, list) qbx.resetVehicleExtras(v) for i, on in pairs(list) do qbx.setVehicleExtra(v, i, on) end end
function qbx.isWearingGloves()
    local ped = PlayerPedId()
    local t = GetEntityModel(ped) == joaat('mp_m_freemode_01') and qbx.armsWithoutGloves.male or qbx.armsWithoutGloves.female
    return not t[GetPedDrawableVariation(ped, 3)]
end
function qbx.isWearingDuffelbag() local d = GetPedDrawableVariation(PlayerPedId(), 5) return d >= 40 and d <= 45 end
function qbx.loadAudioBank(name, ms)
    local limit = GetGameTimer() + (ms or 500)
    while not RequestScriptAudioBank(name, false) do if GetGameTimer() > limit then error((GetConvar('ench_lang', 'it'):lower():match('^%s*en') and 'audio bank not found: ' or 'banco audio non trovato: ') .. name) end Wait(0) end
    return name
end
function qbx.playAudio(p)
    local id = GetSoundId()
    local s = p.audioSource
    if type(s) == 'number' then PlaySoundFromEntity(id, p.audioName, s, p.audioRef or '', false, 0)
    elseif s then PlaySoundFromCoord(id, p.audioName, s.x, s.y, s.z, p.audioRef or '', false, math.floor(p.range or 5), false)
    else PlaySoundFrontend(id, p.audioName, p.audioRef or '', true) end
    if p.returnSoundId then return id end
    ReleaseSoundId(id)
end
