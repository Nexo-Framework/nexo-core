-- xPlayer: la "scheda" che gli script ESX ricevono. I dati veri restano in ench_core; qui c'e' una copia che si aggiorna da sola.
XPlayers = {}       -- id -> xPlayer
XByIdentifier = {}  -- codice del personaggio -> xPlayer

local TO_CORE = { money = 'cash', bank = 'bank', black_money = 'black_money' }
ACCOUNT_OF = { cash = 'money', bank = 'bank', black_money = 'black_money' }
local LABEL = { money = NX.t('Contanti', 'Cash'), bank = NX.t('Banca', 'Bank'), black_money = NX.t('Soldi sporchi', 'Dirty money') }
local ORDER = { 'bank', 'black_money', 'money' }

function JobForEsx(j)
    return { id = j.name, name = j.name, label = j.label, type = j.type, onDuty = j.duty == true, whitelisted = false, grade = j.grade, grade_name = j.gradeKey, grade_label = j.gradeName, grade_salary = j.payment, skin_male = {}, skin_female = {} }
end

local function balance(p, account) return account == 'money' and p.cash or account == 'bank' and p.bank or p.acc.black_money end

function RefreshInventory(self)
    local items, weight = {}, Bridge:Weight(self.source)
    local held = {}
    for _, i in ipairs(Bridge:Items(self.source) or {}) do
        local h = held[i.name] or { count = 0 }
        h.count, h.slot, h.meta, h.label = h.count + i.count, h.slot or i.slot, h.meta or i.meta, i.label
        held[i.name] = h
    end
    -- ESX elenca tutti gli oggetti esistenti, con quantita' 0 per quelli che mancano: diversi script ci contano.
    for name, d in pairs(ESX.Items) do
        local h = held[name]
        items[#items + 1] = { name = name, count = h and h.count or 0, label = d.label, weight = d.weight, usable = d.useable == true, rare = d.rare, canRemove = d.canRemove, slot = h and h.slot, metadata = h and h.meta }
        held[name] = nil
    end
    for name, h in pairs(held) do items[#items + 1] = { name = name, count = h.count, label = h.label or name, weight = 0, usable = false, rare = false, canRemove = true, slot = h.slot, metadata = h.meta } end
    table.sort(items, function(a, b) return a.label < b.label end)
    self.inventory, self.weight = items, weight or 0
end

function CreateXPlayer(p)
    local self = {
        source = p.id, playerId = p.id, identifier = p.cid, license = p.license, ssn = p.cid, group = Bridge:IsAdmin(p.id) and 'admin' or 'user', admin = Bridge:IsAdmin(p.id),
        name = p.name, firstName = p.first, lastName = p.last, dateofbirth = p.info.birthdate, sex = p.female and 'f' or 'm', height = p.info.height, dead = not p.alive,
        job = JobForEsx(p.job), accounts = {}, inventory = {}, loadout = {}, weight = 0, maxWeight = 30000, metadata = p.meta, variables = {}, paycheckEnabled = true, lastPlaytime = 0, loadedAt = os.time(),
    }
    for i, a in ipairs(ORDER) do self.accounts[i] = { name = a, money = balance(p, a), label = LABEL[a], round = true, index = i } end
    self.variables = { sex = self.sex, firstName = p.first, lastName = p.last, dateofbirth = p.info.birthdate, height = p.info.height, phoneNumber = p.info.phone, phone_number = p.info.phone }
    local id = p.id
    local function known(item) return ESX.Items[item] ~= nil or tostring(item):lower():find('^weapon_') ~= nil end

    function self.triggerEvent(name, ...) TriggerClientEvent(name, id, ...) end
    function self.kick(reason) DropPlayer(tostring(id), tostring(reason or '')) end
    function self.getPlayTime() return os.time() - self.loadedAt end
    function self.getIdentifier() return self.identifier end
    function self.getSSN() return self.ssn end
    function self.getName() return self.name end
    function self.setName(name)
        local first, last = tostring(name):match('^(%S+)%s+(.+)$')
        if first and Bridge:SetInfo(id, 'firstname', first) then Bridge:SetInfo(id, 'lastname', last) end
    end
    function self.getCoords(vector, heading)
        local ped = GetPlayerPed(id)
        local c, h = GetEntityCoords(ped), GetEntityHeading(ped)
        if vector then return heading and vector4(c.x, c.y, c.z, h) or vector3(c.x, c.y, c.z) end
        return { x = c.x, y = c.y, z = c.z, heading = h }
    end
    function self.setCoords(c)
        local ped = GetPlayerPed(id)
        SetEntityCoords(ped, c.x + 0.0, c.y + 0.0, c.z + 0.0, false, false, false, false)
        local h = c.w or c.heading
        if h then SetEntityHeading(ped, h + 0.0) end
    end
    self.updateCoords = function() end

    -- soldi
    function self.getAccounts(minimal)
        if not minimal then return self.accounts end
        local o = {}
        for _, a in ipairs(self.accounts) do o[a.name] = a.money end
        return o
    end
    function self.getAccount(name) for _, a in ipairs(self.accounts) do if a.name == name then return a end end end
    function self.setAccountMoney(name, amount, reason) return TO_CORE[name] ~= nil and Bridge:SetMoney(id, TO_CORE[name], amount, reason) end
    function self.addAccountMoney(name, amount, reason)
        amount = tonumber(amount)
        return TO_CORE[name] ~= nil and amount ~= nil and amount > 0 and Bridge:Money(id, TO_CORE[name], amount, reason)
    end
    function self.removeAccountMoney(name, amount, reason)
        amount = tonumber(amount)
        return TO_CORE[name] ~= nil and amount ~= nil and amount > 0 and Bridge:Money(id, TO_CORE[name], -amount, reason)
    end
    self.chargeAccount = self.removeAccountMoney
    function self.getMoney() return self.getAccount('money').money end
    function self.setMoney(n, reason) return self.setAccountMoney('money', n, reason) end
    function self.addMoney(n, reason) return self.addAccountMoney('money', n, reason) end
    function self.removeMoney(n, reason) return self.removeAccountMoney('money', n, reason) end
    function self.togglePaycheck(on) self.paycheckEnabled = on end

    -- lavoro, gruppo, variabili
    function self.getJob() return self.job end
    function self.setJob(name, grade, onDuty)
        if not Bridge:SetJob(id, name, tonumber(grade) or 0) then print((NX.t('[es_extended] lavoro non valido per %s: %s %s', '[es_extended] invalid job for %s: %s %s')):format(self.name, tostring(name), tostring(grade))) return false end
        if onDuty ~= nil then Bridge:SetDuty(id, onDuty) end
        return true
    end
    function self.getGroup() return self.group end
    function self.setGroup(group)
        -- I permessi veri si danno in secrets.cfg: qui vale solo fino all'uscita e solo per gli script ESX.
        local last = self.group
        self.group = group
        TriggerEvent('esx:setGroup', id, group, last)
        TriggerClientEvent('esx:setGroup', id, group, last)
    end
    function self.isAdmin() return self.group == 'admin' or self.group == 'superadmin' end
    function self.set(key, value) self.variables[key] = value TriggerClientEvent('esx:updatePlayerData', id, 'variables', self.variables) end
    function self.get(key) return self.variables[key] end
    function self.updatePlayerData(key, value) self[key] = value TriggerClientEvent('esx:updatePlayerData', id, key, value) end

    -- metadata
    function self.getMeta(key, sub)
        if key == nil then return self.metadata end
        local v = self.metadata[key]
        if sub == nil or type(v) ~= 'table' then return v end
        if type(sub) ~= 'table' then return v[sub] end
        local o = {}
        for _, k in ipairs(sub) do o[k] = v[k] end
        return o
    end
    function self.setMeta(key, value, sub)
        if sub ~= nil then
            local t = type(self.metadata[key]) == 'table' and self.metadata[key] or {}
            t[value] = sub
            value = t
        end
        return Bridge:SetMeta(id, key, value)
    end
    function self.clearMeta(key, sub)
        if sub == nil then return Bridge:SetMeta(id, key, nil) end
        local t = type(self.metadata[key]) == 'table' and self.metadata[key] or {}
        for _, k in ipairs(type(sub) == 'table' and sub or { sub }) do t[k] = nil end
        return Bridge:SetMeta(id, key, t)
    end

    -- oggetti
    function self.getInventory(minimal)
        if not minimal then return self.inventory end
        local o = {}
        for _, i in ipairs(self.inventory) do if i.count > 0 then o[i.name] = i.count end end
        return o
    end
    function self.getInventoryItem(name, meta)
        local d = ESX.Items[name]
        if not d and not known(name) then return nil end
        d = d or { label = name, weight = 1000 }
        return { name = name, label = d.label, weight = d.weight, count = Bridge:CountItem(id, name, meta), usable = d.useable == true, rare = d.rare == true, canRemove = d.canRemove ~= false }
    end
    function self.addInventoryItem(name, count, meta, slot) return Bridge:AddItem(id, name, count or 1, meta, slot) end
    function self.removeInventoryItem(name, count, meta, slot) return Bridge:RemoveItem(id, name, count or 1, meta, slot) end
    function self.setInventoryItem(name, count, meta)
        local diff = math.floor(tonumber(count) or 0) - Bridge:CountItem(id, name, meta)
        if diff > 0 then return Bridge:AddItem(id, name, diff, meta) elseif diff < 0 then return Bridge:RemoveItem(id, name, -diff, meta) end
        return true
    end
    function self.canCarryItem(name, count) return Bridge:CanCarryItem(id, name, count or 1) end
    function self.canSwapItem(first, firstCount, second, secondCount)
        local a, b = ESX.Items[first], ESX.Items[second]
        if not a or not b or Bridge:CountItem(id, first) < firstCount then return false end
        local weight, max = Bridge:Weight(id)
        return weight - a.weight * firstCount + b.weight * secondCount <= max
    end
    function self.hasItem(name)
        local i = self.getInventoryItem(name)
        if i and i.count > 0 then return i, i.count end
        return false
    end
    function self.getWeight() return (Bridge:Weight(id)) end
    function self.getMaxWeight() local _, m = Bridge:Weight(id) return m end
    function self.setMaxWeight() end -- lo zaino e il peso li decide l'inventario in uso

    -- armi: su NEXO sono oggetti come gli altri
    local function gun(name) return tostring(name):lower() end
    function self.getLoadout(minimal)
        local o = {}
        for _, i in ipairs(Bridge:Items(id) or {}) do
            local n = i.name:lower()
            if n:find('^weapon_') then
                local w = { name = n:upper(), ammo = i.meta and tonumber(i.meta.ammo) or 0, label = ESX.GetWeaponLabel(n), components = i.meta and i.meta.components or {}, tintIndex = i.meta and tonumber(i.meta.tint) or 0 }
                if minimal then o[w.name] = { ammo = w.ammo } else o[#o + 1] = w end
            end
        end
        return o
    end
    function self.hasWeapon(name) return Bridge:CountItem(id, gun(name)) > 0 end
    function self.getWeapon(name) for i, w in ipairs(self.getLoadout()) do if w.name == gun(name):upper() then return i, w end end end
    function self.addWeapon(name, ammo) if self.hasWeapon(name) then return false end return Bridge:AddItem(id, gun(name), 1, ammo and ammo > 0 and { ammo = ammo } or nil) end
    function self.removeWeapon(name) return self.hasWeapon(name) and Bridge:RemoveItem(id, gun(name), 1) or false end
    function self.addWeaponAmmo(name, ammo) if self.hasWeapon(name) then TriggerClientEvent('ench_core:client:weapon', id, gun(name):upper(), math.floor(ammo)) end end
    self.updateWeaponAmmo = self.addWeaponAmmo
    self.setWeaponAmmo = self.addWeaponAmmo
    function self.removeWeaponAmmo() end
    function self.addWeaponComponent() end
    function self.removeWeaponComponent() end
    function self.hasWeaponComponent() return false end
    function self.setWeaponTint() end
    function self.getWeaponTint() return 0 end

    -- avvisi
    function self.showNotification(msg, kind, length, title, position) TriggerClientEvent('esx:showNotification', id, msg, kind, length, title, position) end
    function self.showAdvancedNotification(...) TriggerClientEvent('esx:showAdvancedNotification', id, ...) end
    function self.showHelpNotification(msg, thisFrame, beep, duration) TriggerClientEvent('esx:showHelpNotification', id, msg, thisFrame, beep, duration) end
    function self.executeCommand(command) if type(command) == 'string' then TriggerClientEvent('esx:executeCommand', id, command) end end

    --- Chiamata da ox_inventory a ogni cambio della borsa.
    function self.syncInventory(weight, maxWeight, items, money)
        self.weight, self.maxWeight, self.inventory = weight, maxWeight, items
        TriggerClientEvent('esx:setInventory', id, items, weight, maxWeight)
        for name, amount in pairs(money or {}) do if TO_CORE[name] then Bridge:CashFromBag(id, TO_CORE[name], amount) end end
    end
    self.dropPlayer = self.kick
    return self
end

--- Dati senza funzioni, per il client.
function XData(self)
    local o = {}
    for k, v in pairs(self) do if type(v) ~= 'function' then o[k] = v end end
    o.money = self.getMoney()
    o.loadout = self.getLoadout()
    return o
end
