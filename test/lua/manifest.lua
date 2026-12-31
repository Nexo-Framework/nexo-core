-- Ogni fxmanifest.lua si deve leggere come fa FiveM e i file che nomina devono esserci; gli altri .lua si devono almeno compilare.
local base = '../../server-data/resources/'
local prove, no = 0, 0
local function ok(c, che) prove = prove + 1; if not c then no = no + 1; print('NO   ' .. tostring(che)) end end
local function elenco(nome)
    local p, t = io.popen('find "' .. base .. '" -name "' .. nome .. '" | sort'), {}
    for r in p:lines() do t[#t + 1] = r end
    p:close(); return t
end
local function esiste(f) local h = io.open(f, 'rb'); if h then h:close() end; return h ~= nil end

local FILE = { client_script = 1, server_script = 1, shared_script = 1, file = 1, ui_page = 1, loadscreen = 1 }
for _, m in ipairs(elenco('fxmanifest.lua')) do
    local cartella, visti = m:match('^(.*/)'), {}
    -- Come in FiveM: ogni nome sconosciuto e' una voce del manifest, chiamata con un testo o una tabella (ed eventualmente un secondo valore).
    local env = setmetatable({}, { __index = function(_, voce)
        return function(v)
            visti[voce] = true
            for _, x in ipairs(type(v) == 'table' and v or { v }) do
                local uno = FILE[voce] or FILE[voce:gsub('s$', '')]
                if uno and type(x) == 'string' and not x:find('[*@]') and not x:find('://', 1, true) then ok(esiste(cartella .. x), m .. ': manca ' .. x) end
            end
            return function() end
        end
    end })
    local f, err = loadfile(m, 't', env)
    ok(f, err)
    if f then
        local bene, e = pcall(f)
        ok(bene, e); ok(visti.fx_version and visti.game or visti.games, m .. ': mancano fx_version o game')
    end
end
for _, f in ipairs(elenco('*.lua')) do
    if not f:find('fxmanifest.lua', 1, true) then local c, e = loadfile(f); ok(c, e) end
end
print(('manifest: %d/%d prove'):format(prove - no, prove))
os.exit(no == 0)
