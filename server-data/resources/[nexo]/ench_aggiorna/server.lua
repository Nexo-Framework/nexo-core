-- Aggiornamenti e riavvii a server acceso, senza far uscire i giocatori.
-- I file li copia aggiorna.ps1 -Guarda (acceso con il server): qui si chiede, si aspetta l'esito e si riavviano le risorse cambiate.
-- FiveM, quando si ferma una risorsa, ferma anche quelle che dipendono da lei ma non le riaccende: qui si ricorda chi era acceso.
local IO = GetCurrentResourceName()
local EN = GetConvar('ench_lang', 'it') == 'en'
local STATO, RICHIESTA, ESITO, RIAVVIA = 'coda/stato.txt', 'coda/richiesta.txt', 'coda/esito.txt', 'coda/riavvia.txt'
local AUTO = GetConvarInt('ench_aggiorna_auto', 1) == 1 -- 0: si applica solo da F10 o con "aggiorna"
local VIVO = 40                                    -- secondi: oltre, chi copia i file non c'e' piu'
local lavoro, ultimo, ultimoOk, avvisato = false, '', true, false
local pronto, vivo, ordine = false, false, {}
local provato, rinnova = false, false            -- pacchetto gia' tentato da solo; ench_nui deve riavviare questa risorsa

local function T(it, en) return EN and en or it end
local function log(testo) print('[aggiorna] ' .. testo) end

local function campi(file)
    local t, testo = {}, LoadResourceFile(IO, file)
    if not testo then return t end
    for k, v in testo:gmatch('([%a_]+)=([^\r\n]*)') do t[k] = v end
    return t
end

local function elenco(testo)
    local t = {}
    for nome in (testo or ''):gmatch('[^,%s]+') do t[#t + 1] = nome end
    return t
end

local function acceso(nome) local s = GetResourceState(nome); return s == 'started' or s == 'starting' end

local function accese()
    local t = {}
    for i = 0, GetNumResources() - 1 do
        local nome = GetResourceByFindIndex(i)
        if nome and acceso(nome) then t[#t + 1] = nome end
    end
    return t
end

-- Lo legge solo il server (convar non replicata): ench_nui lo mostra in F10 > Risorse.
local function pubblica()
    SetConvar('ench_aggiorna_stato', json.encode({ alive = vivo, ready = pronto, busy = lavoro, last = ultimo, ok = ultimoOk, auto = AUTO, renew = rinnova }))
end

local function avvisa(id, tipo, testo) TriggerClientEvent('ench_nui:client:push', id, json.encode({ action = 'notify', kind = tipo, text = testo })) end
local function avvisaStaff(tipo, testo) for _, id in ipairs(GetPlayers()) do if IsPlayerAceAllowed(id, 'ench.admin') then avvisa(id, tipo, testo) end end end

-- "refresh" rilegge i manifest; poi si ferma cio' che cambia e si riaccende tutto quello che era acceso, nell'ordine di server.cfg.
local function riavvia(quali, nuove)
    local prima, da, mancano = {}, {}, {}
    local fila, messi = {}, {}
    local function metti(nome) if not messi[nome] then messi[nome] = true; fila[#fila + 1] = nome end end
    for _, nome in ipairs(accese()) do prima[nome] = true end
    for _, nome in ipairs(nuove or {}) do da[nome] = true end
    for _, nome in ipairs(ordine) do metti(nome) end
    for _, nome in ipairs(accese()) do metti(nome) end
    for _, nome in ipairs(nuove or {}) do metti(nome) end

    ExecuteCommand('refresh')
    local ferma = {}
    for _, nome in ipairs(quali) do if nome ~= IO then ferma[nome] = true end end
    for i = #fila, 1, -1 do if ferma[fila[i]] and prima[fila[i]] and acceso(fila[i]) then ExecuteCommand('stop ' .. fila[i]) end end
    Wait(300)
    for _, nome in ipairs(fila) do
        if nome ~= IO and (prima[nome] or da[nome]) and not acceso(nome) then
            ExecuteCommand('start ' .. nome)
            Wait(50)
        end
    end
    Wait(1200)
    for _, nome in ipairs(fila) do if (prima[nome] or da[nome]) and GetResourceState(nome) ~= 'started' then mancano[#mancano + 1] = nome end end
    return mancano
end

local function preavviso(chi, quali)
    local altri = false
    for _, id in ipairs(GetPlayers()) do if tonumber(id) ~= chi then altri = true end end
    if not altri or #quali == 0 then return end
    for _, id in ipairs(GetPlayers()) do avvisa(id, 'warn', T('Aggiornamento tra 10 secondi: resta collegato, i dati sono salvi.', 'Update in 10 seconds: stay connected, your data is saved.')) end
    Wait(10000)
end

local function contiene(lista, nome) for _, x in ipairs(lista) do if x == nome then return true end end return false end

local function fine(chi, ok, testo, base)
    ultimo, ultimoOk, lavoro = testo, ok, false
    log(testo)
    pubblica()
    if base then Wait(6000) end                    -- l'interfaccia del giocatore si sta ricaricando
    if chi == 0 then avvisaStaff(ok and 'ok' or 'error', testo)
    else
        if GetPlayerName(chi) then avvisa(chi, ok and 'ok' or 'error', testo) end
    end
end

local function esegui(chi, azione)
    if lavoro then if chi > 0 then avvisa(chi, 'warn', T('C\'è già un riavvio in corso.', 'A restart is already running.')) else log(T('riavvio già in corso', 'already running')) end return end
    lavoro = true
    pubblica()
    CreateThread(function()
        local bene, err = pcall(azione)
        if not bene then fine(chi, false, T('Riavvio interrotto: ', 'Restart failed: ') .. tostring(err)) end
    end)
end

local function chiudi(chi, quali, nuove, testo, dopo)
    local base = contiene(quali, 'ench_core') or contiene(quali, 'ench_nui')
    preavviso(chi, quali)
    local mancano = riavvia(quali, nuove)
    if #mancano > 0 then return fine(chi, false, T('Queste risorse non sono ripartite: ', 'These resources did not start: ') .. table.concat(mancano, ', ') .. T('. Guarda la finestra del server.', '. Check the server window.'), base) end
    fine(chi, true, testo .. (dopo or ''), base)
end

local function applica(chi)
    esegui(chi, function()
        if not vivo then return fine(chi, false, T('Chi copia i file è spento: chiudi e riapri la finestra del server.', 'The file helper is off: close and reopen the server window.')) end
        if not pronto then return fine(chi, true, T('Nessun aggiornamento da applicare.', 'No update to apply.')) end
        local id = tostring(os.time()) .. '-' .. tostring(math.random(100000, 999999))
        SaveResourceFile(IO, RICHIESTA, id, -1)
        local esito, limite = nil, GetGameTimer() + 120000
        while GetGameTimer() < limite do
            Wait(500)
            esito = campi(ESITO)
            if esito.id == id and esito.fine == '1' then break end
            esito = nil
        end
        if not esito then
            SaveResourceFile(IO, RICHIESTA, '-', -1)  -- non deve partire piu' tardi a sorpresa
            return fine(chi, false, T('Nessuna risposta da chi copia i file: riprova, o riapri la finestra del server.', 'No answer from the file helper: try again, or reopen the server window.'))
        end
        pronto = false
        if esito.esito ~= 'ok' then pronto = true; return fine(chi, false, T('Aggiornamento non applicato: ', 'Update not applied: ') .. (esito.testo or '?')) end
        if #elenco(esito.ordine) > 0 then ordine = elenco(esito.ordine) end
        local quali, dopo = {}, ''
        for _, nome in ipairs(elenco(esito.cambiate)) do if nome ~= IO and nome ~= 'ench_loading' then quali[#quali + 1] = nome end end
        -- Questa risorsa non puo' riavviarsi da sola: lo fa ench_nui appena vede "renew".
        rinnova = contiene(elenco(esito.cambiate), IO)
        if contiene(elenco(esito.riavvio), 'server.cfg') then dopo = T(' Le modifiche a server.cfg valgono dal prossimo riavvio completo.', ' Changes to server.cfg apply after the next full restart.') end
        chiudi(chi, quali, elenco(esito.nuove), T('Aggiornamento fatto: ', 'Update done: ') .. (#quali > 0 and table.concat(quali, ', ') or T('nessuna risorsa da riavviare', 'no resource to restart')) .. '.', dopo)
    end)
end

local function riavviaUna(chi, nome)
    esegui(chi, function() chiudi(chi, { nome }, {}, T('Riavviata: ', 'Restarted: ') .. nome .. '.') end)
end

-- Eventi solo locali (mai RegisterNetEvent): FiveM scarta quelli mandati da un client. I permessi li ha gia' controllati ench_nui.
AddEventHandler('ench_aggiorna:applica', function(chi) applica(tonumber(chi) or 0) end)
AddEventHandler('ench_aggiorna:riavvia', function(chi, nome) if GetResourceState(nome) == 'started' and nome ~= IO then riavviaUna(tonumber(chi) or 0, nome) end end)

-- Finestra del server: "aggiorna" applica, "aggiorna ench_core" riavvia quella risorsa e chi dipende da lei.
RegisterCommand('aggiorna', function(chi, args)
    if chi ~= 0 then return end
    if not args[1] then return applica(0) end
    if GetResourceState(args[1]) ~= 'started' or args[1] == IO then return log(T('risorsa non avviata: ', 'resource not running: ') .. args[1]) end
    riavviaUna(0, args[1])
end, true)

-- Moduli a parte: chi ne copia i file scrive in coda/riavvia.txt l'ora (secondi Unix) e poi i nomi, uno per riga. Parte solo cio' che e' acceso in server.cfg o moduli.cfg.
local function richieste(nomi)
    ExecuteCommand('refresh')
    local quali, nuove, no = {}, {}, {}
    for _, nome in ipairs(nomi) do
        if nome == IO or not nome:match('^[%w_.-]+$') then no[#no + 1] = nome
        elseif acceso(nome) then quali[#quali + 1] = nome
        elseif contiene(ordine, nome) and GetResourceState(nome) == 'stopped' then nuove[#nuove + 1] = nome
        else no[#no + 1] = nome end
    end
    if #no > 0 then log(T('non riavviate (spente o sconosciute): ', 'not restarted (off or unknown): ') .. table.concat(no, ', ')) end
    if #quali + #nuove == 0 then return end
    local tutte = table.concat(quali, ', ') .. (#quali > 0 and #nuove > 0 and ', ' or '') .. table.concat(nuove, ', ')
    esegui(0, function() chiudi(0, quali, nuove, T('Aggiornate: ', 'Updated: ') .. tutte .. '.') end)
end

CreateThread(function()
    pubblica()
    while true do
        if not lavoro then
            local s = campi(STATO)
            vivo = os.time() - (tonumber(s.ora) or 0) < VIVO
            pronto = vivo and s.pronto == '1'
            if #elenco(s.ordine) > 0 then ordine = elenco(s.ordine) end
            if pronto and not avvisato then
                log(AUTO and T('aggiornamento pronto: lo applico.', 'update ready: applying it.') or T('aggiornamento pronto: F10 > Risorse, oppure scrivi "aggiorna" qui.', 'update ready: F10 > Resources, or type "aggiorna" here.'))
                if not AUTO then avvisaStaff('info', T('Aggiornamento pronto: F10 > Risorse > Applica.', 'Update ready: F10 > Resources > Apply.')) end
            end
            avvisato = pronto
            if not pronto then provato = false end
            pubblica()
            local chieste = elenco(LoadResourceFile(IO, RIAVVIA))
            if #chieste > 0 and chieste[1] ~= '-' then
                SaveResourceFile(IO, RIAVVIA, '-', -1)
                local quando = tonumber(table.remove(chieste, 1))
                if quando and math.abs(os.time() - quando) < 300 then richieste(chieste) else log(T('richiesta di riavvio senza ora o scaduta: ignorata.', 'restart request without time or expired: ignored.')) end
            elseif AUTO and pronto and not provato then
                provato = true                     -- se non riesce non insiste: resta il pulsante in F10
                applica(0)
            end
        end
        Wait(5000)
    end
end)
