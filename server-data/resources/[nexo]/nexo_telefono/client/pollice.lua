-- Il pollice segue il cursore. Il gioco non lascia muovere un dito da solo: si muove il telefono dentro la mano. La telecamera e'
-- agganciata al telefono, quindi sullo schermo si vede la mano che si sposta e tocca.
-- Il telefono puo' salire dalla mano ma quasi non scende, o entrerebbe nel palmo: verso il basso il pollice arriva scorrendo e girando
-- attorno alla sua radice, verso l'alto si allunga appena. Accanto al punto indicato si ferma prima, per non coprirlo; tocca al clic.
Pollice = {}

local ROOT_BONE, TIP_BONE, TIP = 64016, 64017, 0.022 -- SKEL_R_Finger01, SKEL_R_Finger02, metri dall'ultima giuntura al polpastrello
local GAP, WIDTH = 0.016, 0.016      -- distanza dal punto indicato, spessore del dito che copre
local TAP_MS, IDLE_MS, PLAN_MS = 170, 3500, 40
local EASE, TURN_EASE, MAX_SPEED = 0.085, 0.14, 0.5 -- secondi, secondi, metri al secondo
local HALF_W, HALF_H = 0.036, 0.074   -- mezzo telefono, per l'angolo che sta nel palmo
local PALM = 0.003                   -- quanto quell'angolo puo' andare verso il palmo, metri
local cfg = Config.Pollice

local tip, root           -- pollice rispetto allo schermo con il telefono al suo posto: x destra, y verso chi guarda, z alto
local aim, aimAt, tapAt = nil, 0, -10000
local goalX, goalZ, goalA, planned, plannedAt = 0.0, 0.0, 0.0, nil, 0
local x, y, z, a = 0.0, 0.0, 0.0, 0.0 -- quanto e' spostato adesso il telefono; a = gradi, positivi in senso orario
local sign, checked = 1.0, false      -- verso in cui il gioco gira davvero l'oggetto: si controlla una volta

function Pollice.azzera()
    tip, root, aim, planned = nil, nil, nil, nil
    x, y, z, a, goalX, goalZ, goalA, aimAt, tapAt = 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0, -10000
end

--- Dalla pagina: quote 0-1 sullo schermo del telefono.
function Pollice.punta(u, v, now) aim, aimAt = { u, v }, now end
function Pollice.tocca(now) tapAt = now end

--- Dove si vede sullo schermo un punto sollevato, guardando da eye.
local function flat(px, py, pz, eye)
    local t = eye.y / math.max(eye.y - py, 0.02)
    return eye.x + (px - eye.x) * t, eye.z + (pz - eye.z) * t
end

local function turn(px, pz, deg)
    local c, d = math.cos(math.rad(deg)), math.sin(math.rad(deg))
    return px * c + pz * d, pz * c - px * d
end

--- Un punto della mano visto dal telefono spostato di ox, oz e girato di deg attorno alla radice del pollice.
local function seen(p, base, ox, oz, deg)
    local px, pz = turn(p.x - ox - base.x, p.z - oz - base.z, -deg)
    return base.x + px, base.z + pz
end

--- Conto puro: di quanto si sposta un punto del telefono.
function Pollice.scarto(px, pz, base, ox, oz, deg)
    local rx, rz = turn(px - base.x, pz - base.z, deg)
    return base.x + rx + ox - px, base.z + rz + oz - pz
end

--- L'angolo in basso a destra poggia sul palmo: li' il telefono non deve entrare.
local function inPalm(base, ox, oz, deg)
    local dx, dz = Pollice.scarto(HALF_W, -HALF_H, base, ox, oz, deg)
    return dx > PALM or dz < -cfg.giu - 0.0005
end

--- Conto puro: spostamento del telefono (destra, alto, gradi; turns = puo' girare) che porta il pollice vicino al punto ax, az senza coprirlo.
function Pollice.piano(ax, az, thumb, base, eye, gap, turns)
    local bestX, bestZ, bestA, best = 0.0, 0.0, 0.0, math.huge
    for k = turns and -3 or 0, turns and 3 or 0 do for i = -2, 2 do for j = -2, 8 do
        local deg, ox = cfg.gradi * k / 3, cfg.lato * i / 2
        local oz = j < 0 and cfg.giu * j / 2 or cfg.su * j / 8
        if not inPalm(base, ox, oz, deg) then
            local hx, hz = seen(thumb, base, ox, oz, deg)
            local tx, tz = flat(hx, thumb.y, hz, eye)
            hx, hz = seen(base, base, ox, oz, deg)
            local rx, rz = flat(hx, base.y, hz, eye)
            local dx, dz = rx - tx, rz - tz
            local l = math.max(math.sqrt(dx * dx + dz * dz), 1e-4)
            dx, dz = dx / l, dz / l
            local cost = math.sqrt((tx - ax - dx * gap) ^ 2 + (tz - az - dz * gap) ^ 2) + 0.05 * math.sqrt(ox * ox + oz * oz) + (gap > 0 and 0.0002 or 0.0004) * math.abs(deg) -- dritto, se basta
            if gap > 0 then
                local along = Geo.clamp((ax - tx) * dx + (az - tz) * dz, 0.0, l + 0.03) -- oltre la giuntura il dito continua
                local away = math.sqrt((tx + dx * along - ax) ^ 2 + (tz + dz * along - az) ^ 2)
                if away < WIDTH then cost = cost + 20 * (WIDTH - away) end
            end
            if cost < best then best, bestX, bestZ, bestA = cost, ox, oz, deg end
        end
    end end end
    return bestX, bestZ, bestA
end

local function thumbNow(ped, face)
    local from, to = GetPedBoneCoords(ped, ROOT_BONE, 0.0, 0.0, 0.0), GetPedBoneCoords(ped, TIP_BONE, 0.0, 0.0, 0.0)
    return face.dentro(from), face.dentro(to + Geo.unit(to - from) * TIP)
end

--- A telefono girato e fermo il pollice misurato dice se il gioco lo ha girato dalla parte giusta.
local function checkTurn(ped, face)
    if checked or math.abs(a) < 2.0 or GetEntitySpeed(ped) > 0.05 then return end
    checked = true
    local base, now = thumbNow(ped, face)
    local function off(deg)
        local wx, wz = turn(tip.x - root.x, tip.z - root.z, -deg)
        return math.sqrt((now.x - base.x - wx) ^ 2 + (now.z - base.z - wz) ^ 2)
    end
    if off(-a) < off(a) then sign = -sign end
end

--- Il pollice nella posa del gioco, misurato una volta a telefono fermo e non ancora spostato.
local function measure(ped, face)
    root, tip = thumbNow(ped, face)
    -- Fuori da qui non e' una mano che tiene il telefono: meglio fermi che storti.
    if tip.y < -0.03 or tip.y > 0.06 or math.abs(tip.x) > 0.08 or math.abs(tip.z) > 0.13 then tip = nil return false end
    return true
end

--- Ogni frame con lo schermo inquadrato. face: vedi Visuale.schermo.
function Pollice.muovi(ped, prop, entry, face, now, dt)
    if not cfg.attivo or Pollice.fermo then return end
    if not tip and not measure(ped, face) then
        Pollice.fermo = true
        return
    end
    local tap = now - tapAt < TAP_MS
    local away = not aim or now - aimAt > IDLE_MS
    local ax, az = face.larghezza * 0.42, -face.altezza * 0.47 -- da parte: angolo in basso a destra
    if not away then ax, az = (aim[1] - 0.5) * face.larghezza, (0.5 - aim[2]) * face.altezza end
    local gap = (away or tap) and 0.0 or GAP
    local turns = Visuale.fermo() -- camminando la telecamera non gira con il telefono: lo si vedrebbe storto
    if (not planned or planned[3] ~= gap or planned[4] ~= turns or math.abs(planned[1] - ax) + math.abs(planned[2] - az) > 0.0025) and now - plannedAt >= (tap and 0 or PLAN_MS) then
        planned, plannedAt = { ax, az, gap, turns }, now
        goalX, goalZ, goalA = Pollice.piano(ax, az, tip, root, face.occhio, gap, turns)
        -- Punto fuori portata: il tocco si vede lo stesso, con un colpetto verso l'alto (mai verso il palmo).
        if tap and math.abs(goalX - x) + math.abs(goalZ - z) + math.abs(goalA - a) * 0.0009 < 0.002 then goalZ = z + 0.003 end
    end
    local goalY = tap and Geo.clamp(tip.y - 0.007, 0.0, 0.006) or 0.0 -- al clic lo schermo va incontro al polpastrello
    dt = Geo.clamp(dt, 0.001, 0.1)
    local k = 1 - math.exp(-dt / (tap and EASE * 0.4 or EASE))
    local mx, my, mz, ma = (goalX - x) * k, (goalY - y) * k, (goalZ - z) * k, (goalA - a) * (1 - math.exp(-dt / TURN_EASE))
    local step = math.sqrt(mx * mx + my * my + mz * mz) + math.abs(ma) * 0.0009 -- un grado sposta la punta di circa 0,9 mm
    if step < 0.00002 then
        local before = sign
        checkTurn(ped, face)
        if sign == before then return end
    end
    local limit = math.min(1.0, MAX_SPEED * dt / math.max(step, 1e-6))
    x, y, z, a = x + mx * limit, y + my * limit, z + mz * limit, a + ma * limit
    -- Il gioco gira attorno all'origine dell'oggetto: lo si sposta in modo che resti ferma la radice del pollice.
    local bx, bz = Pollice.scarto(-face.centro.x, -face.centro.z, root, x, z, a)
    Mano.sposta(ped, prop, entry, face.right * bx + face.normal * y + face.up * bz, a * sign)
end
