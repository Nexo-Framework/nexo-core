-- Mirino spento nel PvP e lettura dei valori del gioco per il controllo delle mod (server.lua).
local RETICOLO, CECCHINI = 14, GetHashKey('GROUP_SNIPER')
local pvp = {}
for _, m in ipairs(Modalita) do pvp[m] = true end
local spento = false

local function yes(v) return v == true or v == 1 end

-- ------------------------------------------------------------------ mirino
--- Il mirino personale lo disegna ench_nui: qui gli si dice solo di non mostrarlo.
local function spegni(si)
    if si == spento then return end
    spento = si
    TriggerEvent('ench_nui:client:aimOff', si)
    if not si then return end
    CreateThread(function()
        while spento do
            -- L'ottica dei fucili di precisione e' lo stesso elemento del mirino: mentre si guarda dentro resta.
            local ottica = yes(IsFirstPersonAimCamActive()) and GetWeapontypeGroup(GetSelectedPedWeapon(PlayerPedId())) == CECCHINI
            if not ottica then HideHudComponentThisFrame(RETICOLO) end
            Wait(0)
        end
    end)
end

AddEventHandler('onClientResourceStart', function(nome)
    if nome == 'ench_nui' and spento then SetTimeout(1000, function() TriggerEvent('ench_nui:client:aimOff', spento) end) end
end)

CreateThread(function()
    while true do
        local s = LocalPlayer.state
        spegni(pvp[s.gamemode] == true and s.pvpmirino == false)
        Wait(300)
    end
end)

AddEventHandler('onClientResourceStop', function(nome)
    if nome == GetCurrentResourceName() then spegni(false) end
end)

-- ------------------------------------------------------------------ rinculo
local fermo, scosse = {}, {} -- modalita' senza rinculo; arma -> rinculo del gioco, da rimettere all'uscita
for _, m in ipairs(SenzaRinculo or {}) do fermo[m] = true end

local function ridaiRinculo()
    for arma, valore in pairs(scosse) do SetWeaponRecoilShakeAmplitude(arma, valore) end
    scosse = {}
end

--- Si toglie all'arma che si ha in mano: vale per qualunque arma data dalla modalita'.
CreateThread(function()
    while true do
        if fermo[LocalPlayer.state.gamemode] then
            local arma = GetSelectedPedWeapon(PlayerPedId())
            if scosse[arma] == nil and yes(IsWeaponValid(arma)) then
                local valore = GetWeaponRecoilShakeAmplitude(arma)
                if valore and valore > 0 then
                    scosse[arma] = valore + 0.0
                    SetWeaponRecoilShakeAmplitude(arma, 0.0)
                end
            end
            Wait(100)
        else
            if next(scosse) then ridaiRinculo() end
            Wait(300)
        end
    end
end)

AddEventHandler('onClientResourceStop', function(nome)
    if nome == GetCurrentResourceName() then ridaiRinculo() end
end)

-- ------------------------------------------------------------------ velocita' a piedi
local SCATTO, CAPRIOLA = 21, 3 -- comando MAIUSC; compito di GTA della capriola in combattimento

--- In aria, caduti a terra o con uno script che muove il corpo non si tocca niente: li' la velocita' e' giusta.
local function normale(ped)
    return not yes(IsPedInAnyVehicle(ped, false)) and not yes(IsPedRagdoll(ped)) and not yes(IsPedFalling(ped))
        and not yes(IsPedJumping(ped)) and not yes(IsEntityInAir(ped)) and not yes(IsEntityDead(ped)) and not yes(IsEntityAttached(ped))
end

local function limita()
    local modo, leggi = nil, 0 -- lo stato del giocatore costa: tre volte al secondo, non a ogni fotogramma
    local miraDa, senzaScatto, picco, avviso = nil, 0, 0.0, 0
    while true do
        if GetGameTimer() >= leggi then modo, leggi = LocalPlayer.state.gamemode, GetGameTimer() + 300 end
        if not pvp[modo] then
            miraDa = nil
            Wait(500)
        else
            local ped, ora = PlayerPedId(), GetGameTimer()
            local mira = yes(IsPlayerFreeAiming(PlayerId()))
            if mira then
                miraDa = miraDa or ora
            elseif miraDa then
                if ora - miraDa < MiraRapidaMs then senzaScatto = ora + PausaScattoMs end
                miraDa = nil
            end
            if yes(GetIsTaskActive(ped, CAPRIOLA)) then senzaScatto = ora + PausaScattoMs end
            if ora < senzaScatto then DisableControlAction(0, SCATTO, true) end

            -- Il limite della mira parte dopo mezzo secondo: chi arriva di corsa ha il tempo di frenare.
            local massimo = mira and VelocitaMira > 0 and ora - miraDa > 500 and VelocitaMira or VelocitaCorsa
            if massimo > 0 then
                local v = GetEntityVelocity(ped)
                local piano = math.sqrt(v.x * v.x + v.y * v.y)
                if piano > massimo and normale(ped) then
                    local k = massimo / piano
                    SetEntityVelocity(ped, v.x * k, v.y * k, v.z)
                    picco = math.max(picco, piano)
                end
            end
            if picco > 0 and ora > avviso then
                TriggerServerEvent('nexo_regole_pvp:veloce', picco, mira)
                picco, avviso = 0.0, ora + 10000
            end
            Wait(0)
        end
    end
end

CreateThread(limita)

-- ------------------------------------------------------------------ valori del gioco
local function n(v) return ('%.3f'):format(tonumber(v) or 0) end

local function leggiArmi(nomi)
    local t = {}
    for _, nome in ipairs(nomi) do
        local h = GetHashKey(nome)
        if yes(IsWeaponValid(h)) then
            t[nome] = table.concat({ n(GetWeaponDamage(h, 0)), n(GetWeaponTimeBetweenShots(h)), n(GetWeaponRecoilShakeAmplitude(h)), n(GetWeaponAccuracySpread(h)), n(GetWeaponClipSize(h)) }, ' ')
        end
    end
    return t
end

--- Luci e colori del gioco: una somma di controllo per ogni effetto. A pezzi, per non pesare sui fotogrammi.
local function leggiGrafica()
    local t, fatti = {}, 0
    for i = 0, GetTimecycleModifierCount() - 1 do
        local nome = GetTimecycleModifierNameByIndex(i)
        if nome and nome ~= '' then
            local somma = 0
            for k = 0, GetTimecycleModifierVarCount(nome) - 1 do
                local var = GetTimecycleModifierVarNameByIndex(nome, k)
                local ok, a, b = GetTimecycleModifierVar(nome, var)
                if yes(ok) then somma = (somma + GetHashKey(var .. n(a) .. n(b))) & 0xffffffff end -- l'ordine non conta
                fatti = fatti + 1
                if fatti % 60 == 0 then Wait(0) end
            end
            t[nome] = ('%08x'):format(somma)
        end
    end
    return t
end

RegisterNetEvent('nexo_regole_pvp:leggi', function(nomi, grafica)
    CreateThread(function()
        -- Nel PvP ench_danno cambia il danno delle armi: si legge solo fuori.
        while LocalPlayer.state.gamemode == nil or pvp[LocalPlayer.state.gamemode] do Wait(1000) end
        ridaiRinculo() -- il controllo deve leggere i valori veri
        local g = grafica and leggiGrafica() or {}
        TriggerLatentServerEvent('nexo_regole_pvp:impronta', 100000, leggiArmi(nomi), g)
    end)
end)

CreateThread(function()
    while not NetworkIsSessionStarted() do Wait(500) end
    Wait(4000) -- armi ed effetti delle altre risorse devono essere caricati
    TriggerServerEvent('nexo_regole_pvp:pronto')
end)
