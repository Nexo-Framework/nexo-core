-- Telecamera in terza persona spostata dal lato della sporgenza. La visuale di GTA, nascosta sotto, punta nella stessa
-- punto: i colpi vanno dove indica il centro dello schermo. Il mirino lo disegna ench_nui (evento aimCam), perche' GTA nasconde il suo
-- quando la visuale e' di uno script. Al rilascio la mira resta ferma in verticale finche' non si muove il mouse.
Telecamera = {}

local FAR, NEAR, MAX_TURN = 150.0, 3.0, 12.0 -- metri, metri, gradi
local HITS = 1 + 2 + 8 + 16 -- mondo, veicoli, corpo vero delle persone, oggetti. Il 4 e' un cilindro largo intorno al corpo: spostava i colpi dalla testa
local LOOK_LR, LOOK_UD, FIRST_PERSON = 1, 2, 4
local MIN_PITCH, MAX_PITCH = -65.0, 50.0
local cfg = Config.Telecamera
local cam, holdUntil = nil, 0
local yaw, pitch, side = 0.0, 0.0, 0.0

local function clamp(v, low, high) return math.max(low, math.min(high, v)) end
local function wrap(a) return (a + 180.0) % 360.0 - 180.0 end

local function place(ped)
    local p, a = GetEntityCoords(ped), math.rad(yaw)
    local sin, cos, lateral = math.sin(a), math.cos(a), cfg.lato * side
    SetCamCoord(cam, p.x + sin * cfg.distanza + cos * lateral, p.y - cos * cfg.distanza + sin * lateral, p.z + cfg.altezzaPerno + cfg.altezza)
    SetCamRot(cam, pitch, 0.0, yaw, 2)
end

--- Direzione (gradi) dalla visuale di GTA al punto al centro dello schermo: le due visuali partono da posti diversi.
local function target(ped)
    local from, y, p = GetCamCoord(cam), math.rad(yaw), math.rad(pitch)
    local dir = vector3(-math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p))
    local far = from + dir * FAR
    local _, hit, point = GetShapeTestResult(StartExpensiveSynchronousShapeTestLosProbe(from.x, from.y, from.z, far.x, far.y, far.z, HITS, ped, 4))
    local distance = FAR
    if hit and hit ~= 0 then distance = math.max(#(point - from), NEAR + cfg.distanza) end
    local line = from + dir * distance - GetGameplayCamCoord()
    local flat = math.sqrt(line.x * line.x + line.y * line.y)
    if flat < 0.5 then return yaw, pitch end
    local toYaw, toPitch = math.deg(math.atan(-line.x, line.y)), math.deg(math.atan(line.z, flat))
    return yaw + clamp(wrap(toYaw - yaw), -MAX_TURN, MAX_TURN), pitch + clamp(toPitch - pitch, -MAX_TURN, MAX_TURN)
end

local function start(ped)
    if GetRenderingCam() ~= -1 then return false end -- un'altra telecamera e' gia' sulla scena
    local new = CreateCam('DEFAULT_SCRIPTED_CAMERA', true)
    if new == -1 then return false end
    cam = new
    local rot = GetGameplayCamRot(2)
    yaw, pitch, side = rot.z, clamp(rot.x, MIN_PITCH, MAX_PITCH), 0.0
    SetCamNearClip(cam, 0.1)
    SetCamFov(cam, cfg.campoVisivo + 0.0)
    SetCamActive(cam, true)
    place(ped)
    RenderScriptCams(true, false, 0, true, false) -- l'ingresso e' gia' morbido grazie a side
    TriggerEvent('ench_nui:client:aimCam', true)
    return true
end

function Telecamera.stop()
    holdUntil = 0
    if not cam then return end
    local old = cam
    cam = nil
    TriggerEvent('ench_nui:client:aimCam', false)
    -- Uscita senza transizione: con la dissolvenza seguita da DestroyCam la visuale resta bloccata sull'ultimo frame.
    -- Ogni risorsa spegne sempre la sua: se la si salta perche' inquadra un altro, quando l'altro finisce la visuale resta ferma.
    RenderScriptCams(false, false, 0, true, false)
    SetCamActive(old, false)
    DestroyCam(old, false)
end

local function holdAim(now)
    if now >= holdUntil then return end
    if not IsPlayerFreeAiming(PlayerId()) or math.abs(GetControlNormal(0, LOOK_UD)) > 0.05 then holdUntil = 0 return end
    ClampGameplayCamPitch(pitch, pitch)
    SetGameplayCamRelativePitch(pitch, 1.0)
end

--- Ogni frame. want: -1 sinistra, 1 destra, 0 dritto.
function Telecamera.update(ped, want, now)
    if want == 0 or not cfg.attiva or GetFollowPedCamViewMode() == FIRST_PERSON then
        if cam then
            Telecamera.stop()
            holdUntil = now + cfg.tenutaMiraMs
        end
        holdAim(now)
        return
    end
    holdUntil = 0
    if not cam and not start(ped) then return end

    local speed = cfg.sensibilita * cfg.campoVisivo / 55.0
    yaw = wrap(yaw - GetControlNormal(0, LOOK_LR) * speed)
    pitch = clamp(pitch - GetControlNormal(0, LOOK_UD) * speed, MIN_PITCH, MAX_PITCH)
    side = side + (want - side) * math.min(1.0, clamp(GetFrameTime(), 0.001, 0.1) * 14.0)
    place(ped)
    local aimYaw, aimPitch = target(ped)
    SetGameplayCamRelativeHeading(wrap(aimYaw - GetEntityHeading(ped)))
    SetGameplayCamRelativePitch(aimPitch, 1.0)
end

-- Chiesto da nexo_visuali quando nessuno inquadra: toglie una richiesta di telecamera rimasta accesa in questa risorsa.
AddEventHandler('nexo:visuale:libera', function(perche)
    if GetRenderingCam() ~= -1 then return end
    if cam then print('[nexo_sporgenza] visuale: telecamera ancora accesa, la tolgo (' .. tostring(perche) .. ')') end
    RenderScriptCams(false, false, 0, true, false)
end)
