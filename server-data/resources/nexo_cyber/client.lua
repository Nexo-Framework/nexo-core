-- Le immagini si muovono: vengono dalla pagina di animati.lua; da ferme sono in stream/nexo_schermi.ytd, una per modalita'. Le TV trasmettono sul loro schermo vero (render target script_rt_nexotvN
-- dei modelli nexo_tv_N, nella mappa); sui computer l'immagine e' appoggiata al vetro.
-- L'ingresso e' lo stesso del menu F5 (richiesta "modes:set" di ench_nui): posti, attese e blocchi li decide il server.
-- EN: TVs draw on their own render target, PCs get the picture on the glass; entering uses the same request as the F5 menu, so the server decides.
local TXD = 'nexo_schermi'
local VICINO = 45.0       -- metri dal bar entro cui gli schermi sono accesi
local DA_TV, DA_PC, DA_MOTO = 3.5, 1.9, 2.2 -- metri entro cui si puo' entrare
local TIENI = 1000        -- ms: dalla citta' (RP) si tiene premuto, cosi' non si esce per sbaglio

local NOMI = {
    rpfull = 'Full RP', rpsemi = 'Semi RP', arena = 'Arena PvP', rush = 'Rush District', gungame = 'Gungame',
    duello = { 'Duello', 'Duel' }, gangwar = 'Gang War', battleroyale = 'Battle Royale', extraction = 'Extraction', survival = 'Zombie',
    aimlab = 'Aim Lab', drift = 'Drift', ipower = 'iPower', sport = { 'Calcio', 'Football' }, gta1 = { 'GTA alle origini', 'GTA origins' },
    pvp = { 'PvP Mappe', 'PvP Maps' }, pvpsquadre = { 'PvP Squadre', 'PvP Teams' }, moto = 'Moto Sprint', motocross = 'Moto Cross',
}
-- Colore della scheda: lo stesso del menu F5 (web/src/lib/theme.ts).
local COLORI = {
    rpfull = '#10b981', rpsemi = '#a855f7', arena = '#ff2a5f', rush = '#ef4444', gungame = '#eab308', duello = '#f43f5e', gangwar = '#f97316',
    battleroyale = '#f59e0b', extraction = '#d97706', survival = '#84cc16', aimlab = '#22d3ee', drift = '#06b6d4', ipower = '#3b82f6',
    sport = '#22c55e', gta1 = '#facc15', pvp = '#f97316', pvpsquadre = '#e879f9', moto = '#84f03c', motocross = '#ff7a1a',
}
-- Da qui si puo' entrare; durante una partita gli schermi si vedono ma non rispondono.
local DA = { lobby = true, rpfull = true, rpsemi = true }

local inglese = GetConvar('ench_lang', 'it') == 'en'
local function tr(it, en) return inglese and en or it end
local function nome(modo)
    local n = NOMI[modo] or modo
    return type(n) == 'table' and tr(n[1], n[2]) or n
end

local centro = vector3(0.0, 0.0, 0.0)
for _, s in ipairs(Schermi) do
    if s.tv then
        s.modello, s.schermo = GetHashKey('nexo_tv_' .. s.tv), 'nexotv' .. s.tv
    else
        local a, c = s.angoli[1], s.angoli[3]
        s.centro = vector3((a.x + c.x) / 2, (a.y + c.y) / 2, (a.z + c.z) / 2)
    end
    s.testo = nome(s.modo)
    centro = vector3(centro.x + s.centro.x / #Schermi, centro.y + s.centro.y / #Schermi, centro.z + s.centro.z / #Schermi)
end

for _, m in ipairs(Moto) do m.testo = nome(m.modo) end

local function distanza(a, b)
    local x, y, z = a.x - b.x, a.y - b.y, a.z - b.z
    return math.sqrt(x * x + y * y + z * z)
end

local function yes(v) return v == true or v == 1 end

--- Lo schermo della TV si collega quando il gioco ha caricato il modello; si ricontrolla ogni secondo.
local function collega(s, ora)
    if ora < (s.prova or 0) then return end
    s.prova = ora + 1000
    if not yes(IsNamedRendertargetRegistered(s.schermo)) then RegisterNamedRendertarget(s.schermo, false) end
    if not yes(IsNamedRendertargetLinked(s.modello)) then LinkNamedRendertarget(s.modello) end
    s.id = yes(IsNamedRendertargetLinked(s.modello)) and GetNamedRendertargetRenderId(s.schermo) or nil
end

local function trasmetti(s)
    collega(s, GetGameTimer())
    if not s.id then return end
    SetTextRenderId(s.id)
    SetScriptGfxDrawOrder(4)
    SetScriptGfxDrawBehindPausemenu(true)
    local tex, uv = Animati.ritaglio('ingressi', s.modo)
    if tex then DrawSpriteUv(tex, tex, 0.5, 0.5, 1.0, 1.0, uv[1], uv[2], uv[3], uv[4], 0.0, 255, 255, 255, 255)
    else DrawSprite(TXD, s.modo, 0.5, 0.5, 1.0, 1.0, 0.0, 255, 255, 255, 255) end
    SetScriptGfxDrawBehindPausemenu(false)
    SetTextRenderId(GetDefaultScriptRendertargetRenderId())
end

local function spegni()
    for _, s in ipairs(Schermi) do
        if s.tv then
            if s.prova and yes(IsNamedRendertargetRegistered(s.schermo)) then ReleaseNamedRendertarget(s.schermo) end
            s.id, s.prova = nil, nil
        end
    end
end
AddEventHandler('onClientResourceStop', function(name) if name == GetCurrentResourceName() then spegni() end end)

local function disegna(s)
    if s.tv then trasmetti(s) return end
    local tex, uv = Animati.ritaglio(s.pagina or 'ingressi', s.modo)
    Animati.quadro(s.angoli, tex or TXD, tex or s.modo, uv)
end

-- Moto vera al posto di quella della mappa: la vede solo chi e' vicino, non e' un'entita' di rete e la mappa non cambia.
local PROP = `ch_prop_arcade_race_bike_02a`
local function togli(m)
    if m.nascosta then RemoveModelHide(m.posto.x, m.posto.y, m.posto.z, 0.5, PROP, false) m.nascosta = false end
    if m.veicolo and DoesEntityExist(m.veicolo) then SetEntityAsMissionEntity(m.veicolo, true, true) DeleteEntity(m.veicolo) end
    m.veicolo = nil
end

--- Appoggia le ruote sulla pedana del cabinato. Il gioco sposta le ruote con le sospensioni, quindi si misurano i mozzi veri e si corregge.
local function appoggia(m)
    local v, r = m.veicolo, m.ruote
    local a, d = GetEntityBoneIndexByName(v, 'wheel_lf'), GetEntityBoneIndexByName(v, 'wheel_lr')
    if a == -1 or d == -1 then return end
    a, d = GetWorldPositionOfEntityBone(v, a), GetWorldPositionOfEntityBone(v, d)
    a, d = GetOffsetFromEntityGivenWorldCoords(v, a.x, a.y, a.z), GetOffsetFromEntityGivenWorldCoords(v, d.x, d.y, d.z)
    local passo = a.y - d.y
    if passo < 1.0 or passo > 2.0 or math.abs(a.z) > 0.6 or math.abs(d.z) > 0.6 then return end
    local davantiZ, dietroZ = m.pedana + r.davanti - a.z, m.pedana + r.bordo + r.dietro - d.z -- altezza della moto chiesta da ogni ruota
    local z = dietroZ + (davantiZ - dietroZ) * (-d.y / passo)
    local muso = math.deg(math.atan((davantiZ - dietroZ) / passo))
    if m.z and math.abs(z - m.z) < 0.004 and math.abs(muso - m.muso) < 0.2 then return end
    m.z, m.muso = z, muso
    SetEntityCoordsNoOffset(v, m.x, m.y, z, false, false, false)
    SetEntityRotation(v, muso, 0.0, m.direzione, 2, true)
end

local function esponi(m)
    if m.veicolo then
        if GetGameTimer() >= (m.controllo or 0) then m.controllo = GetGameTimer() + 500 appoggia(m) end
        return
    end
    if m.mostra == '' or m.fallita then return end
    local modello = GetHashKey(m.mostra)
    if not IsModelInCdimage(modello) then return end -- modelli spenti: resta la moto della mappa
    if not HasModelLoaded(modello) then
        m.scade = m.scade or GetGameTimer() + 30000
        if GetGameTimer() > m.scade then m.fallita = true SetModelAsNoLongerNeeded(modello) return end
        return RequestModel(modello)
    end
    local a = math.rad(m.direzione)
    m.x, m.y = m.posto.x + math.sin(a) * m.dietro, m.posto.y - math.cos(a) * m.dietro
    m.z, m.muso, m.controllo = nil, nil, nil
    CreateModelHide(m.posto.x, m.posto.y, m.posto.z, 0.5, PROP, true)
    m.nascosta = true
    local alto = m.pedana + m.ruote.alto
    local v = CreateVehicle(modello, m.x, m.y, alto, m.direzione, false, false)
    SetModelAsNoLongerNeeded(modello)
    if v == 0 then m.fallita = true return togli(m) end
    m.veicolo = v
    SetEntityAsMissionEntity(v, true, true)
    FreezeEntityPosition(v, true)
    SetEntityCoordsNoOffset(v, m.x, m.y, alto, false, false, false)
    SetEntityRotation(v, 0.0, 0.0, m.direzione, 2, true)
    SetEntityInvincible(v, true)
    SetVehicleDoorsLocked(v, 2)
    SetVehicleUndriveable(v, true)
    SetVehicleDirtLevel(v, 0.0)
end

AddEventHandler('onClientResourceStop', function(risorsa)
    if risorsa == GetCurrentResourceName() then for _, m in ipairs(Moto) do togli(m) end end
end)

-- Numeri alti: non si confondono con le richieste della pagina, che partono da 1.
local richiesta, attesa = 2000000000, 0
local function entra(modo)
    local qui = LocalPlayer.state.gamemode or 'lobby'
    if not DA[qui] or modo == qui or GetGameTimer() < attesa then return end
    richiesta = richiesta + 1
    attesa = GetGameTimer() + 3500 -- il server accetta un cambio ogni 3 secondi
    TriggerServerEvent('ench_nui:server:rpc', richiesta, 'modes:set', modo, '0')
end

-- Pallino, scheda e tasto li gestisce nexo_target: qui si registrano i punti, di nuovo a ogni cambio di modalita'.
local TARGET = 'nexo_target'
local registrato
AddEventHandler('nexo_target:pronto', function() registrato = nil end)

local function registra(qui)
    if GetResourceState(TARGET) ~= 'started' then return end
    local citta = qui ~= 'lobby'
    local function punto(s, pos, vedi, usa)
        local spenta = s.pedana and GetResourceState('ench_moto') ~= 'started' -- moto: senza ench_moto non c'e' niente in cui entrare
        if spenta or not DA[qui] or s.modo == qui then return exports[TARGET]:togli(s.modo) end
        exports[TARGET]:aggiungi({
            id = s.modo, pos = pos, fronte = s.fronte, vedi = s.vedi or vedi, usa = s.usa or usa, alto = s.alto,
            testo = s.testo, colore = COLORI[s.modo],
            sotto = citta and tr('Tieni premuto: lasci la citt\u{e0}', 'Hold: leave the city') or tr('Gioca', 'Play'),
            tieni = citta and TIENI or 0,
            azione = entra,
        })
    end
    for _, s in ipairs(Schermi) do punto(s, s.centro, s.tv and 9.0 or 5.0, s.tv and DA_TV or DA_PC) end
    for _, m in ipairs(Moto) do punto(m, vector3(m.posto.x, m.posto.y, m.pedana + 0.86), 6.0, DA_MOTO) end
    registrato = qui
end

CreateThread(function()
    local leggi = 0
    while true do
        local ped = PlayerPedId()
        local me = GetEntityCoords(ped)
        if distanza(me, centro) > VICINO then
            spegni()
            if HasStreamedTextureDictLoaded(TXD) then SetStreamedTextureDictAsNoLongerNeeded(TXD) end
            for _, m in ipairs(Moto) do togli(m) m.scade, m.fallita = nil, nil end
            Wait(700)
        elseif not HasStreamedTextureDictLoaded(TXD) then
            RequestStreamedTextureDict(TXD, false)
            Wait(50)
        else
            for _, s in ipairs(Schermi) do disegna(s) end
            for _, m in ipairs(Moto) do esponi(m) end
            if GetGameTimer() >= leggi then -- lo stato del giocatore costa: non a ogni fotogramma
                leggi = GetGameTimer() + 300
                local qui = LocalPlayer.state.gamemode or 'lobby'
                if qui ~= registrato then registra(qui) end
            end
            Wait(0)
        end
    end
end)
