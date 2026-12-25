-- Traduzioni per gli script: shared_script '@es_extended/locale.lua', poi Locales['it'] = { chiave = 'testo %s' } e _U('chiave', valore).
Locales = Locales or {}

local function language()
    local own = type(Config) == 'table' and Config.Locale
    if own and Locales[own] then return own end
    local server = GetConvar('esx:locale', '')
    if server == '' then server = GetConvar('ench_lang', 'it'):lower():match('^%s*en') and 'en' or 'it' end
    if Locales[server] then return server end
    return Locales.en and 'en' or next(Locales)
end

function Translate(key, ...)
    local lang = language()
    local text = lang and Locales[lang][key] or Locales.en and Locales.en[key]
    if not text then return ('[%s]'):format(tostring(key)) end
    if select('#', ...) == 0 then return text end
    local ok, out = pcall(string.format, text, ...)
    return ok and out or text
end

function TranslateCap(key, ...) return (Translate(key, ...):gsub('^%l', string.upper)) end

_, _U = Translate, TranslateCap
