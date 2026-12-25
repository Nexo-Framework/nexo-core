-- ench_core finto: stessi exports e stessi avvisi di ServerMain.Api.cs, scritti in Lua. Se cambia l'uno va cambiato l'altro.
local S, Saved, Defs, List = {}, {}, {}, {}
-- Copertura dei ponti (M10.4): ogni export registrato conta le chiamate fatte durante le prove (vedi prova.lua).
CoreCalls = {}
local rawExports = exports
exports = setmetatable({}, {
    __call = function(_, name, fn)
        CoreCalls[name] = 0
        rawExports(name, function(...)
            CoreCalls[name] = (CoreCalls[name] or 0) + 1
            return fn(...)
        end)
    end,
    __index = function(_, name) return rawExports[name] end,
})
-- Conti società (M1/M3) e veicoli di proprietà (M2) del finto ench_core (globali per i test, come Veh).
Soc = {}
Veh = {}
Home = { medico = true, meccanico = true, tassista = true }
local function def(n, l, g, max, u) Defs[n] = { name = n, label = l, weight = g, max = max, usable = u, description = '', image = n .. '.png' } List[#List + 1] = n end
def('acqua', 'Acqua', 500, 10, true) def('panino', 'Panino', 300, 10, true) def('kit', 'Kit medico', 1000, 3, true) def('weapon_pistol', 'Pistola', 1000, 1, true)
def('water', 'Bottiglia d\'acqua', 500, 10, true) -- usato dalla risorsa di esempio (M10.2)
local function foreign() return GetConvar('ench_inventory_active', 'nexo') ~= 'nexo' end
local function info(s, on)
    if not s then return nil end
    local first, last = s.name:match('^(%S+)%s+(.+)$')
    local d = { cid = s.cid, name = s.name, first = first, last = last, female = false, cash = s.cash, bank = s.bank, xp = 0, level = 1, job = s.job, grade = s.grade, food = s.food, water = s.water, extra = s.extra, online = on }
    if on then d.id, d.license, d.character, d.mode, d.alive, d.city, d.duty = s.id, s.license, 0, 'rp', true, s.city, Player(s.id).state.duty == true end
    return d
end
local function save(s) Saved[s.cid] = { cid = s.cid, name = s.name, cash = s.cash, bank = s.bank, job = s.job, grade = s.grade, food = s.food, water = s.water, extra = s.extra, bag = s.bag } end
function Enter(id, cid, name)
    local o = Saved[cid] or { cid = cid, name = name, cash = 500, bank = 5000, job = '', grade = 0, food = 100, water = 100, extra = '', bag = {} }
    local s = {} for k, v in pairs(o) do s[k] = v end
    s.id, s.license, s.city, s.counts = id, 'lic' .. id, true, {}
    S[id] = s
    TriggerEvent('nexo:playerLoaded', id)
end
function Exit(id, dropped) local s = S[id] TriggerEvent('nexo:playerUnloaded', id, dropped) save(s) S[id] = nil end
exports('GetPlayer', function(id) return info(S[tonumber(id)], true) end)
exports('GetPlayers', function() local o = {} for id in pairs(S) do o[#o + 1] = id end return o end)
local function on(cid) for _, s in pairs(S) do if s.cid == cid then return s end end end
exports('GetCharacter', function(cid) local s = on(cid) return info(s or Saved[cid], s ~= nil) end)
exports('SetExtra', function(id, t) local s = S[id] if not s or type(t) ~= 'string' or #t > 60000 then return false end s.extra = t return true end)
exports('SetName', function(id, a, b) local s = S[id] if not s then return false end s.name = a .. ' ' .. b return true end)
exports('SetNeeds', function(id, f, w) local s = S[id] if not s then return false end s.food, s.water = f or s.food, w or s.water TriggerEvent('nexo:needsChanged', id, s.food, s.water) return true end)
exports('Save', function(id) if not S[id] then return false end save(S[id]) return true end)
local function money(id, acc, n, why)
    if type(acc) == 'string' and acc:match('^society:[%w_]+$') then
        local now = Soc[acc] or 0
        if n == 0 or now + n < 0 or now + n > 1000000000 then return false end
        Soc[acc] = now + n
        TriggerEvent('nexo:moneyChanged', tonumber(id) or 0, acc, n, Soc[acc], why or '')
        return true
    end
    local s = S[tonumber(id)]
    if not s or (acc ~= 'cash' and acc ~= 'bank') or n == 0 or s[acc] + n < 0 then return false end
    s[acc] = s[acc] + n
    TriggerEvent('nexo:moneyChanged', s.id, acc, n, s[acc], why or '')
    return true
end
exports('AddMoney', function(id, a, n, w) return money(id, a, n, w) end)
exports('RemoveMoney', function(id, a, n, w) return money(id, a, -n, w) end)
exports('SetMoney', function(id, a, n, w)
    if type(a) == 'string' and a:match('^society:') then local now = Soc[a] or 0 return n >= 0 and (n == now or money(id, a, n - now, w)) end
    local s = S[id]
    return s ~= nil and n >= 0 and (n == s[a] or money(id, a, n - s[a], w))
end)
exports('GetMoney', function(id, a)
    if type(a) == 'string' and a:match('^society:') then return Soc[a] or 0 end
    local s = S[tonumber(id)]
    return s ~= nil and (a == 'cash' or a == 'bank') and s[a] or -1
end)
exports('GetSocietyMoney', function(job) return Soc['society:' .. tostring(job)] or 0 end)
exports('SetJob', function(id, job, grade)
    local s = S[id]
    if not s then return false end
    s.job, s.grade = job, job == '' and 0 or grade
    Player(id).state:set('duty', false, true)
    TriggerEvent('nexo:jobChanged', id, s.job, s.grade)
    return true
end)
exports('SetDuty', function(id, v) local s = S[id] if not s or s.job == '' or Home[s.job] then return false end Player(id).state:set('duty', v == true, true) return true end)
exports('RegisterItem', function(n, l, g, max, u, about, image) if not n:match('^[%w_%-]+$') then return false end if not Defs[n] then List[#List + 1] = n end Defs[n] = { name = n, label = l, weight = g, max = max == 0 and 100000 or max, usable = u, description = about, image = image } return true end)
exports('SetUsable', function(n) if not Defs[n] then return false end Defs[n].usable, Defs[n].hook = true, true return true end)
exports('GetItemList', function() local o = {} for i, n in ipairs(List) do o[i] = Defs[n] end return o end)
local function counts(s) local c = {} for _, i in pairs(s.bag) do c[i.name] = (c[i.name] or 0) + i.count end return c end
local function changed(s)
    local now, was = counts(s), s.counts
    s.counts = now
    for n in pairs(was) do if not now[n] then TriggerEvent('nexo:itemChanged', s.id, n, 0, -was[n]) end end
    for n, c in pairs(now) do if c ~= (was[n] or 0) then TriggerEvent('nexo:itemChanged', s.id, n, c, c - (was[n] or 0)) end end
    TriggerEvent('nexo:bagChanged', s.id)
end
local function weight(s) local w = 0 for _, i in pairs(s.bag) do w = w + i.count * Defs[i.name].weight end return w end
exports('GetItems', function(id)
    local s, o = S[id], {}
    if not s then return nil end
    for slot = 1, 30 do local i = s.bag[slot] if i then o[#o + 1] = { slot = slot, name = i.name, label = Defs[i.name].label, count = i.count, weight = Defs[i.name].weight, meta = i.meta } end end
    return o
end)
exports('GetItemCount', function(id, n, m) local s, c = S[id], 0 if foreign() then return exports.ench_bridge:CountItem(id, n) end for _, i in pairs(s and s.bag or {}) do if i.name == n and (not m or i.meta == m) then c = c + i.count end end return c end)
exports('GetWeight', function(id) local s = S[id] return s and { weight(s), 30000 } or nil end)
exports('CanCarry', function(id, n, c) local s = S[id] return s ~= nil and Defs[n] ~= nil and weight(s) + Defs[n].weight * c <= 30000 end)
exports('AddItem', function(id, n, c, m, slot)
    if foreign() then return exports.ench_bridge:AddItem(id, n, c, m) end
    local s = S[id]
    assert(m == nil or type(m) == 'string', 'meta deve essere json')
    if not s or not Defs[n] or weight(s) + Defs[n].weight * c > 30000 then return false end
    for i = 1, 30 do local b = s.bag[i] if b and b.name == n and b.meta == m then b.count = b.count + c changed(s) return true end end
    for i = 1, 30 do if not s.bag[i] then s.bag[i] = { name = n, count = c, meta = m } changed(s) return true end end
    return false
end)
exports('RemoveItem', function(id, n, c, m, slot)
    local s = S[id]
    if foreign() then return exports.ench_bridge:RemoveItem(id, n, c) end
    if not s or (counts(s)[n] or 0) < c then return false end
    for i = 1, 30 do local b = s.bag[i] if b and b.name == n and c > 0 and (not slot or slot == i) then local t = math.min(c, b.count) b.count, c = b.count - t, c - t if b.count == 0 then s.bag[i] = nil end end end
    changed(s)
    return c == 0
end)
exports('SetItemMeta', function(id, slot, m) S[id].bag[slot].meta = m changed(S[id]) return true end)
exports('ClearItems', function(id, keep) local s = S[id] for i = 1, 30 do if s.bag[i] and not (',' .. keep .. ','):find(',' .. s.bag[i].name .. ',', 1, true) then s.bag[i] = nil end end changed(s) return true end)
exports('AddMoneyOffline', function(cid, a, n) local s = not on(cid) and Saved[cid] if not s or s[a] + n < 0 then return false end s[a] = s[a] + n return true end)
exports('SetJobOffline', function(cid, j, g) local s = not on(cid) and Saved[cid] if not s then return false end s.job, s.grade = j, g return true end)
exports('SetExtraOffline', function(cid, t) local s = not on(cid) and Saved[cid] if not s then return false end s.extra = t return true end)
--- Veicoli di proprietà: elenco per codice personaggio (M2).
exports('GetVehicles', function(cid) local o = {} for _, v in ipairs(Veh[tostring(cid or '')] or {}) do o[#o + 1] = v end return o end)
Stashes = {}
local function box(id, label, slots, grams)
    if type(id) ~= 'string' or id == '' then return nil end
    local b = Stashes[id] or { label = id, slots = 50, grams = 100000, bag = {} }
    b.label, b.slots, b.grams = label or b.label, slots or b.slots, grams or b.grams
    Stashes[id] = b
    return b
end
exports('RegisterStash', function(id, l, s, g) return box(id, l, s, g) ~= nil end)
exports('OpenStash', function(id, stash, l, s, g) if not S[id] or foreign() or not box(stash, l, s, g) then return false end Opened = { id, stash, l, s, g } return true end)
exports('GetStash', function(id)
    local b, o = Stashes[id], {}
    if not b then return nil end
    for i = 1, b.slots do local x = b.bag[i] if x then o[#o + 1] = { slot = i, name = x.name, label = Defs[x.name].label, count = x.count, weight = Defs[x.name].weight, meta = x.meta } end end
    return o
end)
exports('AddToStash', function(id, n, c, m)
    local b = box(id)
    assert(m == nil or type(m) == 'string', 'meta deve essere json')
    if not b or not Defs[n] or weight(b) + Defs[n].weight * c > b.grams then return false end
    for i = 1, b.slots do local x = b.bag[i] if x and x.name == n and x.meta == m then x.count = x.count + c return true end end
    for i = 1, b.slots do if not b.bag[i] then b.bag[i] = { name = n, count = c, meta = m } return true end end
    return false
end)
exports('RemoveFromStash', function(id, n, c)
    local b = box(id)
    if not b or (counts(b)[n] or 0) < c then return false end
    for i = 1, b.slots do local x = b.bag[i] if x and x.name == n and c > 0 then local t = math.min(c, x.count) x.count, c = x.count - t, c - t if x.count == 0 then b.bag[i] = nil end end end
    return true
end)
exports('ClearStash', function(id) local b = box(id) if not b then return false end b.bag = {} return true end)
-- Export di M1 usati dalla risorsa di esempio (M10.2): stessa forma di ServerMain.Framework.cs.
FakeApps, FakeNotices, FakeActions = {}, {}, {}
exports('RegisterPhoneApp', function(id, label, icon, color, rpc, modes)
    if type(id) ~= 'string' or id == '' or type(rpc) ~= 'string' or not rpc:match('^[%w_]+:[%w_]+$') then return false end
    FakeApps[id] = { id = id, label = label, icon = icon or 'phone', color = color or 'slate', rpc = rpc, modes = modes or '' }
    return true
end)
exports('UnregisterPhoneApp', function(id) if not FakeApps[id] then return false end FakeApps[id] = nil return true end)
exports('Notify', function(id, kind, text)
    if not S[tonumber(id)] or type(text) ~= 'string' or text == '' or #text > 240 then return false end
    FakeNotices[#FakeNotices + 1] = { id = tonumber(id), kind = kind or 'info', text = text }
    return true
end)
exports('LogAction', function(who, action, detail)
    if type(action) ~= 'string' or action == '' then return false end
    FakeActions[#FakeActions + 1] = { who = who or 'sistema', action = action, detail = detail or '' }
    return true
end)
