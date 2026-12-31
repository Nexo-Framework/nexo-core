-- Tiene i valori dell'insegna (KVP: gli aggiornamenti del server non li toccano) e li manda a tutti.
local CHIAVE, PAUSA = 'insegna', 500
local ultimo = {}

local function leggi()
    local salvato = GetResourceKvpString(CHIAVE)
    local ok, dati = pcall(json.decode, salvato or '')
    return ok and Regole.pulisci(dati) or Regole.base()
end
local valori = leggi()

-- Stesso controllo di Perms.Has(id, "server"): proprietario oppure staff con il permesso.
local function permesso(id)
    if IsPlayerAceAllowed(tostring(id), 'ench.admin') then return true end
    local elenco = Player(id).state.adminperms
    if type(elenco) ~= 'string' then return false end
    if elenco == '*' then return true end
    for voce in elenco:gmatch('[^,]+') do if voce == 'server' then return true end end
    return false
end

RegisterNetEvent('ench_vinewood:server:hello', function()
    TriggerClientEvent('ench_vinewood:client:sign', source, json.encode(valori))
end)

RegisterNetEvent('ench_vinewood:server:save', function(testo)
    local id = source
    local function esito(ok, messaggio) TriggerClientEvent('ench_vinewood:client:saved', id, ok, messaggio) end
    if not permesso(id) then return esito(false, 'Permesso negato') end
    local ora = GetGameTimer()
    if ultimo[id] and ora - ultimo[id] < PAUSA then return esito(false, 'Aspetta un istante e riprova') end
    ultimo[id] = ora
    if type(testo) ~= 'string' or #testo > 4096 then return esito(false, 'Valori non validi') end
    local ok, dati = pcall(json.decode, testo)
    local puliti, perche = Regole.pulisci(ok and dati or nil)
    if not puliti then return esito(false, perche) end
    valori = puliti
    SetResourceKvp(CHIAVE, json.encode(valori))
    TriggerClientEvent('ench_vinewood:client:sign', -1, json.encode(valori))
    esito(true, 'Insegna aggiornata per tutti')
    print(('[ench_vinewood] %s ha cambiato l\'insegna: "%s" (%s)'):format(GetPlayerName(id), valori.text, valori.mode))
end)

AddEventHandler('playerDropped', function() ultimo[source] = nil end)
