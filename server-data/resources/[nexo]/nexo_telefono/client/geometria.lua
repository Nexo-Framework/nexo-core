-- Conti puri, senza funzioni del gioco. Vettori in metri; "assi del personaggio" = x destra, y avanti, z alto.
Geo = {}

local sqrt, sin, cos, tan, atan, asin, rad = math.sqrt, math.sin, math.cos, math.tan, math.atan, math.asin, math.rad

function Geo.clamp(v, low, high) return math.max(low, math.min(high, v)) end
function Geo.dot(a, b) return a.x * b.x + a.y * b.y + a.z * b.z end
function Geo.cross(a, b) return vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x) end
function Geo.length(a) return sqrt(Geo.dot(a, a)) end
function Geo.unit(a)
    local l = Geo.length(a)
    return l < 1e-9 and vector3(0.0, 0.0, 0.0) or a * (1.0 / l)
end

--- Dagli assi del personaggio al mondo e ritorno. fx, fy = direzione in piano del personaggio.
function Geo.toWorld(fx, fy, v) return vector3(v.x * fy + v.y * fx, -v.x * fx + v.y * fy, v.z) end
function Geo.toPed(fx, fy, v) return vector3(v.x * fy - v.y * fx, v.x * fx + v.y * fy, v.z) end

function Geo.direction(yaw, pitch) return vector3(-sin(yaw) * cos(pitch), cos(yaw) * cos(pitch), sin(pitch)) end
function Geo.angles(dir)
    local d = Geo.unit(dir)
    return atan(-d.x, d.y), asin(Geo.clamp(d.z, -1.0, 1.0))
end

--- Rotazione di telecamera (gradi, ordine 2) che guarda verso f con il lato alto verso up.
function Geo.rotation(f, up)
    local yaw, pitch = Geo.angles(f)
    local right = Geo.unit(Geo.cross(f, up))
    return math.deg(pitch), math.deg(atan(-right.z, Geo.cross(right, f).z)), math.deg(yaw)
end

--- Obiettivo: eye e forward nel mondo, fov verticale in gradi. up: lato alto dell'immagine, se non e' dritta.
function Geo.lens(eye, forward, fov, aspect, up)
    local f = Geo.unit(forward)
    local right = Geo.unit(Geo.cross(f, up or vector3(0.0, 0.0, 1.0)))
    return { eye = eye, forward = f, right = right, up = Geo.cross(right, f), tan = tan(rad(fov) / 2), aspect = aspect }
end

--- Punto in quote di schermo (0-1), anche fuori dai bordi. nil se sta dietro la telecamera.
function Geo.project(lens, point)
    local d = point - lens.eye
    local depth = Geo.dot(d, lens.forward)
    if depth < 0.02 then return nil end
    return 0.5 + Geo.dot(d, lens.right) / (2 * depth * lens.tan * lens.aspect), 0.5 - Geo.dot(d, lens.up) / (2 * depth * lens.tan)
end

--- I quattro angoli dello schermo del telefono: { x1, y1, ... } da alto a sinistra, in senso orario.
function Geo.corners(lens, center, up, right)
    local out = {}
    for i, p in ipairs({ center + up - right, center + up + right, center - up + right, center - up - right }) do
        local x, y = Geo.project(lens, p)
        if not x then return nil end
        out[i * 2 - 1], out[i * 2] = x, y
    end
    return out
end

--- Centro e altezza sullo schermo di quattro angoli.
function Geo.box(c)
    local left, right = math.min(c[1], c[3], c[5], c[7]), math.max(c[1], c[3], c[5], c[7])
    local top, bottom = math.min(c[2], c[4], c[6], c[8]), math.max(c[2], c[4], c[6], c[8])
    return (left + right) / 2, (top + bottom) / 2, bottom - top
end

--- Matrice prospettica dal quadrato 0-1 a quattro angoli (per righe).
local function square(c)
    local dx1, dx2, sx = c[3] - c[5], c[7] - c[5], c[1] - c[3] + c[5] - c[7]
    local dy1, dy2, sy = c[4] - c[6], c[8] - c[6], c[2] - c[4] + c[6] - c[8]
    local det = dx1 * dy2 - dx2 * dy1
    if math.abs(det) < 1e-9 then return nil end
    local g, h = (sx * dy2 - dx2 * sy) / det, (dx1 * sy - sx * dy1) / det
    return { c[3] - c[1] + g * c[3], c[7] - c[1] + h * c[7], c[1], c[4] - c[2] + g * c[4], c[8] - c[2] + h * c[8], c[2], g, h, 1.0 }
end

--- Porta gli angoli c dove li disegna il gioco, sapendo che from e' stato disegnato in to. Vale anche se il telefono si gira: tra due
--- telecamere nello stesso punto la relazione e' sempre una prospettiva.
function Geo.carry(from, to, c)
    local m, n = square(from), square(to)
    if not m or not n then return to end
    local out = {}
    for i = 1, 7, 2 do
        local x, y = c[i], c[i + 1]
        -- inversa di m tramite i minori, poi n
        local u = (m[5] * m[9] - m[6] * m[8]) * x + (m[3] * m[8] - m[2] * m[9]) * y + m[2] * m[6] - m[3] * m[5]
        local v = (m[6] * m[7] - m[4] * m[9]) * x + (m[1] * m[9] - m[3] * m[7]) * y + m[3] * m[4] - m[1] * m[6]
        local w = (m[4] * m[8] - m[5] * m[7]) * x + (m[2] * m[7] - m[1] * m[8]) * y + m[1] * m[5] - m[2] * m[4]
        local d = n[7] * u + n[8] * v + n[9] * w
        if math.abs(d) < 1e-12 then return to end
        out[i], out[i + 1] = (n[1] * u + n[2] * v + n[3] * w) / d, (n[4] * u + n[5] * v + n[6] * w) / d
    end
    return out
end

--- Direzione dal telefono alla telecamera dietro la spalla, assi del personaggio: la piu' frontale allo schermo tra quelle che non passano
--- dalla testa. Lo scarto di lato pesa piu' di quello in altezza: e' quello che fa vedere il telefono in diagonale.
function Geo.shoulder(normal, head, distance)
    local HEAD_RADIUS = 0.17
    local facing, height = atan(normal.x, -normal.y), asin(Geo.clamp(normal.z, -1.0, 1.0))
    local best, bestCost = vector3(0.0, -0.77, 0.64), math.huge
    for side = -60, 60, 3 do
        for rise = 20, 66, 2 do
            local a, b = rad(side), rad(rise)
            local d = vector3(sin(a) * cos(b), -cos(a) * cos(b), sin(b))
            local gap = Geo.length(head - d * Geo.clamp(Geo.dot(head, d), 0.0, distance))
            local turn, tilt = (a - facing) * cos(b), b - height
            local cost = 3 * turn * turn + tilt * tilt + (gap < HEAD_RADIUS and 100 * (HEAD_RADIUS - gap) + 5 or 0)
            if cost < bestCost then best, bestCost = d, cost end
        end
    end
    return best
end
