-- Elenco dei lavori e delle bande, uguale per tutti gli script. Formato interno:
--   Jobs[nome] = { name, label, type, defaultDuty, offDutyPay, home (id in NEXO se e' un lavoro di casa),
--                  grades = { [0] = { name = 'Recluta', key = 'recluta', payment = 100, isboss = false }, ... } }
Jobs, Gangs = {}, {}
local toHome = {}   -- nome per gli script -> nome in NEXO
local toScript = {} -- nome in NEXO -> nome per gli script

local function slug(s)
    s = tostring(s):lower():gsub('[^%w]+', '_'):gsub('^_+', ''):gsub('_+$', '')
    return s ~= '' and s or 'grado'
end

--- Accetta i gradi con chiave numerica o testuale ('0'), come li scrivono QBCore e Qbox.
local function clean(name, g, home)
    local out = { name = name, label = g.label or name, type = g.type or 'none', defaultDuty = g.defaultDuty ~= false, offDutyPay = g.offDutyPay == true, home = home, grades = {} }
    local top = 0
    for k, v in pairs(type(g.grades) == 'table' and g.grades or {}) do
        local level = tonumber(k)
        if level and level >= 0 and level <= 50 and type(v) == 'table' then
            level = math.floor(level)
            top = math.max(top, level)
            out.grades[level] = { name = v.name or v.label or (NX.t('Grado ', 'Grade ') .. level), payment = tonumber(v.payment) or 0, isboss = v.isboss == true, bankAuth = v.bankAuth, key = v.isboss and 'boss' or v.key or slug(v.name or v.label or level) }
        end
    end
    if not out.grades[0] then out.grades[0] = { name = 'Base', payment = 0, isboss = false, key = 'base' } end
    return out, top
end

function NX.addJob(name, job, home)
    if type(name) ~= 'string' or not name:match('^[%l%d_]+$') or #name > 24 or type(job) ~= 'table' then
        NX.log((NX.t('lavoro "%s" non valido: solo lettere minuscole, numeri e _ (massimo 24)', 'job "%s" is not valid: only lowercase letters, numbers and _ (24 at most)')):format(tostring(name)))
        return false
    end
    Jobs[name] = clean(name, job, home)
    TriggerEvent('ench_bridge:groups', 'job', name)
    return true
end

function NX.addGang(name, gang)
    if type(name) ~= 'string' or #name > 50 or type(gang) ~= 'table' then return false end
    Gangs[name] = clean(name, gang)
    TriggerEvent('ench_bridge:groups', 'gang', name)
    return true
end

function NX.homeName(name)
    if name == nil or name == '' or name == 'unemployed' then return '' end
    return toHome[name] or name
end

function NX.scriptName(name)
    if name == nil or name == '' then return 'unemployed' end
    return toScript[name] or name
end

function NX.loadGroups()
    NX.addJob('unemployed', { label = NX.t('Disoccupato', 'Unemployed'), defaultDuty = true, grades = { ['0'] = { name = NX.t('Nessun lavoro', 'No job'), payment = 0, key = 'unemployed' } } })
    local d = NX.dati.lavori
    for name, j in pairs(type(d.lavori) == 'table' and d.lavori or {}) do NX.addJob(name, j) end
    local alias, types = d.alias or {}, d.tipi or {}
    local defined = type(d.lavori) == 'table' and d.lavori or {}
    for id, j in pairs(NX.homeJobs()) do
        local name = alias[id] or id
        -- Un lavoro già scritto in dati/lavori.lua (es. police, con i suoi gradi e defaultDuty) resta quello del ponte:
        -- i poteri NEXO (police) arrivano comunque da lavori.cfg e dallo stesso nome.
        if not defined[name] then
            toHome[name], toScript[id] = id, name
            local grades = {}
            for i, g in ipairs(j.grades) do
                -- Capo solo dove si entra su invito: nei lavori liberi l'ultimo grado e' solo il piu' esperto.
                grades[i - 1] = { name = g.name, payment = g.payment, isboss = j.invito and i == #j.grades or false }
            end
            NX.addJob(name, { label = j.label, type = types[id], defaultDuty = false, grades = grades }, id)
        end
    end
    for name, g in pairs(NX.dati.bande) do NX.addGang(name, g) end
    if not Gangs.none then NX.addGang('none', { label = NX.t('Nessuna banda', 'No gang'), grades = { ['0'] = { name = NX.t('Nessun grado', 'No grade') } } }) end
end

--- Scheda completa di un lavoro o di una banda per un giocatore.
function NX.card(list, name, grade, duty)
    local g = list[name]
    if not g then
        -- Lavoro tolto dai file mentre qualcuno ce l'aveva: resta leggibile, senza poteri.
        return { name = name, label = name, type = 'none', grade = grade or 0, gradeName = NX.t('Grado ', 'Grade ') .. (grade or 0), gradeKey = 'grado', payment = 0, isboss = false, duty = duty == true }
    end
    local lv = g.grades[grade] and grade or 0
    local r = g.grades[lv]
    return { name = name, label = g.label, type = g.type, grade = lv, gradeName = r.name, gradeKey = r.key, payment = r.payment, isboss = r.isboss, bankAuth = r.bankAuth, duty = duty == true }
end
