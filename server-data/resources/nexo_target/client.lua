-- Nexo Target. Un punto registrato mostra un pallino quando si e' vicini; il piu' vicino al centro dello schermo si seleziona e apre la scheda con il tasto.
-- Gemma 3D e anelli li disegna il gioco, cosi' restano fermi sull'oggetto; la scheda e' la pagina Svelte in ui/ (sorgente in web/target).
-- Qui non si decide niente: chi registra il punto riceve l'avviso e chiede al suo server.
-- EN: registered points show a dot nearby; the one closest to the screen centre is selected and opens the card. The owner script gets the callback and asks its own server.
local IO = GetCurrentResourceName()
local punti = {}      -- chiave "risorsa|id"
local vicini = {}
local scelto, aperta  -- punto selezionato, punto mostrato nella scheda
local premuto, bloccato, attesa = nil, false, 0
local pronta, tastiera = false, nil
local mandatoX, mandatoY

local function yes(v) return v == true or v == 1 end
local function numero(v, base) return tonumber(v) or base end

-- ------------------------------------------------------------------ registro
local function rgb(colore)
    local r, g, b = tostring(colore):match('^#(%x%x)(%x%x)(%x%x)$')
    if not r then return rgb('#00f0ff') end
    return { tonumber(r, 16), tonumber(g, 16), tonumber(b, 16) }
end

local function metti(risorsa, d)
    if type(d) ~= 'table' or d.id == nil then return false end
    local pos = d.pos or d
    local x, y, z = tonumber(pos.x), tonumber(pos.y), tonumber(pos.z)
    if not (x and y and z) then return false end
    local chiave = risorsa .. '|' .. tostring(d.id)
    local p = punti[chiave] or { chiave = chiave, a = 0.0, s = 0.0 }
    if not p.x or math.abs(p.x - x) + math.abs(p.y - y) + math.abs(p.z - z) > 0.5 then p.libero = nil end
    p.risorsa, p.id, p.x, p.y, p.z = risorsa, d.id, x, y, z
    p.testo, p.sotto = tostring(d.testo or ''), tostring(d.sotto or '')
    p.colore = d.colore or Target.colore
    p.rgb = rgb(p.colore)
    p.vedi, p.usa, p.alto, p.mira = numero(d.vedi, Target.vedi), numero(d.usa, Target.usa), numero(d.alto, Target.alto), numero(d.mira, Target.mira)
    p.vedi = math.max(p.vedi, p.usa)
    p.tieni = math.max(0, math.floor(numero(d.tieni, 0)))
    p.tasto = d.tasto ~= false   -- false = solo un avviso, senza tasto
    p.auto = d.auto == true      -- vale anche in macchina
    p.fronte = d.fronte and { x = d.fronte.x + 0.0, y = d.fronte.y + 0.0 } or nil
    p.azione, p.evento, p.dati = d.azione, d.evento, d.dati
    p.vivo = true
    p.cambiato = true
    punti[chiave] = p
    return true
end

local function togli(risorsa, id)
    local chiave = risorsa .. '|' .. tostring(id)
    if punti[chiave] then punti[chiave].vivo = false punti[chiave] = nil end
end

local function svuota(risorsa)
    for chiave, p in pairs(punti) do if p.risorsa == risorsa then p.vivo = false punti[chiave] = nil end end
end

exports('aggiungi', function(d) return metti(GetInvokingResource() or IO, d) end)
exports('togli', function(id) togli(GetInvokingResource() or IO, id) end)
exports('svuota', function() svuota(GetInvokingResource() or IO) end)

-- Per gli script C# (src/Shared/Client/Target.cs): stessi campi, in JSON.
AddEventHandler('nexo_target:metti', function(risorsa, testo)
    local bene, d = pcall(json.decode, testo)
    if bene then metti(tostring(risorsa), d) end
end)
AddEventHandler('nexo_target:togli', function(risorsa, id) togli(tostring(risorsa), id) end)
AddEventHandler('nexo_target:svuota', function(risorsa) svuota(tostring(risorsa)) end)
AddEventHandler('onClientResourceStop', function(risorsa) if risorsa ~= IO then svuota(risorsa) end end)

-- ------------------------------------------------------------------ scheda
local TASTI = { b_1000 = 'Shift', b_1003 = 'Enter', b_2000 = 'Space', b_1002 = 'Tab', b_1013 = 'Ctrl', b_1014 = 'Ctrl', b_1015 = 'Alt', b_1016 = 'Alt' }
local function etichetta()
    local t = GetControlInstructionalButton(2, Target.tasto, true)
    if type(t) ~= 'string' then return 'E' end
    return t:match('^t_(.+)$') or TASTI[t] or 'E'
end

local function chiudi()
    if not aperta then return end
    aperta, mandatoX, mandatoY = nil, nil, nil
    SendNUIMessage({ a = 'chiudi' })
end

local function apri(p, x, y)
    local tasti = yes(IsUsingKeyboard(2))
    if aperta ~= p or p.cambiato or tasti ~= tastiera then
        SendNUIMessage({
            a = 'apri', chiave = p.chiave, testo = p.testo, sotto = p.sotto, colore = p.colore, tieni = p.tieni,
            tasto = p.tasto and (tasti and etichetta() or 'pad') or '', x = x, y = y,
        })
        aperta, tastiera, p.cambiato, mandatoX, mandatoY = p, tasti, false, x, y
    elseif math.abs(x - mandatoX) > 0.0005 or math.abs(y - mandatoY) > 0.0005 then
        mandatoX, mandatoY = x, y
        SendNUIMessage({ a = 'pos', x = x, y = y })
    end
end

RegisterNUICallback('pronta', function(_, cb) pronta, aperta = true, nil cb({}) end)

-- ------------------------------------------------------------------ tasto
local function lascia()
    if premuto then premuto = nil SendNUIMessage({ a = 'lascia' }) end
end

local function usa(p)
    attesa = GetGameTimer() + Target.pausa
    SendNUIMessage({ a = 'fatto' })
    if p.azione then
        local bene, err = pcall(p.azione, p.id, p.dati)
        if not bene then print(('[nexo_target] %s: %s'):format(p.chiave, err)) end
    end
    if p.evento then TriggerEvent(p.evento, p.id, p.dati) end
    TriggerEvent('nexo_target:usa', p.risorsa, p.id)
end

local function tasto(p)
    local giu = yes(IsControlPressed(0, Target.tasto))
    if not giu then lascia() bloccato = false return end
    if bloccato or GetGameTimer() < attesa then return end
    if p.tieni == 0 then bloccato = true return usa(p) end
    if not premuto then
        premuto = GetGameTimer()
        SendNUIMessage({ a = 'tieni', ms = p.tieni })
    elseif GetGameTimer() - premuto >= p.tieni then
        premuto, bloccato = nil, true
        usa(p)
    end
end

-- ------------------------------------------------------------------ cosa si vede
local prova, provato, giro = nil, nil, 0
--- Un raggio alla volta dalla visuale al punto: niente pallini attraverso i muri.
local function muri(ped)
    if prova then
        local stato, colpito, dove = GetShapeTestResult(prova)
        if stato == 1 then return end
        local p = provato
        if stato == 2 and yes(colpito) then
            local x, y, z = dove.x - p.x, dove.y - p.y, dove.z - p.z
            p.libero = x * x + y * y + z * z < 0.5
        else
            p.libero = true
        end
        prova, provato = nil, nil
    end
    if #vicini == 0 then return end
    giro = giro % #vicini + 1
    local p, c = vicini[giro], GetFinalRenderedCamCoord()
    prova, provato = StartShapeTestLosProbe(c.x, c.y, c.z, p.x, p.y, p.z, 1, ped, 7), p
end

local function cerca(me)
    local t = {}
    for _, p in pairs(punti) do
        local x, y, z = me.x - p.x, me.y - p.y, me.z - p.z
        if x * x + y * y + z * z < (p.vedi + 1.0) ^ 2 or p.a > 0.02 then t[#t + 1] = p end
    end
    return t
end

local TXD
local GEMMA = 30 -- fotogrammi di img/gemma_N.png: una faccia della gemma, poi si ricomincia senza salto
local function quadro(nome, x, y, largo, alto, formato, c, alfa)
    DrawSprite(TXD, nome, x, y, largo / 1080.0 / formato, alto / 1080.0, 0.0, c[1], c[2], c[3], math.floor(alfa))
end

local BIANCO = { 255, 255, 255 }
--- Gemma 3D del colore del punto, che gira e galleggia; selezionata cresce, accelera e le girano attorno due anelli.
local function disegna(p, x, y, formato, ora, dt)
    p.giro = ((p.giro or 0.0) + dt * (0.8 + 1.4 * p.s)) % 1.0
    local onda = ora / 1000.0
    y = y + math.sin(onda * 2.4 + p.x + p.y) * Target.onda / 1080.0
    local lato = Target.punto * (0.74 + 0.12 * p.v + 0.14 * p.s)
    if p.s > 0.02 then
        local anello, alfa = Target.anello * (1.5 - 0.5 * p.s), 235 * p.s * p.a
        -- Un cerchio che ruota nello spazio, visto di fronte, si stringe e si allarga.
        quadro('anello', x, y, anello * math.max(0.06, math.abs(math.cos(onda * 1.9))), anello, formato, p.rgb, alfa)
        quadro('anello', x, y, anello, anello * math.max(0.06, math.abs(math.sin(onda * 1.5))), formato, p.rgb, alfa * 0.7)
    end
    local n = math.floor(p.giro * GEMMA) % GEMMA
    quadro('gemma_' .. n, x, y, lato, lato, formato, p.rgb, 255 * p.a)
    quadro('luce_' .. n, x, y, lato, lato, formato, BIANCO, 235 * p.a)
end

local function fuori(ped)
    return yes(IsPauseMenuActive()) or yes(IsNuiFocused()) or yes(IsEntityDead(ped)) or yes(IsScreenFadedOut())
end

local ultimo = 0
local function fotogramma(me, ped)
    local ora = GetGameTimer()
    local dt = math.min(0.1, math.max(0, ora - ultimo) / 1000.0)
    local passo = math.min(1.0, dt / 0.11)
    ultimo = ora
    muri(ped)
    local nascosto, inAuto = fuori(ped), yes(IsPedInAnyVehicle(ped, false))
    local formato = GetAspectRatio(false)
    local migliore, meglio, mx, my, sotto, sottoD
    for _, p in ipairs(vicini) do
        local dx, dy, dz = me.x - p.x, me.y - p.y, me.z - p.z
        local piano = math.sqrt(dx * dx + dy * dy)
        local si, x, y = GetScreenCoordFromWorldCoord(p.x, p.y, p.z)
        si = yes(si)
        local vede = p.vivo and not nascosto and (p.auto or not inAuto) and (not p.fronte or dx * p.fronte.x + dy * p.fronte.y > 0.0)
        local dentro = vede and piano <= p.usa and math.abs(dz) <= p.alto
        vede = vede and math.sqrt(dx * dx + dy * dy + dz * dz) < p.vedi
        p.v = (p.v or 0.0) + ((dentro and 1.0 or 0.0) - (p.v or 0.0)) * passo
        if dentro then
            if si and p.libero then
                local d = math.sqrt(((x - 0.5) * formato) ^ 2 + (y - 0.5) ^ 2)
                -- Chi e' gia' selezionato resta tale un po' piu' a lungo: la scelta non balla tra due punti vicini.
                if d < p.mira * (p == scelto and 1.25 or 1.0) then
                    d = p == scelto and d - 0.05 or d
                    if not meglio or d < meglio then migliore, meglio, mx, my = p, d, x, y end
                end
            end
            if piano < Target.addosso and (not sottoD or piano < sottoD) then sotto, sottoD = p, piano end
        end
        p.a = p.a + ((vede and p.libero and 1.0 or 0.0) - p.a) * passo
        p.sx, p.sy = si and x or nil, y
    end
    if not migliore and sotto then
        migliore, mx, my = sotto, sotto.sx, sotto.sy
        if not mx or mx < 0.1 or mx > 0.9 or my < 0.1 or my > 0.85 then mx, my = 0.5, 0.64 end
    end
    if migliore ~= scelto then
        lascia()
        scelto = migliore
        bloccato = yes(IsControlPressed(0, Target.tasto)) -- premuto prima di selezionare: non vale
    end
    for _, p in ipairs(vicini) do
        p.s = p.s + ((p == scelto and 1.0 or 0.0) - p.s) * passo
        if p.sx and p.a > 0.02 then disegna(p, p.sx, p.sy, formato, ora, dt) end
    end
    if not scelto then return chiudi() end
    if pronta then apri(scelto, mx, my) end
    if scelto.tasto then tasto(scelto) end
end

CreateThread(function()
    -- Nome diverso a ogni avvio: una texture creata da un avvio precedente non si puo' sostituire.
    TXD = 'nexo_target_' .. GetGameTimer()
    local t = CreateRuntimeTxd(TXD)
    for n = 0, GEMMA - 1 do
        CreateRuntimeTextureFromImage(t, 'gemma_' .. n, 'img/gemma_' .. n .. '.png')
        CreateRuntimeTextureFromImage(t, 'luce_' .. n, 'img/luce_' .. n .. '.png')
        if n % 3 == 2 then Wait(0) end
    end
    CreateRuntimeTextureFromImage(t, 'anello', 'img/anello.png')
    TriggerEvent('nexo_target:pronto') -- chi ha dei punti li registra (di nuovo)
    local ricerca = 0
    while true do
        local ped = PlayerPedId()
        local me = GetEntityCoords(ped)
        if GetGameTimer() >= ricerca then ricerca = GetGameTimer() + 250 vicini = cerca(me) end
        if #vicini == 0 then
            lascia()
            scelto = nil
            chiudi()
            Wait(300)
        else
            fotogramma(me, ped)
            Wait(0)
        end
    end
end)
