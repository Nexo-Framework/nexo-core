-- Una pagina animata sola (ui/index.html) con tre riquadri, disegnati sulla facciata. Da lontano non c'e' niente di acceso.
-- EN: one animated page with three tiles, drawn on the shop front; nothing runs from far away.
local W, H = 2048, 960
local POSTI = { grande = { 0, 0, 2048, 512 }, gira = { 0, 520, 768, 440 }, anelli = { 776, 520, 768, 440 } } -- le stesse di ui/banner.js
local ACCENDE, SPEGNE = 100.0, 130.0
local TEX = 'nexo_internetcafe'
local CENTRO = vector3(294.727, -964.0, 31.0)
local BORDO = { 14, 22, 44 }

local dui, legata, pronta, nascosti, detto, ripeti
local vicino = false

local function yes(v) return v == true or v == 1 end

-- Un rettangolo visto da fuori (nord) o da dentro (sud): alto sinistra, alto destra, basso destra, basso sinistra.
local function piano(c, y, dentro)
    local s, d = c.x + c.largo / 2, c.x - c.largo / 2
    if dentro then s, d = d, s end
    local su, giu = c.z + c.alto / 2, c.z - c.alto / 2
    return { vector3(s, y, su), vector3(d, y, su), vector3(d, y, giu), vector3(s, y, giu) }
end

for _, c in ipairs(Config.Cartelli) do
    local r = POSTI[c.id]
    c.uv = { (r[1] + 1) / W, (r[2] + 1) / H, (r[1] + r[3] - 1) / W, (r[2] + r[4] - 1) / H }
    c.fuori = piano(c, c.y)
    c.dietro = c.dentro and piano(c, c.dentro, true)
    c.centro = vector3(c.x, c.y, c.z)
    local f, m = c.fuori, piano(c, c.muro)
    c.lati = {} -- spessore: i quattro fianchi tra il cartello e la parete
    for i = 1, 4 do
        local k = i % 4 + 1
        c.lati[i] = { f[i], m[i], m[k], f[k] }
    end
end

local function immagine(q, uv)
    local a, b, c, d = q[1], q[2], q[3], q[4]
    local u0, v0, u1, v1 = uv[1], uv[2], uv[3], uv[4]
    DrawSpritePoly(c.x, c.y, c.z, b.x, b.y, b.z, a.x, a.y, a.z, 255, 255, 255, 255, TEX, TEX, u1, v1, 1.0, u1, v0, 1.0, u0, v0, 1.0)
    DrawSpritePoly(a.x, a.y, a.z, d.x, d.y, d.z, c.x, c.y, c.z, 255, 255, 255, 255, TEX, TEX, u0, v0, 1.0, u0, v1, 1.0, u1, v1, 1.0)
end

local function tinta(q)
    local a, b, c, d = q[1], q[2], q[3], q[4]
    local r, g, l = BORDO[1], BORDO[2], BORDO[3]
    DrawPoly(c.x, c.y, c.z, b.x, b.y, b.z, a.x, a.y, a.z, r, g, l, 255)
    DrawPoly(a.x, a.y, a.z, d.x, d.y, d.z, c.x, c.y, c.z, r, g, l, 255)
end

local function adesivi(via)
    if via == (nascosti == true) then return end
    nascosti = via
    local m = GetHashKey(Config.Adesivo)
    for _, p in ipairs(Config.Adesivi) do
        if via then CreateModelHide(p.x, p.y, p.z, 0.2, m, false) else RemoveModelHide(p.x, p.y, p.z, 0.2, m, false) end
    end
end

--- Da lontano la pagina si ferma ma resta: cosi' la texture si crea una volta sola.
local function ferma()
    adesivi(false)
    if detto then SendDuiMessage(dui, '{"muovi":false}') detto = false end
end

RegisterNUICallback('pronta', function(_, cb) if legata then pronta = true end cb({}) end)

--- La pagina si crea da vicino; la texture nasce solo quando la pagina c'e' davvero.
local function accendi()
    if not dui then
        dui = CreateDui(('https://cfx-nui-%s/ui/index.html'):format(GetCurrentResourceName()), W, H)
        return
    end
    if not legata and yes(IsDuiAvailable(dui)) then
        local txd = CreateRuntimeTxd(TEX)
        CreateRuntimeTextureFromDuiHandle(txd, TEX, GetDuiHandle(dui))
        legata = GetGameTimer()
    end
    if legata and not pronta and GetGameTimer() - legata > 6000 then pronta = true end
end

CreateThread(function()
    while true do
        local d = #(GetEntityCoords(PlayerPedId()) - CENTRO)
        vicino = d < ACCENDE or (vicino and d < SPEGNE)
        if vicino then
            accendi()
            if pronta then
                adesivi(true)
                -- Si muove solo se la facciata e' inquadrata o si e' molto vicini.
                local si = GetScreenCoordFromWorldCoord(CENTRO.x, CENTRO.y, CENTRO.z)
                local muovi = (yes(si) or d < 15.0) and not yes(IsPauseMenuActive())
                if muovi ~= detto or GetGameTimer() > (ripeti or 0) then
                    detto, ripeti = muovi, GetGameTimer() + 3000
                    SendDuiMessage(dui, json.encode({ muovi = muovi }))
                end
            end
            Wait(250)
        else
            if dui then ferma() end
            Wait(1500)
        end
    end
end)

CreateThread(function()
    while true do
        if vicino and pronta then
            local cam = GetFinalRenderedCamCoord()
            for _, c in ipairs(Config.Cartelli) do
                if #(cam - c.centro) < c.vede then
                    if cam.y > c.y then
                        immagine(c.fuori, c.uv)
                    elseif c.dietro and cam.y < c.dentro then
                        immagine(c.dietro, c.uv)
                    end
                    if cam.y > c.muro then for _, q in ipairs(c.lati) do tinta(q) end end
                end
            end
            Wait(0)
        else
            Wait(300)
        end
    end
end)

AddEventHandler('onClientResourceStop', function(nome) 
    if nome ~= GetCurrentResourceName() then return end
    adesivi(false)
    pronta = false
    if dui then DestroyDui(dui) dui = nil end
end)
