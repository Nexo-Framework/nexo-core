-- FiveM in miniatura per provare gli script Lua senza server: risorse separate, eventi, exports, callback, state bag, tempo simulato.
-- Tutto cio' che passa da una risorsa all'altra viene copiato come fa msgpack: le funzioni diventano tabelle richiamabili, i metatable spariscono.
-- Le funzioni del gioco sono finte, ma controllano numero e tipo dei parametri con l'elenco ufficiale (native.txt).
local W = { now = 0, errors = {}, res = {}, order = {}, convars = {}, log = {}, natives = { server = {}, client = {} }, clients = {}, called = {}, entities = {}, bags = {}, aces = {}, sent = {} }
local realtype = type

-- ------------------------------------------------------------------ vettori
local V = {}
V.__index = V
local AX = { 'x', 'y', 'z', 'w' }
local function vec(n, ...) local v = setmetatable({ n = n }, V) for i = 1, n do v[AX[i]] = (select(i, ...) or 0) + 0.0 end return v end
local function map(a, b, f)
    local v = setmetatable({ n = (realtype(a) == 'table' and a or b).n }, V)
    for i = 1, v.n do local k = AX[i] v[k] = f(realtype(a) == 'table' and a[k] or a, realtype(b) == 'table' and b[k] or b) end
    return v
end
V.__sub = function(a, b) return map(a, b, function(x, y) return x - y end) end
V.__add = function(a, b) return map(a, b, function(x, y) return x + y end) end
V.__mul = function(a, b) return map(a, b, function(x, y) return x * y end) end
V.__len = function(a) local s = 0 for i = 1, a.n do s = s + a[AX[i]] ^ 2 end return math.sqrt(s) end
V.__eq = function(a, b) for i = 1, 4 do if a[AX[i]] ~= b[AX[i]] then return false end end return true end
V.__tostring = function(a) return ('vector%d'):format(a.n) end
local function isvec(v) return getmetatable(v) == V end
local function vtype(v) if realtype(v) == 'table' and isvec(v) then return 'vector' .. v.n end return realtype(v) end
W.vec, W.type = vec, vtype

-- ------------------------------------------------------------------ json come quello di FiveM ({} diventa [])
local json = {}
local ESC = { ['"'] = '\\"', ['\\'] = '\\\\', ['\n'] = '\\n', ['\r'] = '\\r', ['\t'] = '\\t' }
function json.encode(v)
    local t = realtype(v)
    if t == 'nil' then return 'null' elseif t == 'boolean' then return tostring(v)
    elseif t == 'number' then if v ~= v or v == math.huge or v == -math.huge then error('numero non valido') end return math.type(v) == 'integer' and tostring(v) or (v == math.floor(v) and ('%.1f'):format(v) or ('%.14g'):format(v))
    elseif t == 'string' then return '"' .. v:gsub('[%z\1-\31"\\]', function(c) return ESC[c] or ('\\u%04x'):format(c:byte()) end) .. '"'
    elseif t ~= 'table' then error('json: tipo ' .. t) end
    if isvec(v) then local o = {} for i = 1, v.n do o[AX[i]] = v[AX[i]] end return json.encode(o) end
    local n, max = 0, 0
    for k in pairs(v) do n = n + 1 if math.type(k) == 'integer' and k > 0 then max = math.max(max, k) else max = math.huge end end
    local o = {}
    if n == max then for i = 1, n do o[i] = json.encode(v[i]) end return '[' .. table.concat(o, ',') .. ']' end
    local keys = {}
    for k in pairs(v) do keys[#keys + 1] = k end
    table.sort(keys, function(a, b) return tostring(a) < tostring(b) end)
    for i, k in ipairs(keys) do o[i] = json.encode(tostring(k)) .. ':' .. json.encode(v[k]) end
    return '{' .. table.concat(o, ',') .. '}'
end
function json.decode(s)
    if realtype(s) ~= 'string' then error('json.decode: serve un testo') end
    local p = 1
    local value
    local function ws() p = s:find('%S', p) or #s + 1 end
    local function str()
        local o = {}
        p = p + 1
        while true do
            local c = s:sub(p, p)
            if c == '' then error('json: testo non chiuso') elseif c == '"' then p = p + 1 return table.concat(o)
            elseif c == '\\' then
                local e = s:sub(p + 1, p + 1)
                if e == 'u' then o[#o + 1] = utf8.char(tonumber(s:sub(p + 2, p + 5), 16)) p = p + 6
                else o[#o + 1] = ({ n = '\n', r = '\r', t = '\t', b = '\b', f = '\f' })[e] or e p = p + 2 end
            else o[#o + 1] = c p = p + 1 end
        end
    end
    function value()
        ws()
        local c = s:sub(p, p)
        if c == '{' then
            local o = {}
            p = p + 1 ws()
            if s:sub(p, p) == '}' then p = p + 1 return o end
            while true do
                ws() local k = str() ws() assert(s:sub(p, p) == ':', 'json') p = p + 1
                o[k] = value() ws()
                local d = s:sub(p, p) p = p + 1
                if d == '}' then return o end
                assert(d == ',', 'json')
            end
        elseif c == '[' then
            local o, i = {}, 0
            p = p + 1 ws()
            if s:sub(p, p) == ']' then p = p + 1 return o end
            while true do
                i = i + 1 o[i] = value() ws()
                local d = s:sub(p, p) p = p + 1
                if d == ']' then return o end
                assert(d == ',', 'json')
            end
        elseif c == '"' then return str() end
        for w, v in pairs({ ['true'] = true, ['false'] = false }) do if s:sub(p, p + #w - 1) == w then p = p + #w return v end end
        if s:sub(p, p + 3) == 'null' then p = p + 4 return nil end
        local num = s:match('^-?[%d%.eE+-]+', p)
        assert(num, 'json non valido')
        p = p + #num
        return math.tointeger(tonumber(num)) and not num:find('[%.eE]') and math.tointeger(tonumber(num)) or tonumber(num)
    end
    local v = value()
    ws()
    assert(p > #s, 'json: testo in piu\'')
    return v
end
W.json = json

-- ------------------------------------------------------------------ passaggio di dati tra risorse
local current = { env = nil }  -- risorsa in esecuzione e chi l'ha chiamata
local function pack(v, seen, depth)
    if realtype(v) == 'function' or realtype(v) == 'table' and rawget(v, '__cfx_functionReference') then
        local owner, f = current.env, v
        if realtype(v) == 'table' then return v end
        return setmetatable({ __cfx_functionReference = 'ref' }, { __call = function(_, ...) return W.enter(owner, f, ...) end })
    end
    if realtype(v) ~= 'table' or isvec(v) then return v end
    if (depth or 0) > 40 then error('tabella che contiene se stessa: msgpack si bloccherebbe') end
    local o = {}
    for k, x in pairs(v) do local t = realtype(x) if t ~= 'thread' and t ~= 'userdata' then o[k] = pack(x, seen, (depth or 0) + 1) end end
    return o
end
local function packAll(...) local a = table.pack(...) for i = 1, a.n do a[i] = pack(a[i]) end return a end

-- ------------------------------------------------------------------ esecuzione a coroutine
local ready, sleeping = {}, {}
local function fail(env, err) W.errors[#W.errors + 1] = ('[%s%s] %s'):format(env and env._NAME or '?', env and env._PID and ('/client ' .. env._PID) or '', tostring(err)) end
local function resume(t, ...)
    local last = current
    current = t.state
    local env = t.state.env
    if t.src ~= nil then env.source = t.src end
    local ok, a, b = coroutine.resume(t.co, ...)
    t.state = current
    if t.src ~= nil then env.source = nil t.src = nil end -- come in FiveM: dopo un Wait "source" non vale piu'
    current = last
    if not ok then fail(env, debug.traceback(t.co, a)) return end
    if coroutine.status(t.co) == 'dead' then return end
    if a == 'wait' then sleeping[#sleeping + 1] = { at = W.now + math.max(b, 1), t = t, n = #sleeping }
    elseif a == 'await' then b.waiting = b.waiting or {} table.insert(b.waiting, t) end
end
local function spawn(env, invoker, src, f, ...)
    local t = { co = coroutine.create(f), state = { env = env, invoker = invoker }, src = src }
    resume(t, ...)
end
--- Chiamata diretta dentro un'altra risorsa (exports e funzioni passate): stessa coroutine, altro proprietario.
function W.enter(env, f, ...)
    local args = packAll(...)
    local last = current
    if not env then env = last.env end
    if env._DEAD then error('la risorsa ' .. env._NAME .. ' e\' stata fermata', 0) end
    current = { env = env, invoker = last.env and last.env._NAME }
    local mine = current
    local out = table.pack(pcall(f, table.unpack(args, 1, args.n)))
    current = mine
    if not out[1] then current = last error(out[2], 0) end
    out = packAll(table.unpack(out, 2, out.n))
    current = last
    return table.unpack(out, 1, out.n)
end
local Promise = {}
Promise.__index = Promise
function Promise:resolve(v)
    if self.state ~= 0 then return end
    self.state, self.value = 1, v
    for _, t in ipairs(self.waiting or {}) do ready[#ready + 1] = { t, v } end
end
function Promise:reject(v) self.state, self.value = 2, v for _, t in ipairs(self.waiting or {}) do ready[#ready + 1] = { t, nil } end end
local function await(p) if p.state == 0 then coroutine.yield('await', p) end if p.state == 2 then error(p.value, 0) end return p.value end

local function drain() while #ready > 0 do local r = table.remove(ready, 1) resume(r[1], r[2]) end end
--- Fa passare il tempo.
function W.run(ms)
    local limit = W.now + ms
    drain()
    while true do
        table.sort(sleeping, function(a, b) return a.at < b.at end)
        local s = sleeping[1]
        if not s or s.at > limit then break end
        table.remove(sleeping, 1)
        W.now = math.max(W.now, s.at)
        if not s.t.state.env._DEAD then resume(s.t) end
        drain()
    end
    W.now = limit
end

-- ------------------------------------------------------------------ eventi
local function deliver(side, pid, name, src, args)
    for _, e in ipairs(W.order) do
        local env = side == 'server' and W.res[e].server or side == 'client' and (W.res[e].clients or {})[pid]
        if env then for _, h in ipairs({ table.unpack(env._HANDLERS[name] or {}) }) do
            if src == '' or env._NET[name] or h.net then
                local copy = {}
                local from = current
                for i = 1, args.n do copy[i] = pack(args[i]) end
                spawn(env, from.env and from.env._NAME, src, h.f, table.unpack(copy, 1, args.n))
            end
        end end
    end
end
local function netKnown(side, pid, name)
    for _, r in pairs(W.res) do local env = side == 'server' and r.server or side == 'client' and (r.clients or {})[pid] if env and env._NET[name] then return true end end
end

-- ------------------------------------------------------------------ state bag
local function setBag(bag, key, value)
    W.bags[bag] = W.bags[bag] or {}
    W.bags[bag][key] = pack(value)
    for _, e in ipairs(W.order) do
        for _, env in ipairs({ W.res[e].server or false, table.unpack(W.res[e].clientList or {}) }) do
            if env then for _, h in ipairs(env._BAG) do
                if (not h.key or h.key == '' or h.key == key) and (not h.bag or h.bag == '' or h.bag == bag) then spawn(env, nil, nil, h.f, bag, key, pack(value), 0, true) end
            end end
        end
    end
end
W.setBag = setBag
local function state(bag) return { state = setmetatable({}, { __index = function(_, k) if k == 'set' then return function(_, key, v) setBag(bag, key, v) end end return pack((W.bags[bag] or {})[k]) end, __newindex = function(_, k, v) setBag(bag, k, v) end }) } end

-- ------------------------------------------------------------------ ambiente di una risorsa
for line in io.lines(W_DIR .. '/native.txt') do
    local side, name, args, ret = line:match('^(%a)|([%w_]+)|(.-)|(.-)$')
    W.natives[side == 's' and 'server' or 'client'][name] = { args = args, ret = ret }
end
local OK = { n = { number = true, boolean = true }, s = { string = true }, b = { boolean = true, number = true } }
local DEFAULT = { n = 0, s = '', b = false }
W.returns = {} -- valori di ritorno decisi dalla prova: W.returns.GetPlayerPed = function(side, pid, ...) end
local function native(side, pid, name)
    local d = W.natives[side][name]
    if not d then return nil end
    return function(...)
        local a = table.pack(...)
        -- un vettore vale x, y, z
        local flat, n = {}, 0
        for i = 1, a.n do if isvec(a[i]) and name ~= 'x' then for k = 1, a[i].n do n = n + 1 flat[n] = a[i][AX[k]] end else n = n + 1 flat[n] = a[i] end end
        if n > #d.args then error(('%s: %d parametri invece di %d'):format(name, n, #d.args), 2) end
        for i = 1, n do
            local want, got = d.args:sub(i, i), realtype(flat[i])
            if OK[want] and got ~= 'nil' and not OK[want][got] and not (want == 's' and got == 'number') then error(('%s: parametro %d e\' %s'):format(name, i, got), 2) end
            if got == 'nil' and (want == 'n' or want == 's') then error(('%s: parametro %d manca'):format(name, i), 2) end
        end
        W.called[name] = (W.called[name] or 0) + 1
        if W.returns[name] then return W.returns[name](side, pid, ...) end
        local o = {}
        for c in d.ret:gmatch('.') do if c ~= 'v' then o[#o + 1] = c == 't' and vec(3, 0, 0, 0) or DEFAULT[c] end end
        return table.unpack(o)
    end
end

local function joaat(s)
    local h = 0
    for i = 1, #s do h = (h + s:lower():byte(i)) & 0xffffffff h = (h + (h << 10)) & 0xffffffff h = h ~ (h >> 6) end
    h = (h + (h << 3)) & 0xffffffff h = h ~ (h >> 11) h = (h + (h << 15)) & 0xffffffff
    return h >= 0x80000000 and h - 0x100000000 or h
end
W.joaat = joaat
local Entities = W.entities
function W.entity(coords, model) local e = 100 + #Entities * 1 Entities[#Entities + 1] = e W['e' .. e] = { c = coords, m = model, b = 0, plate = 'NEXO 1' } return e end

local function provided(name) if W.res[name] then return W.res[name] end for _, r in pairs(W.res) do if r.provides[name] then return r end end end
W.provided = provided

local function newEnv(side, res, pid)
    local env = { _NAME = res.name, _PID = pid, _SIDE = side, _HANDLERS = {}, _NET = {}, _BAG = {}, _EXPORTS = {} }
    for _, k in ipairs({ 'pairs', 'ipairs', 'tostring', 'tonumber', 'table', 'string', 'math', 'pcall', 'xpcall', 'error', 'assert', 'select', 'next', 'setmetatable', 'getmetatable', 'rawget', 'rawset', 'rawequal', 'utf8', 'coroutine' }) do env[k] = _G[k] end
    env._G, env.type, env.json, env.joaat, env.GetHashKey = env, vtype, json, joaat, joaat
    env.os = { time = function() return 1766600000 + W.now // 1000 end, date = os.date, clock = os.clock }
    env.debug = { traceback = debug.traceback }
    env.load = function(text, name, mode, e) return load(text, name, mode, e or env) end
    env.print = function(...) local t = table.pack(...) for i = 1, t.n do t[i] = tostring(t[i]) end W.log[#W.log + 1] = table.concat(t, ' ') if W.verbose then print('   ' .. W.log[#W.log]) end end
    env.vector2 = function(...) return vec(2, ...) end
    env.vector3 = function(...) return vec(3, ...) end
    env.vector4 = function(...) return vec(4, ...) end
    env.vec3, env.vec4 = env.vector3, env.vector4
    env.Wait = function(ms) coroutine.yield('wait', ms or 0) end
    env.CreateThread = function(f) sleeping[#sleeping + 1] = { at = W.now, t = { co = coroutine.create(f), state = { env = env } } } end
    env.SetTimeout = function(ms, f) sleeping[#sleeping + 1] = { at = W.now + ms, t = { co = coroutine.create(f), state = { env = env } } } end
    env.promise = { new = function() return setmetatable({ state = 0 }, Promise) end }
    env.Citizen = { Await = await, Wait = env.Wait, CreateThread = env.CreateThread, SetTimeout = env.SetTimeout }
    env.AddEventHandler = function(n, f) env._HANDLERS[n] = env._HANDLERS[n] or {} table.insert(env._HANDLERS[n], { f = f }) return { name = n, f = f } end
    env.RegisterNetEvent = function(n, f) env._NET[n] = true if f then env.AddEventHandler(n, f) end end
    env.RegisterServerEvent = env.RegisterNetEvent
    env.RemoveEventHandler = function(d) for i, h in ipairs(env._HANDLERS[d.name] or {}) do if h.f == d.f then table.remove(env._HANDLERS[d.name], i) end end end
    env.TriggerEvent = function(n, ...) deliver(side, pid, n, '', packAll(...)) end
    env.IsDuplicityVersion = function() return side == 'server' end
    env.GetCurrentResourceName = function() return res.name end
    env.GetInvokingResource = function() return current.invoker end
    env.GetGameTimer = function() return W.now end
    env.GetConvar = function(n, d) return W.convars[n] ~= nil and tostring(W.convars[n]) or d end
    env.GetConvarInt = function(n, d) return math.tointeger(tonumber(W.convars[n])) or d end
    env.SetConvar = function(n, v) W.convars[n] = v end
    env.SetConvarReplicated = env.SetConvar
    env.GetResourceState = function(n) return provided(n) and 'started' or 'missing' end
    env.GetResourceMetadata = function(n, k) local r = provided(n) return r and r.meta[k] end
    env.LoadResourceFile = function(n, f)
        local r = provided(n)
        local h = r and r.path and io.open(r.path .. '/' .. f, 'rb') or r and r.files and r.files[f]
        if type(h) == 'string' then return h end
        if not h then return nil end
        local t = h:read('a') h:close() return t
    end
    env.RegisterCommand = function(n, f, r) W.commands = W.commands or {} W.commands[side .. (pid or '') .. ':' .. n] = { env = env, f = f } end
    env.AddStateBagChangeHandler = function(k, b, f) table.insert(env._BAG, { key = k, bag = b, f = f }) return #env._BAG end
    env.Player = function(id) return state('player:' .. id) end
    env.Entity = function(e) return state('entity:' .. e) end
    env.GlobalState = state('global').state
    env.GetStateBagValue = function(b, k) return pack((W.bags[b] or {})[k]) end
    -- exports('nome', f) dichiara; exports.risorsa:nome(...) chiama
    env.exports = setmetatable({}, {
        __call = function(_, n, f) env._EXPORTS[n] = f end,
        __index = function(_, name)
            return setmetatable({ _RES = name }, { __index = function(_, fn)
                return function(me, ...)
                    assert(type(me) == 'table' and rawget(me, '_RES') == name, 'exports.' .. name .. '.' .. fn .. ' va chiamato con i due punti')
                    local r = provided(name)
                    local target = r and (side == 'server' and r.server or (r.clients or {})[pid])
                    -- Come il vero FiveM: la funzione si cerca con un evento, quindi puo' rispondere anche un'altra risorsa.
                    if side == 'server' and not (target and target._EXPORTS[fn]) then
                        for _, o in pairs(W.res) do
                            for _, h in ipairs(o.server and o.server._HANDLERS['__cfx_export_' .. name .. '_' .. fn] or {}) do
                                local got
                                h.f(function(x) got = x end)
                                if got then return W.enter(o.server, got, ...) end
                            end
                        end
                    end
                    if not target then error(('No such export %s in resource %s'):format(fn, name), 0) end
                    local f = target._EXPORTS[fn]
                    if not f then error(('No such export %s in resource %s'):format(fn, name), 0) end
                    return W.enter(target, f, ...)
                end
            end })
        end,
    })
    if side == 'server' then
        env.TriggerClientEvent = function(n, to, ...)
            local args = packAll(...)
            W.sent[#W.sent + 1] = { n, tonumber(to), args }
            for _, c in ipairs(W.clients) do if tonumber(to) == -1 or tonumber(to) == c then deliver('client', c, n, 65535, args) end end
        end
        env.GetPlayers = function() local o = {} for i, c in ipairs(W.clients) do o[i] = tostring(c) end return o end
        env.GetPlayerIdentifiers = function(id) return { 'license:lic' .. id } end
    else
        env.TriggerServerEvent = function(n, ...) local a = packAll(...) if not netKnown('server', nil, n) then W.unheard = W.unheard or {} W.unheard[n] = true end deliver('server', nil, n, pid, a) end
        env.LocalPlayer = state('player:' .. pid)
    end
    setmetatable(env, { __index = function(_, k) return native(side, pid, k) end })
    return env
end

-- ------------------------------------------------------------------ risorse
local function runFile(env, res, file)
    local r, f = res, file
    local from, inner = file:match('^@([^/]+)/(.+)$')
    if from then r, f = assert(provided(from), 'manca ' .. from), inner end
    local text = r.files and r.files[f]
    if not text then local h = assert(io.open(r.path .. '/' .. f, 'rb'), ('manca il file %s di %s'):format(f, r.name)) text = h:read('a') h:close() end
    local run, err = load(text, '@' .. r.name .. '/' .. f, 't', env)
    if not run then error(err) end
    spawn(env, nil, nil, run)
end
local function manifest(res)
    local m = { shared = {}, server = {}, client = {} }
    local env = setmetatable({}, { __index = function(_, k)
        return function(v)
            local base = k:match('^(%a+)_scripts?$')
            if base and m[base] then for _, f in ipairs(type(v) == 'table' and v or { v }) do table.insert(m[base], f) end
            elseif k == 'provide' or k == 'provides' then for _, p in ipairs(type(v) == 'table' and v or { v }) do res.provides[p] = true end
            elseif k == 'dependency' or k == 'dependencies' then for _, d in ipairs(type(v) == 'table' and v or { v }) do assert(provided(d), res.name .. ' ha bisogno di ' .. d) end
            else res.meta[k] = v end
        end
    end })
    local text = res.files and res.files['fxmanifest.lua']
    if not text then local h = assert(io.open(res.path .. '/fxmanifest.lua')) text = h:read('a') h:close() end
    assert(load(text, '@fxmanifest', 't', env))()
    return m
end
local function startClient(res, pid)
    local env = newEnv('client', res, pid)
    res.clients = res.clients or {} res.clientList = res.clientList or {}
    res.clients[pid] = env
    table.insert(res.clientList, env)
    for _, f in ipairs(res.manifest.shared) do runFile(env, res, f) end
    for _, f in ipairs(res.manifest.client) do runFile(env, res, f) end
end
--- W.start('nome', percorso) oppure W.start('nome', nil, { ['fxmanifest.lua'] = ..., ['server.lua'] = ... })
function W.start(name, path, files)
    local res = { name = name, path = path, files = files, provides = {}, meta = {} }
    res.manifest = manifest(res)
    W.res[name] = res
    table.insert(W.order, name)
    if #res.manifest.server + #res.manifest.shared > 0 then
        res.server = newEnv('server', res)
        for _, f in ipairs(res.manifest.shared) do runFile(res.server, res, f) end
        for _, f in ipairs(res.manifest.server) do runFile(res.server, res, f) end
    end
    for _, c in ipairs(W.clients) do startClient(res, c) end
    deliver('server', nil, 'onResourceStart', '', packAll(name))
    return res
end
function W.stop(name)
    deliver('server', nil, 'onResourceStop', '', packAll(name))
    local r = W.res[name]
    if r.server then r.server._DEAD = true end
    for _, c in ipairs(r.clientList or {}) do c._DEAD = true end
    W.res[name] = nil
    for i, n in ipairs(W.order) do if n == name then table.remove(W.order, i) end end
end
function W.join(pid)
    table.insert(W.clients, pid)
    for _, n in ipairs(W.order) do startClient(W.res[n], pid) end
end
function W.leave(pid)
    deliver('server', nil, 'playerDropped', pid, packAll('uscito'))
    for _, h in pairs({}) do end
    for i, c in ipairs(W.clients) do if c == pid then table.remove(W.clients, i) end end
    for _, r in pairs(W.res) do if r.clients then for i, e in ipairs(r.clientList) do if e == r.clients[pid] then e._DEAD = true table.remove(r.clientList, i) end end r.clients[pid] = nil end end
end
--- Esegue codice dentro una risorsa e fa passare il tempo che serve.
function W.on(res, pid, f)
    local env = pid and W.res[res].clients[pid] or W.res[res].server
    local out
    spawn(env, nil, nil, function() out = table.pack(f(env)) end)
    for _ = 1, 40 do if out then break end W.run(250) end
    if not out then W.errors[#W.errors + 1] = 'la funzione di prova non ha mai finito' return end
    return table.unpack(out, 1, out.n)
end
function W.trigger(name, ...) deliver('server', nil, name, '', packAll(...)) end
function W.fromClient(pid, name, ...) deliver('server', nil, name, pid, packAll(...)) end
return W
