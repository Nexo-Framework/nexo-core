-- Una pagina animata sola (ui/index.html) con cinque riquadri, disegnati davanti ai cartelloni della pista: brillano anche di notte.
-- Sotto c'e' lo stesso disegno fermo, dentro la mappa (rbring_general.ytd): si vede da lontano e se questa risorsa e' spenta.
-- EN: one animated page, five tiles, drawn over the track billboards; nothing runs away from the track.
local W, H = 2048, 744
local POSTI = { onda = { 0, 0, 2048, 160 }, corsa = { 0, 168, 2048, 160 }, corto = { 0, 336, 1000, 200 }, breve = { 1008, 336, 640, 200 }, giri = { 0, 544, 1000, 200 } } -- le stesse di ui/index.html
local CENTRO, ACCENDE, SPEGNE = vector3(-6600.0, 7170.0, 60.0), 1100.0, 1300.0
local VEDE, LUCE = 380.0, 55.0
local TEX = 'nexo_rbring'

local dui, legata, pronta, detto, ripeti
local vicino, accesi = false, {}

local function yes(v) return v == true or v == 1 end

for _, c in ipairs(Cartelli) do
    local r, a, b, d, e = POSTI[c[1]], c[2], c[3], c[4], c[5]
    c.uv = { (r[1] + 1) / W, (r[2] + 1) / H, (r[1] + r[3] - 1) / W, (r[2] + r[4] - 1) / H }
    c.centro = (a + b + d + e) / 4
    local dx, dy, dz = b.x - a.x, b.y - a.y, b.z - a.z          -- verso destra
    local sx, sy, sz = a.x - e.x, a.y - e.y, a.z - e.z          -- verso l'alto
    local n = vector3(dy * sz - dz * sy, dz * sx - dx * sz, dx * sy - dy * sx) -- verso chi legge
    c.verso = n / #n
end

-- Staccato dal modello quanto basta per non sfarfallare: di piu' da lontano.
local function disegna(c, dist)
    local o = c.verso * (0.04 + dist * 0.0016)
    local a, b, d, e = c[2] + o, c[3] + o, c[4] + o, c[5] + o
    local u0, v0, u1, v1 = c.uv[1], c.uv[2], c.uv[3], c.uv[4]
    DrawSpritePoly(d.x, d.y, d.z, b.x, b.y, b.z, a.x, a.y, a.z, 255, 255, 255, 255, TEX, TEX, u1, v1, 1.0, u1, v0, 1.0, u0, v0, 1.0)
    DrawSpritePoly(a.x, a.y, a.z, e.x, e.y, e.z, d.x, d.y, d.z, 255, 255, 255, 255, TEX, TEX, u0, v0, 1.0, u0, v1, 1.0, u1, v1, 1.0)
    if dist < LUCE then -- il cartellone colora la strada sotto: turchese a sinistra, corallo a destra
        local f = c.verso * 1.6
        local s, r = c[5] + (c[4] - c[5]) * 0.22 + f, c[5] + (c[4] - c[5]) * 0.78 + f
        DrawLightWithRange(s.x, s.y, s.z, 33, 225, 220, 13.0, 2.5)
        DrawLightWithRange(r.x, r.y, r.z, 255, 82, 88, 13.0, 2.5)
    end
end

RegisterNUICallback('pronta', function(_, cb) if legata then pronta = true end cb({}) end)

--- La pagina si crea arrivando in pista; la texture nasce solo quando la pagina c'e' davvero.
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

local function muovi(si)
    if si == detto and GetGameTimer() <= (ripeti or 0) then return end
    detto, ripeti = si, GetGameTimer() + 3000
    SendDuiMessage(dui, json.encode({ muovi = si }))
end

-- Quattro volte al secondo si scelgono i cartelloni da disegnare: vicini, rivolti verso chi guarda e davanti alla telecamera.
CreateThread(function()
    while true do
        local d = #(GetEntityCoords(PlayerPedId()) - CENTRO)
        vicino = d < ACCENDE or (vicino and d < SPEGNE)
        if vicino then
            accendi()
            if pronta then
                local cam, lista = GetFinalRenderedCamCoord(), {}
                for _, c in ipairs(Cartelli) do
                    if #(cam - c.centro) < VEDE + 40.0 then lista[#lista + 1] = c end
                end
                accesi = lista
                muovi(#lista > 0 and not yes(IsPauseMenuActive()))
            end
            Wait(250)
        else
            if #accesi > 0 then accesi = {} end
            if dui and detto then muovi(false) end
            Wait(1500)
        end
    end
end)

CreateThread(function()
    while true do
        if #accesi > 0 then
            local cam = GetFinalRenderedCamCoord()
            for _, c in ipairs(accesi) do
                local v = cam - c.centro
                local fronte = v.x * c.verso.x + v.y * c.verso.y + v.z * c.verso.z
                if fronte > 0.3 then
                    local dist = #v
                    if dist < VEDE then disegna(c, dist) end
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
    accesi, pronta = {}, false
    if dui then DestroyDui(dui) dui = nil end
end)
