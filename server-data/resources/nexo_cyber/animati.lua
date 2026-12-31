-- Schermi e loghi animati: pagine Svelte (sorgente in web/schermi): ingressi alle modalita', i due schermi 4:3 del cabinato arcade e i loghi Nexo 6 della mappa.
-- Ogni pagina e' un foglio con tutti i riquadri; qui si ritaglia quello giusto e si dice alla pagina quali muovere: solo quelli vicini e inquadrati.
-- Se la pagina non parte, o da lontano, restano le immagini ferme di stream/nexo_schermi.ytd e stream/nexo_loghi.ytd.
-- EN: animated screens and signs. Two Svelte sheets; only the nearby tiles on screen move, still pictures are the fallback.
Animati = {}
local PRIMI, ALTRI = 4, 6          -- quanti riquadri si muovono: i primi a 30 fotogrammi al secondo, gli altri a 15, il resto e' fermo
local VELOCE, LENTO = 33, 66
local LOGHI_TXD = 'nexo_loghi'

-- Le misure sono quelle di web/schermi/atlante.ts.
local PAGINE = {
    ingressi = { w = 3072, h = 1584, posti = {} },
    -- I due pannelli del cabinato arcade (4:3): PvP Squadre a sinistra, PvP Mappe a destra.
    arcade = { w = 1536, h = 600, posti = {
        pvpsquadre = { 0, 0, 768, 600 }, pvp = { 768, 0, 768, 600 },
    } },
    loghi = {
        w = 2048, h = 1792,
        posti = {
            insegna = { 0, 0, 1024, 456 }, grande = { 1024, 0, 1024, 456 }, sala1 = { 0, 460, 640, 284 }, sala2 = { 640, 460, 640, 284 },
            porta1 = { 1280, 460, 512, 228 }, porta2 = { 1280, 692, 512, 228 },
            manifesto = { 0, 1072, 712, 720 }, retro = { 716, 1072, 556, 720 },
        },
    },
}
for i, id in ipairs({ 'rpfull', 'rpsemi', 'arena', 'rush' }) do PAGINE.ingressi.posti[id] = { (i - 1) * 768, 0, 768, 432 } end
for i, id in ipairs({ 'gungame', 'duello', 'gangwar', 'battleroyale', 'extraction', 'survival', 'aimlab', 'drift', 'ipower', 'sport', 'gta1' }) do
    PAGINE.ingressi.posti[id] = { ((i - 1) % 4) * 768, 432 + ((i - 1) // 4) * 384, 768, 384 }
end
for nome, p in pairs(PAGINE) do
    p.nome, p.tex, p.uv = nome, 'nexo_animati_' .. nome, {}
    -- un pixel in meno per lato: non si vede il bordo del riquadro accanto
    for id, r in pairs(p.posti) do p.uv[id] = { (r[1] + 1) / p.w, (r[2] + 1) / p.h, (r[1] + r[3] - 1) / p.w, (r[2] + r[4] - 1) / p.h } end
end

-- I loghi Nexo 6 della mappa. angoli = alto sinistra, alto destra, basso destra, basso sinistra visti da chi guarda, presi dai modelli e staccati di pochi millimetri.
-- vede = metri entro cui si disegna, muove = metri entro cui si anima. Le porte si aprono: i loro angoli sono nello spazio della porta.
local function lato(ax, ay, az, bx, by, bz, cz) return { vector3(ax, ay, az), vector3(bx, by, bz), vector3(bx, by, cz), vector3(ax, ay, cz) } end
Loghi = {
    { id = 'insegna', vede = 75.0, muove = 50.0, lati = { lato(309.862, -904.926, 36.040, 309.862, -908.926, 36.040, 34.270) } },
    { id = 'manifesto', vede = 60.0, muove = 35.0, lati = { { vector3(339.517, -940.436, 34.776), vector3(342.384, -940.436, 34.772), vector3(342.384, -940.436, 31.881), vector3(339.557, -940.436, 31.881) } } },
    { id = 'grande', vede = 30.0, muove = 22.0, lati = {
        lato(317.063, -909.963, 30.466, 314.943, -909.963, 30.466, 29.528), lato(314.943, -909.977, 30.466, 317.063, -909.977, 30.466, 29.528) } },
    { id = 'sala1', vede = 30.0, muove = 14.0, lati = {
        lato(336.651, -906.333, 29.072, 335.591, -906.333, 29.072, 28.603), lato(335.591, -906.347, 29.072, 336.651, -906.347, 29.072, 28.603) } },
    { id = 'sala2', vede = 30.0, muove = 14.0, lati = {
        lato(335.340, -916.417, 29.072, 336.400, -916.417, 29.072, 28.603), lato(336.400, -916.403, 29.072, 335.340, -916.403, 29.072, 28.603) } },
    -- Il cabinato arcade della sala giochi ha gli schermi di PvP Squadre (sinistra) e PvP Mappe (destra), in schermi.lua
    { id = 'porta1', vede = 25.0, muove = 14.0, porta = 'patoche_cyber_door2', dove = vector3(310.252, -907.980, 28.320), locali = {
        lato(-0.982, -0.056, 1.435, -0.432, -0.056, 1.435, 1.191), lato(-0.432, -0.042, 1.435, -0.982, -0.042, 1.435, 1.191) } },
    { id = 'porta2', vede = 25.0, muove = 14.0, porta = 'patoche_cyber_door3', dove = vector3(310.248, -906.016, 28.320), locali = {
        lato(-0.431, 0.051, 1.435, -0.981, 0.051, 1.435, 1.191), lato(-0.981, 0.036, 1.435, -0.431, 0.036, 1.435, 1.191) } },
    { id = 'retro', vede = 30.0, muove = 14.0, porta = 'patoche_cyber_door5', dove = vector3(341.453, -939.637, 29.568), locali = {
        lato(-0.109, 0.016, 0.924, -0.985, 0.016, 0.924, -0.208), lato(-0.985, -0.016, 0.924, -0.109, -0.016, 0.924, -0.208) } },
}

local function yes(v) return v == true or v == 1 end
local function lontano(a, b)
    local x, y, z = a.x - b.x, a.y - b.y, a.z - b.z
    return math.sqrt(x * x + y * y + z * z)
end
local function mezzo(q)
    local a, c = q[1], q[3]
    return vector3((a.x + c.x) / 2, (a.y + c.y) / 2, (a.z + c.z) / 2)
end
--- Verso chi guarda: dal lato alto (sinistra verso destra) girato di 90 gradi. Tutte queste superfici sono verticali.
local function verso(q)
    local x, y = q[2].x - q[1].x, q[2].y - q[1].y
    local l = math.sqrt(x * x + y * y)
    return vector2(y / l, -x / l)
end
local function davanti(cam, centro, f) return (cam.x - centro.x) * f.x + (cam.y - centro.y) * f.y > 0.0 end

-- ------------------------------------------------------------------ pagine
RegisterNUICallback('animati', function(d, cb)
    local p = type(d) == 'table' and PAGINE[d.pagina]
    if p then p.avvisa = true end
    cb({})
end)

--- Crea la pagina alla prima occasione. E' pronta quando avvisa lei, o comunque dopo qualche secondo.
local function accendi(p)
    if not p.dui then
        local lingua = GetConvar('ench_lang', 'it') == 'en' and 'en' or 'it'
        p.dui = CreateDui(('https://cfx-nui-%s/ui/animati/index.html?pagina=%s&lingua=%s'):format(GetCurrentResourceName(), p.nome, lingua), p.w, p.h)
    end
    if p.pronta or not yes(IsDuiAvailable(p.dui)) then return end
    local ora = GetGameTimer()
    if not p.legata then
        CreateRuntimeTextureFromDuiHandle(CreateRuntimeTxd(p.tex), p.tex, GetDuiHandle(p.dui))
        p.legata = ora
    elseif (p.avvisa and ora - p.legata > 500) or ora - p.legata > 6000 then
        p.pronta = true
    end
end

--- Dice alla pagina chi si muove. Si ripete ogni 3 secondi: un messaggio partito prima che la pagina ascolti andrebbe perso.
local function manda(p, passi)
    local testo = json.encode(passi)
    if testo == '[]' then testo = '{}' end
    local ora = GetGameTimer()
    if testo == p.detto and (testo == '{}' or ora < p.ripeti) then return end
    p.detto, p.ripeti = testo, ora + 3000
    SendDuiMessage(p.dui, '{"passi":' .. testo .. '}')
end

--- Texture e ritaglio da usare per un riquadro, o niente se si deve usare l'immagine ferma.
function Animati.ritaglio(pagina, id)
    local p = PAGINE[pagina]
    if p.pronta and p.uv[id] then return p.tex, p.uv[id] end
end

-- ------------------------------------------------------------------ disegno
local INTERO = { 0.0, 0.0, 1.0, 1.0 }
--- Un rettangolo nel mondo con la sua immagine. q = alto sinistra, alto destra, basso destra, basso sinistra.
function Animati.quadro(q, txd, txn, uv)
    local a, b, c, d = q[1], q[2], q[3], q[4]
    local u0, v0, u1, v1 = table.unpack(uv or INTERO)
    DrawSpritePoly(c.x, c.y, c.z, b.x, b.y, b.z, a.x, a.y, a.z, 255, 255, 255, 255, txd, txn, u1, v1, 1.0, u1, v0, 1.0, u0, v0, 1.0)
    DrawSpritePoly(a.x, a.y, a.z, d.x, d.y, d.z, c.x, c.y, c.z, 255, 255, 255, 255, txd, txn, u0, v0, 1.0, u0, v1, 1.0, u1, v1, 1.0)
end

for _, l in ipairs(Loghi) do
    l.centro = l.dove or mezzo(l.lati[1])
    l.modello = l.porta and GetHashKey(l.porta)
    if l.lati then l.facce = {} for i, q in ipairs(l.lati) do l.facce[i] = { q = q, centro = mezzo(q), verso = verso(q) } end end
end

--- Le porte si muovono: gli angoli si ricalcolano solo quando la porta cambia posizione.
local function porta(l)
    if not (l.ent and yes(DoesEntityExist(l.ent))) then l.facce, l.gira = nil, nil return end
    local g, p = GetEntityHeading(l.ent), GetEntityCoords(l.ent)
    if l.gira and math.abs(l.gira - g) < 0.02 and lontano(l.posa, p) < 0.002 then return end
    l.gira, l.posa, l.facce = g, p, {}
    for i, q in ipairs(l.locali) do
        local m = {}
        for k, v in ipairs(q) do m[k] = GetOffsetFromEntityInWorldCoords(l.ent, v.x, v.y, v.z) end
        l.facce[i] = { q = m, centro = mezzo(m), verso = verso(m) }
    end
    l.centro = l.facce[1].centro
end

local attivi = {} -- loghi abbastanza vicini da disegnare
CreateThread(function()
    while true do
        if #attivi == 0 then
            Wait(300)
        else
            local cam = GetFinalRenderedCamCoord()
            local ferme = yes(HasStreamedTextureDictLoaded(LOGHI_TXD))
            for _, l in ipairs(attivi) do
                if l.porta then porta(l) end
                local txd, uv = Animati.ritaglio('loghi', l.id)
                local txn = txd
                if not txd and ferme then txd, txn = LOGHI_TXD, l.id end
                if txd and l.facce then
                    for _, f in ipairs(l.facce) do
                        if davanti(cam, f.centro, f.verso) then Animati.quadro(f.q, txd, txn, uv) end
                    end
                end
            end
            Wait(0)
        end
    end
end)

-- ------------------------------------------------------------------ chi si muove
local TV_MUOVE, PC_MUOVE = 24.0, 15.0

local function inquadrato(centro, d)
    if d < 4.0 then return true end -- da molto vicino il centro puo' uscire dallo schermo mentre il bordo si vede ancora
    local si, x, y = GetScreenCoordFromWorldCoord(centro.x, centro.y, centro.z)
    return yes(si) and x > -0.15 and x < 1.15 and y > -0.15 and y < 1.15
end

local function vuoto(campi)
    local t = {}
    for nome in pairs(PAGINE) do t[nome] = campi and {} or false end
    return t
end

CreateThread(function()
    while true do
        local me, cam = GetEntityCoords(PlayerPedId()), GetFinalRenderedCamCoord()
        local vicini, voglia, lista = {}, vuoto(false), {}
        for _, s in ipairs(Schermi) do
            local pagina = s.pagina or 'ingressi'
            local d = lontano(me, s.centro)
            if d < 30.0 then voglia[pagina] = true end
            if d < (s.tv and TV_MUOVE or PC_MUOVE) and davanti(cam, s.centro, s.fronte) and inquadrato(s.centro, d) then
                lista[#lista + 1] = { pagina = pagina, id = s.modo, d = s.tv and d * 0.6 or d } -- le TV sono piu' grandi: contano come piu' vicine
            end
        end
        for _, l in ipairs(Loghi) do
            local d = lontano(me, l.centro)
            if d < l.vede then
                vicini[#vicini + 1] = l
                if l.porta and not (l.ent and yes(DoesEntityExist(l.ent))) then
                    local e = GetClosestObjectOfType(l.dove.x, l.dove.y, l.dove.z, 2.0, l.modello, false, false, false)
                    l.ent = e ~= 0 and e or nil
                end
                if d < l.muove then
                    voglia.loghi = true
                    local vista = false
                    for _, f in ipairs(l.facce or {}) do vista = vista or davanti(cam, f.centro, f.verso) end
                    if vista and inquadrato(l.centro, d) then lista[#lista + 1] = { pagina = 'loghi', id = l.id, d = d * 14.0 / l.muove } end
                end
            elseif l.ent then
                l.ent, l.facce, l.gira = nil, nil, nil
            end
        end
        attivi = vicini
        if #vicini > 0 then
            if not yes(HasStreamedTextureDictLoaded(LOGHI_TXD)) then RequestStreamedTextureDict(LOGHI_TXD, false) Animati.loghi = true end
        elseif Animati.loghi then
            SetStreamedTextureDictAsNoLongerNeeded(LOGHI_TXD)
            Animati.loghi = false
        end
        table.sort(lista, function(a, b) return a.d < b.d end)
        local passi = vuoto(true)
        for i = 1, math.min(#lista, PRIMI + ALTRI) do passi[lista[i].pagina][lista[i].id] = i <= PRIMI and VELOCE or LENTO end
        if yes(IsPauseMenuActive()) then passi = vuoto(true) end
        for nome, p in pairs(PAGINE) do
            if voglia[nome] then accendi(p) end
            if p.pronta then manda(p, passi[nome]) end
        end
        Wait(#vicini > 0 and 200 or 1000)
    end
end)

AddEventHandler('onClientResourceStop', function(risorsa)
    if risorsa ~= GetCurrentResourceName() then return end
    for _, p in pairs(PAGINE) do
        p.pronta = false
        if p.dui then DestroyDui(p.dui) p.dui = nil end
    end
end)
