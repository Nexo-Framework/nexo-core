-- Veicoli di proprietà NEXO -> tabelle owned_vehicles (ESX) e player_vehicles (QBCore/Qbox).
-- Solo andata: ogni cambio di un veicolo NEXO riscrive le auto del personaggio nelle due tabelle.
-- Le modifiche fatte da altri script direttamente alle tabelle non tornano in NEXO (limite in COMPATIBILITA.md).
local function sync(id)
    local p = Players[tonumber(id) or -1]
    if p and p._ready then NX.dbVehicles(p) end
end

for _, name in ipairs({ 'nexo:vehicleBought', 'nexo:vehicleSold', 'nexo:vehicleSummoned', 'nexo:vehicleParked', 'nexo:vehicleImpounded', 'nexo:vehicleReleased' }) do
    AddEventHandler(name, function(id) CreateThread(function() sync(id) end) end)
end
