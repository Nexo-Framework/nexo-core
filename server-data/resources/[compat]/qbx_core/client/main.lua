-- Exports di Qbox lato client.
local function data() return QB.Functions.GetPlayerData() or {} end

local function notify(text, kind, ms, sub)
    if type(text) == 'table' then text, sub = text.text or '', text.caption or sub end
    NX.notify(sub and sub ~= '' and (tostring(text) .. ': ' .. tostring(sub)) or text, kind)
end
exports('Notify', notify)
RegisterNetEvent('qbx_core:nx:notify', notify)

exports('GetPlayerData', data)
exports('HasPrimaryGroup', function(filter) local d = data() return d.job ~= nil and InGroup(PrimaryGroups(d), filter) end)
exports('HasGroup', function(filter) local d = data() return d.job ~= nil and InGroup(AllGroups(d), filter) end)
exports('GetGroups', function() return AllGroups(data()) end)

QB.Functions.CreateClientCallback('qbx_core:nx:class', function(cb, model) cb(GetVehicleClassFromName(NX.hash(model))) end)
