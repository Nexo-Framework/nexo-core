-- Mappa, cornice, linea del radar e puntini li disegna la pagina ui/index.html; il radar di GTA resta spento in ogni modalita' (tranne dove config.lua dice 'gta').
-- Si vedono solo i giocatori che il server ha messo nella stessa istanza e che sono nella stessa modalita', vivi. Nessun dato in piu' viene chiesto al server.
-- La pagina riceve la posizione di un giocatore solo nel momento in cui la linea gli passa sopra.
-- EN: the page draws everything; a player's position is sent to it only when the sweep touches him.
local EN = GetConvar('ench_lang', 'it') == 'en'
local modo, menu, voluta = nil, nil, true
local pronta, mostrata = false, false
local altri = {} -- { ped, compagno, id, npc }
local npc = {} -- ped dei nemici del computer, li manda la modalita' (Gang War)
local radarGta = false
local lontanoFino = nil -- ora in cui la mappa allontanata con Z torna normale

local function yes(v) return v == true or v == 1 end
local function modoDi(id) return GetStateBagValue('player:' .. id, 'gamemode') end

--- Chi si puo' vedere: ricontrollato 5 volte al secondo.
local function aggiorna()
    local io, mia, nuovi = PlayerId(), GetPlayerTeam(PlayerId()), {}
    for _, p in ipairs(GetActivePlayers()) do
        local ped, id = GetPlayerPed(p), GetPlayerServerId(p)
        if p ~= io and ped ~= 0 and yes(DoesEntityExist(ped)) and not yes(IsPedDeadOrDying(ped, true)) and modoDi(id) == modo then
            nuovi[#nuovi + 1] = { ped = ped, id = id, compagno = mia >= 0 and GetPlayerTeam(p) == mia }
        end
    end
    for _, ped in ipairs(npc) do
        if yes(DoesEntityExist(ped)) and not yes(IsPedDeadOrDying(ped, true)) then nuovi[#nuovi + 1] = { ped = ped, id = 'npc' .. ped, npc = true } end
    end
    altri = nuovi
end

-- ------------------------------------------------------------------ radar
--- Gradi da nord in senso orario: la linea segue i punti cardinali, cosi' girare la visuale non fa saltare o ripetere nessuno.
local function toccato(dx, dy, da, passo)
    return passo >= 360.0 or (math.deg(math.atan(dx, dy)) - da) % 360.0 < passo
end

local function passaggio(me, da, passo)
    local t = {}
    for _, o in ipairs(altri) do
        if yes(DoesEntityExist(o.ped)) and not yes(IsPedDeadOrDying(o.ped, true)) then
            local c = GetEntityCoords(o.ped)
            if toccato(c.x - me.x, c.y - me.y, da, passo) then
                t[#t + 1] = { id = o.id, x = math.floor(c.x * 10) / 10, y = math.floor(c.y * 10) / 10, amico = o.compagno, npc = o.npc }
            end
        end
    end
    return t
end

--- Misura del cerchio e modalita' in cui si vede: serve alla schermata F7.
local function misura()
    local dove = {}
    for nome, si in pairs(Modalita) do if si == true then dove[#dove + 1] = nome end end
    return json.encode({ left = Cerchio.sinistra, bottom = Cerchio.basso, max = Cerchio.massimo, part = Cerchio.parte, modes = dove })
end

-- ------------------------------------------------------------------ accendi e spegni
local function mostra(si)
    if si == mostrata then return end
    mostrata = si
    SendNUIMessage({ tipo = 'mostra', si = si })
end

--- Ripremendo Z mentre e' lontana, il tempo riparte.
local function allontana(si)
    if si ~= (lontanoFino ~= nil) then SendNUIMessage({ tipo = 'lontano', si = si }) end
    lontanoFino = si and GetGameTimer() + Zoom.secondi * 1000 or nil
end

AddEventHandler('ench_nui:client:menu', function(nome) menu = nome end)
AddEventHandler('nexo_minimappa:client:npc', function(elenco)
    npc = {}
    for ped in tostring(elenco or ''):gmatch('%d+') do npc[#npc + 1] = tonumber(ped) end
end)
-- Se l'interfaccia riparte, anche il suo HUD torna visibile.
AddEventHandler('onClientResourceStart', function(nome) if nome == 'ench_nui' then menu, voluta = nil, true end end)
RegisterNUICallback('pronta', function(_, cb)
    pronta, mostrata, lontanoFino = true, false, nil
    TriggerEvent('ench_nui:client:hudAsk', misura()) -- dove l'ha messa il giocatore (F7)
    cb({ cerchio = Cerchio, zoom = Zoom, colori = Puntini, foto = Foto, mondo = Mondo, visibile = Radar.visibile })
end)

-- Dal menu di pausa (Impostazioni, Schermo) l'HUD si accende e si spegne: la minimappa lo segue.
AddEventHandler('ench_nui:client:hudWanted', function(si) voluta = si == true end)
-- Posto, grandezza e rotazione scelti da F7: la pagina di ench_nui manda "minimappa:x,y,grandezza,rotazione,nascosta;..."
AddEventHandler('ench_nui:client:mod:hud', function(cosa, testo)
    if cosa == 'ciao' then TriggerEvent('ench_nui:client:hudAsk', misura()) return end
    local x, y, s, r, off = tostring(testo or ''):match('minimappa:(%-?%d+),(%-?%d+),(%d+),(%-?%d+),(%d)')
    if x then SendNUIMessage({ tipo = 'posto', x = tonumber(x), y = tonumber(y), s = tonumber(s), r = tonumber(r), off = tonumber(off) }) end
end)
RegisterCommand('nexo_minimappa_zoom', function() if mostrata and menu == nil then allontana(true) end end, false)
RegisterKeyMapping('nexo_minimappa_zoom', EN and 'NEXO: zoom the minimap out (PvP)' or 'NEXO: allontana la minimappa (PvP)', 'keyboard', 'Z')

-- Il radar di GTA lo riaccendono altri script (il telefono, quando si chiude): si ricontrolla a ogni fotogramma. La mappa del menu di pausa non c'entra.
CreateThread(function()
    SetMinimapClipType(0) -- forma normale, se qualcuno l'aveva resa rotonda
    while true do
        if yes(IsRadarHidden()) == radarGta then DisplayRadar(radarGta) end
        Wait(0)
    end
end)

CreateThread(function()
    while true do
        modo = modoDi(GetPlayerServerId(PlayerId()))
        local serve = pronta and Modalita[modo] == true
        mostra(serve and (voluta or menu == 'hud') and (menu == nil or menu == 'chat' or menu == 'hud') and not yes(IsPauseMenuActive()) and not yes(IsScreenFadedOut()))
        radarGta = Modalita[modo] == 'gta' and voluta and menu == nil
        if serve then aggiorna() else altri = {} allontana(false) end
        Wait(serve and 200 or 500)
    end
end)

CreateThread(function()
    local linea, ultimo = 0.0, GetGameTimer()
    local da, arco, guarda = 0.0, 0.0, 0 -- chi tocca la linea si cerca 10 volte al secondo, sull'arco fatto intanto: con tanti nemici pesava a ogni fotogramma
    while true do
        if mostrata then
            local ora = GetGameTimer()
            if lontanoFino and ora >= lontanoFino then allontana(false) end
            if ora - ultimo >= 15 then -- al massimo 60 messaggi al secondo
                local passo = (ora - ultimo) / 1000.0 * 360.0 / math.max(0.5, Radar.giro)
                local ped = PlayerPedId()
                local me = GetEntityCoords(ped)
                arco = arco + passo
                local visti = {}
                if ora >= guarda then
                    visti = passaggio(me, da, arco)
                    da, arco, guarda = (da + arco) % 360.0, 0.0, ora + 100
                end
                linea, ultimo = (linea + passo) % 360.0, ora
                SendNUIMessage({
                    tipo = 'giro', x = me.x, y = me.y, g = GetGameplayCamRot(2).z, h = GetEntityHeading(ped),
                    linea = linea, visti = #visti > 0 and visti or nil,
                })
            end
            -- Z in GTA mostra per un attimo nome della via e altre scritte: qui serve alla mappa.
            DisableControlAction(0, 20, true)
            DisableControlAction(0, 48, true)
            Wait(0)
        else
            Wait(200)
            ultimo = GetGameTimer()
        end
    end
end)
