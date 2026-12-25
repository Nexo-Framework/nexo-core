-- Prova del database con un MariaDB vero: usa (e svuota) solo il database "nexo_prova".
-- Linux: socket /run/mysqld/mysqld.sock e FIFO in /tmp (sql.py avviato qui).
-- Windows: niente FIFO, test-sql.ps1 avvia sql.py --dir e passa NEXO_SQL_DIR; sql.py ascolta su 127.0.0.1 (vedi docs/TESTING.md).
local win = package.config:sub(1, 1) == '\\'
local q, a, dir
local function sql(text, params) end
local function stop_sql() end
if win then
    dir = assert(os.getenv('NEXO_SQL_DIR'), 'NEXO_SQL_DIR mancante: usa test-sql.ps1 (vedi docs/TESTING.md)'):gsub('\\', '/')
    os.remove(dir .. '/stop')
    local n = 0
    local function wait_line(path, seconds)
        local t0 = os.clock()
        while os.clock() - t0 < seconds do
            local f = io.open(path, 'r')
            if f then
                local line = f:read('l')
                f:close()
                if line then return line end
            end
        end
    end
    function sql(text, params)
        local list = {}
        for i = 1, #(params or {}) do list[i] = params[i] end
        n = n + 1
        local f = assert(io.open(dir .. '/q.tmp', 'w'))
        f:write(W.json.encode({ sql = text, params = list }) .. '\n') f:close()
        local qf, moved = dir .. '/q_' .. n, false
        for _ = 1, 100 do
            if os.rename(dir .. '/q.tmp', qf) then moved = true break end
        end
        if not moved then error('sql.py: impossibile inviare la richiesta', 0) end
        local line = wait_line(dir .. '/a_' .. n, 60)
        if not line then error('sql.py non risponde', 0) end
        os.remove(dir .. '/a_' .. n)
        local r = W.json.decode(line)
        if not r.ok then error(r.err, 0) end
        return r.out
    end
    function stop_sql()
        local f = io.open(dir .. '/stop', 'w')
        if f then f:write('stop\n') f:close() end
    end
else
    os.execute('rm -f /tmp/nx_q /tmp/nx_a; mkfifo /tmp/nx_q /tmp/nx_a')
    os.execute('python3 ' .. W_DIR .. '/sql.py /tmp/nx_q /tmp/nx_a &')
    q, a = io.open('/tmp/nx_q', 'w'), io.open('/tmp/nx_a', 'r')
    function sql(text, params)
        local list = {}
        for i = 1, #(params or {}) do list[i] = params[i] end
        q:write(W.json.encode({ sql = text, params = list }) .. '\n') q:flush()
        local r = W.json.decode(a:read('l'))
        if not r.ok then error(r.err, 0) end
        return r.out
    end
    function stop_sql() q:close() a:close() end
end
local OXM = { ['fxmanifest.lua'] = manifest "server_script 's.lua'", ['s.lua'] = [[
    exports('query_async', function(s, p) Wait(5) return Sql(s, p) end)
]] }
print('Database MariaDB')
local function boot(saved)
    world({ mysql_connection_string = 'mysql://prova' }, function()
        W.start('oxmysql', nil, OXM)
        W.res.oxmysql.server.Sql = sql
        W.res.oxmysql.server.exports('query_async', function(s, p) W.res.oxmysql.server.Wait(5) return sql(s, p) end)
    end)
    W.run(5000)
    W.join(1)
    scripts()
end
sql("CREATE TABLE IF NOT EXISTS job_grades (id INT AUTO_INCREMENT PRIMARY KEY, job_name VARCHAR(50), grade INT NOT NULL, name VARCHAR(50) NOT NULL, label VARCHAR(50) NOT NULL, salary INT NOT NULL, skin_male LONGTEXT NOT NULL, skin_female LONGTEXT NOT NULL)")
sql("CREATE TABLE IF NOT EXISTS jobs (name VARCHAR(50) PRIMARY KEY, label VARCHAR(50), type VARCHAR(50) NOT NULL DEFAULT 'civ', whitelisted TINYINT NOT NULL DEFAULT 0)")
sql("INSERT INTO jobs (name, label) VALUES ('fornaio', 'Fornaio')")
sql("INSERT INTO job_grades (job_name, grade, name, label, salary, skin_male, skin_female) VALUES ('fornaio', 0, 'base', 'Garzone', 20, '{}', '{}'), ('fornaio', 1, 'boss', 'Capo', 90, '{}', '{}')")
boot()
check('database collegato', W.on('ench_bridge', nil, function(e) return e.exports.ench_bridge:HasDatabase() end))
check('lavoro messo da uno script nel database', W.on('negozio_esx', nil, function(e) return e.ESX.DoesJobExist('fornaio', 1) end))
check('i nostri lavori nel database', sql("SELECT COUNT(*) AS n FROM jobs WHERE name IN ('police','ambulance','unemployed')")[1].n, 3)
check('i nostri oggetti nel database', sql("SELECT label FROM items WHERE name = 'lockpick'")[1].label, 'Grimaldello')
W.on('ench_core', nil, function(e) e.Veh['ABC12345'] = {
    { plate = 'NXAAAAAA', model = 'asea', type = 'automobile', state = 'parked', garage = 'centro', color1 = 1, color2 = 2, fee = 0 },
    { plate = 'NXBBBBBB', model = 'sultan', type = 'automobile', state = 'impounded', garage = 'centro', color1 = 0, color2 = 0, fee = 500 },
} end)
enter(1, 'ABC12345', "Mario D'Angelo")
local ov = sql("SELECT owner, plate, stored, parking, pound FROM owned_vehicles WHERE owner = 'ABC12345' ORDER BY plate")
local pv = sql("SELECT citizenid, vehicle, plate, garage, state, depotprice FROM player_vehicles WHERE citizenid = 'ABC12345' ORDER BY plate")
check('veicoli NEXO nel database ESX/QB', { #ov, ov[1].plate, ov[1].stored, ov[1].parking, ov[2].plate, ov[2].stored, ov[2].pound, #pv, pv[1].vehicle, pv[1].plate, pv[2].state, pv[2].depotprice }, { 2, 'NXAAAAAA', 1, 'centro', 'NXBBBBBB', 0, '500', 2, 'asea', 'NXAAAAAA', 2, 500 })
W.on('ench_core', nil, function(e) e.Veh['ABC12345'] = {
    { plate = 'NXAAAAAA', model = 'asea', type = 'automobile', state = 'out', garage = 'centro', color1 = 1, color2 = 2, fee = 0 },
} end)
W.trigger('nexo:vehicleSummoned', 1, 'NXAAAAAA', 'asea') W.run(400)
check('veicoli: cambio di stato riscritto nelle tabelle', { sql("SELECT COUNT(*) AS n FROM owned_vehicles WHERE owner = 'ABC12345'")[1].n, sql("SELECT stored FROM owned_vehicles WHERE plate = 'NXAAAAAA'")[1].stored, sql("SELECT state FROM player_vehicles WHERE plate = 'NXAAAAAA'")[1].state, sql("SELECT COUNT(*) AS n FROM player_vehicles WHERE plate = 'NXBBBBBB'")[1].n }, { 1, 0, 0, 0 })
enter(1, 'ABC12345', "Mario D'Angelo")
W.on('negozio_esx', nil, function(e) local x = e.ESX.GetPlayerFromId(1) x.setJob('police', 1) x.addMoney(100) x.addAccountMoney('black_money', 30) x.addInventoryItem('pane', 2) end)
exit(1)
local u = sql("SELECT * FROM users WHERE identifier = 'ABC12345'")[1]
check('riga ESX', { u.job, u.job_grade, W.json.decode(u.accounts).money, W.json.decode(u.accounts).black_money, u.lastname, W.json.decode(u.inventory).pane }, { 'police', 1, 600, 30, "D'Angelo", 2 })
local p = sql("SELECT * FROM players WHERE citizenid = 'ABC12345'")[1]
check('riga QBCore', { W.json.decode(p.job).name, W.json.decode(p.money).cash, W.json.decode(p.charinfo).firstname, p.license }, { 'police', 600, 'Mario', 'license:lic1' })
-- uno script paga e cambia lavoro direttamente nel database mentre il giocatore e' fuori
sql([[UPDATE players SET money = '{"cash":600,"bank":7500,"crypto":0}' WHERE citizenid = 'ABC12345']])
sql("UPDATE users SET job = 'fornaio', job_grade = 1 WHERE identifier = 'ABC12345'")
enter(1, 'ABC12345')
check('cambi fatti nel database applicati', W.on('officina_qbx', nil, function(e) local d = e.X:GetPlayer(1).PlayerData return { d.money.bank, d.money.cash, d.job.name, d.job.isboss } end), { 7500, 600, 'fornaio', true })
exit(1) enter(1, 'ABC12345')
check('applicati una volta sola', W.on('officina_qbx', nil, function(e) return e.X:GetMoney(1, 'bank') end), 7500)
check('fuori gioco: anche il database', W.on('banca_qb', nil, function(e) return true end))
exit(1)
W.on('banca_qb', nil, function(e) e.F().GetOfflinePlayerByCitizenId('ABC12345').Functions.RemoveMoney('bank', 500) end) W.run(200)
check('multa a chi e\' fuori', W.json.decode(sql("SELECT accounts FROM users WHERE identifier = 'ABC12345'")[1].accounts).bank, 7000)
enter(1, 'ABC12345')
check('multa contata una volta', W.on('officina_qbx', nil, function(e) return e.X:GetMoney(1, 'bank') end), 7000)
W.trigger('nexo:characterDeleted', 'ZZZ00000') W.run(100)
clean('database')
-- secondo avvio: le tabelle ci sono gia'
boot() clean('secondo avvio')
check('nessun lavoro doppio', sql("SELECT COUNT(*) AS n FROM job_grades WHERE job_name = 'police' AND grade = 0")[1].n, 1)
stop_sql()
