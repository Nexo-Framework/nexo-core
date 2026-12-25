-- Parte uguale per server e client.
ESX = {}
Bridge = exports.ench_bridge

Config = {
    Locale = GetConvar('esx:locale', NX.lang), Accounts = { bank = { label = NX.t('Banca', 'Bank'), round = true, icon = 'bank' }, black_money = { label = NX.t('Soldi sporchi', 'Dirty money'), round = true, icon = 'black_money' }, money = { label = NX.t('Contanti', 'Cash'), round = true, icon = 'money' } },
    MaxWeight = 30, EnableDefaultInventory = false, EnableDebug = false, EnablePaycheck = true, Multichar = true, Identity = true, DefaultJobDuty = false, AdminGroups = { admin = true, superadmin = true }, PlayerFunctionOverride = false,
}

--- L'inventario puo' cambiare dopo l'avvio: si legge al momento.
function Config.refresh()
    local names = { ox_inventory = 'ox', ['qs-inventory'] = 'qs' }
    local bag = GetConvar('ench_inventory_active', 'nexo')
    Config.CustomInventory = names[bag] or (bag ~= 'nexo' and bag) or false
    Config.OxInventory = bag == 'ox_inventory'
    return Config
end
Config.refresh()

function ESX.GetConfig(key)
    local c = Config.refresh()
    if key then return c[key] end
    local copy = {}
    for k, v in pairs(c) do if type(v) ~= 'function' then copy[k] = v end end
    return copy
end

function ESX.GetRandomString(n) return NX.random('any', n or 1) end

-- ------------------------------------------------------------------ numeri e tabelle
ESX.Math = {}
function ESX.Math.Round(v, d) return NX.round(v or 0, d) end
function ESX.Math.Trim(v) return NX.trim(v) end
function ESX.Math.Random(a, b) return math.random(a or 0, b or 100) end
function ESX.Math.GroupDigits(v)
    local sign, digits, rest = tostring(v):match('^([^%d]*%d)(%d*)(.-)$')
    return sign and sign .. digits:reverse():gsub('(%d%d%d)', '%1.'):reverse() .. rest or tostring(v)
end
function ESX.Math.GetHeadingFromCoords(from, to) return (math.deg(math.atan(to.y - from.y, to.x - from.x)) - 90.0) % 360.0 end

ESX.Table = {}
local T = ESX.Table
function T.SizeOf(t) local n = 0 for _ in pairs(t or {}) do n = n + 1 end return n end
function T.Set(t) local s = {} for _, v in ipairs(t) do s[v] = true end return s end
function T.IndexOf(t, value) for i = 1, #t do if t[i] == value then return i end end return -1 end
function T.LastIndexOf(t, value) for i = #t, 1, -1 do if t[i] == value then return i end end return -1 end
function T.Find(t, f) for i = 1, #t do if f(t[i]) then return t[i] end end end
function T.FindIndex(t, f) for i = 1, #t do if f(t[i]) then return i end end return -1 end
function T.Filter(t, f) local o = {} for i = 1, #t do if f(t[i]) then o[#o + 1] = t[i] end end return o end
function T.Map(t, f) local o = {} for i = 1, #t do o[i] = f(t[i], i) end return o end
function T.Reverse(t) local o = {} for i = #t, 1, -1 do o[#o + 1] = t[i] end return o end
function T.Clone(t) return NX.copy(t) end
function T.Concat(a, b) local o = {} for i = 1, #a do o[i] = a[i] end for i = 1, #b do o[#o + 1] = b[i] end return o end
function T.Join(t, sep) local o = {} for i = 1, #t do o[i] = tostring(t[i]) end return table.concat(o, sep or ',') end
function T.TableContains(t, value) for _, v in pairs(t) do if type(value) == 'table' and T.TableContains(value, v) or v == value then return true end end return false end
function T.ToArray(t) local o = {} for _, v in pairs(t) do o[#o + 1] = v end return o end
function T.Wipe(t) for k in pairs(t) do t[k] = nil end return t end
function T.Sort(t, order)
    local keys, i = {}, 0
    for k in pairs(t) do keys[#keys + 1] = k end
    if order then table.sort(keys, function(a, b) return order(t, a, b) end) else table.sort(keys) end
    return function() i = i + 1 if keys[i] ~= nil then return keys[i], t[keys[i]] end end
end

function ESX.DumpTable(t, depth)
    if type(t) ~= 'table' then return tostring(t) end
    depth = depth or 0
    if depth > 8 then return '...' end
    local out = '{\n'
    for k, v in pairs(t) do out = out .. ('  '):rep(depth + 1) .. '[' .. tostring(k) .. '] = ' .. ESX.DumpTable(v, depth + 1) .. ',\n' end
    return out .. ('  '):rep(depth) .. '}'
end
function ESX.Round(v, d) return NX.round(v, d) end

-- ------------------------------------------------------------------ timer annullabili
local dead, nextId = {}, 0
function ESX.SetTimeout(ms, f)
    nextId = nextId + 1
    local id = nextId
    SetTimeout(ms, function() if dead[id] then dead[id] = nil else f() end end)
    return id
end
function ESX.ClearTimeout(id) if id then dead[id] = true end end

-- ------------------------------------------------------------------ armi: servono il nome e l'etichetta
local WEAPONS = { KNIFE = 'Coltello', NIGHTSTICK = 'Manganello', HAMMER = 'Martello', BAT = 'Mazza', CROWBAR = 'Piede di porco', PISTOL = 'Pistola', PISTOL_MK2 = 'Pistola Mk2', COMBATPISTOL = 'Pistola da combattimento', APPISTOL = 'Pistola AP', PISTOL50 = 'Pistola calibro 50', HEAVYPISTOL = 'Pistola pesante', VINTAGEPISTOL = 'Pistola vintage', SNSPISTOL = 'Pistola SNS', REVOLVER = 'Revolver', STUNGUN = 'Taser', FLAREGUN = 'Lanciarazzi', MICROSMG = 'Micro SMG', SMG = 'SMG', ASSAULTSMG = 'SMG d\'assalto', COMBATPDW = 'PDW', MACHINEPISTOL = 'Pistola mitragliatrice', PUMPSHOTGUN = 'Fucile a pompa', SAWNOFFSHOTGUN = 'Fucile a canne mozze', ASSAULTSHOTGUN = 'Fucile d\'assalto a pompa', BULLPUPSHOTGUN = 'Fucile bullpup', HEAVYSHOTGUN = 'Fucile pesante', ASSAULTRIFLE = 'Fucile d\'assalto', CARBINERIFLE = 'Carabina', ADVANCEDRIFLE = 'Fucile avanzato', SPECIALCARBINE = 'Carabina speciale', BULLPUPRIFLE = 'Fucile bullpup d\'assalto', COMPACTRIFLE = 'Fucile compatto', MG = 'Mitragliatrice', COMBATMG = 'Mitragliatrice da combattimento', SNIPERRIFLE = 'Fucile di precisione', HEAVYSNIPER = 'Fucile di precisione pesante', MARKSMANRIFLE = 'Fucile da tiratore', MOLOTOV = 'Molotov', GRENADE = 'Granata', SMOKEGRENADE = 'Granata fumogena', FLASHLIGHT = 'Torcia', FIREEXTINGUISHER = 'Estintore', PETROLCAN = 'Tanica', PARACHUTE = 'Paracadute', SWITCHBLADE = 'Coltello a scatto', MACHETE = 'Machete', KNUCKLE = 'Tirapugni', DAGGER = 'Pugnale', BOTTLE = 'Bottiglia rotta', GOLFCLUB = 'Mazza da golf', HATCHET = 'Accetta', POOLCUE = 'Stecca', WRENCH = 'Chiave inglese' }
if NX.lang == 'en' then
    WEAPONS = { KNIFE = 'Knife', NIGHTSTICK = 'Nightstick', HAMMER = 'Hammer', BAT = 'Bat', CROWBAR = 'Crowbar', PISTOL = 'Pistol', PISTOL_MK2 = 'Pistol Mk2', COMBATPISTOL = 'Combat pistol', APPISTOL = 'AP pistol', PISTOL50 = 'Pistol .50', HEAVYPISTOL = 'Heavy pistol', VINTAGEPISTOL = 'Vintage pistol', SNSPISTOL = 'SNS pistol', REVOLVER = 'Revolver', STUNGUN = 'Taser', FLAREGUN = 'Flare gun', MICROSMG = 'Micro SMG', SMG = 'SMG', ASSAULTSMG = 'Assault SMG', COMBATPDW = 'Combat PDW', MACHINEPISTOL = 'Machine pistol', PUMPSHOTGUN = 'Pump shotgun', SAWNOFFSHOTGUN = 'Sawed-off shotgun', ASSAULTSHOTGUN = 'Assault shotgun', BULLPUPSHOTGUN = 'Bullpup shotgun', HEAVYSHOTGUN = 'Heavy shotgun', ASSAULTRIFLE = 'Assault rifle', CARBINERIFLE = 'Carbine rifle', ADVANCEDRIFLE = 'Advanced rifle', SPECIALCARBINE = 'Special carbine', BULLPUPRIFLE = 'Bullpup rifle', COMPACTRIFLE = 'Compact rifle', MG = 'MG', COMBATMG = 'Combat MG', SNIPERRIFLE = 'Sniper rifle', HEAVYSNIPER = 'Heavy sniper', MARKSMANRIFLE = 'Marksman rifle', MOLOTOV = 'Molotov', GRENADE = 'Grenade', SMOKEGRENADE = 'Smoke grenade', FLASHLIGHT = 'Flashlight', FIREEXTINGUISHER = 'Fire extinguisher', PETROLCAN = 'Jerry can', PARACHUTE = 'Parachute', SWITCHBLADE = 'Switchblade', MACHETE = 'Machete', KNUCKLE = 'Brass knuckles', DAGGER = 'Dagger', BOTTLE = 'Broken bottle', GOLFCLUB = 'Golf club', HATCHET = 'Hatchet', POOLCUE = 'Pool cue', WRENCH = 'Wrench' }
end
local function weapon(name)
    name = tostring(name):upper():gsub('^WEAPON_', '')
    return { name = 'WEAPON_' .. name, label = WEAPONS[name] or (name:sub(1, 1) .. name:sub(2):lower():gsub('_', ' ')), components = {}, tints = {}, ammo = { label = NX.t('Colpi', 'Rounds'), hash = 0 } }
end
function ESX.GetWeapon(name) local w = weapon(name) return T.IndexOf(ESX.GetWeaponList(), w), w end
function ESX.GetWeaponLabel(name) return weapon(name).label end
function ESX.GetWeaponComponent() return nil end
function ESX.GetWeaponFromHash(hash) for n in pairs(WEAPONS) do if joaat('WEAPON_' .. n) == hash then return weapon(n) end end end
function ESX.GetWeaponList(byHash)
    local o = {}
    for n in pairs(WEAPONS) do if byHash then o[joaat('WEAPON_' .. n)] = weapon(n) else o[#o + 1] = weapon(n) end end
    return o
end

exports('getSharedObject', function() return ESX end)
