-- Legge i file della cartella dati e quelli di ench_jobs. Un file scritto male non ferma il server: lo si dice e si va avanti.
Core = exports.ench_core
NX = NX or {}

function NX.log(msg) print('[ench_bridge] ' .. msg) end

local function read(file)
    local text = LoadResourceFile(GetCurrentResourceName(), file)
    if not text then NX.log(NX.t('manca ', 'missing ') .. file) return {} end
    local run, err = load(text, '@' .. file, 't', { T = NX.t })
    if not run then NX.log(file .. NX.t(' ha un errore: ', ' has an error: ') .. err) return {} end
    local ok, data = pcall(run)
    if not ok or type(data) ~= 'table' then NX.log(file .. NX.t(' non restituisce un elenco: ', ' does not return a list: ') .. tostring(data)) return {} end
    return data
end

--- Nomi del lavori.cfg di fabbrica: con il server in inglese si traducono, quelli scritti da te restano come sono.
local EN = {
    ['Corriere'] = 'Courier', ['Capo corriere'] = 'Head courier', ['Netturbino'] = 'Garbage collector', ['Aiutante'] = 'Helper', ['Caposquadra'] = 'Crew leader',
    ['Tassista'] = 'Taxi driver', ['Principiante'] = 'Beginner', ['Tassista esperto'] = 'Expert taxi driver', ['Responsabile'] = 'Manager',
    ['Meccanico'] = 'Mechanic', ['Apprendista'] = 'Apprentice', ['Capofficina'] = 'Shop foreman', ['Medico'] = 'Medic', ['Tirocinante'] = 'Trainee', ['Primario'] = 'Chief physician',
    ['Polizia'] = 'Police', ['Agente'] = 'Officer', ['Ispettore'] = 'Inspector', ['Commissario'] = 'Commissioner',
}
local function named(s) return NX.t(s, EN[s] or s) end

NX.dati = { lavori = read('dati/lavori.lua'), bande = read('dati/bande.lua'), oggetti = read('dati/oggetti.lua') }

--- lavori.cfg di ench_jobs: servono solo nome, gradi e paghe.
function NX.homeJobs()
    local jobs, job = {}, nil
    for line in ((LoadResourceFile('ench_jobs', 'config/lavori.cfg') or '') .. '\n'):gmatch('(.-)\r?\n') do
        line = line:gsub('^\239\187\191', ''):match('^%s*(.-)%s*$')
        local section = line:match('^%[(.-)%]$')
        if section then
            section = section:lower():match('^%s*(.-)%s*$')
            job = nil
            if section ~= 'generale' and section ~= 'general' and section:match('^[%w_]+$') then
                job = { id = section, label = section, grades = {} }
                jobs[section] = job
            end
        elseif job and line:sub(1, 1) ~= '#' then
            local k, v = line:match('^(.-)%s*=%s*(.*)$')
            k = k and k:lower()
            if k == 'nome' or k == 'name' then job.label = named(v)
            elseif k == 'assunzione' or k == 'hiring' then job.invito = v:lower() ~= 'libera' and v:lower() ~= 'open'
            elseif k == 'grado' or k == 'grade' then
                local name, pay = v:match('^%s*(.-)%s*|%s*(%d+)')
                if name then job.grades[#job.grades + 1] = { name = named(name), payment = tonumber(pay) } end
            end
        end
    end
    for id, j in pairs(jobs) do if #j.grades == 0 then jobs[id] = nil end end
    return jobs
end
