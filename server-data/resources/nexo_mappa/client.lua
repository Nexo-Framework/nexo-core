-- Tasto M: tablet in mano e pagina ui/ (sorgente in web/mappa). Con la mappa aperta manda posizione, segnaposto e segnali della modalita'.
-- EN: M key opens the tablet page; while open it is fed position, waypoint and the mode's live signals.
local EN = GetConvar('ench_lang', 'it') == 'en'
local aperta, chiede = false, false
local luoghi, versione, mandati = nil, -1, -1
local emergenze, ente, menu = {}, nil, nil
local gang, attese, prossima = {}, {}, 0
local oggetto, gira, scherm = nil, 0, false
local blips = {}

local function yes(v) return v == true or v == 1 end
local function modo() return LocalPlayer.state.gamemode or 'lobby' end
local function rgb(c) local r, g, b = tostring(c):match('^#(%x%x)(%x%x)(%x%x)$') if r then return tonumber(r, 16), tonumber(g, 16), tonumber(b, 16) end end

-- ------------------------------------------------------------------ tablet
--- Sul tablet di GTA lo schermo e' la texture bianca e la scocca quella verde: diventano la mappa Nexo e un grigio scuro.
--- EN: GTA's tablet uses the white texture as screen and the green one as body; both are replaced.
local function schermo()
    if scherm then return end
    scherm = true
    local t = CreateRuntimeTxd('nexo_mappa_tablet')
    CreateRuntimeTextureFromImage(t, 'schermo', 'ui/tablet-schermo.png')
    CreateRuntimeTextureFromImage(t, 'scocca', 'ui/tablet-scocca.png')
    AddReplaceTexture('prop_cs_tablet', 'prop_base_white_fullb', 'nexo_mappa_tablet', 'schermo')
    AddReplaceTexture('prop_cs_tablet', 'prop_green_glass3_a', 'nexo_mappa_tablet', 'scocca')
end

local function posa()
    gira = gira + 1
    local T, ped = Config.Tablet, PlayerPedId()
    if yes(IsEntityPlayingAnim(ped, T.diz, T.clip, 3)) then StopAnimTask(ped, T.diz, T.clip, 3.0) end
    if oggetto then if DoesEntityExist(oggetto) then DeleteEntity(oggetto) end oggetto = nil end
end

local function prendi()
    local T, ped = Config.Tablet, PlayerPedId()
    if yes(IsPedInAnyVehicle(ped, true)) or yes(IsPedSwimming(ped)) or yes(IsPedFalling(ped)) or yes(IsPedRagdoll(ped)) or yes(IsPedClimbing(ped)) or yes(IsEntityAttached(ped)) then return end
    gira = gira + 1
    local mio, h, fine = gira, GetHashKey(T.modello), GetGameTimer() + 2000
    CreateThread(function()
        RequestModel(h) RequestAnimDict(T.diz)
        while not (yes(HasModelLoaded(h)) and yes(HasAnimDictLoaded(T.diz))) do
            if GetGameTimer() > fine or mio ~= gira then return end
            Wait(0)
        end
        if mio ~= gira or not aperta then return end
        schermo()
        local p = GetEntityCoords(ped)
        local o = CreateObject(h, p.x, p.y, p.z, false, false, false)
        SetModelAsNoLongerNeeded(h)
        if o == 0 then return end
        oggetto = o
        SetEntityCollision(o, false, false)
        AttachEntityToEntity(o, ped, GetPedBoneIndex(ped, T.osso), T.pos[1], T.pos[2], T.pos[3], T.rot[1], T.rot[2], T.rot[3], true, true, false, true, 1, true)
        TaskPlayAnim(ped, T.diz, T.clip, 3.0, 3.0, -1, 49, 0.0, false, false, false)
        RemoveAnimDict(T.diz)
    end)
end

-- ------------------------------------------------------------------ dati vivi
local segnali, letti = {}, -1e9
--- Simboli che la modalita' ha messo sulla mappa di GTA (checkpoint, casse, avversari segnalati): si leggono ogni 2 secondi. Zone e percorsi esclusi.
local function leggiSegnali()
    if GetGameTimer() - letti < 2000 then return segnali end
    letti, segnali = GetGameTimer(), {}
    local noti = luoghi and luoghi[modo()] and luoghi[modo()].punti or {}
    for simbolo = 1, 920 do
        if simbolo ~= 6 and simbolo ~= 8 and simbolo ~= 9 and simbolo ~= 5 then
            local b = GetFirstBlipInfoId(simbolo)
            local giri = 0
            while b ~= 0 and yes(DoesBlipExist(b)) and giri < 40 and #segnali < 60 do
                giri = giri + 1
                local c, doppio = GetBlipInfoIdCoord(b), false
                for _, n in ipairs(noti) do if math.abs(n.x - c.x) + math.abs(n.y - c.y) < 25.0 then doppio = true break end end
                if not doppio and (c.x ~= 0.0 or c.y ~= 0.0) and GetBlipInfoIdDisplay(b) ~= 0 then segnali[#segnali + 1] = { x = math.floor(c.x), y = math.floor(c.y) } end
                b = GetNextBlipInfoId(simbolo)
            end
        end
    end
    return segnali
end

local function nomeVia(x, y, z)
    local via, incrocio = GetStreetNameAtCoord(x + 0.0, y + 0.0, z + 0.0)
    local a, b = via ~= 0 and GetStreetNameFromHashKey(via) or '', incrocio ~= 0 and GetStreetNameFromHashKey(incrocio) or ''
    local zona = GetLabelText(GetNameOfZone(x + 0.0, y + 0.0, z + 0.0))
    return (b ~= '' and a ~= '') and a .. ' / ' .. b or a, zona ~= 'NULL' and zona or ''
end

local function io()
    local ped, mio = PlayerPedId(), PlayerId()
    local c = GetEntityCoords(ped)
    local d = { x = math.floor(c.x * 10) / 10, y = math.floor(c.y * 10) / 10, h = GetEntityHeading(ped) }
    local b = GetFirstBlipInfoId(8)
    if b ~= 0 and yes(DoesBlipExist(b)) then local w = GetBlipInfoIdCoord(b) d.wx, d.wy = math.floor(w.x * 10 + 0.5) / 10, math.floor(w.y * 10 + 0.5) / 10 end
    d.via, d.zona = nomeVia(c.x, c.y, c.z)
    local squadra, amici = GetPlayerTeam(mio), {}
    if squadra >= 0 then
        for _, p in ipairs(GetActivePlayers()) do
            if p ~= mio and GetPlayerTeam(p) == squadra and GetStateBagValue('player:' .. GetPlayerServerId(p), 'gamemode') == modo() then
                local q = GetEntityCoords(GetPlayerPed(p))
                amici[#amici + 1] = { x = math.floor(q.x), y = math.floor(q.y) }
            end
        end
    end
    d.amici, d.segnali = amici, leggiSegnali()
    if modo() == 'gangwar' then d.gang = gang end
    return d
end

-- ------------------------------------------------------------------ apri e chiudi
local function chiudi(dallaPagina)
    if not aperta then return end
    aperta = false
    SetNuiFocus(false, false)
    if not dallaPagina then SendNUIMessage({ a = 'chiudi' }) end
    posa()
    TriggerEvent('nexo_mappa:client:aperta', false)
    -- L'ESC che chiude la mappa non apre anche il menu di pausa.
    CreateThread(function()
        local fine = GetGameTimer() + 350
        while GetGameTimer() < fine do DisableControlAction(0, 199, true) DisableControlAction(0, 200, true) Wait(0) end
    end)
end

local function puo()
    local ped = PlayerPedId()
    return menu == nil and not yes(IsNuiFocused()) and not yes(IsPauseMenuActive()) and not yes(IsEntityDead(ped)) and not yes(IsScreenFadedOut()) and not yes(IsScreenFadingOut())
        and LocalPlayer.state.gamemode ~= nil and not yes(IsPlayerSwitchInProgress())
end

local function mostra()
    if aperta or not puo() then return end
    aperta = true
    SetNuiFocus(true, true)
    SendNUIMessage({ a = 'apri', modo = modo(), en = EN, luoghi = mandati ~= versione and luoghi or nil, emergenze = emergenze, ente = ente, io = io() })
    mandati = versione
    TriggerEvent('nexo_mappa:client:aperta', true)
    prendi()
    CreateThread(function()
        local ped, qui, vita = PlayerPedId(), modo(), GetEntityHealth(PlayerPedId())
        while aperta do
            Wait(250)
            if not aperta then break end
            local ora = GetEntityHealth(PlayerPedId())
            -- Se cambia modalita', si muore o si viene colpiti la mappa si toglie di mezzo.
            if modo() ~= qui or PlayerPedId() ~= ped or yes(IsEntityDead(ped)) or yes(IsPauseMenuActive()) or ora < vita - 3 then chiudi() break end
            vita = ora
            SendNUIMessage({ a = 'io', io = io() })
        end
    end)
end

local function apri()
    if aperta then chiudi() return end
    if chiede or not puo() then return end
    chiede = true
    TriggerServerEvent('nexo_mappa:chiede', versione)
    CreateThread(function()
        local fine = GetGameTimer() + 3000
        while chiede and GetGameTimer() < fine do Wait(50) end
        if chiede then chiede = false if luoghi then mostra() end end
    end)
end

RegisterNetEvent('nexo_mappa:dati')
AddEventHandler('nexo_mappa:dati', function(nuovi, v, zone, mio)
    if nuovi then luoghi, versione = nuovi, v end
    emergenze, ente = zone or {}, mio
    if chiede then chiede = false mostra() end
end)

local function cerchi()
    for _, b in ipairs(blips) do RemoveBlip(b) end
    blips = {}
    for _, z in ipairs(emergenze) do
        local b = AddBlipForRadius(z.x + 0.0, z.y + 0.0, 0.0, z.r + 0.0)
        SetBlipColour(b, 1)
        SetBlipAlpha(b, 110)
        blips[#blips + 1] = b
    end
end
RegisterNetEvent('nexo_mappa:emergenze')
AddEventHandler('nexo_mappa:emergenze', function(zone)
    emergenze = zone or {}
    cerchi()
    if aperta then SendNUIMessage({ a = 'emergenze', emergenze = emergenze }) end
end)
RegisterNetEvent('nexo_mappa:esito')
AddEventHandler('nexo_mappa:esito', function(n, esito) if attese[n] then attese[n](esito) attese[n] = nil end end)

AddEventHandler('ench_nui:client:menu', function(nome) menu = nome end)
AddEventHandler('onClientResourceStart', function(nome) if nome == 'ench_nui' then menu = nil end end)
AddEventHandler('ench_core:client:mode', function() if #emergenze > 0 then emergenze = {} cerchi() end end)

-- Proprietari delle zone della Gang War: lo stesso avviso che riceve la modalita'. "x,y,z,raggio,proprietario,avanzamento,nome;..."
RegisterNetEvent('ench_gangwar:client:zones')
AddEventHandler('ench_gangwar:client:zones', function(testo)
    gang = {}
    for riga in tostring(testo or ''):gmatch('[^;]+') do
        local o, p, n = riga:match('^[^,]+,[^,]+,[^,]+,[^,]+,(%-?%d+),(%-?%d+),(.+)$')
        if n then gang[#gang + 1] = { n = n, o = tonumber(o), p = tonumber(p) } end
    end
end)

-- ------------------------------------------------------------------ richieste della pagina
RegisterNUICallback('pronta', function(_, cb) mandati = -1 cb({}) end)
RegisterNUICallback('chiudi', function(_, cb) cb({}) chiudi(true) end)
RegisterNUICallback('segna', function(d, cb)
    cb({})
    local x, y = tonumber(d.x), tonumber(d.y)
    if x and y then SetNewWaypoint(x + 0.0, y + 0.0) end
end)
RegisterNUICallback('togli', function(_, cb) cb({}) SetWaypointOff() end)
RegisterNUICallback('dove', function(d, cb)
    local x, y = tonumber(d.x), tonumber(d.y)
    if not (x and y) then return cb({ via = '', zona = '' }) end
    local _, z = GetGroundZFor_3dCoord(x + 0.0, y + 0.0, 900.0, false)
    local via, zona = nomeVia(x, y, z or 30.0)
    cb({ via = via, zona = zona })
end)
--- Colori scelti dal giocatore, anche per il menu di pausa vero di GTA: 142 segnaposto, 117 sfondo, 116 evidenziato.
RegisterNUICallback('colori', function(d, cb)
    cb({})
    local r, g, b = rgb(d.percorso)
    if r then ReplaceHudColourWithRgba(142, r, g, b, 255) end
    r, g, b = rgb(d.sfondo)
    if r then ReplaceHudColourWithRgba(117, r, g, b, 186) end
    r, g, b = rgb(d.accento)
    if r then ReplaceHudColourWithRgba(116, r, g, b, 255) end
end)
RegisterNUICallback('zonaNuova', function(d, cb)
    prossima = prossima + 1
    local mia = prossima
    attese[mia] = cb
    TriggerServerEvent('nexo_mappa:zonaNuova', mia, d)
    SetTimeout(4000, function() if attese[mia] then attese[mia]({ ok = false, testo = EN and 'The server is not answering.' or 'Il server non risponde.' }) attese[mia] = nil end end)
end)
RegisterNUICallback('zonaVia', function(d, cb) cb({}) TriggerServerEvent('nexo_mappa:zonaVia', d.id) end)

RegisterCommand('nexo_mappa', apri, false)
RegisterKeyMapping('nexo_mappa', EN and 'NEXO: map' or 'NEXO: mappa', 'keyboard', Config.Tasto)

AddEventHandler('onResourceStop', function(nome)
    if nome ~= GetCurrentResourceName() then return end
    if aperta then SetNuiFocus(false, false) end
    posa()
    if scherm then
        RemoveReplaceTexture('prop_cs_tablet', 'prop_base_white_fullb')
        RemoveReplaceTexture('prop_cs_tablet', 'prop_green_glass3_a')
    end
    for _, b in ipairs(blips) do RemoveBlip(b) end
end)
