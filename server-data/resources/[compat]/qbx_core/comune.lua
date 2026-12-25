-- Elenchi disponibili sia dal server sia dal client. QB e' l'oggetto di qb-core, che li tiene aggiornati.
QB = exports['qb-core']:GetCoreObject()

local function groups(kind)
    local o = {}
    for n, g in pairs(exports['qb-core']:GetShared(kind) or {}) do
        local c = NX.copy(g)
        c.grades = {}
        for level, v in pairs(g.grades) do c.grades[tonumber(level)] = v end -- Qbox usa i gradi con numeri, QBCore con testo
        o[n] = c
    end
    return o
end
exports('GetJobs', function() return groups('Jobs') end)
exports('GetGangs', function() return groups('Gangs') end)
exports('GetJob', function(n) return groups('Jobs')[n] end)
exports('GetGang', function(n) return groups('Gangs')[n] end)
exports('GetVehiclesByName', function(n) if n then return QB.Shared.Vehicles[n] end return QB.Shared.Vehicles end)
exports('GetVehiclesByHash', function(h) if h then return QB.Shared.VehicleHashes[h] end return QB.Shared.VehicleHashes end)
exports('GetVehiclesByCategory', function(cat)
    local o = {}
    for n, v in pairs(QB.Shared.Vehicles) do o[v.category] = o[v.category] or {} table.insert(o[v.category], n) end
    if cat then return o[cat] or {} end
    return o
end)
exports('GetWeapons', function(h) if h then return QB.Shared.Weapons[h] end return QB.Shared.Weapons end)
exports('GetLocations', function() return {} end)

--- Un giocatore fa parte di uno dei gruppi? filter: nome, elenco di nomi, oppure { nome = grado minimo }
function InGroup(have, filter)
    if type(filter) == 'string' then return have[filter] ~= nil end
    for k, v in pairs(filter or {}) do
        if type(k) == 'number' then if have[v] ~= nil then return true end elseif have[k] and have[k] >= v then return true end
    end
    return false
end
function AllGroups(d)
    local o = {}
    for n, g in pairs(d.jobs or {}) do o[n] = g end
    for n, g in pairs(d.gangs or {}) do o[n] = g end
    if d.job and d.job.name ~= 'unemployed' then o[d.job.name] = d.job.grade.level end
    if d.gang and d.gang.name ~= 'none' then o[d.gang.name] = d.gang.grade.level end
    return o
end
function PrimaryGroups(d) return { [d.job.name] = d.job.grade.level, [d.gang.name] = d.gang.grade.level } end
