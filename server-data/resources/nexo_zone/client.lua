-- Dentro una zona verde: arma via, niente colpi, niente danni da armi. Il server annulla comunque i colpi (server.lua).
-- EN: inside a safe zone weapons are put away and attacks are off; the server cancels hits anyway.
local inglese = GetConvar('ench_lang', 'it') == 'en'
local function tr(it, en) return inglese and en or it end
local PUGNI = `WEAPON_UNARMED`
-- Attacco, mira, attacco dall'auto, colpi corpo a corpo. | EN: attack, aim, vehicle attack, melee.
local TASTI = { 24, 25, 68, 69, 70, 91, 92, 114, 140, 141, 142, 143, 257, 263, 264, 331 }

local zona, protetto, blips, avviso = nil, nil, {}, 0

local function avvisa(tipo, testo)
    TriggerEvent('ench_nui:client:push', json.encode({ action = 'notify', kind = tipo, text = testo }))
end

--- Protezione da proiettili, fuoco, esplosioni e corpo a corpo; cadute e investimenti restano quelli del gioco.
local function proteggi(ped)
    if ped == protetto then return end
    if protetto and DoesEntityExist(protetto) then SetEntityProofs(protetto, false, false, false, false, false, false, false, false) end
    if ped then SetEntityProofs(ped, true, true, true, false, true, false, false, false) end
    protetto = ped
end

local function mappa(si)
    if si == (#blips > 0) then return end
    for _, b in ipairs(blips) do RemoveBlip(b) end
    blips = {}
    if not si then return end
    for i, z in ipairs(Config.Zone) do
        local b = AddBlipForArea(z.x, z.y, z.basso, z.lungo, z.largo)
        SetBlipRotation(b, math.floor(z.gradi % 360))
        SetBlipColour(b, 2)
        SetBlipAlpha(b, 110)
        SetBlipDisplay(b, 4)
        SetBlipAsShortRange(b, true)
        SetBlipHiddenOnLegend(b, true)
        blips[i] = b
    end
end

local function frame()
    local io, ped = PlayerId(), PlayerPedId()
    proteggi(ped) -- il personaggio cambia quando si rinasce o si cambia aspetto
    DisablePlayerFiring(io, true)
    for _, t in ipairs(TASTI) do DisableControlAction(0, t, true) end
    if GetSelectedPedWeapon(ped) ~= PUGNI then
        SetCurrentPedWeapon(ped, PUGNI, true)
        if GetGameTimer() > avviso then
            avviso = GetGameTimer() + 4000
            avvisa('warn', tr('Zona verde: qui le armi restano via', 'Safe zone: weapons stay away here'))
        end
    end
end

local function entra(z)
    zona, avviso = z, GetGameTimer() + 1500 -- l'arma che avevi in mano si mette via senza un secondo avviso
    avvisa('info', tr('Zona verde: ' .. z.nome .. '. Niente pugni, spari o armi', 'Safe zone: ' .. z.en .. '. No fighting, shooting or weapons'))
    CreateThread(function()
        while zona do frame() Wait(0) end
        proteggi(nil)
    end)
end

CreateThread(function()
    while true do
        local rp = Config.Modi[LocalPlayer.state.gamemode] == true
        mappa(rp and Config.Mappa)
        local z = rp and ZonaDi(GetEntityCoords(PlayerPedId())) or nil
        if z and not zona then entra(z)
        elseif z then zona = z
        elseif zona then
            zona = nil
            if rp then avvisa('info', tr('Sei uscito dalla zona verde', 'You left the safe zone')) end
        end
        Wait(250)
    end
end)

AddEventHandler('onResourceStop', function(r)
    if r ~= GetCurrentResourceName() then return end
    zona = nil
    proteggi(nil)
    mappa(false)
end)
