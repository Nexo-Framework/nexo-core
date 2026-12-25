-- shared_script '@es_extended/imports.lua': mette a disposizione la variabile ESX, tenendo aggiornati i dati del giocatore.
ESX = exports.es_extended:getSharedObject()

if not IsDuplicityVersion() then
    if GetCurrentResourceName() ~= 'es_extended' then
        AddEventHandler('esx:setPlayerData', function(key, value) if GetInvokingResource() == 'es_extended' then ESX.PlayerData[key] = value end end)
        RegisterNetEvent('esx:playerLoaded', function(data)
            for k, v in pairs(data) do ESX.PlayerData[k] = v end
            ESX.PlayerLoaded = true
        end)
        RegisterNetEvent('esx:onPlayerLogout', function() ESX.PlayerLoaded, ESX.PlayerData = false, {} end)
    end
    function ESX.SecureNetEvent(name, f)
        RegisterNetEvent(name, function(...) if source ~= '' then f(...) end end)
    end
else
    ESX.Player = function(src) return exports.es_extended:Player(src) end
    ESX.ExtendedPlayers = ESX.GetExtendedPlayers
end

-- ESX.require come nel modulo di ESX: carica un file Lua della propria risorsa una volta sola.
local loaded = {}
function ESX.require(name)
    if loaded[name] ~= nil then return loaded[name] end
    local res, path = name:match('^@([^/]+)/(.+)$')
    path = (path or name):gsub('%.', '/') .. '.lua'
    local text = LoadResourceFile(res or GetCurrentResourceName(), path)
    if not text then error((GetConvar('ench_lang', 'it'):lower():match('^%s*en') and 'module "%s" not found' or 'modulo "%s" non trovato'):format(name), 2) end
    local value = assert(load(text, '@' .. path))()
    loaded[name] = value == nil and true or value
    return loaded[name]
end
