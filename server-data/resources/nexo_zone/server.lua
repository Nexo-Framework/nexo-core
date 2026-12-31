-- Il server annulla colpi, lanci ed esplosioni quando chi attacca o chi e' colpito sta in una zona verde.
-- Vale anche per chi spara da fuori e per chi ha il client modificato.
-- EN: the server cancels hits, throws and explosions if either side is in a safe zone.
local function rp(id)
    local g = Player(id)
    return g ~= nil and Config.Modi[g.state.gamemode] == true
end

local function dentro(entita) return entita ~= 0 and DoesEntityExist(entita) and ZonaDi(GetEntityCoords(entita)) ~= nil end

--- true se chi attacca gioca all'RP ed e' in zona.
local function attaccaDaDentro(id) return dentro(GetPlayerPed(id)) end

AddEventHandler('weaponDamageEvent', function(da, colpo)
    if not rp(da) then return end
    if attaccaDaDentro(da) then CancelEvent() return end
    local lista = colpo.hitGlobalIds
    if type(lista) ~= 'table' or #lista == 0 then lista = { colpo.hitGlobalId } end
    for _, rete in ipairs(lista) do
        if rete and rete ~= 0 and dentro(NetworkGetEntityFromNetworkId(rete)) then CancelEvent() return end
    end
end)

AddEventHandler('explosionEvent', function(da, e)
    if not rp(da) then return end
    if attaccaDaDentro(da) or (e.posX and ZonaDi(vector3(e.posX, e.posY, e.posZ))) then CancelEvent() end
end)

AddEventHandler('startProjectileEvent', function(da)
    if rp(da) and attaccaDaDentro(da) then CancelEvent() end
end)

--- Angoli delle zone per la mappa sul tablet (nexo_mappa): { x1, y1, x2, y2, x3, y3, x4, y4 }. | EN: zone corners for the map tablet.
exports('elenco', function()
    local t = {}
    for _, z in ipairs(Config.Zone) do
        local p = {}
        for _, s in ipairs({ { -1, -1 }, { 1, -1 }, { 1, 1 }, { -1, 1 } }) do
            local dx, dy = s[1] * z.lungo / 2, s[2] * z.largo / 2
            p[#p + 1] = z.x + dx * z.cos - dy * z.sin
            p[#p + 1] = z.y + dx * z.sin + dy * z.cos
        end
        t[#t + 1] = p
    end
    return t
end)
