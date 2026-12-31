-- Quando un personaggio muore, ogni gioco ne mette una copia solo sua al posto dell'originale. Il server toglie l'originale
-- dopo pochi secondi come prima; la copia resta a terra e non passa dalla rete.
-- EN: when an NPC dies each client swaps it for a local copy; the server still removes the real one, the copy stays.
local vivi, nascosti, corpi = {}, {}, {}

local function togli(i)
    local ped = corpi[i]
    if DoesEntityExist(ped) then DeleteEntity(ped) end
    table.remove(corpi, i)
end

local function pulisci()
    for i = #corpi, 1, -1 do togli(i) end
    for ped in pairs(nascosti) do if DoesEntityExist(ped) then ResetEntityAlpha(ped) end end
    vivi, nascosti = {}, {}
end

--- Fa posto: prima il piu' vecchio che non si vede, altrimenti il piu' vecchio.
local function posto()
    while #corpi >= Config.massimo do
        local quale = 1
        for i, ped in ipairs(corpi) do if not IsEntityOnScreen(ped) then quale = i break end end
        togli(quale)
    end
end

local function nascondi(ped)
    SetEntityAlpha(ped, 0, false)
    local arma = GetCurrentPedWeaponEntityIndex(ped)
    if arma ~= 0 and DoesEntityExist(arma) then SetEntityAlpha(arma, 0, false) end
end

local function caduto(ped)
    posto()
    local p, v = GetEntityCoords(ped), GetEntityVelocity(ped)
    local copia = ClonePed(ped, false, false, true)
    if copia == 0 or not DoesEntityExist(copia) then return end -- resta l'originale, finche' il server non lo toglie
    corpi[#corpi + 1] = copia
    SetEntityAsMissionEntity(copia, true, true)
    ResetEntityAlpha(copia)
    SetEntityNoCollisionEntity(copia, ped, false)
    SetEntityCoordsNoOffset(copia, p.x, p.y, p.z, false, false, false)
    SetEntityHeading(copia, GetEntityHeading(ped))
    SetBlockingOfNonTemporaryEvents(copia, true)
    SetPedConfigFlag(copia, 281, true) -- non si contorce a terra
    DisablePedPainAudio(copia, true)
    StopPedSpeaking(copia, true)
    SetPedDropsWeaponsWhenDead(copia, false)
    RemoveAllPedWeapons(copia, true)
    if IsPedHuman(copia) then ApplyPedDamagePack(copia, 'BigHitByVehicle', 0.0, 9.0) end
    SetPedToRagdoll(copia, 5000, 5000, 0, false, false, false)
    SetEntityVelocity(copia, v.x, v.y, v.z)
    SetEntityHealth(copia, 0)
    nascosti[ped] = true
    nascondi(ped)
end

--- Solo i personaggi della modalita' (in rete, non giocatori) visti vivi: chi entra dopo non raddoppia i corpi gia' a terra.
local function cerca()
    for _, ped in ipairs(GetGamePool('CPed')) do
        if not vivi[ped] and not nascosti[ped] and not IsPedAPlayer(ped) and NetworkGetEntityIsNetworked(ped) and not IsEntityDead(ped) then
            vivi[ped] = true
        end
    end
    local qui = GetEntityCoords(PlayerPedId())
    for i = #corpi, 1, -1 do
        if not DoesEntityExist(corpi[i]) or #(GetEntityCoords(corpi[i]) - qui) > Config.distanza then togli(i) end
    end
end

CreateThread(function()
    local attivo, prossimo = false, 0
    while true do
        local adesso = Config.modalita[LocalPlayer.state.gamemode] == true
        if adesso ~= attivo then
            attivo = adesso
            pulisci()
        end
        if not attivo then
            Wait(1000)
        else
            local ora = GetGameTimer()
            if ora >= prossimo then prossimo = ora + 400 cerca() end
            for ped in pairs(nascosti) do if DoesEntityExist(ped) then nascondi(ped) else nascosti[ped] = nil end end
            local morti = {}
            for ped in pairs(vivi) do
                if not DoesEntityExist(ped) then vivi[ped] = nil
                elseif IsEntityDead(ped) then vivi[ped] = nil morti[#morti + 1] = ped end
            end
            for _, ped in ipairs(morti) do caduto(ped) end
            Wait(0)
        end
    end
end)

AddEventHandler('onClientResourceStop', function(nome) if nome == GetCurrentResourceName() then pulisci() end end)
