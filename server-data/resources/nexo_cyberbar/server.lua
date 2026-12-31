-- Cyber Bar NEXO 6: il server decide soldi, distanza, lavoro e capienza.
local inglese = GetConvar('ench_lang', 'it') == 'en'
local function tr(it, en) return inglese and en or it end

local function trovaBevanda(id)
    for _, b in ipairs(Config.bevande) do
        if b.id == id then return b end
    end
end

local function giocatore(src)
    local p = exports.ench_core:GetPlayer(src)
    if not p or not p.mode or not p.mode:find('^rp') then return nil, tr("Solo nell'RP", 'RP only') end
    if not p.alive then return nil, tr('Non puoi comprare adesso', "You can't buy right now") end
    return p
end

local function vicino(src, punto)
    local ped = GetPlayerPed(src)
    if ped == 0 then return false end
    local pos = GetEntityCoords(ped)
    return #(pos - punto) <= Config.raggio
end

--- Quello che il menu mostra: soldi e borsa veri, letti ogni volta dal server.
local function stato(src)
    local core, borsa = exports.ench_core, {}
    for _, o in ipairs(core:GetItems(src) or {}) do borsa[#borsa + 1] = { slot = o.slot, name = o.name, label = o.label, count = o.count } end
    local peso = core:GetWeight(src) or {}
    return {
        contanti = math.max(0, core:GetMoney(src, 'cash') or 0), banca = math.max(0, core:GetMoney(src, 'bank') or 0),
        grammi = peso[1] or 0, massimo = peso[2] or 30000, posti = 40, borsa = borsa,
    }
end

RegisterNetEvent('nexo_cyberbar:guarda')
AddEventHandler('nexo_cyberbar:guarda', function()
    local src = source
    local p, errore = giocatore(src)
    if not p then exports.ench_core:Notify(src, 'warn', errore) return end
    if not vicino(src, Config.bancone) then return end
    TriggerClientEvent('nexo_cyberbar:apri', src, stato(src))
end)

RegisterNetEvent('nexo_cyberbar:compra')
AddEventHandler('nexo_cyberbar:compra', function(id, quantita)
    local src = source
    local b = trovaBevanda(id)
    quantita = math.floor(tonumber(quantita) or 0)
    if not b or not (quantita >= 1 and quantita <= 10) then return end
    local function no(testo) TriggerClientEvent('nexo_cyberbar:esito', src, false, testo) end

    local p, errore = giocatore(src)
    if not p then return no(errore) end
    if not vicino(src, Config.bancone) then return no(tr('Vai al bancone della Cyber Bar', 'Go to the Cyber Bar counter')) end

    local pieno = tr("Non hai posto nell'inventario, o pesa troppo", "No room in your inventory, or it's too heavy")
    local totale = b.prezzo * quantita
    if not exports.ench_core:CanCarry(src, b.id, quantita) then return no(pieno) end

    local conto = 'cash'
    if not exports.ench_core:RemoveMoney(src, 'cash', totale, 'Cyber Bar') then
        conto = 'bank'
        if not exports.ench_core:RemoveMoney(src, 'bank', totale, 'Cyber Bar') then return no(tr('Non hai abbastanza soldi', 'Not enough money')) end
    end

    if not exports.ench_core:AddItem(src, b.id, quantita) then
        exports.ench_core:AddMoney(src, conto, totale, 'Rimborso Cyber Bar')
        return no(pieno)
    end

    exports.ench_core:AddMoney(0, 'society:' .. Config.lavoro, totale, 'Vendita Cyber Bar')
    exports.ench_core:LogAction(p.cid or '', 'cyberbar:acquisto', b.id .. ' x' .. quantita .. ' ($' .. totale .. ')')
    TriggerClientEvent('nexo_cyberbar:esito', src, true, tr('Comprato: %s x%d (-$%d)', 'Bought: %s x%d (-$%d)'):format(b.nome, quantita, totale), b.id, stato(src))
end)

RegisterNetEvent('nexo_cyberbar:frigo')
AddEventHandler('nexo_cyberbar:frigo', function()
    local src = source
    local p = giocatore(src)
    if not p then exports.ench_core:Notify(src, 'warn', tr("Solo nell'RP", 'RP only')) return end
    if p.job ~= Config.lavoro then exports.ench_core:Notify(src, 'warn', tr('Solo per i dipendenti della Cyber Bar', 'Cyber Bar staff only')) return end
    if not p.duty then exports.ench_core:Notify(src, 'warn', tr('Prendi servizio per aprire il frigo', 'Go on duty to open the fridge')) return end
    if not vicino(src, Config.frigo) then exports.ench_core:Notify(src, 'warn', tr('Vai al frigo della Cyber Bar', 'Go to the Cyber Bar fridge')) return end
    exports.ench_core:OpenStash(src, 'cyber_fridge', tr('Frigo Cyber Bar', 'Cyber Bar fridge'), Config.frigoPosti, Config.frigoGrammi)
end)
