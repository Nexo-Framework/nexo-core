-- Il telefono in mano agli altri giocatori: il server scrive chi lo tiene, ogni client crea da solo un oggetto locale.
-- Nessuna entita' in rete: rispetta entityLockdown strict e non resta niente per terra. L'animazione la sincronizza gia' il gioco.
local EVERY_MS, MARGIN, MAX = 400, 6.0, 12 -- MARGIN: al limite non appare e scompare
local RANGE = (tonumber(Config.VistoDaAltri) or 0) + 0.0
if RANGE <= 0 or not TelefonoInMano then return end

local entries, held, told = {}, {}, nil
for _, p in ipairs(Config.Telefoni) do entries[p.nome] = p end

local function drop(id)
    local h = held[id]
    held[id] = nil
    if h and DoesEntityExist(h.prop) then DeleteEntity(h.prop) end
end

local function scan()
    local me, self, near, keepIds = GetEntityCoords(PlayerPedId()), PlayerId(), {}, {}
    for _, player in ipairs(GetActivePlayers()) do
        local ped = player ~= self and GetPlayerPed(player) or 0
        if ped ~= 0 and DoesEntityExist(ped) then
            local id = GetPlayerServerId(player)
            local entry = entries[Player(id).state.nexoTelefono or '']
            local distance = #(me - GetEntityCoords(ped))
            if entry and distance <= RANGE + (held[id] and MARGIN or 0) and not IsEntityDead(ped) and not IsPedRagdoll(ped) and IsEntityVisible(ped) then
                near[#near + 1] = { id = id, ped = ped, entry = entry, distance = distance }
            end
        end
    end
    table.sort(near, function(a, b) return a.distance < b.distance end)
    for i = 1, math.min(#near, MAX) do keepIds[near[i].id] = near[i] end
    for id, h in pairs(held) do
        local n = keepIds[id]
        if not n or n.ped ~= h.ped or n.entry ~= h.entry or not DoesEntityExist(h.prop) then drop(id) end
    end
    for id, n in pairs(keepIds) do
        if not held[id] then
            local prop = Mano.attacca(n.ped, n.entry, true) -- nil finche' il modello non e' caricato: si riprova al prossimo giro
            if prop then held[id] = { ped = n.ped, prop = prop, entry = n.entry } end
        end
    end
end

CreateThread(function()
    while true do
        Wait(EVERY_MS)
        local mine = TelefonoInMano()
        if mine ~= told then
            told = mine
            TriggerServerEvent('nexo_telefono:inMano', mine or false)
        end
        scan()
    end
end)

AddEventHandler('onClientResourceStop', function(name)
    if name ~= GetCurrentResourceName() then return end
    for id in pairs(held) do drop(id) end
end)
