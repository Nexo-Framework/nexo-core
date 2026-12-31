-- Telecamera agganciata al telefono e posizione del suo schermo.
-- Da fermi la telecamera e' solidale al telefono: respiro e giri del pollice muovono la mano e lo sfondo, mai i pulsanti sotto il cursore.
-- In movimento segue l'oggetto ma guarda sempre nella stessa direzione rispetto al personaggio, o a ogni passo oscillerebbe tutto. La posizione vera si misura da fermi su cio' che il gioco ha disegnato, poi si corregge finche' e' al suo posto.
Visuale = {}

local HEAD_BONE = 31086 -- SKEL_Head
local STILL_SPEED, BLEND = 0.2, 0.15 -- metri al secondo, secondi
local EASE_MS, FIT_EVERY_MS, FIT_TRIES = 350, 90, 10
local FIRST_EYE, FIRST_AIM, FIRST_SIDE = vector3(0.0, 0.16, 0.07), vector3(-0.03, 0.0, 0.02), 0.35
local PAGE_RATIO = 308 / 640 -- larghezza / altezza del telefono nella pagina
local KVP = 'nexo_telefono_inq_'
local cfg = Config.Telecamera

local cam, view, prop, ped, key
local axisX, axisY, axisZ, origin -- assi dell'oggetto nel mondo, riletti a ogni frame
local fx, fy = 0.0, 1.0           -- direzione del personaggio
local face                        -- schermo nelle coordinate dell'oggetto: center, up, right
local eye, aim, fov               -- decisi all'apertura, assi del personaggio, distanze dallo schermo
local turnX, turnY, scale = 0.0, 0.0, 1.0
local readyAt, fitAt, tries, fitted = 0, 0, 0, false
local fixed                       -- { eye, forward, up } della telecamera negli assi dell'oggetto, presi a inquadratura riuscita
local hold = 0.0                  -- 1 = solidale al telefono, 0 = direzione fissa
local zoom, zoomTo, panX, panY = 1.0, 1.0, 0.0, 0.0 -- ingrandimento e spostamento (tangenti) quando il telefono non ci sta piu' tutto
local ZOOM_MAX, WHEEL_IN, WHEEL_OUT = 4.0, { 15, 17, 241 }, { 14, 16, 242 }
local rest                        -- { vero = angoli misurati da fermi, calcolo = angoli calcolati nello stesso momento }

local function readAxes()
    -- Misurati a 100 m di distanza: gli arrotondamenti delle coordinate spariscono.
    local function point(x, y, z) return GetOffsetFromEntityInWorldCoords(prop, x, y, z) end
    origin = point(0.0, 0.0, 0.0)
    axisX = (point(100.0, 0.0, 0.0) - origin) * 0.01
    axisY = (point(0.0, 100.0, 0.0) - origin) * 0.01
    axisZ = (point(0.0, 0.0, 100.0) - origin) * 0.01
    local f = GetEntityForwardVector(ped)
    local l = math.sqrt(f.x * f.x + f.y * f.y)
    if l > 1e-4 then fx, fy = f.x / l, f.y / l end
end

local function turned(v) return axisX * v.x + axisY * v.y + axisZ * v.z end
local function toLocal(v) return vector3(Geo.dot(v, axisX), Geo.dot(v, axisY), Geo.dot(v, axisZ)) end

local function axis(name, half)
    local sign, letter = tostring(name or ''):lower():match('^([+-]?)([xyz])$')
    if not letter then return nil end
    local s = sign == '-' and -1.0 or 1.0
    return vector3(letter == 'x' and s * half.x or 0.0, letter == 'y' and s * half.y or 0.0, letter == 'z' and s * half.z or 0.0)
end

--- Quale faccia dell'oggetto e' lo schermo: lato lungo = alto, lato sottile = verso chi guarda. Decisa una volta per apertura.
local function findFace(entry)
    local low, high = GetModelDimensions(GetHashKey(entry.modello))
    local center, half = (low + high) * 0.5, (high - low) * 0.5
    local sides = { axis('x', half), axis('y', half), axis('z', half) }
    table.sort(sides, function(a, b) return Geo.length(a) > Geo.length(b) end)
    local up, thin = axis(entry.alto, half), axis(entry.fronte, half)
    if not thin then
        thin = sides[3]
        local head = GetPedBoneCoords(ped, HEAD_BONE, 0.0, 0.0, 0.0) - (origin + turned(center))
        if Geo.dot(turned(thin), head) < 0 then thin = thin * -1.0 end
    end
    if not up then
        up = sides[1]
        if Geo.dot(turned(up), vector3(fx * 0.6, fy * 0.6, 1.0)) < 0 then up = up * -1.0 end
    end
    local right = Geo.unit(Geo.cross(up, thin))
    local ratio = (math.abs(right.x) * half.x + math.abs(right.y) * half.y + math.abs(right.z) * half.z) / math.max(Geo.length(up), 1e-6)
    if ratio < 0.42 or ratio > 0.6 then ratio = PAGE_RATIO end -- le misure non sono da telefono
    return { center = center + thin, up = up * ((entry.altezza or 1) + 0.0), right = right * (Geo.length(up) * ratio * (entry.larghezza or 1)), size = Geo.length(up) }
end

local function size() return view == 'occhi' and cfg.grandezzaOcchi or cfg.grandezzaSpalla end
local function wide() return Geo.clamp(math.deg(2 * math.atan(math.tan(math.rad(fov) / 2) * scale)), 10.0, 80.0) end
local function fovNow() return zoom == 1.0 and wide() or math.deg(2 * math.atan(math.tan(math.rad(wide()) / 2) / zoom)) end

--- Direzione della telecamera nel mondo: verso il telefono, piu' la correzione.
local function look()
    local yaw, pitch = Geo.angles(Geo.toWorld(fx, fy, aim - eye))
    return yaw + turnX, Geo.clamp(pitch + turnY, -1.48, 1.48)
end

--- La telecamera di adesso: punto rispetto al centro dello schermo (assi dell'oggetto), poi direzione e lato alto nel mondo.
local function straight()
    local at, forward, up = toLocal(Geo.toWorld(fx, fy, eye)), Geo.direction(look()), vector3(0.0, 0.0, 1.0)
    if not fixed or hold <= 0.0 then return at, forward, up end
    if hold >= 1.0 then return fixed.eye, turned(fixed.forward), turned(fixed.up) end
    local function mix(a, b) return a + (b - a) * hold end
    return mix(at, fixed.eye), Geo.unit(mix(forward, turned(fixed.forward))), Geo.unit(mix(up, turned(fixed.up)))
end

local function pose()
    local at, forward, up = straight()
    if panX == 0.0 and panY == 0.0 then return at, forward, up end
    local right = Geo.unit(Geo.cross(forward, up))
    return at, Geo.unit(forward + right * panX + Geo.cross(right, forward) * panY), up
end

local function place()
    local at, forward, up = pose()
    at = face.center + at
    AttachCamToEntity(cam, prop, at.x, at.y, at.z, true)
    local pitch, roll, yaw = Geo.rotation(forward, up)
    SetCamRot(cam, pitch, roll, yaw, 2)
    SetCamFov(cam, fovNow())
end

--- Dove stanno occhio e punto guardato, e quanto stringere perche' il telefono abbia la grandezza scelta.
local function decide()
    local head = Geo.toPed(fx, fy, GetPedBoneCoords(ped, HEAD_BONE, 0.0, 0.0, 0.0) - (origin + turned(face.center)))
    if view == 'occhi' then
        local e = head + FIRST_EYE
        eye, aim = vector3(e.x * FIRST_SIDE, e.y, e.z), FIRST_AIM -- l'occhio va verso il telefono: di lato si vedrebbe storto
    else
        local distance = cfg.distanza + 0.0
        local normal = Geo.unit(Geo.toPed(fx, fy, turned(Geo.cross(face.right, face.up))))
        -- 0.02 e 0.07: dall'osso al centro della testa
        eye, aim = Geo.shoulder(normal, head + vector3(0.0, 0.02, 0.07), distance) * distance, vector3(0.0, 0.0, 0.0)
    end
    local line = Geo.unit(aim - eye)
    local up = Geo.toPed(fx, fy, turned(face.up))
    up = up - line * Geo.dot(up, line) -- altezza come si vede da qui
    fov = Geo.clamp(math.deg(2 * math.atan(Geo.length(up) / (Geo.length(aim - eye) * size()))), 10.0, 70.0)
end

--- Ultima inquadratura buona per questa visuale e questo telefono.
local function load()
    turnX, turnY, scale = 0.0, 0.0, 1.0
    local x, y, s = (GetResourceKvpString(KVP .. key) or ''):match('^(%-?%d+);(%-?%d+);(%d+)$')
    if x then turnX, turnY, scale = Geo.clamp(x / 10000, -1.0, 1.0), Geo.clamp(y / 10000, -1.0, 1.0), Geo.clamp(s / 10000, 0.3, 4.0) end
end
local function save() SetResourceKvp(KVP .. key, ('%d;%d;%d'):format(math.floor(turnX * 10000 + 0.5), math.floor(turnY * 10000 + 0.5), math.floor(scale * 10000 + 0.5))) end

--- Angoli come li ha disegnati il gioco nell'ultimo fotogramma.
local function measured()
    local rot = GetFinalRenderedCamRot(2)
    local lens = Geo.lens(GetFinalRenderedCamCoord(), Geo.direction(math.rad(rot.z), math.rad(rot.x)), GetFinalRenderedCamFov(), GetAspectRatio(false))
    return Geo.corners(lens, origin + turned(face.center), turned(face.up), turned(face.right))
end

--- Angoli calcolati dalla telecamera che abbiamo messo noi: non dipendono da dove si trova il personaggio.
local function computed()
    local at, forward, up = pose()
    local lens = Geo.lens(turned(at), forward, fovNow(), GetAspectRatio(false), up)
    return Geo.corners(lens, vector3(0.0, 0.0, 0.0), turned(face.up), turned(face.right))
end

local function fit(now)
    if now < fitAt or GetEntitySpeed(ped) > 0.05 then return end
    fitAt = now + FIT_EVERY_MS
    local real = measured()
    if not real then return end
    local x, y, height = Geo.box(real)
    if height < 0.02 then return end
    local want = size()
    local good = math.abs(x - 0.5) < 0.006 and math.abs(y - 0.5) < 0.006 and math.abs(height / want - 1) < 0.02
    if good or tries >= FIT_TRIES then
        rest, fitted = { vero = real, calcolo = computed() }, true
        local at, forward, up = pose()
        fixed, hold = { eye = at, forward = toLocal(forward), up = toLocal(up) }, 1.0
        if good then save() end
        return
    end
    -- Sposta e ingrandisce l'immagine girando e stringendo la telecamera.
    local t = math.tan(math.rad(fovNow()) / 2)
    turnX = Geo.clamp(turnX + math.atan((0.5 - x) * 2 * t * GetAspectRatio(false)), -1.0, 1.0)
    turnY = Geo.clamp(turnY + math.atan((0.5 - y) * 2 * t), -1.0, 1.0)
    scale = Geo.clamp(scale / Geo.clamp(want / height, 0.5, 2.0), 0.3, 4.0)
    tries = tries + 1
end

function Visuale.attiva() return cam ~= nil end

local function turnedWheel(controls)
    for _, c in ipairs(controls) do if IsDisabledControlJustPressed(0, c) then return true end end
    return false
end
--- Tasto destro premuto sul telefono inquadrato: la rotella non scorre le app.
function Visuale.zoomando() return cam ~= nil and view ~= 'classica' and IsDisabledControlPressed(0, 25) end

--- Ogni frame. Tasto destro e rotella ingrandiscono; lasciato il tasto l'ingrandimento resta e il telefono si usa.
--- Quando non ci sta piu' tutto, l'inquadratura si sposta verso il cursore.
function Visuale.zooma()
    if not cam or view == 'classica' or not fitted then return end
    if Visuale.zoomando() then
        if turnedWheel(WHEEL_IN) then zoomTo = math.min(ZOOM_MAX, zoomTo * 1.2)
        elseif turnedWheel(WHEEL_OUT) then zoomTo = zoomTo / 1.2 if zoomTo < 1.05 then zoomTo = 1.0 end end
    end
    if zoom == 1.0 and zoomTo == 1.0 then panX, panY = 0.0, 0.0 return end
    local dt = Geo.clamp(GetFrameTime(), 0.001, 0.1)
    zoom = zoom + (zoomTo - zoom) * (1 - math.exp(-dt / 0.08))
    if math.abs(zoom - zoomTo) < 0.005 then zoom = zoomTo end
    local w, h = GetActiveScreenResolution()
    local x, y = GetNuiCursorPosition()
    local half, t, aspect = size() * zoom / 2, math.tan(math.rad(fovNow()) / 2), GetAspectRatio(false)
    local overX, overY = math.max(0.0, half * PAGE_RATIO / aspect - 0.47), math.max(0.0, half - 0.47) -- quanto esce dallo schermo
    local goalX = (Geo.clamp(x / w, 0.0, 1.0) - 0.5) * 2 * overX * 2 * t * aspect
    local goalY = (0.5 - Geo.clamp(y / h, 0.0, 1.0)) * 2 * overY * 2 * t
    local k = 1 - math.exp(-dt / 0.12)
    panX, panY = panX + (goalX - panX) * k, panY + (goalY - panY) * k
end
function Visuale.fermo() return GetEntitySpeed(ped) < STILL_SPEED end

--- false = un altro script usa la visuale.
function Visuale.avvia(p, object, entry, wanted, now)
    if cam then return true end
    if GetRenderingCam() ~= -1 then return false end
    ped, prop, view = p, object, wanted
    key = ('%s_%s_%s'):format(view, Mano.aPiedi() and 'piedi' or 'auto', entry.nome) .. (Mano.stile() ~= 'normale' and '_' .. Mano.stile() or '')
    readAxes()
    face = findFace(entry)
    decide()
    load()
    local new = CreateCam('DEFAULT_SCRIPTED_CAMERA', true)
    if new == -1 then return false end
    cam = new
    SetCamNearClip(cam, 0.05)
    place()
    RenderScriptCams(true, true, EASE_MS, true, false)
    zoom, zoomTo, panX, panY = 1.0, 1.0, 0.0, 0.0
    readyAt, tries, fitted, rest, fixed, hold = now + EASE_MS + 100, 0, false, nil, nil, 0.0
    fitAt = readyAt
    return true
end

--- Di fronte al personaggio, spostata di lato: lui sta a sinistra, il telefono al centro dello schermo.
function Visuale.classica(p)
    if cam then return true end
    if GetRenderingCam() ~= -1 or GetEntitySpeed(p) > 1.5 or IsPedInAnyVehicle(p, false) then return false end
    local from = GetOffsetFromEntityInWorldCoords(p, -0.35, 2.0, 0.45)
    local to = GetOffsetFromEntityInWorldCoords(p, -0.7, 0.0, 0.3)
    local chest = GetEntityCoords(p)
    local ray = StartExpensiveSynchronousShapeTestLosProbe(chest.x, chest.y, chest.z + 0.4, from.x, from.y, from.z, 1 + 16, p, 7)
    local _, hit = GetShapeTestResult(ray)
    if hit and hit ~= 0 then return false end -- muro: resta la visuale normale
    local new = CreateCam('DEFAULT_SCRIPTED_CAMERA', true)
    if new == -1 then return false end
    cam, view, ped = new, 'classica', p
    SetCamCoord(cam, from.x, from.y, from.z)
    PointCamAtCoord(cam, to.x, to.y, to.z)
    SetCamFov(cam, 45.0)
    RenderScriptCams(true, true, EASE_MS, true, false)
    return true
end

--- Ogni frame. Restituisce gli angoli dello schermo (quote 0-1) quando sono sicuri, altrimenti nil.
--- Secondo valore: true se lo schermo non e' rivolto verso la telecamera.
function Visuale.segui(now)
    if not cam or view == 'classica' or not DoesEntityExist(prop) then return nil end
    readAxes()
    if not fitted and now >= readyAt then fit(now) end
    if fixed then
        local goal = Visuale.fermo() and 1.0 or 0.0
        hold = hold + (goal - hold) * (1 - math.exp(-Geo.clamp(GetFrameTime(), 0.001, 0.1) / BLEND))
        if math.abs(goal - hold) < 0.002 then hold = goal end
    end
    place()
    if not fitted then return nil end
    local normal = Geo.unit(turned(Geo.cross(face.right, face.up)))
    if Geo.dot(Geo.unit(turned((pose()))), normal) < 0.2 then return nil, true end
    local c = computed()
    if not c or not rest.calcolo then return rest.vero end
    return Geo.carry(rest.calcolo, rest.vero, c)
end

--- Lo schermo inquadrato, per il pollice: assi dell'oggetto, misure e punto di vista. nil se non e' ancora a posto.
--- occhio e dentro(): x destra, y verso chi guarda, z alto, dal centro dello schermo.
function Visuale.schermo()
    if not cam or view == 'classica' or not fitted or not DoesEntityExist(prop) then return nil end
    readAxes()
    local right, up = Geo.unit(face.right), Geo.unit(face.up)
    local normal = Geo.cross(right, up)
    local function split(v) return vector3(Geo.dot(v, right), Geo.dot(v, normal), Geo.dot(v, up)) end
    return { right = right, up = up, normal = normal, larghezza = 2 * Geo.length(face.right), altezza = 2 * Geo.length(face.up),
        centro = split(face.center), occhio = split((pose())), dentro = function(v) return split(toLocal(v - origin) - face.center) end }
end

function Visuale.ferma(instant)
    if not cam then return end
    local old = cam
    cam = nil
    -- Ogni risorsa spegne sempre la sua: se la si salta perche' inquadra un altro, quando l'altro finisce la visuale resta ferma.
    local rendering = GetRenderingCam()
    if rendering ~= old and rendering ~= -1 then instant = true end
    RenderScriptCams(false, not instant, instant and 0 or EASE_MS, true, false)
    if instant then DestroyCam(old, false) return end
    -- Distruggerla durante il passaggio bloccherebbe la visuale sull'ultimo fotogramma.
    SetTimeout(EASE_MS + 50, function() DestroyCam(old, false) end)
end

-- Chiesto da nexo_visuali quando nessuno inquadra: toglie una richiesta di telecamera rimasta accesa in questa risorsa.
AddEventHandler('nexo:visuale:libera', function(perche)
    if GetRenderingCam() ~= -1 then return end
    if cam then print('[nexo_telefono] visuale: telecamera ancora accesa, la tolgo (' .. tostring(perche) .. ')') end
    RenderScriptCams(false, false, 0, true, false)
end)
