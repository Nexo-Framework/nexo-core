-- Il client dice solo quale telefono ha in mano; il server controlla che esista e lo scrive nello state bag del giocatore.
local EVERY_MS = 250
local known, last, pending = {}, {}, {}
for _, p in ipairs(Config.Telefoni) do known[p.nome] = true end

local function write(id, name)
    last[id] = { at = GetGameTimer(), name = name }
    Player(id).state:set('nexoTelefono', name, true)
end

RegisterNetEvent('nexo_telefono:inMano', function(name)
    local id = tonumber(source)
    if not id or name ~= false and not (type(name) == 'string' and known[name]) then return end
    local before = last[id]
    local left = before and EVERY_MS - (GetGameTimer() - before.at) or 0
    if left <= 0 then
        if not before or before.name ~= name then write(id, name) end
        return
    end
    -- Troppo in fretta: vale solo l'ultima richiesta, scritta appena possibile.
    local waiting = pending[id]
    pending[id] = { name = name }
    if waiting then return end
    SetTimeout(left, function()
        local want = pending[id]
        pending[id] = nil
        if want and last[id] and last[id].name ~= want.name then write(id, want.name) end
    end)
end)

AddEventHandler('playerDropped', function()
    local id = tonumber(source)
    last[id], pending[id] = nil, nil
end)

-- Al riavvio della risorsa nessuno deve restare con il telefono in mano per gli altri.
AddEventHandler('onResourceStart', function(name)
    if name ~= GetCurrentResourceName() then return end
    for _, id in ipairs(GetPlayers()) do Player(tonumber(id)).state:set('nexoTelefono', false, true) end
end)
