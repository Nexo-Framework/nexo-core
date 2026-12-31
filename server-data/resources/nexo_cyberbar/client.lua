-- Cyber Bar NEXO 6: punti interattivi (nexo_target) e bancone delle bevande (pagina Svelte in ui/, sorgente in web/bancone).
-- Qui si mostra e si chiede: soldi, distanza e posto nella borsa li decide server.lua.
-- EN: interaction points and the drinks counter page; the server decides money, distance and carry space.
local inglese = GetConvar('ench_lang', 'it') == 'en'
local function tr(it, en) return inglese and en or it end
local aperto = false

local function chiudi()
    if not aperto then return end
    aperto = false
    SetNuiFocus(false, false)
    SendNUIMessage({ a = 'chiudi' })
    -- L'ESC che chiude il bancone non deve aprire anche il menu di pausa.
    CreateThread(function()
        local fine = GetGameTimer() + 300
        while GetGameTimer() < fine do
            DisableControlAction(0, 199, true)
            DisableControlAction(0, 200, true)
            Wait(0)
        end
    end)
end

local function lontano()
    local ped = PlayerPedId()
    return IsEntityDead(ped) or #(GetEntityCoords(ped) - Config.bancone) > Config.raggio
end

RegisterNetEvent('nexo_cyberbar:apri')
AddEventHandler('nexo_cyberbar:apri', function(stato)
    if aperto or lontano() then return end
    local bevande = {}
    for i, b in ipairs(Config.bevande) do
        bevande[i] = { id = b.id, nome = b.nome, prezzo = b.prezzo, sete = b.sete, fame = b.fame or 0, grammi = b.grammi, testo = tr(b.descrizione, b.descrizione_en) }
    end
    aperto = true
    SetNuiFocus(true, true)
    SendNUIMessage({ a = 'apri', en = inglese, semi = LocalPlayer.state.gamemode == 'rpsemi', bevande = bevande, stato = stato })
    CreateThread(function()
        while aperto do
            if lontano() then chiudi() end
            Wait(400)
        end
    end)
end)

RegisterNetEvent('nexo_cyberbar:esito')
AddEventHandler('nexo_cyberbar:esito', function(bene, testo, id, stato)
    SendNUIMessage({ a = 'esito', bene = bene, testo = testo, id = id, stato = stato })
end)

RegisterNUICallback('chiudi', function(_, cb) chiudi() cb({}) end)
RegisterNUICallback('compra', function(d, cb)
    if aperto then TriggerServerEvent('nexo_cyberbar:compra', d.id, d.quantita) end
    cb({})
end)

local function registra()
    if GetResourceState('nexo_target') ~= 'started' then return end
    exports.nexo_target:aggiungi({
        id = 'cyberbar_bancone', pos = Config.bancone, testo = 'Cyber Bar', sotto = tr('Ordina da bere', 'Order a drink'),
        colore = '#ff5a5f', vedi = 6.0, usa = 2.6,
        azione = function() TriggerServerEvent('nexo_cyberbar:guarda') end,
    })
    exports.nexo_target:aggiungi({
        id = 'cyberbar_frigo', pos = Config.frigo, testo = tr('Frigo Cyber Bar', 'Cyber Bar fridge'), sotto = tr('Solo dipendenti in servizio', 'On-duty staff only'),
        colore = '#18c9c4', vedi = 5.0, usa = 2.4,
        azione = function() TriggerServerEvent('nexo_cyberbar:frigo') end,
    })
end

AddEventHandler('nexo_target:pronto', registra)

CreateThread(function()
    Wait(500)
    registra()
end)

AddEventHandler('onClientResourceStop', function(risorsa)
    if risorsa == GetCurrentResourceName() then chiudi() end
    if risorsa == GetCurrentResourceName() and GetResourceState('nexo_target') == 'started' then
        pcall(function() exports.nexo_target:togli('cyberbar_bancone') end)
        pcall(function() exports.nexo_target:togli('cyberbar_frigo') end)
    end
end)
