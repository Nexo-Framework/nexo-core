-- Ordine di partenza: file, inventario, database, poi i giocatori gia' in citta' (dopo un restart).
local ready = false

CreateThread(function()
    math.randomseed(os.time())
    NX.loadGroups()
    NX.loadItems()
    NX.chooseInventory()
    NX.readForeignDefs()
    -- oxmysql e l'inventario possono partire qualche istante dopo di noi.
    for _ = 1, 20 do
        if GetConvar('mysql_connection_string', '') == '' or GetResourceState('oxmysql') == 'started' then break end
        if GetResourceState('oxmysql') == 'missing' then break end
        Wait(250)
    end
    if not NX.dbStart() then NX.log(NX.t('senza database: vanno solo gli script che non usano MySQL', 'no database: only scripts that do not use MySQL will work')) end
    NX.startLoops()
    ready = true
    TriggerEvent('ench_bridge:ready')
    local jobs = 0
    for _ in pairs(Jobs) do jobs = jobs + 1 end
    NX.log((NX.t('pronto: %d lavori, inventario %s', 'ready: %d jobs, inventory %s')):format(jobs, NX.inventoryName()))
    for _, id in ipairs(Core:GetPlayers() or {}) do NX.load(id) end
end)

AddEventHandler('onResourceStart', function(r)
    if ready and r == NX.inventoryName() then SetTimeout(3000, NX.readForeignDefs) end
end)

AddEventHandler('onResourceStop', function(r)
    if r ~= GetCurrentResourceName() then return end
    for _, p in pairs(Players) do if p._ready then NX.save(p, true) end end
    SetConvarReplicated('ench_inventory_active', 'nexo')
end)

exports('Ready', function() return ready end)
