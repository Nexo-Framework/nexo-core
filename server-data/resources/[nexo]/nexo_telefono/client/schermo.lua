-- Schermo acceso sul modello del telefono: la pagina di ench_nui gira fuori schermo (DUI) e il gioco la disegna sulla texture
-- script_rt_<nome> del modello. Cosi' il telefono e' un oggetto vero e le dita ci passano davanti.
-- La pagina resta viva tra un'apertura e l'altra: crearla ogni volta e' lento.
-- Con la pagina parla solo questo file: messaggi con SendDuiMessage, risposte da ench_nui:client:mod:telefono (vedi main.lua).
Schermo = { pronto = false }

local TXD, TEX = 'nexo_telefono_schermo', 'pagina'
local PAGES = { 'https://cfx-nui-ench_nui/ui/index.html#telefono', 'nui://ench_nui/ui/index.html#telefono' }
local ANSWER_MS, LINK_MS, RELEASE_MS = 12000, 1500, 150 -- RELEASE_MS: smesso di disegnare si aspetta qualche fotogramma, poi si libera

local dui, width, height, textured
local target, renderId, releasing -- render target in uso
local triedAt, broken = nil, {}   -- modelli senza lo schermo richiesto
local attempt = 0

local function yes(value) return value == true or value == 1 end

local function destroy()
    attempt = attempt + 1
    Schermo.pronto, Schermo.carica, textured = false, false, false
    if dui then DestroyDui(dui) end
    dui = nil
end

--- Una volta sola: la pagina continua a caricarsi in sottofondo.
function Schermo.prepara()
    if dui or Schermo.guasto then return end
    local _, tall = GetActiveScreenResolution()
    width = (tonumber(tall) or 0) < 1200 and 768 or 1024
    height = width * 2
    dui = CreateDui(PAGES[1], width, height)
    Schermo.carica = true
    attempt = attempt + 1
    local mine = attempt
    CreateThread(function()
        for index = 1, #PAGES do
            if index > 1 then SetDuiUrl(dui, PAGES[index]) end
            local untilAt = GetGameTimer() + ANSWER_MS
            while GetGameTimer() < untilAt do
                Wait(200)
                if mine ~= attempt or Schermo.pronto then return end
            end
        end
        -- ench_nui e' di una versione che non conosce la pagina #telefono: resta il pannello davanti al telefono.
        destroy()
        Schermo.guasto = true
        print('[nexo_telefono] ' .. (GetConvar('ench_lang', 'it') == 'en' and 'phone screen page not answering: is ench_nui up to date?'
            or 'la pagina dello schermo non risponde: ench_nui e\' aggiornato?'))
    end)
end

--- La pagina si e' presentata.
function Schermo.collegata()
    if not dui then return false end
    local first = not Schermo.pronto
    Schermo.pronto, Schermo.carica = true, false
    Schermo.manda({ action = 'phoneHello' })
    return first
end

function Schermo.manda(message)
    if dui and Schermo.pronto then SendDuiMessage(dui, type(message) == 'string' and message or json.encode(message)) end
end

local function release()
    if target and yes(IsNamedRendertargetRegistered(target)) then ReleaseNamedRendertarget(target) end
    target, renderId, releasing, triedAt = nil, nil, false, nil
end

--- Smette di disegnare; il render target si libera poco dopo.
function Schermo.spegni()
    if not target or releasing then return end
    releasing, renderId = true, nil
    SetTimeout(RELEASE_MS, release)
end

--- Questo telefono puo' avere lo schermo vero?
function Schermo.adatto(entry) return entry.schermo ~= nil and not broken[entry.nome] and not Schermo.guasto end

local function link(prop, entry, now)
    if releasing then return false end
    if not textured then
        textured = true
        local txd = CreateRuntimeTxd(TXD .. attempt)
        CreateRuntimeTextureFromDuiHandle(txd, TEX, GetDuiHandle(dui))
        return false -- pronta dal fotogramma dopo
    end
    local model = GetEntityModel(prop)
    target, triedAt = entry.schermo, triedAt or now
    if not yes(IsNamedRendertargetRegistered(target)) then RegisterNamedRendertarget(target, false) end
    if not yes(IsNamedRendertargetLinked(model)) then LinkNamedRendertarget(model) end
    if yes(IsNamedRendertargetLinked(model)) then
        renderId = GetNamedRendertargetRenderId(target)
        return true
    end
    if now - triedAt > LINK_MS then
        broken[entry.nome] = true
        print(('[nexo_telefono] %s: %s "%s"'):format(entry.modello, GetConvar('ench_lang', 'it') == 'en' and 'no render target' or 'non ha lo schermo', entry.schermo))
        release()
    end
    return false
end

--- Ogni frame con il telefono in mano. true = lo schermo e' acceso sul modello.
function Schermo.disegna(prop, entry, now)
    if not Schermo.pronto or not Schermo.adatto(entry) or not prop or not DoesEntityExist(prop) then Schermo.spegni() return false end
    if not renderId and not link(prop, entry, now) then return false end
    SetTextRenderId(renderId)
    SetScriptGfxDrawOrder(4)
    SetScriptGfxDrawBehindPausemenu(true)
    DrawRect(0.5, 0.5, 1.0, 1.0, 5, 7, 13, 255)
    DrawSprite(TXD .. attempt, TEX, 0.5, 0.5, 1.0, 1.0, 0.0, 255, 255, 255, 255)
    SetScriptGfxDrawBehindPausemenu(false)
    SetTextRenderId(GetDefaultScriptRendertargetRenderId())
    return true
end

--- Dalla pagina principale: "m;x;y" muove, "d;x;y" preme, "u;x;y" rilascia, "w;x;y;giri" rotella. Quote da 0 a 10000 sullo schermo.
function Schermo.mouse(text)
    if not dui or not Schermo.pronto then return end
    local kind, x, y, turns = text:match('^([mduw]);?(%d*);?(%d*);?(%-?%d*)$')
    x, y = tonumber(x), tonumber(y)
    if x and y then SendDuiMouseMove(dui, math.floor(x * (width - 1) / 10000), math.floor(y * (height - 1) / 10000)) end
    if kind == 'd' then SendDuiMouseDown(dui, 'left')
    elseif kind == 'u' then SendDuiMouseUp(dui, 'left')
    elseif kind == 'w' then SendDuiMouseWheel(dui, math.floor(tonumber(turns) or 0), 0) end
end

--- ench_nui o questa risorsa si fermano.
function Schermo.chiudi()
    renderId = nil
    release()
    destroy()
    Schermo.guasto, broken = nil, {}
end
