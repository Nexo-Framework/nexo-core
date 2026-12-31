-- ench_aggiorna con un FXServer in miniatura: fermare una risorsa ferma anche chi dipende da lei, e nessuno la riaccende da solo.
local n, bad = 0, 0
local function ok(c, che) n = n + 1; if not c then bad = bad + 1; print('NO   ' .. che) end end
local FILE = '../../server-data/resources/[nexo]/ench_aggiorna/server.lua'

local function mondo(opt)
    local M = { t = 0, files = {}, stato = {}, dip = {}, cmd = {}, avvisi = {}, ev = {}, comandi = {}, convar = {}, guasti = opt.guasti or {}, fili = {}, log = {} }
    M.nomi = { 'ench_aggiorna', 'ench_arena', 'ench_camera', 'ench_core', 'ench_gta1', 'ench_jobs', 'ench_nui', 'ench_radio', 'nexo_telefono', 'spenta' }
    for _, x in ipairs(M.nomi) do M.stato[x] = 'started' end
    M.stato.spenta = 'stopped'
    M.dip = { ench_arena = { 'ench_core' }, ench_camera = { 'ench_core' }, ench_gta1 = { 'ench_core', 'ench_camera' }, ench_jobs = { 'ench_core', 'ench_nui' }, ench_nui = { 'ench_core' }, nexo_telefono = { 'ench_core', 'ench_nui' }, spenta = { 'ench_core' } }
    local function ferma(x)
        if M.stato[x] ~= 'started' then return end
        for y, d in pairs(M.dip) do for _, z in ipairs(d) do if z == x then ferma(y) end end end
        M.stato[x] = 'stopped'
    end
    local function avvia(x)
        if not M.stato[x] or M.stato[x] == 'started' then return end
        for _, z in ipairs(M.dip[x] or {}) do avvia(z); if M.stato[z] ~= 'started' then return end end
        if not M.guasti[x] then M.stato[x] = 'started' end
    end
    local E = setmetatable({}, { __index = _G }); M.E = E
    E.os = setmetatable({ time = function() return 1000 + M.t // 1000 end }, { __index = os })
    E.print = function(s) M.log[#M.log + 1] = s end
    E.GetCurrentResourceName = function() return 'ench_aggiorna' end
    E.GetConvar = function(k, d) return M.convar[k] or d end
    E.GetConvarInt = function(k, d) return opt.auto or 0 end
    E.SetConvar = function(k, v) M.convar[k] = v end
    E.json = { encode = function(t) local o = {} for k, v in pairs(t) do o[#o + 1] = k .. '=' .. tostring(v) end table.sort(o) return table.concat(o, ';') end }
    E.LoadResourceFile = function(_, f) return M.files[f] end
    E.SaveResourceFile = function(_, f, s) M.files[f] = s return true end
    E.GetResourceState = function(x) return M.stato[x] or 'missing' end
    E.GetNumResources = function() return #M.nomi end
    E.GetResourceByFindIndex = function(i) return M.nomi[i + 1] end
    E.GetPlayers = function() return opt.giocatori or { '1' } end
    E.GetPlayerName = function(i) return 'G' .. i end
    E.GetGameTimer = function() return M.t end
    E.IsPlayerAceAllowed = function(i) return i == '1' end
    E.TriggerClientEvent = function(_, id, s) M.avvisi[#M.avvisi + 1] = tostring(id) .. ' ' .. s end
    E.AddEventHandler = function(k, f) M.ev[k] = f end
    E.RegisterNetEvent = function() M.rete = true end
    E.RegisterCommand = function(k, f, chiuso) M.comandi[k] = f; M.chiuso = chiuso end
    E.Wait = function(ms) coroutine.yield(ms or 0) end
    E.CreateThread = function(f) M.fili[#M.fili + 1] = { co = coroutine.create(f), a = M.t } end
    E.ExecuteCommand = function(c)
        M.cmd[#M.cmd + 1] = c
        local v, x = c:match('^(%S+)%s*(%S*)$')
        if v == 'stop' then ferma(x) elseif v == 'start' then avvia(x) elseif v == 'refresh' and opt.nuova then M.nomi[#M.nomi + 1] = opt.nuova; M.stato[opt.nuova] = M.stato[opt.nuova] or 'stopped' end
    end
    M.battito = true
    function M.corri(ms)
        local fine = M.t + ms
        while M.t < fine do
            if M.battito and M.t % 5000 == 0 then M.files['coda/stato.txt'] = ('ora=%d\npronto=%s\nordine=ench_aggiorna,ench_core,ench_nui,ench_arena,ench_camera,ench_gta1,ench_radio,ench_jobs,nexo_telefono\n'):format(E.os.time(), opt.pronto or '1') end
            local r = M.files['coda/richiesta.txt']
            if opt.risposta and r and r:match('^%d+%-%d+$') then M.files['coda/richiesta.txt'] = '-'; M.files['coda/esito.txt'] = 'id=' .. r .. '\n' .. opt.risposta .. '\nfine=1\n' end
            for i = #M.fili, 1, -1 do
                local f = M.fili[i]
                if M.t >= f.a then
                    local bene, w = coroutine.resume(f.co)
                    if not bene then error(w) end
                    if coroutine.status(f.co) == 'dead' then table.remove(M.fili, i) else f.a = M.t + w end
                end
            end
            M.t = M.t + 50
        end
    end
    function M.ha(testo) for _, a in ipairs(M.avvisi) do if a:find(testo, 1, true) then return a end end end
    function M.tutte() for x, s in pairs(M.stato) do if x ~= 'spenta' and s ~= 'started' then return false end end return M.stato.spenta == 'stopped' end
    assert(loadfile(FILE, 't', E))()
    M.corri(100)
    return M
end
local function conta(M, c) local k = 0 for _, x in ipairs(M.cmd) do if x == c then k = k + 1 end end return k end

local M = mondo({ risposta = 'esito=ok\ncambiate=ench_core,ench_nui\nnuove=\nordine=ench_core,ench_nui\nriavvio=' })
ok(not M.rete and M.chiuso, 'nessun evento di rete e comando riservato')
ok(M.ha('1 ') and M.ha('Aggiornamento pronto'), 'avvisa chi gestisce il server')
M.ev['ench_aggiorna:applica'](1); M.corri(15000)
ok(M.tutte(), 'base riavviata: tutto cio\' che era acceso e\' riacceso, il resto resta spento')
ok(conta(M, 'refresh') == 1 and conta(M, 'stop ench_core') == 1 and conta(M, 'stop ench_radio') == 0 and conta(M, 'stop ench_aggiorna') == 0, 'si ferma solo cio\' che serve')
ok(M.ha('Aggiornamento fatto: ench_core, ench_nui') and M.convar.ench_aggiorna_stato:find('ok=true') and M.convar.ench_aggiorna_stato:find('busy=false'), 'esito a chi ha chiesto e nel pannello')
local i1, i2 for i, c in ipairs(M.cmd) do if c == 'start ench_core' then i1 = i elseif c == 'start ench_nui' then i2 = i end end
ok(i1 and i2 and i1 < i2, 'ordine di server.cfg')

M = mondo({ risposta = 'esito=ok\ncambiate=ench_arena,ench_aggiorna,ench_loading\nnuove=ench_nuova\nordine=ench_core,ench_nuova\nriavvio=server.cfg', nuova = 'ench_nuova', giocatori = { '1', '2' } })
M.ev['ench_aggiorna:applica'](1); M.corri(5000)
ok(M.ha('2 ') and conta(M, 'stop ench_arena') == 0, 'con altri giocatori: prima l\'avviso, poi il riavvio')
M.corri(12000)
ok(conta(M, 'stop ench_core') == 0 and conta(M, 'stop ench_aggiorna') == 0 and conta(M, 'start ench_nuova') == 1 and M.tutte(), 'solo la modalita\' cambiata, e la risorsa nuova parte')
ok(M.ha('Le modifiche a server.cfg valgono dal prossimo riavvio completo'), 'dice cosa aspetta il riavvio completo')

M = mondo({ risposta = 'esito=errore\ntesto=file in uso' }); M.ev['ench_aggiorna:applica'](1); M.corri(5000)
ok(#M.cmd == 0 and M.ha('file in uso') and M.tutte(), 'copia fallita: niente riavvii')
M = mondo({}); M.ev['ench_aggiorna:applica'](1); M.ev['ench_aggiorna:applica'](1); M.corri(130000)
ok(#M.cmd == 0 and M.ha('già un riavvio') and M.ha('Nessuna risposta') and M.files['coda/richiesta.txt'] == '-', 'nessuna risposta: richiesta ritirata')
M = mondo({}); M.battito = false; M.corri(60000); M.ev['ench_aggiorna:applica'](1); M.corri(1000)
ok(M.ha('Chi copia i file è spento') and M.convar.ench_aggiorna_stato:find('alive=false'), 'chi copia i file e\' spento')
M = mondo({ pronto = '0' }); M.ev['ench_aggiorna:riavvia'](1, 'ench_camera'); M.corri(5000)
ok(M.tutte() and conta(M, 'start ench_gta1') == 1, 'riavvio singolo: riparte anche chi ne dipende')
M.comandi.aggiorna(0, { 'ench_core' }); M.corri(15000); ok(M.tutte() and conta(M, 'stop ench_core') == 1, 'comando nella finestra del server')
M.comandi.aggiorna(3, { 'ench_core' }); M.comandi.aggiorna(0, { 'spenta' }); M.ev['ench_aggiorna:riavvia'](1, 'ench_aggiorna'); M.corri(5000); ok(conta(M, 'stop ench_core') == 1 and conta(M, 'start spenta') == 0, 'comando solo dalla finestra, mai su risorse spente o su se stessa')
M = mondo({ guasti = { ench_gta1 = true } }); M.ev['ench_aggiorna:riavvia'](1, 'ench_core'); M.corri(12000)
ok(M.ha('non sono ripartite: ench_gta1') and M.stato.ench_arena == 'started', 'una che non riparte viene detta, le altre partono')

-- da solo
M = mondo({ auto = 1, risposta = 'esito=ok\ncambiate=ench_core,ench_aggiorna\nnuove=\nordine=ench_core\nriavvio=ench_loading, ench_aggiorna' }); M.corri(5000)
ok(M.ha('tra 10 secondi') and conta(M, 'stop ench_core') == 0, 'si applica da solo, prima avvisa'); M.corri(20000)
ok(M.tutte() and conta(M, 'stop ench_core') == 1 and M.ha('Aggiornamento fatto: ench_core.') and M.convar.ench_aggiorna_stato:find('renew=true') and not M.ha('F10 >'), 'applicato una volta sola; chiede a ench_nui di rinnovare questa risorsa')
M = mondo({ auto = 1, risposta = 'esito=errore\ntesto=modelli 3D' }); M.corri(60000)
local k = 0 for _, a in ipairs(M.avvisi) do if a:find('modelli 3D', 1, true) then k = k + 1 end end
ok(k == 1 and #M.cmd == 0, 'se non riesce lo dice una volta e non insiste')
M = mondo({ pronto = '0', auto = 1 }); local ora = tostring(M.E.os.time())
M.files['coda/riavvia.txt'] = ora .. '\r\nnexo_telefono\r\nspenta\r\nench_aggiorna\r\nx;quit\r\n'; M.corri(25000)
ok(conta(M, 'stop nexo_telefono') == 1 and conta(M, 'start nexo_telefono') == 1 and M.tutte() and M.files['coda/riavvia.txt'] == '-' and M.ha('Aggiornate: nexo_telefono.'), 'modulo a parte ricaricato su richiesta, il resto ignorato')
M.files['coda/riavvia.txt'] = '5\nnexo_telefono'; M.corri(25000); M.files['coda/riavvia.txt'] = 'nexo_telefono'; M.corri(25000)
ok(conta(M, 'stop nexo_telefono') == 1, 'richiesta vecchia o senza ora ignorata')
M.stato.nexo_telefono = 'stopped'; M.files['coda/riavvia.txt'] = tostring(M.E.os.time()) .. '\nnexo_telefono'; M.corri(25000); ok(M.tutte(), 'modulo acceso in moduli.cfg ma fermo: parte')
print(('aggiorna: %d/%d prove'):format(n - bad, n))
os.exit(bad == 0)
