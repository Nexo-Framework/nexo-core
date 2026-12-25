-- Traduzioni per gli script QBCore: shared_script '@qb-core/shared/locale.lua', poi
--   Lang = Lang or Locale:new({ phrases = Traduzioni, warnOnMissing = true })   e   Lang:t('errore.soldi', { nome = 'x' })
Locale = {}
Locale.__index = Locale

local function flatten(into, phrases, prefix)
    for k, v in pairs(phrases or {}) do
        local key = prefix and (prefix .. '.' .. k) or tostring(k)
        if type(v) == 'table' then flatten(into, v, key) else into[key] = v end
    end
end

function Locale.new(_, o)
    o = o or {}
    local self = setmetatable({ phrases = {}, warnOnMissing = o.warnOnMissing ~= false, fallback = o.fallbackLang, currentLocale = o.locale }, Locale)
    flatten(self.phrases, o.phrases)
    return self
end
function Locale:extend(phrases, prefix) flatten(self.phrases, phrases, prefix) end
function Locale:replace(phrases) self.phrases = {} flatten(self.phrases, phrases) end
function Locale:clear() self.phrases = {} end
function Locale:has(key) return self.phrases[key] ~= nil end
function Locale:locale(l) if l then self.currentLocale = l end return self.currentLocale end
function Locale:delete(target, prefix)
    if type(target) == 'string' then self.phrases[target] = nil return end
    for k, v in pairs(target) do
        local key = prefix and (prefix .. '.' .. k) or k
        if type(v) == 'table' then self:delete(v, key) else self.phrases[key] = nil end
    end
end
function Locale:t(key, values)
    local text = self.phrases[key]
    if text == nil then
        if self.fallback then return self.fallback:t(key, values) end
        if self.warnOnMissing then print((GetConvar('ench_lang', 'it'):lower():match('^%s*en') and '^3missing translation "%s"^7' or '^3manca la traduzione "%s"^7'):format(tostring(key))) end
        return tostring(key)
    end
    return (tostring(text):gsub('%%{(.-)}', function(k) return values and values[k] ~= nil and tostring(values[k]) or '%{' .. k .. '}' end))
end
