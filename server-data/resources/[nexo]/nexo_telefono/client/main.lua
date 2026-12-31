-- Unisce le parti: quando si apre il telefono di Nexo (F3) il personaggio lo prende in mano e la pagina si disegna sul suo schermo.
-- Aggancio con ench_nui, solo eventi locali:
--   ench_nui:client:menu (nome)            menu aperto, nil = chiuso
--   ench_nui:client:mod:telefono (cosa, testo)   dalla pagina: "pronto", "scrive" 1/0, "mouse", "testo", "invio", "msg" (da ripetere allo schermo)
--                                          dallo schermo sul modello (schermo.lua): "schermo", "campo", "salva", "avviso", "pannello"
--   ench_nui:client:push (json)            alla pagina: phonePose, phoneLink, phoneField, phoneStore, phoneApp, notify
--   ench_nui:client:keepInput (bool)       il gioco riceve i tasti anche con il telefono aperto
--   ench_nui:client:torch (bool)            torcia accesa: a telefono chiuso resta in mano; luce e braccio li muove ench_nui
--   ench_nui:client:view (motivo, bool)    chi usa la visuale: le altre telecamere si fermano
-- Se la pagina non risponde "pronto" (versione vecchia di ench_nui) il telefono resta dov'e' e si usa la visuale classica.
local VIEWS = { 'spalla', 'occhi', 'classica' }
local GIVE_UP_MS, LOST_MS, POSE_EVERY_MS, STILL = 3500, 1200, 33, 25 -- STILL in decimillesimi di schermo
-- Camminata, guida e voce: tutto il resto e' spento, cosi' i clic non sparano e le lettere non fanno azioni.
local MOVE = { 21, 30, 31, 32, 33, 34, 35, 59, 60, 63, 64, 71, 72, 76, 249 }
local KVP_VIEW, KVP_PHONE = 'nexo_telefono_visuale', 'nexo_telefono_modello'

local EN = GetConvar('ench_lang', 'it') == 'en'
local function tr(it, en) return EN and en or it end
local function push(message) TriggerEvent('ench_nui:client:push', json.encode(message)) end
local function say(kind, text) push({ action = 'notify', kind = kind, text = text }) end

local views, phones, excluded = {}, {}, {}
for _, v in ipairs(VIEWS) do views[v] = true end
for _, p in ipairs(Config.Telefoni) do phones[p.nome] = p end
for _, m in ipairs(Config.ModalitaEscluse) do excluded[m] = true end

local saved = GetResourceKvpString(KVP_VIEW)
local view = views[saved] and saved or views[Config.Visuale] and Config.Visuale or 'spalla'
local phone = phones[GetResourceKvpString(KVP_PHONE) or ''] or Config.Telefoni[1]
if not phone then print(tr('[nexo_telefono] nessun telefono in config.lua', '[nexo_telefono] no phones in config.lua')) return end

local open, running, linked, typing = false, false, false, false
local mode = LocalPlayer.state.gamemode
local openedAt, lostAt, sentAt = 0, nil, 0
local sent, keep, viewAsked, cursorPlaced = nil, false, false, false
local others = {} -- chi altro ha chiesto la visuale (fotocamera, editor)
local torch = false
local onModel -- le app sono sullo schermo del modello; nil = non ancora deciso per questa apertura
local prova -- { fine, detto }: anteprima di un'animazione in corso, il telefono aspetta
local usedView -- la visuale con cui e' partita la telecamera

--- La visuale che serve adesso: se lo schermo non guarda il viso si guarda il personaggio, da davanti (foto) o in terza persona (chiamata).
local function vista() return Stile.siLegge() and view or Stile.terza() and 'terza' or 'classica' end
--- Le app stanno di lato sullo schermo, non sul telefono in mano.
local function diLato() local v = vista() return v == 'classica' or v == 'terza' end

-- ================================================================== pagina
local function sendPose(pose, corners, now)
    if corners then
        local p, moved = {}, not (sent and sent.p and sent.pose == pose)
        for i = 1, 8 do
            p[i] = math.floor(corners[i] * 10000 + 0.5)
            if not moved and math.abs(p[i] - sent.p[i]) >= STILL then moved = true end
        end
        -- Sotto un quarto di punto percentuale il pannello non si muove: le scritte restano nitide.
        if not moved or (sent and sent.p and sent.pose == pose and now - sentAt < POSE_EVERY_MS) then return end
        sent, sentAt = { pose = pose, p = p }, now
    else
        if sent and sent.pose == pose and not sent.p then return end
        sent = { pose = pose }
    end
    push({ action = 'phonePose', pose = pose, p = sent.p })
end

local function setKeep(on)
    if keep == on then return end
    keep = on
    TriggerEvent('ench_nui:client:keepInput', on)
end

local function askView(on)
    if viewAsked == on then return end
    viewAsked = on
    TriggerEvent('ench_nui:client:view', 'telefono', on)
end

-- ================================================================== ogni frame, solo con il telefono aperto o mentre torna in tasca
local function movement(ped)
    DisableAllControlActions(0)
    if typing or not Config.Cammina or usedView == 'classica' then return end
    for _, control in ipairs(MOVE) do EnableControlAction(0, control, true) end
    -- La visuale del gioco (che decide dov'e' "avanti") segue il personaggio. Non all'indietro: girerebbe su se stesso.
    if usedView == 'terza' then -- tasto destro tenuto: ci si guarda intorno
        if IsDisabledControlPressed(0, 25) then EnableControlAction(0, 1, true) EnableControlAction(0, 2, true) end
        return
    end
    if usedView and not IsPedInAnyVehicle(ped, false) and GetControlNormal(0, 31) < 0.3 then SetGameplayCamRelativeHeading(0.0) end
end

--- Terza persona di GTA, girata per vedere la mano destra con il telefono all'orecchio. Chi era in prima persona ci torna alla fine.
local eraPrima = false
local function terza(ped)
    if not IsPedInAnyVehicle(ped, false) then
        eraPrima = GetFollowPedCamViewMode() == 4
        if eraPrima then SetFollowPedCamViewMode(1) end
        SetGameplayCamRelativeHeading(35.0)
        SetGameplayCamRelativePitch(-4.0, 1.0)
    end
    usedView = 'terza'
end

local function stopView(instant)
    if usedView == 'terza' and eraPrima then eraPrima = false SetFollowPedCamViewMode(4) end
    Visuale.ferma(instant)
    usedView, lostAt, cursorPlaced = nil, nil, false
    if Mano.oggetto and DoesEntityExist(Mano.oggetto) then Mano.sposta(PlayerPedId(), Mano.oggetto, phone, vector3(0.0, 0.0, 0.0), 0.0) end
    Pollice.azzera()
end

function Mano.primaDiLasciare(instant) if usedView then stopView(instant) end end

--- Le app vanno sullo schermo del modello? Si decide una volta per apertura: cambiare a meta' farebbe ripartire dalla schermata iniziale.
local function decide(lit, now)
    if onModel ~= nil then return end
    if diLato() or not Schermo.adatto(phone) or Schermo.guasto then onModel = false
    elseif lit then
        onModel = true
        push({ action = 'phoneLink', on = true })
        sendPose('model')
    elseif now - openedAt > GIVE_UP_MS then onModel = false end
end

--- Mette la pagina sullo schermo del telefono, o al centro se non si puo'.
local function follow(ped, now)
    local wanted = linked and vista() or 'classica'
    if wanted ~= 'classica' and wanted ~= 'terza' and not Mano.aPiedi() then wanted = 'occhi' end -- in auto dietro la spalla c'e' il sedile
    if usedView and usedView ~= wanted then stopView(true) end
    if wanted == 'terza' then
        sendPose('center')
        if not usedView then terza(ped) end
        return
    end
    if wanted == 'classica' then
        sendPose('center')
        if not Visuale.attiva() then
            if now - openedAt < 3000 and Visuale.classica(ped) then usedView = 'classica' end
        elseif GetEntitySpeed(ped) > 1.5 then
            openedAt = 0 -- spinto o trascinato: torna la visuale normale e per questa volta ci resta
            stopView(false)
        end
        return
    end
    if not Visuale.attiva() then
        if Visuale.avvia(ped, Mano.oggetto, phone, wanted, now) then usedView, lostAt = wanted, now
        elseif now - openedAt > GIVE_UP_MS then
            onModel = false -- la visuale e' di un altro script: il telefono in mano non si inquadra
            sendPose('center')
        end
        return
    end
    if onModel then
        local face = Visuale.schermo()
        if face then Pollice.muovi(ped, Mano.oggetto, phone, face, now, GetFrameTime()) end
    end
    Visuale.zooma()
    local corners = Visuale.segui(now)
    if corners then
        lostAt = nil
        if onModel == nil then return end -- lo schermo si sta ancora accendendo
        sendPose(onModel and 'model' or 'hand', corners, now)
        if not cursorPlaced and sent.p then
            cursorPlaced = true
            local x, y = Geo.box(corners)
            SetCursorLocation(Geo.clamp(x, 0.02, 0.98), Geo.clamp(y, 0.02, 0.98))
        end
        return
    end
    -- Misura in corso, oppure lo schermo guarda altrove (gesto, colpo): solo se dura si passa al centro.
    if onModel then sendPose('model') return end -- le app restano sul modello, solo il mouse aspetta
    lostAt = lostAt or now
    if now - lostAt > (sent and sent.p and LOST_MS or GIVE_UP_MS) then sendPose('center') end
end

local function tick()
    local ped, now = PlayerPedId(), GetGameTimer()
    if prova then
        if open and now < prova.fine and not next(others) then
            askView(true)
            if now - prova.detto > 800 then prova.detto = now push({ action = 'phonePose', pose = 'wait' }) end -- la pagina aspetta poco: glielo si ripete
            return true
        end
        prova = nil
        Stile.fineAnteprima()
        Mano.gestoVisto = open
        onModel, openedAt, sent = nil, now, nil
        if open then sendPose(linked and not diLato() and 'wait' or 'center') end
    end
    local allowed = open and not excluded[mode or ''] and not Mano.guasto
    -- Con la torcia accesa lo tiene davanti a se' anche a telefono chiuso, camminando. In auto no.
    local lighting = torch and not open and not excluded[mode or ''] and not Mano.guasto and not next(others) and not IsPedInAnyVehicle(ped, true)
    if others.foto then Mano.foto() else Mano.tick(ped, allowed or lighting, phone, now, lighting) end
    local lit = Schermo.disegna(Mano.oggetto, phone, now)
    if open and allowed and linked then decide(lit, now) end
    if Mano.guasto and allowed then
        print(tr('[nexo_telefono] modello non trovato: ', '[nexo_telefono] model not found: ') .. Mano.guasto)
        allowed = false
        Mano.lascia()
    end
    if not open then return torch or Mano.stato ~= 'vuota' end

    local busy = next(others) ~= nil
    askView(allowed and not busy and Mano.stato ~= 'vuota')
    setKeep(linked and allowed and not typing and not busy)
    if keep then movement(ped) end
    if busy then
        if usedView then stopView(true) end
        if not (onModel and others.foto) then sendPose('center') end -- con la fotocamera ci pensa la pagina; poi si torna sul modello
        openedAt = now
    elseif allowed and (Mano.ferma(now) or linked and vista() == 'terza' and Mano.stato ~= 'vuota') then follow(ped, now)
    elseif not allowed or not linked or diLato() or now - openedAt > GIVE_UP_MS then sendPose('center')
    elseif Mano.stato == 'vuota' and not Mano.puo(ped) then sendPose('center') -- in moto, in acqua: telefono solo a schermo
    end
    return true
end

local function run()
    if running then return end
    running = true
    CreateThread(function()
        while true do
            local ok, more = pcall(tick)
            if not ok then
                print('[nexo_telefono] ' .. tostring(more))
                stopView(true) Mano.lascia() Schermo.spegni() setKeep(false) askView(false)
                if open then sendPose('center') end
                break
            end
            if not more then break end
            Wait(0)
        end
        running = false
    end)
end

local function setOpen(on)
    if on == open then return end
    open, typing, sent = on, false, nil
    onModel, Pollice.fermo = nil, false
    Schermo.manda({ action = 'setMenu', menu = on and 'phone' or '' })
    Mano.gestoVisto = false
    if on then
        Stile.rileggi()
        if Schermo.adatto(phone) then Schermo.prepara() end
        openedAt, Mano.guasto = GetGameTimer(), nil
        if torch then Mano.assesta(openedAt) end
        if linked and not diLato() and not excluded[mode or ''] then sendPose('wait') end
        run()
        return
    end
    keep = false -- chiudendo il menu ench_nui lo spegne da solo
    stopView(false)
    askView(false)
    -- L'oggetto lo rimette in tasca il ciclo, che e' ancora in funzione.
end

-- ================================================================== eventi
AddEventHandler('ench_nui:client:menu', function(menu) setOpen(menu == 'phone') end)

AddEventHandler('ench_nui:client:mod:telefono', function(what, text)
    if what == 'pronto' then
        linked = true
        if not open then return end
        local pose = sent
        sent = nil
        if pose and pose.p then
            sent = pose
            push({ action = 'phonePose', pose = pose.pose, p = pose.p })
        else sendPose(pose and pose.pose or (diLato() or excluded[mode or '']) and 'center' or 'wait') end
    elseif what == 'scrive' then typing = text == '1'
    elseif what == 'schermo' then
        if Schermo.collegata() and open then Schermo.manda({ action = 'setMenu', menu = 'phone' }) end
    elseif not onModel then return
    -- Dalla pagina principale allo schermo sul modello.
    elseif what == 'mouse' then
        if text:sub(1, 1) == 'w' and Visuale.zoomando() then return end -- con il tasto destro la rotella e' dello zoom
        Schermo.mouse(text)
        local kind, u, v = text:match('^(%a);(%d+);(%d+)')
        if u then Pollice.punta(u / 10000, v / 10000, GetGameTimer()) end
        if kind == 'd' then Pollice.tocca(GetGameTimer()) end
    elseif what == 'testo' then
        Schermo.manda({ action = 'phoneText', v = text })
        Pollice.tocca(GetGameTimer())
    elseif what == 'invio' then Schermo.manda({ action = 'phoneEnter' })
    elseif what == 'msg' then Schermo.manda(text)
    -- Dallo schermo sul modello alla pagina principale.
    elseif what == 'campo' then
        local field = json.decode(text)
        typing = type(field) == 'table'
        push({ action = 'phoneField', field = typing and field or nil })
    elseif what == 'salva' or what == 'avviso' then
        local data = json.decode(text)
        if type(data) ~= 'table' then return end
        data.action = what == 'salva' and 'phoneStore' or 'notify'
        push(data)
    elseif what == 'pannello' then -- un'app che da qui non funziona: per questa apertura il telefono passa al pannello
        onModel, typing = false, false
        push({ action = 'phoneLink', on = false })
        push({ action = 'phoneApp', app = text })
    end
end)

AddEventHandler('ench_nui:client:torch', function(on)
    torch = on == true
    if torch then run() end
end)

AddEventHandler('ench_nui:client:view', function(who, on)
    if who ~= 'telefono' and who ~= 'telefono_anim' and type(who) == 'string' then others[who] = on and true or nil end
end)

-- Entrati in gioco si prepara lo schermo in sottofondo: alla prima apertura e' gia' pronto.
local function ready(id)
    mode = id
    if id and Schermo.adatto(phone) then Schermo.prepara() end
end
RegisterNetEvent('ench_core:client:mode', ready)
CreateThread(function() Wait(3000) ready(mode) end)

AddEventHandler('onClientResourceStop', function(name)
    if name == 'ench_nui' then linked, others, torch = false, {}, false setOpen(false) Schermo.chiudi() end
    if name ~= GetCurrentResourceName() then return end
    if usedView then stopView(true) end
    Visuale.ferma(true)
    Mano.lascia()
    Schermo.chiudi()
    if open then
        sendPose('center')
        TriggerEvent('ench_nui:client:keepInput', false)
        askView(false)
    end
end)

-- ================================================================== comandi
local function setView(name)
    view = name
    if name == 'classica' or not onModel then onModel = nil end
    SetResourceKvp(KVP_VIEW, name)
    if open then openedAt = GetGameTimer() end
end

--- Animazione nuova scelta dal pannello.
function Stile.cambiato()
    if not open or excluded[mode or ''] then return end
    if usedView then stopView(true) end
    Mano.lascia()
    onModel, openedAt, sent = nil, GetGameTimer(), nil
    -- Prima il gesto visto da davanti, poi il telefono torna sullo schermo.
    local ms = not next(others) and not Stile.terza() and Stile.anteprima(1500)
    if ms then prova = { fine = openedAt + ms, detto = 0 }
    else sendPose(linked and not diLato() and 'wait' or 'center') end
    run()
end

RegisterCommand('telefono', function(_, args)
    local what, name = (args[1] or ''):lower(), (args[2] or ''):lower()
    if views[what] then setView(what) say('ok', tr('Visuale del telefono: ', 'Phone view: ') .. what) return end
    if what == 'modello' and phones[name] then
        phone, Mano.guasto, onModel = phones[name], nil, nil
        if Schermo.adatto(phone) then Schermo.prepara() end
        if open then openedAt, sent = GetGameTimer(), nil sendPose('wait') end
        SetResourceKvp(KVP_PHONE, name)
        say('ok', tr('Telefono: ', 'Phone: ') .. name)
        return
    end
    local names = {}
    for _, p in ipairs(Config.Telefoni) do names[#names + 1] = p.nome end
    say('info', tr('Uso: /telefono spalla | occhi | classica, oppure /telefono modello ', 'Usage: /telefono spalla | occhi | classica, or /telefono modello ') .. table.concat(names, ' | '))
end, false)

RegisterCommand('nexo_telefono_visuale', function()
    if not open or typing or not linked then return end
    for i, v in ipairs(VIEWS) do if v == view then setView(VIEWS[i % #VIEWS + 1]) return end end
end, false)
RegisterKeyMapping('nexo_telefono_visuale', tr('NEXO: cambia visuale del telefono', 'NEXO: change phone view'), 'keyboard', 'V')

--- Per altri.lua: quale telefono si vede in mano adesso.
function TelefonoInMano() return Mano.oggetto and phone.nome or nil end
