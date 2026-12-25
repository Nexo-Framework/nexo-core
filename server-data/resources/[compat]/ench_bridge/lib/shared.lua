-- Piccole funzioni comuni ai tre ponti.
NX = NX or {}

--- Lingua del server (setr ench_lang in server.cfg). Ogni testo si scrive due volte sul posto: NX.t('Banca', 'Bank').
NX.lang = GetConvar('ench_lang', 'it'):lower():match('^%s*en') and 'en' or 'it'
function NX.t(it, en) return NX.lang == 'en' and en or it end

function NX.trim(s) return s and (tostring(s):gsub('^%s+', ''):gsub('%s+$', '')) or nil end

function NX.round(n, d)
    local k = 10 ^ (d or 0)
    local v = math.floor(n * k + 0.5) / k
    return (d == nil or d == 0) and math.floor(v) or v
end

function NX.random(kind, n)
    local set = kind == 'num' and '0123456789' or 'ABCDEFGHJKLMNPQRSTUVWXYZ'
    local out = {}
    for i = 1, math.max(0, n or 0) do
        local k = math.random(#set)
        out[i] = set:sub(k, k)
    end
    return table.concat(out)
end

function NX.copy(t, seen)
    if type(t) ~= 'table' then return t end
    seen = seen or {}
    if seen[t] then return seen[t] end
    local c = {}
    seen[t] = c
    for k, v in pairs(t) do c[NX.copy(k, seen)] = NX.copy(v, seen) end
    return c
end

--- I colori ~r~ ~b~ di GTA non hanno senso nelle nostre notifiche.
function NX.plain(text) return (tostring(text or ''):gsub('~[%w_]-~', '')) end

local KINDS = { success = 'ok', error = 'error', warning = 'warn', police = 'warn', ambulance = 'warn' }
function NX.notice(text, kind)
    if type(text) == 'table' then text = (text.text or '') .. (text.caption and text.caption ~= '' and (': ' .. text.caption) or '') end
    return json.encode({ action = 'notify', kind = KINDS[kind] or 'info', text = NX.plain(text) })
end

--- Per gli elenchi "un nome", {"a","b"} oppure {a = 1, b = 2}: chiama f(nome, quantita').
function NX.each(items, f)
    if type(items) ~= 'table' then f(items, nil) return end
    if #items > 0 then for _, n in ipairs(items) do f(n, nil) end
    else for n, c in pairs(items) do f(n, tonumber(c)) end end
end

-- ------------------------------------------------------------------ stessa forma di QBCore e Qbox, usata dai ponti e dal database
function NX.charinfo(p)
    return { firstname = p.first, lastname = p.last, birthdate = p.info.birthdate, gender = p.female and 1 or 0, nationality = p.info.nationality, phone = p.info.phone, account = p.info.account, cid = p.character or 1, backstory = p.info.backstory or '', card = p.info.card or 0 }
end

function NX.qbJob(j)
    return { name = j.name, label = j.label, type = j.type, payment = j.payment, onduty = j.duty == true, isboss = j.isboss == true, bankAuth = j.bankAuth, grade = { name = j.gradeName, level = j.grade } }
end

function NX.qbGang(g)
    return { name = g.name, label = g.label, isboss = g.isboss == true, bankAuth = g.bankAuth, grade = { name = g.gradeName, level = g.grade } }
end

function NX.contains(list, v) for _, x in pairs(list or {}) do if x == v then return true end end return false end

--- Una funzione, oppure una funzione arrivata da un'altra risorsa (che e' una tabella richiamabile).
function NX.callable(f)
    if type(f) == 'function' then return true end
    local m = type(f) == 'table' and getmetatable(f)
    return type(m) == 'table' and m.__call ~= nil or type(f) == 'table' and rawget(f, '__cfx_functionReference') ~= nil
end
