-- Q ed E piegano il corpo mentre si mira, il tasto sopra TAB entra ed esce dal riparo.
-- La piega e' un'animazione additiva del gioco: si vede anche dagli altri e la testa si espone davvero.
local CTRL_AIM, CTRL_COVER, CTRL_PICKUP, CTRL_ABOVE_TAB = 25, 44, 38, 243
-- Mentre si mira Q ed E servono solo a sporgersi: riparo, radio, corpo a corpo, uso e raccolta restano spenti.
local AIM_BLOCKED = { 44, 52, 141, 264, 38, 51 }
local LEAN_FLAGS = 2 + 16 + 32 + 256 -- resta sull'ultimo frame, solo busto, si continua a muoversi, additiva
local BLEND_IN, BLEND_OUT = Config.Entrata + 0.0, -(Config.Uscita + 0.0) -- sempre decimali: un numero intero arriverebbe sbagliato al gioco

local EN = GetConvar('ench_lang', 'it') == 'en'
local function tr(it, en) return EN and en or it end
local function log(text, ...) print('[nexo_sporgenza] ' .. text:format(...)) end

if GetResourceState('ench_sporgenza') == 'started' then return end -- la vecchia versione usa gli stessi tasti: lo dice server.lua

local clips = Config.Pieghe[Config.Piega]
if not clips then
    log(tr('piega sconosciuta in config.lua: %s', 'unknown lean in config.lua: %s'), tostring(Config.Piega))
    return
end

local modes = {}
for _, mode in ipairs(Config.Modalita) do modes[mode] = true end

local on, leftDown, rightDown, lastWasRight = false, false, false, false
local anim = { side = 0, ped = 0, at = 0, nextAt = 0 }
local cover = { ready = false, exit = false, tries = 0, pulseUntil = 0, nextAt = 0 }
local nextDictAt = 0
local passo -- { x, y = verso del passo, da = punto di partenza, side, finoA, torna }

-- ================================================================== sporgenza
local function clip(side) return side < 0 and clips.sinistra or clips.destra end

local function stopLean(ped)
    if anim.side ~= 0 and anim.ped == ped then
        -- Tutti e due i lati: in un cambio veloce il primo puo' essere ancora in dissolvenza.
        StopAnimTask(ped, clips.dizionario, clips.sinistra, BLEND_OUT)
        StopAnimTask(ped, clips.dizionario, clips.destra, BLEND_OUT)
    end
    anim.side, anim.ped = 0, 0
end

--- Con tutti e due i tasti premuti vince l'ultimo; rilasciato quello, torna l'altro.
local function wantedSide(pad)
    local left, right = leftDown, rightDown
    if pad then
        if IsDisabledControlJustPressed(0, CTRL_PICKUP) then lastWasRight = false end
        if IsDisabledControlJustPressed(0, CTRL_COVER) then lastWasRight = true end
        left = left or IsDisabledControlPressed(0, CTRL_PICKUP)
        right = right or IsDisabledControlPressed(0, CTRL_COVER)
    end
    if left and right then return lastWasRight and 1 or -1 end
    return left and -1 or right and 1 or 0
end

local function lean(ped, side, now)
    -- Il corpo comanda: finche' l'animazione non e' pronta non si sposta nemmeno la telecamera.
    if not HasAnimDictLoaded(clips.dizionario) then side = 0 end
    if anim.side ~= 0 and (side == 0 or anim.ped ~= ped) then stopLean(ped) end
    if side == 0 or now < anim.nextAt then return end
    -- Si rilancia se cambia lato o se un'altra animazione l'ha interrotta.
    local lost = anim.side == side and now - anim.at > 400 and not IsEntityPlayingAnim(ped, clips.dizionario, clip(side), 3)
    if anim.side == side and not lost then return end
    TaskPlayAnim(ped, clips.dizionario, clip(side), BLEND_IN, BLEND_OUT, -1, LEAN_FLAGS, 0.0, false, false, false)
    anim.ped, anim.side, anim.at, anim.nextAt = ped, side, now, now + Config.PausaMs
end

-- ================================================================== passo di lato
local CTRL_MOVE_LR = 30
-- W, S, A, D e levetta: comandi separati dal 30, cosi' il passo che impostiamo noi non sembra un tasto del giocatore.
local CTRL_WASD = { 32, 33, 34, 35 }

local function siMuove()
    for _, c in ipairs(CTRL_WASD) do if GetControlNormal(0, c) > 0.2 then return true end end
    return false
end

--- Il personaggio cammina davvero, con i comandi di GTA: posizione e corpo arrivano uguali agli altri e i muri lo fermano.
local function passoTick(ped, side, now)
    if Config.Passo.metri <= 0 then return end
    if siMuove() then passo = nil return end
    local p = GetEntityCoords(ped)
    if side ~= 0 and (not passo or passo.torna or passo.side ~= side) then
        local a = math.rad(GetGameplayCamRot(2).z)
        -- Da un lato all'altro senza rilasciare si riparte dal punto iniziale, non da dove si era arrivati.
        local da = passo and passo.da or p
        passo = { x = math.cos(a) * side, y = math.sin(a) * side, da = da, side = side, finoA = now + Config.Passo.maxMs * (passo and 2 or 1) }
    elseif side == 0 and passo and not passo.torna then
        passo.torna, passo.finoA = true, now + Config.Passo.maxMs
    end
    if not passo then return end
    local fatto = (p.x - passo.da.x) * passo.x + (p.y - passo.da.y) * passo.y
    if passo.torna then
        if fatto <= 0.05 or now >= passo.finoA then passo = nil return end
        SetControlNormal(0, CTRL_MOVE_LR, -passo.side + 0.0)
    elseif fatto < Config.Passo.metri and now < passo.finoA then
        SetControlNormal(0, CTRL_MOVE_LR, passo.side + 0.0)
    end
end

-- ================================================================== riparo
local function startCover()
    if not on or not cover.ready then return end
    SetPlayerCanUseCover(PlayerId(), true)
    cover.exit = IsPedInCover(PlayerPedId(), false)
    cover.tries = cover.exit and 1 or Config.Riparo.tentativi -- per uscire basta una pressione: una seconda rientrerebbe
    cover.pulseUntil, cover.nextAt = 0, 0
end

--- Preme il controllo riparo di GTA per un attimo. Per entrare riprova finche' il personaggio non parte.
local function coverTick(inCover, now)
    if not cover.exit and inCover then cover.tries, cover.pulseUntil = 0, 0 return end
    if cover.tries > 0 and now >= cover.pulseUntil and now >= cover.nextAt then
        cover.tries = cover.tries - 1
        cover.pulseUntil = now + Config.Riparo.impulsoMs
        cover.nextAt = cover.pulseUntil + Config.Riparo.pausaMs
    end
    if now >= cover.pulseUntil then return end
    EnableControlAction(0, CTRL_COVER, true)
    SetControlNormal(0, CTRL_COVER, 1.0)
end

-- ================================================================== ogni frame, solo nelle modalita' scelte
local function reset(ped)
    cover.ready, cover.tries, cover.pulseUntil = false, 0, 0
    stopLean(ped)
    passo = nil
    Telecamera.stop()
end

local function onFoot(ped)
    return ped ~= 0 and not IsEntityDead(ped) and not IsPedDeadOrDying(ped, true) and not IsPedInAnyVehicle(ped, true)
        and not IsPauseMenuActive() and not IsNuiFocused()
end

local function steady(ped)
    return not IsPedRagdoll(ped) and not IsPedGettingUp(ped) and not IsPedFalling(ped) and not IsPedJumping(ped) and not IsPedClimbing(ped)
        and not IsPedSwimming(ped) and not IsPedInParachuteFreeFall(ped) and GetPedParachuteState(ped) <= 0
end

local function tick()
    local ped, now = PlayerPedId(), GetGameTimer()
    if not onFoot(ped) then reset(ped) return end
    if now >= nextDictAt then
        nextDictAt = now + 500
        if not HasAnimDictLoaded(clips.dizionario) then RequestAnimDict(clips.dizionario) end
    end

    local pad = not IsInputDisabled(0)
    local inCover = IsPedInCover(ped, false) or IsPedGoingIntoCover(ped)
    local aiming = IsPlayerFreeAiming(PlayerId()) or IsControlPressed(0, CTRL_AIM) or IsDisabledControlPressed(0, CTRL_AIM)
    local canLean = aiming and not inCover and IsPedArmed(ped, 4) and steady(ped)

    if Config.Riparo.attivo then
        DisableControlAction(0, CTRL_ABOVE_TAB, true)
        -- Q non apre piu' il riparo; gia' al riparo si spegne solo mentre Q e' premuto, cosi' GTA tiene la posa.
        -- Sul pad il riparo resta su RB; mentre si mira LB e RB servono per sporgersi.
        local block
        if pad then block = canLean else block = not inCover or leftDown end
        if block then DisableControlAction(0, CTRL_COVER, true) end
    end
    if canLean then for _, control in ipairs(AIM_BLOCKED) do DisableControlAction(0, control, true) end end

    local side = canLean and wantedSide(pad) or 0
    lean(ped, side, now)
    if inCover or not steady(ped) then passo = nil else passoTick(ped, side, now) end
    Telecamera.update(ped, anim.side, now)
    if Config.Riparo.attivo then
        cover.ready = true
        coverTick(inCover, now)
    end
end

local function set(active)
    if active == on then return end
    on = active
    if not on then
        reset(PlayerPedId())
        for _, c in pairs(Config.Pieghe) do RemoveAnimDict(c.dizionario) end
        return
    end
    CreateThread(function()
        while on do
            tick()
            Wait(0)
        end
    end)
end

local function setMode(mode) set(modes['*'] or modes[mode] or false) end

-- ================================================================== comandi ed eventi
-- Stessi nomi della vecchia versione: chi ha cambiato i tasti in GTA li ritrova.
local function hold(name, label, key, change)
    RegisterCommand('+' .. name, function() change(true) end, false)
    RegisterCommand('-' .. name, function() change(false) end, false)
    RegisterKeyMapping('+' .. name, label, 'keyboard', key)
end

hold('ench_sporgi_sx', tr('NEXO: sporgiti a sinistra mentre miri', 'NEXO: lean left while aiming'), 'Q', function(down)
    leftDown = down
    if down then lastWasRight = false end
end)
hold('ench_sporgi_dx', tr('NEXO: sporgiti a destra mentre miri', 'NEXO: lean right while aiming'), 'E', function(down)
    rightDown = down
    if down then lastWasRight = true end
end)

if Config.Riparo.attivo then
    -- GRAVE = tasto sopra TAB: FiveM usa le posizioni della tastiera americana, su quella italiana e' "\".
    RegisterCommand('ench_riparo', startCover, false)
    RegisterKeyMapping('ench_riparo', tr('NEXO: riparo, entra ed esci', 'NEXO: cover, in and out'), 'keyboard', 'GRAVE')
end

-- F8 "sporgenza ampia": prova un'altra piega, solo per se' e fino al riavvio.
RegisterCommand('sporgenza', function(_, args)
    local name = (args[1] or ''):lower()
    if not Config.Pieghe[name] then
        local names = {}
        for key in pairs(Config.Pieghe) do names[#names + 1] = key end
        table.sort(names)
        log(tr('uso: sporgenza <%s>', 'usage: sporgenza <%s>'), table.concat(names, ' | '))
        return
    end
    stopLean(PlayerPedId())
    clips, nextDictAt = Config.Pieghe[name], 0
    log(tr('piega in prova: %s', 'trying lean: %s'), name)
end, false)

RegisterNetEvent('ench_core:client:mode', setMode)
AddEventHandler('onClientResourceStop', function(name) if name == GetCurrentResourceName() then set(false) end end)
-- Dopo un "restart nexo_sporgenza" si e' gia' in partita e l'evento non arriva piu'.
setMode(LocalPlayer.state.gamemode)
