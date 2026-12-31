-- Animazioni di cibo e bevande: il server manda il nome dell'oggetto dopo un consumo riuscito.
-- Stesse animazioni e posizioni del vecchio inventario RP (FeverInventoryRp): il prop e' locale al giocatore.
local EAT = { dict = 'mp_player_inteat@burger', clip = 'mp_player_int_eat_burger', durata = 4500, prop = nil,
    pos = { 0.02, 0.02, -0.02, 0.0, 0.0, 0.0 } }
local BOTTLE = { dict = 'mp_player_intdrink', clip = 'loop_bottle', durata = 4000, prop = 'prop_ld_flow_bottle',
    pos = { 0.03, 0.03, 0.02, 0.0, 0.0, -1.5 } }
local CAN = { dict = 'mp_player_intdrink', clip = 'loop_bottle', durata = 4000, prop = 'prop_ecola_can',
    pos = { 0.01, 0.01, 0.06, 5.0, 5.0, -180.5 } }

local function copia(base, prop, pos)
    return { dict = base.dict, clip = base.clip, durata = base.durata, prop = prop, pos = pos or base.pos }
end

local CONSUMI = {
    -- cibo
    bread = copia(EAT, 'prop_cs_burger_01'),
    snack = copia(EAT, 'prop_food_bs_chips'),
    cookie_classic = copia(EAT, 'prop_amb_donut'),
    cookie_choco = copia(EAT, 'prop_amb_donut'),
    cookie_butter = copia(EAT, 'prop_amb_donut'),
    cookie_burnt = copia(EAT, 'prop_amb_donut'),
    -- bevande base
    water = copia(BOTTLE, 'prop_ld_flow_bottle'),
    coffee = copia(CAN, 'p_amb_coffeecup_01'),
    soda = copia(CAN, 'prop_ecola_can'),
    energy_drink = copia(CAN, 'prop_energy_drink'),
    -- Cyber Bar NEXO 6 (prop della mappa, rietichettati NEXO 6)
    nexo_lager = copia(BOTTLE, 'boisson_patoche'),
    nexo_classic = copia(BOTTLE, 'boisson_duff'),
    nexo_ipa = copia(BOTTLE, 'boisson_dvr'),
    nexo_sunrise = copia(BOTTLE, 'boisson_dbz'),
    nexo_power = copia(BOTTLE, 'boisson_hulk'),
    nexo_ice = copia(BOTTLE, 'boisson_marvel'),
    nexo_milk = copia(BOTTLE, 'boisson_milk'),
    nexo_energy = copia(BOTTLE, 'boisson_onepunch'),
    nexo_juice = copia(BOTTLE, 'boisson_yoshi'),
}

local MANO_SINISTRA, MANO_DESTRA = 60309, 28422 -- PH_L_Hand, PH_R_Hand

--- Posizione e prop cambiati dallo staff dal laboratorio della lobby (editor "Oggetti in mano"). Formato: src/Logic/HandPose.cs
local function posa(item, a)
    local prop, pos, mano = a.prop, a.pos, MANO_SINISTRA
    local cerca = 'u:' .. item .. '='
    for riga in tostring(GlobalState.nexo_mano or ''):gmatch('[^|]+') do
        if riga:sub(1, #cerca) == cerca then
            local v = {}
            for pezzo in (riga:sub(#cerca + 1) .. ';'):gmatch('([^;]*);') do v[#v + 1] = pezzo end
            local n = {}
            for i = 1, 6 do n[i] = tonumber(v[i]) end
            if #n == 6 then
                pos, mano = n, v[7] == 'R' and MANO_DESTRA or MANO_SINISTRA
                if v[8] and v[8] ~= '' then prop = v[8] end
            end
        end
    end
    return prop, pos, mano
end

local FLAG_BUSTO = 49    -- ripeti + solo busto: si puo' camminare
local attivo = false

local function interrotto(ped)
    return ped == 0 or not DoesEntityExist(ped) or IsEntityDead(ped) or IsPedInAnyVehicle(ped, true)
        or IsPedSwimming(ped) or IsPedRagdoll(ped)
end

local function mangia(item)
    local a = CONSUMI[item]
    if not a or attivo then return end
    local ped = PlayerPedId()
    if interrotto(ped) then return end
    attivo = true

    local obj = nil
    local prop, q, mano = posa(item, a)
    if prop then
        local modello = GetHashKey(prop)
        if IsModelInCdimage(modello) then
            RequestModel(modello)
            local scadenza = GetGameTimer() + 1500
            while not HasModelLoaded(modello) and GetGameTimer() < scadenza do Wait(10) end
            if HasModelLoaded(modello) then
                local p = GetEntityCoords(ped)
                obj = CreateObject(modello, p.x, p.y, p.z, false, false, false)
                SetEntityCollision(obj, false, false)
                AttachEntityToEntity(obj, ped, GetPedBoneIndex(ped, mano), q[1] + 0.0, q[2] + 0.0, q[3] + 0.0, q[4] + 0.0, q[5] + 0.0, q[6] + 0.0, true, true, false, true, 1, true)
            end
            SetModelAsNoLongerNeeded(modello)
        end
    end

    RequestAnimDict(a.dict)
    local scadenza = GetGameTimer() + 1500
    while not HasAnimDictLoaded(a.dict) and GetGameTimer() < scadenza do Wait(10) end
    if not HasAnimDictLoaded(a.dict) or interrotto(ped) then
        if obj and DoesEntityExist(obj) then DeleteEntity(obj) end
        attivo = false
        return
    end

    SetCurrentPedWeapon(ped, GetHashKey('WEAPON_UNARMED'), true)
    TaskPlayAnim(ped, a.dict, a.clip, 4.0, -4.0, -1, FLAG_BUSTO, 0.0, false, false, false)
    local inizio = GetGameTimer()
    Wait(600)
    while GetGameTimer() - inizio < a.durata do
        ped = PlayerPedId()
        if interrotto(ped) then break end
        if not IsEntityPlayingAnim(ped, a.dict, a.clip, 3) then break end
        Wait(0)
    end

    ped = PlayerPedId()
    if DoesEntityExist(ped) then StopAnimTask(ped, a.dict, a.clip, 2.0) end
    if obj and DoesEntityExist(obj) then DeleteEntity(obj) end
    RemoveAnimDict(a.dict)
    attivo = false
end

RegisterNetEvent('ench_core:client:consumed')
AddEventHandler('ench_core:client:consumed', function(item)
    if CONSUMI[item] then CreateThread(function() mangia(item) end) end
end)
