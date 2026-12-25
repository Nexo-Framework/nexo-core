-- UN SOLO MODO DI USARE L'INVENTARIO, qualunque sia quello installato. Convar ench_inventory:
--   auto (consigliato) = usa quello che trova acceso, altrimenti il nostro
--   nexo | qs-inventory | ox_inventory | qb-inventory | ps-inventory | lj-inventory | codem-inventory | core_inventory | jaksam_inventory
-- Per aggiungerne un altro basta copiare uno dei blocchi qui sotto e cambiare i nomi delle sue funzioni.
local function call(res, name, ...)
    local args = table.pack(...)
    local out = table.pack(pcall(function() return exports[res][name](exports[res], table.unpack(args, 1, args.n)) end))
    if not out[1] then
        NX.log((NX.t('%s: %s non risponde (%s)', '%s: %s is not answering (%s)')):format(res, name, tostring(out[2])))
        return nil
    end
    return table.unpack(out, 2, out.n)
end

local function meta(t) return type(t) == 'table' and next(t) ~= nil and t or nil end
local function encode(t) t = meta(t) return t and json.encode(t) or nil end
local function decode(s)
    if type(s) == 'table' then return s end
    if type(s) ~= 'string' or s == '' then return nil end
    local ok, t = pcall(json.decode, s)
    return ok and type(t) == 'table' and t or nil
end

--- Porta un elenco qualsiasi alla stessa forma: { slot, name, label, count, weight (di un pezzo), meta }.
local function list(raw)
    local out = {}
    for k, v in pairs(type(raw) == 'table' and raw or {}) do
        if type(v) == 'table' and v.name then
            local count = tonumber(v.count or v.amount) or 1
            out[#out + 1] = { slot = tonumber(v.slot) or tonumber(k) or 0, name = v.name, label = v.label, count = count, weight = tonumber(v.weight) or 0, meta = meta(v.metadata or v.info) }
        end
    end
    table.sort(out, function(a, b) return a.slot < b.slot end)
    return out
end

local function sum(items, name)
    local n = 0
    for _, i in ipairs(items) do if i.name:lower() == name:lower() then n = n + i.count end end
    return n
end

-- ------------------------------------------------------------------ gli inventari
local Bags = {}

Bags['nexo'] = {
    count = function(id, name, m) return Core:GetItemCount(id, name, encode(m)) end,
    add = function(id, name, n, m, slot) return Core:AddItem(id, name, n, encode(m), slot) == true end,
    remove = function(id, name, n, m, slot) return Core:RemoveItem(id, name, n, encode(m), slot) == true end,
    can = function(id, name, n) return Core:CanCarry(id, name, n) == true end,
    items = function(id)
        local l = Core:GetItems(id) or {}
        for _, i in ipairs(l) do i.meta = decode(i.meta) end
        return l
    end,
    setMeta = function(id, slot, m) return Core:SetItemMeta(id, slot, encode(m)) == true end,
    clear = function(id, keep) return Core:ClearItems(id, type(keep) == 'table' and table.concat(keep, ',') or keep or '') == true end,
    weight = function(id) local w = Core:GetWeight(id) or { 0, 0 } return w[1], w[2] end,
    stash = function(id, stash, o) return Core:OpenStash(id, stash, o.label or stash, o.slots, o.weight) == true end,
}

local QS = 'qs-inventory'
Bags[QS] = {
    count = function(id, name) return call(QS, 'GetItemTotalAmount', id, name) end,
    add = function(id, name, n, m, slot) return call(QS, 'AddItem', id, name, n, slot, m) end,
    remove = function(id, name, n, m, slot) return call(QS, 'RemoveItem', id, name, n, slot, m) end,
    can = function(id, name, n) return call(QS, 'CanCarryItem', id, name, n) end,
    items = function(id) return list(call(QS, 'GetInventory', id)) end,
    setMeta = function(id, slot, m) return call(QS, 'SetItemMetadata', id, slot, m) end,
    clear = function(id, keep) return call(QS, 'ClearInventory', id, keep) end,
    weight = function(id) local _, w = call(QS, 'GetTotalUsedSlots', id) return w or 0, call(QS, 'GetPlayerMaxWeight', id) or 0 end,
    defs = function() return call(QS, 'GetItemList') end,
    stash = function(id, stash, o) return call(QS, 'RegisterStash', id, stash, o.slots, o.weight, o.label) end,
}

local OX = 'ox_inventory'
Bags[OX] = {
    count = function(id, name, m) return call(OX, 'GetItemCount', id, name, m) end,
    add = function(id, name, n, m, slot) return (call(OX, 'AddItem', id, name, n, m, slot)) end,
    remove = function(id, name, n, m, slot) return (call(OX, 'RemoveItem', id, name, n, m, slot)) end,
    can = function(id, name, n) return call(OX, 'CanCarryItem', id, name, n) end,
    items = function(id)
        local l = list(call(OX, 'GetInventoryItems', id))
        for _, i in ipairs(l) do i.weight = i.count > 0 and math.floor(i.weight / i.count) or 0 end -- ox da' il peso di tutto il mucchio
        return l
    end,
    setMeta = function(id, slot, m) call(OX, 'SetMetadata', id, slot, m or {}) return true end,
    clear = function(id, keep) call(OX, 'ClearInventory', id, keep) return true end,
    weight = function(id) local i = call(OX, 'GetInventory', id) return i and i.weight or 0, i and i.maxWeight or 0 end,
    defs = function() return call(OX, 'Items') end,
    stash = function(id, stash, o)
        call(OX, 'RegisterStash', stash, o.label or stash, o.slots, o.weight, false)
        call(OX, 'forceOpenInventory', id, 'stash', stash)
        return true
    end,
    -- In ox i contanti sono oggetti: li teniamo uguali al portafoglio.
    cash = { cash = 'money', black_money = 'black_money' },
}

--- qb-inventory e i suoi derivati tengono gli oggetti in PlayerData.items: vedi Player.Functions.SetPlayerData nel ponte.
local function qbLike(res, old)
    return {
        blob = true,
        count = function(id, name) local p = NX.player(id) return sum(list(p and p.blob), name) end,
        add = function(id, name, n, m, slot) return call(res, 'AddItem', id, name, n, slot or false, m or false, 'ench_bridge') end,
        remove = function(id, name, n, _, slot) return call(res, 'RemoveItem', id, name, n, slot or false, 'ench_bridge') end,
        can = function(id, name, n) if old then return true end return (call(res, 'CanAddItem', id, name, n)) end,
        items = function(id) local p = NX.player(id) return list(p and p.blob) end,
        setMeta = function(id, slot, m)
            local p = NX.player(id)
            for k, v in pairs(p and type(p.blob) == 'table' and p.blob or {}) do
                if type(v) == 'table' and tonumber(v.slot or k) == slot then v.info = m or {} NX.setBlob(id, p.blob) return true end
            end
            return false
        end,
        clear = function(id, keep) call(res, 'ClearInventory', id, keep) return true end,
        weight = function(id) local p = NX.player(id) local w = 0 for _, i in ipairs(list(p and p.blob)) do w = w + i.weight * i.count end return w, GetConvarInt('ench_max_weight', 120000) end,
        load = function(p) p.blob = call(res, 'LoadInventory', p.id, p.cid) or {} end,
        save = function(p) call(res, 'SaveInventory', p.id, false) end,
        stash = function(id, stash, o)
            if old then TriggerClientEvent('inventory:client:SetCurrentStash', id, stash) call(res, 'OpenInventory', 'stash', stash, { maxweight = o.weight, slots = o.slots }, id)
            else call(res, 'OpenInventory', id, stash, { label = o.label or stash, maxweight = o.weight, slots = o.slots }) end
            return true
        end,
    }
end
Bags['qb-inventory'] = qbLike('qb-inventory', false)
Bags['ps-inventory'] = qbLike('ps-inventory', true)
Bags['lj-inventory'] = qbLike('lj-inventory', true)

local CODEM = 'codem-inventory'
Bags[CODEM] = {
    count = function(id, name) return call(CODEM, 'GetItemsTotalAmount', id, name) end,
    add = function(id, name, n, m, slot) return call(CODEM, 'AddItem', id, name, n, slot, m) end,
    remove = function(id, name, n, _, slot) return call(CODEM, 'RemoveItem', id, name, n, slot) end,
    can = function() return true end, -- la sua documentazione non ha un controllo: se non c'e' posto lo dice AddItem
    items = function(id) local p = NX.player(id) return list(p and call(CODEM, 'GetInventory', p.cid, id)) end,
    setMeta = function(id, slot, m) call(CODEM, 'SetItemMetadata', id, slot, m or {}) return true end,
    clear = function(id) call(CODEM, 'ClearInventory', id) return true end,
    defs = function() return call(CODEM, 'GetItemList') end,
}

local CORE = 'core_inventory'
Bags[CORE] = {
    count = function(id, name) return call(CORE, 'getItemCount', id, name) end,
    add = function(id, name, n, m) return call(CORE, 'addItem', id, name, n, m) end,
    remove = function(id, name, n) return call(CORE, 'removeItem', id, name, n) end,
    can = function(id, name, n, m) return call(CORE, 'canCarry', id, name, n, m) end,
    items = function(id) return list(call(CORE, 'getInventory', id)) end,
    setMeta = function(id, slot, m) call(CORE, 'setMetadata', id, slot, m or {}) return true end,
    clear = function(id) call(CORE, 'clearInventory', id, id) return true end,
    defs = function() return call(CORE, 'getItemsList') end,
    stash = function(id, stash) call(CORE, 'openInventory', id, stash, 'stash', nil, nil, true, nil, false) return true end,
}

local JAKSAM = 'jaksam_inventory'
Bags[JAKSAM] = {
    count = function(id, name, m) return (call(JAKSAM, 'getTotalItemAmount', id, name, m)) end,
    add = function(id, name, n, m, slot) return (call(JAKSAM, 'addItem', id, name, n, m, slot)) end,
    remove = function(id, name, n, m, slot) return (call(JAKSAM, 'removeItem', id, name, n, m, slot)) end,
    can = function(id, name, n) return call(JAKSAM, 'canCarryItem', id, name, n) end,
    items = function(id) local i = call(JAKSAM, 'getInventory', id) return list(i and i.items) end,
    setMeta = function(id, slot, m) return (call(JAKSAM, 'setItemMetadataInSlot', id, slot, m or {})) end,
    weight = function(id) local i = call(JAKSAM, 'getInventory', id) return i and i.totalWeight or 0, i and i.limits and i.limits.maxWeight or 0 end,
    stash = function(id, stash, o)
        call(JAKSAM, 'createInventory', stash, o.label or stash, { maxWeight = o.weight, maxSlots = o.slots }, {}, 'stash')
        call(JAKSAM, 'forceOpenInventory', id, stash)
        return true
    end,
}

-- ------------------------------------------------------------------ scelta
local active, Bag = 'nexo', Bags['nexo']
local ORDER = { QS, OX, 'qb-inventory', 'ps-inventory', 'lj-inventory', CODEM, CORE, JAKSAM }

local function choose()
    local want, found = GetConvar('ench_inventory', 'auto'), 'nexo'
    if want == 'auto' then
        for _, r in ipairs(ORDER) do if GetResourceState(r) == 'started' then found = r break end end
    elseif Bags[want] then
        if want == 'nexo' or GetResourceState(want) == 'started' then found = want end
    else NX.log((NX.t('ench_inventory "%s" non esiste: uso quello di NEXO', 'ench_inventory "%s" does not exist: using the NEXO one')):format(want)) end
    if found ~= active then NX.log(NX.t('inventario in uso: ', 'inventory in use: ') .. found) end
    active, Bag = found, Bags[found]
    -- Lo leggono ench_core (per passare di qui) ed ench_nui (per lasciare liberi TAB, F2 e i numeri).
    SetConvarReplicated('ench_inventory_active', found)
end

AddEventHandler('onResourceStart', function(r) if Bags[r] then choose() end end)
AddEventHandler('onResourceStop', function(r) if r == active then SetTimeout(0, choose) end end)
NX.chooseInventory = choose
function NX.inventoryName() return active end

-- ------------------------------------------------------------------ oggetti: elenco e uso
Defs = {}
local Usable, needs = {}, {}

--- Accetta QBCore ({label, weight, unique, useable, description}) e ox ({label, weight, stack, description}).
function NX.defineItem(name, d)
    if type(name) ~= 'string' or type(d) ~= 'table' or not name:match('^[%w_%-]+$') or #name > 50 then return false end
    local single = d.unique == true or d.stack == false
    Defs[name] = {
        name = name, label = d.label or name, weight = tonumber(d.weight) or 0, unique = single, useable = d.useable == true or d.usable == true or Usable[name] ~= nil,
        shouldClose = d.shouldClose ~= false and d.close ~= false, description = d.description or '', image = type(d.image) == 'string' and d.image or name .. '.png', type = d.type or (name:lower():find('^weapon_') and 'weapon' or 'item'),
        rare = d.rare == true or d.rare == 1, canRemove = d.canRemove ~= false and d.can_remove ~= 0,
    }
    if d.food or d.water then needs[name] = { food = tonumber(d.food) or 0, water = tonumber(d.water) or 0 } end
    Core:RegisterItem(name, Defs[name].label, math.floor(Defs[name].weight), single and 1 or tonumber(d.max) or 0, Defs[name].useable or needs[name] ~= nil, Defs[name].description, Defs[name].image)
    TriggerEvent('ench_bridge:itemDef', name)
    return true
end

function NX.loadItems()
    for _, d in ipairs(Core:GetItemList() or {}) do
        Defs[d.name] = { name = d.name, label = d.label, weight = d.weight, unique = d.max == 1, useable = d.usable, shouldClose = true, description = d.description, image = d.image, type = d.name:find('^weapon_') and 'weapon' or 'item', rare = false, canRemove = true }
    end
    local n = 0
    for name, d in pairs(NX.dati.oggetti) do if NX.defineItem(name, d) then n = n + 1 else NX.log('oggetti.lua: "' .. tostring(name) .. NX.t('" non valido', '" is not valid')) end end
    for name in pairs(needs) do Core:SetUsable(name) end
    return n
end

--- L'inventario di un altro ha il suo elenco: si unisce al nostro, cosi' nomi ed etichette combaciano.
function NX.readForeignDefs()
    if not Bag.defs then return end
    for k, d in pairs(Bag.defs() or {}) do
        if type(d) == 'table' then
            local name = d.name or k
            if type(name) == 'string' then
                Defs[name] = { name = name, label = d.label or name, weight = tonumber(d.weight) or 0, unique = d.unique == true or d.stack == false, useable = d.useable == true or d.usable == true or Usable[name] ~= nil, shouldClose = d.shouldClose ~= false, description = d.description or '', image = type(d.image) == 'string' and d.image or name .. '.png', type = d.type or 'item', rare = false, canRemove = true }
            end
        end
    end
    TriggerEvent('ench_bridge:itemDef')
end

local function itemAt(id, name, slot)
    for _, i in ipairs(Bag.items(id) or {}) do if (slot and i.slot == slot) or (not slot and i.name == name) then return i end end
end

--- style: 'esx' chiama f(id, nome, oggetto) ; 'qb' chiama f(id, oggetto)
function NX.registerUsable(name, style, f)
    if type(name) ~= 'string' or f == nil then return false end
    Usable[name] = { style = style, run = f, from = GetInvokingResource() }
    -- Oggetto mai dichiarato: se l'elenco e' nostro lo si crea con il suo nome, altrimenti lo script non funzionerebbe.
    if Defs[name] then Defs[name].useable = true elseif not Bag.defs then NX.defineItem(name, {}) end
    Core:SetUsable(name)
    return true
end

--- data = l'oggetto come lo passa l'inventario; se manca lo cerca nella borsa.
function NX.use(id, name, data, slot)
    local p, u = NX.player(id), Usable[name]
    if not p then return false end
    if not u then
        local n = needs[name]
        if not n or not NX.removeItem(id, name, 1, nil, slot) then return false end
        Core:SetNeeds(id, math.min(100, p.hunger + n.food), math.min(100, p.thirst + n.water))
        return true
    end
    if type(data) ~= 'table' then
        local i = itemAt(id, name, slot) or { slot = slot or 0, name = name, count = 1 }
        local d = Defs[name] or {}
        data = { name = name, slot = i.slot, amount = i.count, count = i.count, info = i.meta or {}, metadata = i.meta or {}, label = d.label or name, weight = d.weight or 0, type = d.type or 'item', unique = d.unique, useable = true, image = d.image, description = d.description }
    end
    local ok, err
    if u.style == 'esx' then ok, err = pcall(u.run, id, name, data) else ok, err = pcall(u.run, id, data) end
    if not ok then NX.log((NX.t('uso di %s (%s): %s', 'using %s (%s): %s')):format(name, tostring(u.from), tostring(err))) end
    return ok
end

AddEventHandler('nexo:useItem', function(id, name, slot) NX.use(id, name, nil, slot) end)
AddEventHandler('onResourceStop', function(r) for n, u in pairs(Usable) do if u.from == r then Usable[n] = nil end end end)

-- ------------------------------------------------------------------ borsa
local function amount(n) n = math.floor(tonumber(n) or 1) return n >= 1 and n or nil end
local function changed(id, name, delta) if active ~= 'nexo' then TriggerEvent('ench_bridge:item', id, name, NX.countItem(id, name), delta) end end

function NX.countItem(id, name, m) return type(name) == 'string' and NX.player(id) and math.floor(tonumber(Bag.count(tonumber(id), name, meta(m))) or 0) or 0 end

function NX.addItem(id, name, n, m, slot)
    n = amount(n)
    if not n or type(name) ~= 'string' or not NX.player(id) then return false end
    -- Alcuni inventari non restituiscono niente: conta solo un "no" esplicito.
    local ok = Bag.add(tonumber(id), name, n, meta(m), tonumber(slot)) ~= false
    if ok then changed(id, name, n) end
    return ok
end

function NX.removeItem(id, name, n, m, slot)
    n = amount(n)
    if not n or type(name) ~= 'string' or not NX.player(id) or NX.countItem(id, name) < n then return false end
    local ok = Bag.remove(tonumber(id), name, n, meta(m), tonumber(slot)) ~= false
    if ok then changed(id, name, -n) end
    return ok
end

function NX.canCarry(id, name, n)
    n = amount(n)
    return n ~= nil and type(name) == 'string' and NX.player(id) ~= nil and Bag.can(tonumber(id), name, n) ~= false
end

function NX.items(id)
    local l = NX.player(id) and Bag.items(tonumber(id)) or {}
    for _, i in ipairs(l) do i.label = i.label or Defs[i.name] and Defs[i.name].label or i.name end
    return l
end

function NX.setBlob(id, items)
    local p = NX.player(id)
    if not p then return end
    p.blob = items
    TriggerEvent('ench_bridge:bag', id)
end

AddEventHandler('nexo:itemChanged', function(id, name, count, delta) if active == 'nexo' and NX.player(id) then TriggerEvent('ench_bridge:item', id, name, count, delta) end end)
AddEventHandler('nexo:bagChanged', function(id) if active == 'nexo' and NX.player(id) then TriggerEvent('ench_bridge:bag', id) end end)

function NX.inventoryLoad(p) if Bag.load then Bag.load(p) end end
function NX.inventoryUnload(p) if Bag.save then Bag.save(p) end end

--- Contanti come oggetto (ox): dopo ogni cambio del portafoglio si corregge il mucchio.
function NX.inventoryMoney(p, account)
    local item = Bag.cash and Bag.cash[account]
    if not item or p._syncing then return end
    p._syncing = true
    local diff = NX.balance(p, account) - (tonumber(Bag.count(p.id, item)) or 0)
    if diff > 0 then Bag.add(p.id, item, diff) elseif diff < 0 then Bag.remove(p.id, item, -diff) end
    p._syncing = nil
end

--- Il contrario: l'inventario dice quanti contanti ha (buttati a terra, dati a un altro, raccolti).
exports('CashFromBag', function(id, account, value)
    local p = NX.player(id)
    if not p or p._syncing or NX.balance(p, account) == value then return end
    p._syncing = true
    NX.setMoney(id, account, value, 'inventario')
    p._syncing = nil
end)
exports('SyncCash', function(id) local p = NX.player(id) if p then NX.inventoryMoney(p, 'cash') NX.inventoryMoney(p, 'black_money') end end)

-- ------------------------------------------------------------------ funzioni per i ponti e per ench_core
exports('InventoryName', function() return active end)
exports('CountItem', function(id, name, m) return NX.countItem(id, name, decode(m)) end)
exports('AddItem', function(id, name, n, m, slot) return NX.addItem(id, name, n, decode(m), slot) end)
exports('RemoveItem', function(id, name, n, m, slot) return NX.removeItem(id, name, n, decode(m), slot) end)
exports('CanCarryItem', NX.canCarry)
exports('Items', NX.items)
exports('SetItemMeta', function(id, slot, m) return NX.player(id) ~= nil and Bag.setMeta ~= nil and Bag.setMeta(tonumber(id), tonumber(slot), decode(m)) ~= false end)
exports('ClearItems', function(id, keep) return NX.player(id) ~= nil and Bag.clear ~= nil and Bag.clear(tonumber(id), keep) ~= false end)
exports('Weight', function(id) if not NX.player(id) or not Bag.weight then return 0, 0 end return Bag.weight(tonumber(id)) end)
exports('SetBlob', NX.setBlob)
exports('ItemDefs', function() return Defs end)
exports('ItemDef', function(name) return Defs[name] end)
exports('DefineItem', function(name, d) return NX.defineItem(name, d) end)
exports('RegisterUsable', NX.registerUsable)
exports('CanUse', function(name) local u = Usable[name] return u and u.run or nil, u and u.style or nil end)
exports('Use', NX.use)
exports('TakeWeapons', function(id)
    local n = 0
    for _, i in ipairs(NX.items(id)) do if i.name:lower():find('^weapon_') and NX.removeItem(id, i.name, i.count, nil, i.slot) then n = n + i.count end end
    return n
end)
exports('OpenStash', function(id, stash, o)
    if not NX.player(id) or type(stash) ~= 'string' then return false end
    if not Bag.stash then
        TriggerClientEvent('ench_nui:client:push', id, NX.notice(NX.t('Con questo inventario i depositi li apre solo lo script', 'With this inventory only the script can open storages'), 'error'))
        return false
    end
    o = type(o) == 'table' and o or {}
    return Bag.stash(tonumber(id), stash, { slots = tonumber(o.slots) or 50, weight = tonumber(o.maxweight or o.maxWeight or o.weight) or 100000, label = o.label }) ~= false
end)

-- ------------------------------------------------------------------ depositi letti e cambiati da uno script
--- Contenuto di un deposito nella forma di list(); solo con il nostro inventario, gli altri hanno le loro funzioni.
local function stashItems(stash)
    local l = active == 'nexo' and type(stash) == 'string' and Core:GetStash(stash) or {}
    for _, i in ipairs(l) do i.meta = decode(i.meta) end
    return l
end
exports('StashItems', stashItems)
exports('AddToStash', function(stash, name, n, m) return active == 'nexo' and amount(n) ~= nil and Core:AddToStash(stash, name, amount(n), encode(m)) == true end)
exports('RemoveFromStash', function(stash, name, n, m) return active == 'nexo' and amount(n) ~= nil and Core:RemoveFromStash(stash, name, amount(n), encode(m)) == true end)

-- ------------------------------------------------------------------ script che chiamano un inventario per nome
-- Molti script non passano dal framework ma scrivono exports['qb-inventory']:OpenInventory(...). Con il nostro inventario in uso
-- rispondiamo noi alle funzioni piu' comuni, solo lato server. Le aperture chieste dal client restano fuori: chiunque aprirebbe qualsiasi deposito.
local function isPlayer(inv) return tonumber(inv) ~= nil and NX.player(tonumber(inv)) ~= nil end
local function put(inv, name, n, m, slot)
    if isPlayer(inv) then return NX.addItem(tonumber(inv), name, n, m, slot or nil) end
    return type(inv) == 'string' and amount(n) ~= nil and Core:AddToStash(inv, name, amount(n), encode(m)) == true
end
local function take(inv, name, n, m, slot)
    if isPlayer(inv) then return NX.removeItem(tonumber(inv), name, n, m, slot or nil) end
    return type(inv) == 'string' and amount(n) ~= nil and Core:RemoveFromStash(inv, name, amount(n), encode(m)) == true
end
local function content(inv) if isPlayer(inv) then return NX.items(tonumber(inv)) end return stashItems(inv) end
local function total(inv, name) if isPlayer(inv) then return NX.countItem(tonumber(inv), name) end return sum(content(inv), name) end
local function open(id, stash, slots, weight, label) return exports.ench_bridge:OpenStash(id, stash, { slots = slots, weight = weight, label = label }) end
--- Oggetti con i nomi dei campi di QBCore e Quasar, al loro posto.
local function qbItems(inv)
    local out = {}
    for _, i in ipairs(content(inv)) do
        local d = Defs[i.name] or {}
        out[i.slot] = { name = i.name, label = i.label or d.label or i.name, amount = i.count, info = i.meta or {}, slot = i.slot, weight = i.weight, type = d.type or 'item', image = d.image, unique = d.unique, useable = d.useable }
    end
    return out
end
local function has(id, items, n)
    if type(items) ~= 'table' then return total(id, items) >= (tonumber(n) or 1) end
    for k, v in pairs(items) do
        local name, need = v, n
        if type(k) == 'string' then name, need = k, v end
        if total(id, name) < (tonumber(need) or 1) then return false end
    end
    return true
end

local QBLIKE = {
    AddItem = function(inv, name, n, slot, info) return put(inv, name, n or 1, info, slot) end,
    RemoveItem = function(inv, name, n, slot) return take(inv, name, n or 1, nil, slot) end,
    HasItem = has,
    CanAddItem = function(id, name, n) return NX.canCarry(id, name, n or 1) end,
    GetItemCount = function(id, items) if type(items) ~= 'table' then return total(id, items) end local c = 0 for _, n in pairs(items) do c = c + total(id, n) end return c end,
    GetItemByName = function(id, name) for _, i in pairs(qbItems(id)) do if i.name == name then return i end end end,
    GetItemBySlot = function(id, slot) return qbItems(id)[tonumber(slot)] end,
    GetInventory = function(inv) return { items = qbItems(inv) } end,
    ClearStash = function(stash) return Core:ClearStash(stash) == true end,
    CreateInventory = function(stash, d) d = type(d) == 'table' and d or {} return Core:RegisterStash(stash, d.label, d.slots, d.maxweight) == true end,
    OpenInventory = function(id, stash, d)
        if type(stash) ~= 'string' then return false end
        d = type(d) == 'table' and d or {}
        return open(id, stash, d.slots, d.maxweight, d.label)
    end,
}
local registered = {}
local STAND_IN = {
    ['qb-inventory'] = QBLIKE, ['ps-inventory'] = QBLIKE, ['lj-inventory'] = QBLIKE,
    ['qs-inventory'] = {
        AddItem = QBLIKE.AddItem, RemoveItem = QBLIKE.RemoveItem, CanCarryItem = QBLIKE.CanAddItem, GetInventory = qbItems,
        GetItemTotalAmount = function(id, name) return total(id, name) end,
        RegisterStash = function(id, stash, slots, weight, label) return open(id, stash, slots, weight, label) end,
    },
    ox_inventory = {
        AddItem = function(inv, name, n, m, slot) return put(inv, name, n or 1, type(m) == 'table' and m or nil, slot) end,
        RemoveItem = function(inv, name, n, m, slot) return take(inv, name, n or 1, type(m) == 'table' and m or nil, slot) end,
        CanCarryItem = function(id, name, n) return NX.canCarry(id, name, n or 1) end,
        GetItemCount = function(inv, name) return total(inv, name) end,
        GetInventoryItems = function(inv)
            local out = {}
            for _, i in ipairs(content(inv)) do out[i.slot] = { name = i.name, label = i.label, count = i.count, slot = i.slot, weight = i.weight * i.count, metadata = i.meta or {} } end
            return out
        end,
        ClearInventory = function(inv) if isPlayer(inv) then return Core:ClearItems(tonumber(inv), '') == true end return Core:ClearStash(inv) == true end,
        --- owner = true: un deposito a testa, come fa ox.
        RegisterStash = function(stash, label, slots, weight, owner) registered[stash] = { label = label, slots = slots, weight = weight, owner = owner } if not owner then Core:RegisterStash(stash, label, slots, weight) end end,
        forceOpenInventory = function(id, kind, data)
            local stash = type(data) == 'table' and data.id or data
            local p, r = NX.player(id), registered[stash]
            if kind ~= 'stash' or not p or not r then return false end
            local own = type(data) == 'table' and data.owner or r.owner
            return open(id, own and ('%s:%s'):format(stash, own == true and p.cid or own) or stash, r.slots, r.weight, r.label)
        end,
    },
}
for res, list in pairs(STAND_IN) do
    for name, f in pairs(list) do
        -- E' l'evento con cui FiveM cerca una funzione di un'altra risorsa. Se l'inventario vero e' acceso stiamo zitti.
        AddEventHandler(('__cfx_export_%s_%s'):format(res, name), function(give) if active == 'nexo' and GetResourceState(res) ~= 'started' then give(f) end end)
    end
end
