-- Quale animazione usare per prendere, tenere e riporre il telefono. La sceglie il giocatore in nexo_telefono_anim;
-- senza quella risorsa resta quella di sempre.
Stile = {}

local ANIM = 'nexo_telefono_anim'
local BASE = { id = 'normale', prendi = 'cellphone_text_in', tieni = 'cellphone_text_read_base', riponi = 'cellphone_text_out', alza = 800, attacca = 150, riponiMs = 550 }
local scelta

local function valida(a) return type(a) == 'table' and a.prendi and a.tieni and a.riponi and a or nil end
local function leggi()
    if GetResourceState(ANIM) ~= 'started' then return nil end
    local ok, a = pcall(function() return exports[ANIM]:scelta() end)
    return ok and valida(a) or nil
end
CreateThread(function() Wait(1000) scelta = leggi() end)

--- A ogni apertura: il personaggio puo' essere cambiato (uomo o donna hanno clip diverse).
function Stile.rileggi()
    local nuova = leggi()
    if not nuova or not scelta or nuova.id ~= scelta.id or nuova.diz ~= scelta.diz then scelta = nuova end
end

--- Stile di adesso. semplice = in auto, o con la torcia a telefono chiuso (ench_nui riconosce solo la posa di sempre).
function Stile.adesso(semplice) return not semplice and scelta or BASE end

--- false = lo schermo non guarda il viso: le app vanno al centro.
function Stile.siLegge() return not scelta or scelta.leggi ~= false end

--- Chiamata: si vede il personaggio in terza persona, con lo schermo di lato.
function Stile.terza() return scelta ~= nil and scelta.terza == true end

function Stile.dizionario(stile) return stile.diz or 'cellphone@' end

--- Durate in millesimi: il gesto intero, quando compare il telefono, il ritorno in tasca.
function Stile.tempi(stile) return stile.prendiMs or BASE.alza, stile.manoMs or BASE.attacca, stile.riponiMs or BASE.riponiMs end

--- Anteprima da davanti, a telefono via: la fa nexo_telefono_anim. Restituisce quanto dura, nil se adesso non si puo'.
function Stile.anteprima(ms)
    local ok, quanto = pcall(function() return exports[ANIM]:presa(true, ms) end)
    return ok and quanto or nil
end
function Stile.fineAnteprima() pcall(function() exports[ANIM]:lascia() end) end

AddEventHandler(ANIM .. ':cambiata', function(a)
    scelta = valida(a)
    if Stile.cambiato then Stile.cambiato() end
end)
AddEventHandler('onClientResourceStop', function(nome) if nome == ANIM then scelta = nil end end)
AddEventHandler('onClientResourceStart', function(nome) if nome == ANIM then Wait(500) scelta = leggi() end end)
