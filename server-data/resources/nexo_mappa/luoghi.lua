-- Legge i luoghi di ogni modalita' dagli stessi file che usano le modalita': se sposti una zona o una pista, la mappa la segue da sola.
-- EN: reads every mode's places from the modes' own data files, so the map follows any change.
local EN = GetConvar('ench_lang', 'it') == 'en'
local function tr(it, en) return EN and en or it end

local function numeri(testo)
    local t = {}
    for v in tostring(testo or ''):gmatch('[^,]+') do t[#t + 1] = tonumber(v) end
    return t
end

local function dividi(testo, segno)
    local t = {}
    for v in (tostring(testo or '') .. segno):gmatch('(.-)%' .. segno) do t[#t + 1] = v:match('^%s*(.-)%s*$') end
    return t
end

--- Righe "campo|campo|..." di un file dati; file mancante = nessuna riga.
local function righe(risorsa, file)
    local t = {}
    if GetResourceState(risorsa) ~= 'started' then return t end
    for riga in (LoadResourceFile(risorsa, file) or ''):gsub('^\239\187\191', ''):gmatch('[^\r\n]+') do
        if not riga:match('^%s*#') and riga:find('|', 1, true) then t[#t + 1] = dividi(riga, '|') end
    end
    return t
end

local function nuovo(nome) return { nome = nome, punti = {}, cerchi = {}, linee = {}, aree = {} } end
local function punto(m, t, n, testo)
    local v = type(testo) == 'table' and testo or numeri(testo)
    if v[1] and v[2] then m.punti[#m.punti + 1] = { t = t, n = n, x = v[1], y = v[2] } end
end
local function cerchio(m, n, testo, r, c)
    local v = numeri(testo)
    if v[1] and v[2] and tonumber(r) then m.cerchi[#m.cerchi + 1] = { n = n, x = v[1], y = v[2], r = tonumber(r), c = c } end
end

--- Arene con centro e raggio (Arena, Gungame).
local function arene(nome, risorsa, colore)
    local m = nuovo(nome)
    for _, r in ipairs(righe(risorsa, 'data/arene.txt')) do if r[1] == 'arena' then cerchio(m, r[2], r[3], r[4], colore) end end
    return m
end

--- Una pista: linea che passa dai checkpoint, con la partenza.
local function pista(m, risorsa, file, colore, nomeSenza)
    local nome, giri, primo, p, linea = nomeSenza, 1, nil, {}, {}
    for _, r in ipairs(righe(risorsa, file)) do
        if r[1] == 'nome' then nome = r[2]
        elseif r[1] == 'giri' then giri = tonumber(r[2]) or 1
        elseif r[1] == 'spawn' then primo = primo or r[2]
        elseif r[1] == 'checkpoint' or r[1] == 'linea' then
            local v, t = numeri(r[2]), r[1] == 'linea' and linea or p
            if v[2] then t[#t + 1] = v[1] t[#t + 1] = v[2] end
        end
    end
    if #linea >= 4 then p = linea end
    if #p < 4 then return end
    local inizio = primo and numeri(primo) or { p[1], p[2] }
    if giri <= 1 and #linea == 0 then table.insert(p, 1, inizio[2]) table.insert(p, 1, inizio[1]) end
    m.linee[#m.linee + 1] = { n = '', c = colore, p = p, chiusa = giri > 1 or #linea > 0 }
    punto(m, 'gara', nome, inizio)
end

--- Campi con un confine a poligono (PvP).
local function campi(nome, risorsa, confine)
    local m = nuovo(nome)
    for _, r in ipairs(righe(risorsa, 'data/mappe.txt')) do
        if r[1] == 'mappa' and r[confine] then
            local p = {}
            for _, a in ipairs(dividi(r[confine], ';')) do local v = numeri(a) if v[2] then p[#p + 1] = v[1] p[#p + 1] = v[2] end end
            if #p >= 6 then
                m.aree[#m.aree + 1] = { n = r[3], c = '#2dd4bf', p = p }
                local x, y = 0, 0
                for i = 1, #p, 2 do x, y = x + p[i], y + p[i + 1] end
                punto(m, 'base', r[3], { x / (#p / 2), y / (#p / 2) })
            end
        end
    end
    return m
end

local function globale(nome) return tostring(GlobalState[nome] or '') end
--- "x,y,z;x,y,z"
local function lista(m, t, n, stato) for _, a in ipairs(dividi(globale(stato), ';')) do punto(m, t, n, a) end end

local function locali(m) for _, l in ipairs(Config.Locali) do punto(m, l.t, tr(l.it, l.en), { l.x, l.y }) end end

local function citta(nome)
    local m = nuovo(nome)
    locali(m)
    lista(m, 'negozio', tr('Negozio', 'Shop'), 'ench_shops')
    lista(m, 'abbigliamento', tr('Abbigliamento', 'Clothing'), 'ench_cloth')
    lista(m, 'armeria', tr('Armeria', 'Gun shop'), 'ench_armories')
    lista(m, 'deposito', tr('Deposito', 'Storage'), 'ench_deposits')
    for _, r in ipairs(dividi(globale('ench_garages'), ';')) do
        local p = dividi(r, '|')
        if p[4] then punto(m, p[1] == 'garage' and 'garage' or p[1] == 'sequestro' and 'sequestro' or 'concessionario', p[3], p[4]) end
    end
    for _, r in ipairs(dividi(globale('ench_houses'), ';')) do local p = dividi(r, '|') if p[3] then punto(m, 'casa', p[2], p[3]) end end
    for _, r in ipairs(dividi(globale('ench_activity'), ';')) do local p = dividi(r, '|') if p[4] then punto(m, 'attivita', p[3], p[4]) end end
    for _, r in ipairs(dividi(globale('ench_jobs'), ';')) do local p = dividi(r, '|') if p[5] then punto(m, 'lavoro', p[2], p[5]) end end
    if GetResourceState('nexo_zone') == 'started' then
        local ok, verdi = pcall(function() return exports.nexo_zone:elenco() end)
        for _, z in ipairs(ok and verdi or {}) do
            m.aree[#m.aree + 1] = { n = tr('Zona verde', 'Safe zone'), c = '#22c55e', p = z }
        end
    end
    return m
end

--- Tutte le modalita', pronte per la pagina.
function LeggiLuoghi()
    local M = {}
    M.arena = arene('Arena PvP', 'ench_arena', '#f43f5e')
    M.gungame = arene('Gungame', 'ench_gungame', '#f97316')

    M.gangwar = nuovo('Gang War')
    local GANG = { ['viola'] = '#a855f7', ['verdi'] = '#22c55e', ['rossi'] = '#ef4444' }
    for _, r in ipairs(righe('ench_gangwar', 'data/zone.txt')) do
        if r[1] == 'zona' then cerchio(M.gangwar, r[2], r[3], r[4], GANG[(r[6] or ''):lower()] or '#94a3b8')
        elseif r[1] == 'base' then punto(M.gangwar, 'base', tr('Base ' .. r[2], ({ viola = 'Purple', verdi = 'Green', rossi = 'Red' })[r[2]:lower()] and (({ viola = 'Purple', verdi = 'Green', rossi = 'Red' })[r[2]:lower()] .. ' base') or r[2] .. ' base'), r[3])
        elseif r[1] == 'auto' and not M.gangwar['a' .. r[2]] then M.gangwar['a' .. r[2]] = true punto(M.gangwar, 'garage', tr('Auto ' .. r[2], r[2] .. ' cars'), r[3]) end
    end
    for k in pairs(M.gangwar) do if type(k) == 'string' and k:match('^a[A-Z]') then M.gangwar[k] = nil end end

    M.duello = nuovo(tr('Duello', 'Duel'))
    for _, r in ipairs(righe('ench_duel', 'data/campi.txt')) do
        local a, b = numeri(r[3]), numeri(r[4])
        if a[2] and b[2] then
            local x, y = (a[1] + b[1]) / 2, (a[2] + b[2]) / 2
            cerchio(M.duello, r[2], ('%f,%f'):format(x, y), math.sqrt((a[1] - b[1]) ^ 2 + (a[2] - b[2]) ^ 2) / 2 + 12, '#38bdf8')
        end
    end

    M.extraction = nuovo('Extraction')
    for _, r in ipairs(righe('ench_extraction', 'data/raid.txt')) do
        if r[1] == 'spawn' then punto(M.extraction, 'base', tr('Partenza', 'Start'), r[2])
        elseif r[1] == 'cassa' then punto(M.extraction, 'cassa', tr('Cassa', 'Crate'), r[2])
        elseif r[1] == 'estrazione' then punto(M.extraction, 'uscita', tr('Estrazione', 'Extraction'), r[2]) cerchio(M.extraction, tr('Estrazione', 'Extraction'), r[2], r[3] or 8, '#34d399') end
    end

    M.battleroyale = nuovo('Battle Royale')
    for _, r in ipairs(righe('ench_royale', 'data/mappe.txt')) do if r[1] == 'mappa' then cerchio(M.battleroyale, r[2], r[3], r[4], '#fbbf24') end end

    M.survival = nuovo('Zombie')
    for _, r in ipairs(righe('ench_zombie', 'data/luoghi.txt')) do if r[1] == 'luogo' then punto(M.survival, 'zombie', r[2], r[3]) end end

    M.drift = nuovo('Drift')
    local gara, primo = {}, nil
    for _, r in ipairs(righe('ench_drift', 'data/partenze.txt')) do
        if r[1] == 'spawn' and not primo then primo = r[2] punto(M.drift, 'base', tr('Partenza Drift', 'Drift start'), r[2])
        elseif r[1] == 'checkpoint' then local v = numeri(r[2]) if v[2] then gara[#gara + 1] = v[1] gara[#gara + 1] = v[2] end end
    end
    if #gara >= 4 then
        M.drift.linee[1] = { n = '', c = '#ec4899', p = gara, chiusa = false }
        punto(M.drift, 'gara', tr('Gara Drift (/gara)', 'Drift race (/race)'), { gara[1], gara[2] })
    end

    M.moto = nuovo('Moto Sprint')
    pista(M.moto, 'ench_moto', 'data/strada.txt', '#2dd4bf', tr('Colline di Vinewood', 'Vinewood hills'))
    pista(M.moto, 'ench_moto', 'data/ponte.txt', '#60a5fa', tr('Ponte', 'Bridge'))
    pista(M.moto, 'ench_moto', 'data/calafia.txt', '#fbbf24', 'Calafia')
    pista(M.moto, 'ench_moto', 'data/rbring.txt', '#f472b6', 'RB Ring')
    M.motocross = nuovo('Moto Cross')
    pista(M.motocross, 'ench_moto', 'data/cross.txt', '#f97316', 'Redwood Lights')

    M.ipower = nuovo('iPower')
    pista(M.ipower, 'ench_ipower', 'data/rbring.txt', '#f472b6', 'RB Ring')
    local giro = {}
    for _, r in ipairs(righe('ench_ipower', 'data/percorsi.txt')) do
        local v = numeri(r[2])
        if r[1] == 'partenza' then punto(M.ipower, 'gara', tr('Duello', 'Duel'), v) end
        if (r[1] == 'partenza' or r[1] == 'tappa') and v[2] then giro[#giro + 1] = v[1] giro[#giro + 1] = v[2] end
        if r[1] == 'arena' then punto(M.ipower, 'base', tr('Demolizione', 'Demolition'), v) end
    end
    if #giro >= 4 then M.ipower.linee[#M.ipower.linee + 1] = { n = '', c = '#22d3ee', p = giro, chiusa = false } end

    M.rush = nuovo('Rush District')
    local rush = GetResourceState('ench_rush') == 'started' and json.decode(LoadResourceFile('ench_rush', 'data/rush.json') or '{}') or {}
    for _, q in ipairs(rush.robberies or {}) do punto(M.rush, 'rapina', q.name, { q.x, q.y }) end
    for _, q in ipairs(rush.refuges or {}) do punto(M.rush, 'uscita', q.name, { q.x, q.y }) end
    for _, q in ipairs(rush.cars or {}) do punto(M.rush, 'garage', q.model, { q.x, q.y }) end

    M.pvp = campi(tr('PvP Mappe', 'PvP Maps'), 'ench_pvp', 7)
    M.pvpsquadre = campi(tr('PvP Squadre', 'PvP Teams'), 'ench_pvpsquadre', 7)
    M.sport = nuovo(tr('Calcio', 'Football'))
    M.aimlab = nuovo('Aim Lab')
    M.gta1 = nuovo(tr('GTA alle origini', 'Back to GTA 1'))
    for _, r in ipairs(righe('ench_gta1', 'data/partenze.txt')) do punto(M.gta1, 'base', r[1], r[2]) end

    M.rpfull = citta('Full RP')
    M.rpsemi = citta('Semi RP')

    -- Lobby: i nostri locali e dove si gioca ogni modalita' (quelle fuori dalla mappa di GTA si guardano dal loro elenco).
    M.lobby = nuovo('Lobby')
    locali(M.lobby)
    for _, id in ipairs({ 'arena', 'gungame', 'gangwar', 'duello', 'extraction', 'battleroyale', 'survival', 'drift', 'moto', 'motocross', 'ipower' }) do
        local fatto = {}
        for _, l in ipairs({ M[id].cerchi, M[id].punti }) do
            for _, p in ipairs(l) do
                if p.t ~= 'garage' and p.t ~= 'cassa' and p.t ~= 'uscita' and p.x > -4500 and p.x < 5000 and not fatto[p.n] and not (l == M[id].punti and #M[id].cerchi > 0) then
                    fatto[p.n] = true
                    M.lobby.punti[#M.lobby.punti + 1] = { t = 'modalita', n = M[id].nome .. (p.n ~= M[id].nome and ': ' .. p.n or ''), x = p.x, y = p.y }
                end
            end
        end
    end
    return M
end
