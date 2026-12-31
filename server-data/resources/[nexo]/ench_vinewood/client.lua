-- Insegna Vinewood: crea le lettere sulla collina e ne cambia la texture (colore, immagini che scorrono o video).
-- Posizioni e modelli vengono da Ricky-VinewoodSign di R1CKY6 (GPL-3.0). L'editor e' la scheda Insegna dell'F10.
local POSTI = {
    { 668.4682, 1211.0850, 326.0588, 343.5 }, { 681.3944, 1204.1750, 326.2883, 345.0 }, { 696.2234, 1199.1080, 326.3676, 345.0 },
    { 711.2237, 1196.9670, 326.2217, 345.0 }, { 728.8736, 1194.6030, 326.5620, 345.0 }, { 745.7531, 1187.6000, 327.8065, 345.0 },
    { 763.6939, 1184.8940, 329.1479, 345.0 }, { 776.6939, 1174.8940, 326.1479, 345.0 },
}
local TXD, TXN = 'mainTexture', 'techdevontop' -- texture delle lettere
local MIO, ATTESA_MS = 'ench_vinewood', 5000
local RISORSA = GetCurrentResourceName()

local salvati, provando = Regole.base(), false
local lettere, scritto = {}, nil
local txd, tinta, schermo, giro = nil, nil, nil, 0
local sostituita = false

local function togliLettere()
    for _, o in ipairs(lettere) do if DoesEntityExist(o) then DeleteEntity(o) end end
    lettere, scritto = {}, nil
end

local function carica(modello)
    if not IsModelInCdimage(modello) then return false end
    local fine = GetGameTimer() + ATTESA_MS
    RequestModel(modello)
    while not HasModelLoaded(modello) do
        if GetGameTimer() > fine then return false end
        Wait(0)
    end
    return true
end

-- Il caricamento aspetta: se intanto arriva un testo nuovo, il giro vecchio si ferma.
local function scrivi(testo)
    if testo == scritto then return end
    togliLettere()
    scritto, giro = testo, giro + 1
    local mio = giro
    for i = 1, math.min(#testo, #POSTI) do
        local c = testo:sub(i, i):lower()
        if c ~= ' ' then
            local modello = GetHashKey(c)
            local pronto = carica(modello)
            if mio ~= giro then return end
            if pronto then
                local p = POSTI[i]
                local o = CreateObject(modello, p[1], p[2], p[3], false, false, false)
                SetEntityHeading(o, p[4])
                FreezeEntityPosition(o, true)
                SetEntityInvincible(o, true)
                SetModelAsNoLongerNeeded(modello)
                lettere[#lettere + 1] = o
            end
        end
    end
end

local function originale()
    if sostituita then RemoveReplaceTexture(TXD, TXN) end
    sostituita = false
end

local function usa(nome)
    originale()
    AddReplaceTexture(TXD, TXN, MIO, nome)
    sostituita = true
end

local function spegniSchermo()
    if schermo then originale(); DestroyDui(schermo.dui); schermo = nil end
end

local function colora(hex)
    spegniSchermo()
    if hex == '#FFFFFF' then return originale() end -- bianco = luci di GTA
    txd = txd or CreateRuntimeTxd(MIO)
    tinta = tinta or CreateRuntimeTexture(txd, 'tinta', 4, 4)
    local r, g, b = tonumber(hex:sub(2, 3), 16), tonumber(hex:sub(4, 5), 16), tonumber(hex:sub(6, 7), 16)
    for x = 0, 3 do for y = 0, 3 do SetRuntimeTexturePixel(tinta, x, y, r, g, b, 255) end end
    CommitRuntimeTexture(tinta)
    usa('tinta')
end

local nomeSchermo = 0
local function proietta(v)
    local film = v.video
    if film ~= '' and not film:lower():find('^https://') then film = ('https://cfx-nui-%s/media/%s'):format(RISORSA, film) end
    local foto = {}
    for i, nome in ipairs(v.images) do foto[i] = ('https://cfx-nui-ench_nui/data/banners/%s.jpg'):format(nome) end
    local messaggio = json.encode({ mode = v.mode, images = foto, video = film, speed = v.speed })
    if schermo then
        schermo.messaggio = messaggio
        if schermo.pronto then SendDuiMessage(schermo.dui, messaggio) end
        return
    end
    originale()
    txd = txd or CreateRuntimeTxd(MIO)
    nomeSchermo = nomeSchermo + 1
    local mio = { dui = CreateDui(('https://cfx-nui-%s/dui.html'):format(RISORSA), 768, 256), messaggio = messaggio, nome = 'schermo' .. nomeSchermo }
    schermo = mio
    CreateThread(function()
        while schermo == mio and not IsDuiAvailable(mio.dui) do Wait(100) end
        if schermo ~= mio then return end
        CreateRuntimeTextureFromDuiHandle(txd, mio.nome, GetDuiHandle(mio.dui))
        usa(mio.nome)
        mio.pronto = true
        -- La pagina puo' non essere ancora in ascolto: si ripete per poco, i messaggi uguali non fanno niente.
        for _ = 1, 8 do
            if schermo ~= mio then return end
            SendDuiMessage(mio.dui, mio.messaggio)
            Wait(400)
        end
    end)
end

local function mostra(v)
    if v.mode == 'color' then colora(v.color) else proietta(v) end
    CreateThread(function() scrivi(v.text) end)
end

local function pagina(azione, dati)
    dati.action = azione
    TriggerEvent('ench_nui:client:push', json.encode(dati))
end

local function fineProva()
    if not provando then return end
    provando = false
    mostra(salvati)
end

RegisterNetEvent('ench_vinewood:client:sign', function(testo)
    local ok, dati = pcall(json.decode, testo)
    local v = Regole.pulisci(ok and dati or nil)
    if not v then return end
    salvati, provando = v, false
    mostra(v)
    pagina('sign', { sign = v })
end)

RegisterNetEvent('ench_vinewood:client:saved', function(ok, messaggio)
    pagina('signSaved', { ok = ok == true, text = tostring(messaggio) })
end)

-- F10 > Insegna: open = manda i valori, try = prova solo per me, end = lascia perdere, save = per tutti.
AddEventHandler('ench_nui:client:mod:vinewood', function(azione, testo)
    if azione == 'open' then return pagina('sign', { sign = salvati }) end
    if azione == 'end' then return fineProva() end
    if azione == 'save' then return TriggerServerEvent('ench_vinewood:server:save', testo) end
    if azione ~= 'try' then return end
    local ok, dati = pcall(json.decode, testo)
    local v = Regole.pulisci(ok and dati or nil, true)
    if not v then return end
    provando = true
    mostra(v)
end)
AddEventHandler('ench_nui:client:menu', function(menu) if menu ~= 'admin' then fineProva() end end)

AddEventHandler('onClientResourceStop', function(nome)
    if nome ~= RISORSA then return end
    giro = giro + 1
    togliLettere()
    spegniSchermo()
    originale()
end)

CreateThread(function() TriggerServerEvent('ench_vinewood:server:hello') end)
