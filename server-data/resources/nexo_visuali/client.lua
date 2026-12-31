-- Unico punto che parla con sl_camera, solo con i suoi export documentati (setPaused, setZoomBlocked). Se non c'e', non succede nulla.
local SL = 'sl_camera'
local dove = {}
for _, m in ipairs(Config.Modalita) do dove[m] = true end

local modo = LocalPlayer.state.gamemode
local prima, torcia, mano = false, false, false
local altri = {}                 -- chi usa la visuale: telefoni, fotocamera, menu di pausa, cam di morte
local detta, bloccata, auto      -- ultime cose dette, per non ripeterle
local avvisato = false
local risponde = false           -- sl_camera e' partita davvero: se i suoi file non si leggono risulta avviata ma non fa nulla

local function chiama(nome, si)
    local ok, err = pcall(function() exports[SL][nome](exports[SL], 'nexo', si) end)
    if ok and not risponde then print('[nexo_visuali] ' .. SL .. ' risponde: visuali attive') end
    risponde = ok
    if not ok and not avvisato then
        avvisato = true
        print('[nexo_visuali] ' .. SL .. ': ' .. tostring(err))
    end
    return ok
end

local function applica()
    local acceso = GetResourceState(SL) == 'started'
    local ferma = not dove[modo or ''] or prima or mano or next(altri) ~= nil
    if not acceso then detta, bloccata, risponde = nil, nil, false
    else
        if ferma ~= detta and chiama('setPaused', ferma) then detta = ferma end
        -- Con la torcia in mano il tasto destro muove il telefono.
        if torcia ~= bloccata and chiama('setZoomBlocked', torcia) then bloccata = torcia end
    end
    -- In auto la telecamera di F10 > Visuali si fa da parte. A piedi no: fermerebbe la prima persona.
    local guida = acceso and risponde and dove[modo or ''] == true and IsPedInAnyVehicle(PlayerPedId(), false)
    if guida ~= auto then
        auto = guida
        TriggerEvent('ench_camera:client:hold', 'sl_camera', guida and '1' or '0')
    end
end

--- Cambiata modalita', quando nessuno inquadra piu' si tolgono le richieste rimaste accese: coperte da sl_camera non si vedevano, e fuori dalla lobby bloccavano l'immagine.
local giro = 0
local function ripulisci()
    giro = giro + 1
    local mio, fine = giro, GetGameTimer() + 15000
    CreateThread(function()
        Wait(600)
        while mio == giro and GetGameTimer() < fine do
            if GetRenderingCam() == -1 then TriggerEvent('nexo:visuale:libera', 'cambio modalita') return end
            Wait(200)
        end
    end)
end

RegisterNetEvent('ench_core:client:mode', function(id) modo = id applica() ripulisci() end)
AddEventHandler('ench_camera:client:first', function(si) prima = si == true applica() end)
AddEventHandler('ench_nui:client:torch', function(si) torcia = si == true applica() end)
AddEventHandler('ench_nui:client:hand', function(si) mano = si == true applica() end) -- lo zoom della torcia usa la visuale di GTA
AddEventHandler('ench_nui:client:view', function(chi, si)
    if type(chi) ~= 'string' then return end
    altri[chi] = si == true or nil
    applica()
end)

AddEventHandler('onClientResourceStop', function(nome)
    if nome == 'ench_nui' then altri, torcia, mano, auto = {}, false, false, nil
    elseif nome == 'ench_camera' then prima, auto = false, nil
    elseif nome == GetCurrentResourceName() and auto then TriggerEvent('ench_camera:client:hold', 'sl_camera', '0') end
end)

-- ------------------------------------------------------------------ visuale ferma
-- Se l'immagine resta immobile mentre il mouse gira o il personaggio cammina, una telecamera di script e' rimasta accesa: si torna a quella di GTA
-- e si scrive nel registro (F8) chi c'era. Non vale quando la visuale e' ferma apposta: morte, menu, telefono, GTA dall'alto.
-- EN: safety net; if the picture stays frozen while the player looks around or walks, give the view back to GTA and log it.
local FERMA_MS, GIRO, PASSI, OGNI = 1500, 5.0, 4.0, 50 -- venti controlli al secondo bastano: non serve ogni fotogramma
CreateThread(function()
    local pos, rot, da, giro, partenza, prove = nil, nil, 0, 0.0, nil, 0
    while true do
        local ped, ora = PlayerPedId(), GetGameTimer()
        if next(altri) ~= nil or mano or modo == 'gta1' or IsNuiFocused() or IsPauseMenuActive() or IsEntityDead(ped) or not IsScreenFadedIn() then
            pos = nil
            Wait(200)
        else
            local p, r, me = GetFinalRenderedCamCoord(), GetFinalRenderedCamRot(2), GetEntityCoords(ped)
            if not pos or #(p - pos) > 0.01 or #(r - rot) > 0.05 then
                if pos then prove = 0 end -- si e' mossa: tutto a posto
                pos, rot, da, giro, partenza = p, r, ora, 0.0, me
            else
                if not IsPedInAnyVehicle(ped, false) then giro = giro + math.abs(GetDisabledControlNormal(0, 1)) * OGNI / 16 end
                if ora - da > FERMA_MS and (giro > GIRO or #(me - partenza) > PASSI) and prove < 5 then
                    prove = prove + 1
                    print(('[nexo_visuali] visuale ferma in %s (prova %d): telecamera %s, sl_camera in pausa %s, prima persona %s. Torno a quella di GTA')
                        :format(tostring(modo), prove, tostring(GetRenderingCam()), tostring(detta), tostring(prima)))
                    -- GTA conta le richieste risorsa per risorsa: ognuno deve togliere la sua, da qui non si puo' fare per gli altri.
                    TriggerEvent('nexo:visuale:libera', 'bloccata')
                    RenderScriptCams(false, false, 0, true, false)
                    if prove > 1 then -- non e' bastato: sl_camera riparte e si rimette in pausa, cosi' chiude da sola la sua
                        if detta and chiama('setPaused', false) then detta = false Wait(400) applica() end
                        DestroyAllCams(false)
                        ClearFocus()
                    end
                    pos = nil
                end
            end
            Wait(OGNI)
        end
    end
end)

-- Partenza e ripartenza di sl_camera, auto, modalita' cambiata senza evento.
CreateThread(function()
    while true do
        modo = LocalPlayer.state.gamemode or modo
        applica()
        Wait(250)
    end
end)
