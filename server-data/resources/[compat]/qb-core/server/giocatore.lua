-- Player: la "scheda" che gli script QBCore e Qbox ricevono. { PlayerData = {...}, Functions = {...}, Offline = bool }
-- I dati veri restano in ench_core; PlayerData e' una copia che si aggiorna da sola.
local BLOOD = QBConfig.Player.Bloodtypes

--- Numeri che non cambiano mai, ricavati dal codice del personaggio.
local function seed(cid, salt) local h = salt for i = 1, #cid do h = (h * 31 + cid:byte(i)) % 2147483647 end return h end

local function metadata(p)
    local m = {}
    local h = seed(p.cid, 7)
    local def = {
        stress = 0, isdead = false, inlaststand = false, armor = 0, ishandcuffed = false, tracker = false, injail = 0, jailitems = {}, status = {}, phone = {}, rep = {}, commandbinds = {}, callsign = 'NO CALLSIGN',
        bloodtype = BLOOD[h % #BLOOD + 1], fingerprint = ('NX%09d'):format(h % 1000000000), walletid = ('NX-%08d'):format(seed(p.cid, 13) % 100000000), dealerrep = 0, craftingrep = 0, attachmentcraftingrep = 0, currentapartment = nil, jobrep = {},
        criminalrecord = { hasRecord = false, date = nil }, inside = { house = nil, apartment = { apartmentType = nil, apartmentId = nil } }, phonedata = { SerialNumber = seed(p.cid, 17) % 100000000, InstalledApps = {} },
    }
    for k, v in pairs(def) do m[k] = v end
    for k, v in pairs(p.meta or {}) do m[k] = v end
    m.hunger, m.thirst = p.hunger, p.thirst
    return m
end

--- Formato di PlayerData.items: elenco per posto.
local function items(p)
    if type(p.blob) == 'table' then return p.blob end
    if not p.id then return {} end
    local o = {}
    for _, i in ipairs(Bridge:Items(p.id) or {}) do
        local d = QBShared.Items[i.name] or {}
        o[i.slot] = { name = i.name, label = i.label, amount = i.count, info = i.meta or {}, slot = i.slot, weight = i.weight, type = d.type or 'item', unique = d.unique == true, useable = d.useable == true, image = d.image or i.name .. '.png', shouldClose = true, description = d.description or '' }
    end
    return o
end

function BuildPlayerData(p)
    local d = {
        source = p.id, citizenid = p.cid, cid = p.character or 1, license = p.license, name = p.id and GetPlayerName(p.id) or p.name, optin = true,
        money = { cash = p.cash, bank = p.bank, crypto = p.acc.crypto }, charinfo = NX.charinfo(p), job = NX.qbJob(p.job), gang = NX.qbGang(p.gang), jobs = p.jobs or {}, gangs = p.gangs or {}, metadata = metadata(p), items = items(p),
    }
    local ped = p.id and GetPlayerPed(p.id) or 0
    if ped ~= 0 then local c = GetEntityCoords(ped) d.position = vector4(c.x, c.y, c.z, GetEntityHeading(ped)) else d.position = QBConfig.DefaultSpawn end
    return d
end

function CreatePlayer(p, offline)
    local self = { PlayerData = BuildPlayerData(p), Functions = {}, Offline = offline == true }
    local F, id, cid = self.Functions, p.id, p.cid

    local function good(kind) return type(kind) == 'string' and self.PlayerData.money[kind:lower()] ~= nil and kind:lower() or nil end
    local function move(kind, amount, reason)
        if offline then
            if not Bridge:OfflineMoney(cid, kind, amount) then return false end
            self.PlayerData.money[kind] = self.PlayerData.money[kind] + math.floor(amount + 0.5)
            return true
        end
        return Bridge:Money(id, kind, amount, reason)
    end
    function F.AddMoney(kind, amount, reason)
        kind, amount = good(kind), tonumber(amount)
        if not kind or not amount or amount < 0 then return false end
        return amount == 0 or move(kind, amount, reason)
    end
    function F.RemoveMoney(kind, amount, reason)
        kind, amount = good(kind), tonumber(amount)
        if not kind or not amount or amount < 0 then return false end
        return amount == 0 or move(kind, -amount, reason)
    end
    function F.SetMoney(kind, amount, reason)
        kind, amount = good(kind), tonumber(amount)
        if not kind or not amount or amount < 0 then return false end
        if offline then return move(kind, amount - self.PlayerData.money[kind], reason) end
        return Bridge:SetMoney(id, kind, amount, reason)
    end
    function F.GetMoney(kind) kind = good(kind) return kind and self.PlayerData.money[kind] or false end

    function F.SetJob(job, grade)
        grade = tonumber(grade) or 0
        if offline then return Bridge:OfflineJob(cid, job, grade) end
        return Bridge:SetJob(id, job, grade)
    end
    function F.SetGang(gang, grade)
        if offline then return Bridge:OfflineGang(cid, gang, tonumber(grade) or 0) end
        return Bridge:SetGang(id, gang, tonumber(grade) or 0)
    end
    function F.SetJobDuty(on) return not offline and Bridge:SetDuty(id, on == true) end

    function F.SetMetaData(key, value)
        if type(key) == 'table' then for k, v in pairs(key) do F.SetMetaData(k, v) end return end
        if type(key) ~= 'string' then return end
        if offline then self.PlayerData.metadata[key] = value return Bridge:OfflineMeta(cid, key, value) end
        return Bridge:SetMeta(id, key, value)
    end
    function F.GetMetaData(key) if key == nil then return self.PlayerData.metadata end return self.PlayerData.metadata[key] end
    function F.GetRep(name) return self.PlayerData.metadata.rep[name] or 0 end
    function F.AddRep(name, n)
        local rep = NX.copy(self.PlayerData.metadata.rep)
        rep[name] = math.max(0, (rep[name] or 0) + (tonumber(n) or 0))
        return F.SetMetaData('rep', rep)
    end
    function F.RemoveRep(name, n) return F.AddRep(name, -(tonumber(n) or 0)) end
    F.AddJobReputation = function(n) return F.AddRep(self.PlayerData.job.name, n) end

    --- Scrivere in PlayerData non deve far sparire soldi o lavoro: le chiavi conosciute passano dalle funzioni giuste.
    function F.SetPlayerData(key, value)
        if type(key) ~= 'string' then return end
        if key == 'items' then self.PlayerData.items = value if id then Bridge:SetBlob(id, value) end return end
        if key == 'metadata' and type(value) == 'table' then for k, v in pairs(value) do if json.encode(v) ~= json.encode(self.PlayerData.metadata[k]) then F.SetMetaData(k, v) end end return end
        if key == 'money' and type(value) == 'table' then for k, v in pairs(value) do F.SetMoney(k, v, 'SetPlayerData') end return end
        if key == 'charinfo' and type(value) == 'table' and id then for k, v in pairs(value) do if self.PlayerData.charinfo[k] ~= v then Bridge:SetInfo(id, k, v) end end return end
        self.PlayerData[key] = value
        F.UpdatePlayerData()
    end
    function F.UpdatePlayerData()
        if offline then return end
        TriggerEvent('QBCore:Player:SetPlayerData', self.PlayerData)
        TriggerClientEvent('QBCore:Player:SetPlayerData', id, self.PlayerData)
    end
    function F.GetPlayerData() return self.PlayerData end
    function F.GetName() return self.PlayerData.charinfo.firstname .. ' ' .. self.PlayerData.charinfo.lastname end
    function F.Notify(text, kind, length) if id then TriggerClientEvent('QBCore:Notify', id, text, kind, length) end end
    function F.HasItem(names, amount) return QBCore.Functions.HasItem(id, names, amount) end
    function F.SetInfo(key, value) return id and Bridge:SetInfo(id, key, value) end

    -- oggetti: slot puo' essere false, come in QBCore
    local function slotOf(s) s = tonumber(s) return s and s > 0 and s or nil end
    local function own(name) return type(name) == 'string' and (QBShared.Items[name] and name or name:lower()) or name end
    function F.AddItem(name, amount, slot, info) return id ~= nil and Bridge:AddItem(id, own(name), tonumber(amount) or 1, type(info) == 'table' and info or nil, slotOf(slot)) end
    function F.RemoveItem(name, amount, slot) return id ~= nil and Bridge:RemoveItem(id, own(name), tonumber(amount) or 1, nil, slotOf(slot)) end
    function F.GetItemBySlot(slot) for k, i in pairs(self.PlayerData.items) do if (tonumber(i.slot) or tonumber(k)) == tonumber(slot) then return i end end end
    function F.GetItemsByName(name)
        local o = {}
        for _, i in pairs(self.PlayerData.items) do if i.name:lower() == tostring(name):lower() then o[#o + 1] = i end end
        table.sort(o, function(a, b) return (tonumber(a.slot) or 0) < (tonumber(b.slot) or 0) end)
        return o
    end
    --- Il primo mucchio, ma con la quantita' totale non cambiata: molti script guardano solo .amount del primo posto.
    function F.GetItemByName(name) return F.GetItemsByName(name)[1] end
    function F.ClearInventory(keep) return id ~= nil and Bridge:ClearItems(id, keep) end
    function F.SetInventory(list) F.SetPlayerData('items', list) end
    function F.GetCardSlot() return nil end

    function F.AddMethod(name, f) F[name] = f end
    function F.AddField(name, value) self[name] = value end
    function F.Save() return offline or Bridge:Save(id) end
    function F.Logout() if id then QBCore.Player.Logout(id) end end
    self.SetPlayerData = F.SetPlayerData
    return self
end
