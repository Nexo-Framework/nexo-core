-- Oggetto e animazione: il personaggio tira fuori il telefono, lo tiene fermo e lo rimette in tasca.
Mano = { stato = 'vuota' } -- vuota, alza, tiene, riponi
--- Chiamata prima che il telefono sparisca (subito) o torni in tasca: la telecamera e' agganciata all'oggetto e va fermata prima.
function Mano.primaDiLasciare(subito) end

local DRIVER, PASSENGER = 'cellphone@in_car@ds', 'cellphone@in_car@ps'
local HAND_BONE = 28422 -- PH_R_Hand
local SETTLE_MS, GRACE_MS, RETRY_MS = 250, 800, 1500

local ped, dict, since, retryAt, readAt = 0, nil, 0, 0, 0
local inPhoto = false
local RETURN_MS = 250 -- il braccio torna alla posa di lettura
local phone -- voce di Config.Telefoni in mano adesso
local stile = Stile.adesso(true) -- clip in uso (stile.lua)
local alzaMs, attaccaMs, riponiMs = Stile.tempi(stile)
local semplice = false -- torcia accesa a telefono chiuso

function Mano.dizionario(p)
    if not IsPedInAnyVehicle(p, false) then return Stile.dizionario(Stile.adesso(semplice)) end
    return GetPedInVehicleSeat(GetVehiclePedIsIn(p, false), -1) == p and DRIVER or PASSENGER
end

function Mano.puo(p)
    return p ~= 0 and not IsEntityDead(p) and not IsPedRagdoll(p) and not IsPedSwimming(p) and not IsPedFalling(p) and not IsPedClimbing(p)
        and not IsPedShooting(p) and not IsPlayerFreeAiming(PlayerId()) and not IsPedInMeleeCombat(p) and not IsPedOnAnyBike(p)
        and not IsPedGettingIntoAVehicle(p)
end

--- Crea il telefono e lo mette in mano a un personaggio. Oggetto locale: niente entita' in rete.
--- altrui: per chi ti sta vicino, con lo schermo fisso (quello acceso e' uno solo e mostra le tue app).
function Mano.attacca(p, entry, altrui)
    local model = GetHashKey(altrui and entry.altri or entry.modello)
    if not IsModelInCdimage(model) then return nil, true end
    if not HasModelLoaded(model) then RequestModel(model) return nil end
    local at = GetEntityCoords(p)
    local prop = CreateObject(model, at.x, at.y, at.z, false, false, false)
    SetModelAsNoLongerNeeded(model)
    if prop == 0 then return nil end
    SetEntityCollision(prop, false, false)
    Mano.sposta(p, prop, entry, vector3(0.0, 0.0, 0.0), 0.0)
    return prop
end

--- Posizione nella mano, piu' uno spostamento negli assi dell'oggetto e un'inclinazione in gradi attorno a y (vedi pollice.lua).
function Mano.sposta(p, prop, entry, by, tilt)
    local pos, rot = entry.pos or { 0, 0, 0 }, entry.rot or { 0, 0, 0 }
    AttachEntityToEntity(prop, p, GetPedBoneIndex(p, HAND_BONE), pos[1] + by.x + 0.0, pos[2] + by.y + 0.0, pos[3] + by.z + 0.0,
        rot[1] + 0.0, rot[2] + tilt + 0.0, rot[3] + 0.0, true, true, false, true, 1, true)
end

--- Subito: via oggetto e animazione, l'arma torna in mano.
function Mano.lascia()
    Mano.primaDiLasciare(true)
    if Mano.oggetto then
        if DoesEntityExist(Mano.oggetto) then DeleteEntity(Mano.oggetto) end
        Mano.oggetto = nil
    end
    if Mano.stato == 'vuota' then return end
    Mano.stato = 'vuota'
    if DoesEntityExist(ped) then
        for _, clip in ipairs({ stile.prendi, stile.tieni, stile.riponi }) do StopAnimTask(ped, dict, clip, 3.0) end
        SetPedCurrentWeaponVisible(ped, true, false, true, true)
    end
    RemoveAnimDict(dict)
end

--- Con calma: lo rimette in tasca.
function Mano.riponi()
    if Mano.stato == 'vuota' or Mano.stato == 'riponi' then return end
    if Mano.stato ~= 'tiene' or not DoesEntityExist(ped) then Mano.lascia() return end
    Mano.primaDiLasciare(false)
    Mano.stato, since = 'riponi', GetGameTimer()
    TaskPlayAnim(ped, dict, stile.riponi, 4.0, -4.0, -1, stile.riponiVel and 50 or 48, stile.riponiInizio or 0.0, false, false, false)
end

local function raise(p, entry, now)
    if now < retryAt then return end
    local want = Mano.dizionario(p)
    if not HasAnimDictLoaded(want) then RequestAnimDict(want) return end
    ped, dict, phone, since = p, want, entry, now
    stile = Stile.adesso(semplice or IsPedInAnyVehicle(p, false))
    alzaMs, attaccaMs, riponiMs = Stile.tempi(stile)
    Mano.stato = 'alza'
    SetPedCurrentWeaponVisible(p, false, false, true, true) -- l'arma resta selezionata, solo nascosta
    -- 50 = resta sull'ultima posa + solo busto + movimento libero
    if Mano.gestoVisto then -- appena visto nell'anteprima: si passa subito alla posa
        Mano.gestoVisto, alzaMs, attaccaMs = false, 100, 0
        TaskPlayAnim(p, dict, stile.tieni, 8.0, -4.0, -1, 49, 0.0, false, false, false)
        return
    end
    TaskPlayAnim(p, dict, stile.prendi, 4.0, -4.0, -1, 50, stile.prendiInizio or 0.0, false, false, false)
end

--- Ogni frame. aperto = il telefono deve stare in mano. torcia = solo per far luce, a telefono chiuso.
function Mano.tick(p, aperto, entry, now, torcia)
    if aperto then semplice = torcia == true end
    if inPhoto then -- finita la foto si riprende il telefono da capo
        inPhoto = false
        Mano.lascia()
    end
    if Mano.stato == 'riponi' then
        if stile.riponiVel and DoesEntityExist(ped) then SetEntityAnimSpeed(ped, dict, stile.riponi, stile.riponiVel) end
        if now - since >= riponiMs or aperto then Mano.lascia() end
        if not aperto then return end
    end
    local can = aperto and Mano.puo(p)
    if Mano.stato == 'vuota' then
        if can then raise(p, entry, now) end
        return
    end
    if not can and aperto or p ~= ped or Mano.oggetto and not DoesEntityExist(Mano.oggetto) then Mano.lascia() return end
    if not aperto then Mano.riponi() return end
    -- Salito o sceso dall'auto, o cambiato telefono: riparte con la posa giusta.
    if entry ~= phone or Mano.dizionario(p) ~= dict or Stile.adesso(semplice or not Mano.aPiedi()) ~= stile then Mano.lascia() return end

    local elapsed = now - since
    if Mano.stato == 'alza' and stile.prendiVel then SetEntityAnimSpeed(p, dict, stile.prendi, stile.prendiVel) end
    if not Mano.oggetto and elapsed > attaccaMs then
        local missing
        Mano.oggetto, missing = Mano.attacca(p, entry)
        if missing then Mano.guasto = entry.modello end
    end
    if Mano.stato == 'alza' and elapsed >= alzaMs then
        Mano.stato, readAt = 'tiene', now
        TaskPlayAnim(p, dict, stile.tieni, 4.0, -4.0, -1, 49, 0.0, false, false, false)
    elseif Mano.stato == 'tiene' then
        if stile.leggi ~= false then SetEntityAnimSpeed(p, dict, stile.tieni, 0.0) end -- posa bloccata, senza il respiro: lo schermo non trema
        if now - readAt > GRACE_MS and not IsEntityPlayingAnim(p, dict, stile.tieni, 3) then
            -- Un'altra animazione ha preso il posto (cibo, colpo ricevuto): si lascia finire e si riprova dopo.
            retryAt = now + RETRY_MS
            Mano.lascia()
        end
    end
end

--- Con la fotocamera aperta l'animazione e' della base (selfie): si lascia stare. Il telefono resta in mano, ma non davanti all'obiettivo.
function Mano.foto()
    inPhoto = Mano.stato ~= 'vuota'
    if Mano.oggetto and DoesEntityExist(Mano.oggetto) then SetEntityLocallyInvisible(Mano.oggetto) end
end

--- La posa e' cambiata (con la torcia il braccio era teso): si aspetta che torni prima di inquadrare.
function Mano.assesta(now) readAt = math.max(readAt, now + RETURN_MS) end

--- Braccio fermo e oggetto presente: si puo' inquadrare.
function Mano.ferma(now) return Mano.stato == 'tiene' and Mano.oggetto ~= nil and now - readAt >= SETTLE_MS end
function Mano.stile() return stile.id end
function Mano.aPiedi() return dict ~= DRIVER and dict ~= PASSENGER end
