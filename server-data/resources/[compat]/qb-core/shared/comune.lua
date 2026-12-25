-- Parte uguale per server e client: QBCore.Shared e QBCore.Config.
Bridge = exports.ench_bridge
QBShared = { Items = {}, Jobs = {}, Gangs = {}, Vehicles = {}, VehicleHashes = {}, Weapons = {}, StarterItems = {}, ForceJobDefaultDutyAtLogin = false }
QBConfig = {
    MaxPlayers = GetConvarInt('sv_maxclients', 32), DefaultSpawn = vector4(195.2, -933.8, 30.7, 144.5), UpdateInterval = 5, StatusInterval = 5000,
    Money = { MoneyTypes = { cash = 500, bank = 5000, crypto = 0 }, DontAllowMinus = { 'cash', 'bank', 'crypto' }, MinusLimit = 0, PayCheckTimeOut = 10, PayCheckSociety = false },
    Player = { HungerRate = 0, ThirstRate = 0, Bloodtypes = { 'A+', 'A-', 'B+', 'B-', 'AB+', 'AB-', '0+', '0-' } },
    Server = { Closed = false, ClosedReason = '', Uptime = 0, Whitelist = false, PVP = true, Discord = '', CheckDuplicateLicense = true, Permissions = { 'god', 'admin', 'mod' } },
    Commands = { OOCColor = { 255, 151, 133 } }, Notify = { NotificationStyling = { group = false, position = 'right', progress = true } },
}

function QBShared.RandomStr(n) return NX.random('any', n) end
function QBShared.RandomInt(n) return NX.random('num', n) end
function QBShared.SplitStr(s, sep)
    local out, from = {}, 1
    while true do
        local a, b = s:find(sep, from, true)
        out[#out + 1] = s:sub(from, (a or 0) - 1)
        if not a or b < a then return out end
        from = b + 1
    end
end
function QBShared.Trim(v) return NX.trim(v) end
function QBShared.FirstToUpper(v) return v and (v:gsub('^%l', string.upper)) or nil end
function QBShared.Round(v, d) return NX.round(v, d) end
function QBShared.ChangeVehicleExtra(veh, extra, on) if DoesExtraExist(veh, extra) then SetVehicleExtra(veh, extra, not on) end end
function QBShared.SetDefaultVehicleExtras(veh, list)
    for i = 1, 20 do if DoesExtraExist(veh, i) then SetVehicleExtra(veh, i, true) end end
    for i, on in pairs(list or {}) do QBShared.ChangeVehicleExtra(veh, tonumber(i), on) end
end
QBShared.MaleNoGloves, QBShared.FemaleNoGloves = {}, {}
for i = 0, 15 do QBShared.MaleNoGloves[i], QBShared.FemaleNoGloves[i] = true, true end

--- Lavoro o banda nel formato di QBCore: gradi con chiave testuale.
function GroupForQb(g, textKeys)
    local o = { label = g.label, type = g.type, defaultDuty = g.defaultDuty, offDutyPay = g.offDutyPay, grades = {} }
    for level, v in pairs(g.grades) do o.grades[textKeys and tostring(level) or level] = { name = v.name, payment = v.payment, isboss = v.isboss or nil, bankAuth = v.bankAuth } end
    return o
end

QBCore = { Config = QBConfig, Shared = QBShared, Functions = {}, Players = {}, Player = {}, ServerCallbacks = {}, ClientCallbacks = {}, UsableItems = {}, Commands = { List = {}, IgnoreList = {} }, PlayerData = {} }

function QBCore.Debug(what) print(type(what) == 'table' and json.encode(what, { indent = true }) or tostring(what)) end
function QBCore.ShowError(res, msg) print(('^1[%s] %s^7'):format(res, msg)) end
function QBCore.ShowSuccess(res, msg) print(('^2[%s] %s^7'):format(res, msg)) end

exports('GetCoreObject', function(filters)
    if type(filters) ~= 'table' then return QBCore end
    local o = {}
    for _, k in ipairs(filters) do o[k] = QBCore[k] end
    return o
end)
exports('GetShared', function(namespace, item)
    local t = namespace and QBShared[namespace] or QBShared
    return item ~= nil and type(t) == 'table' and t[item] or t
end)
