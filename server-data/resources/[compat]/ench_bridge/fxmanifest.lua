fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'ench_bridge'
author 'NEXO'
description 'Compatibilita con gli script scritti per ESX, QBCore e Qbox e con gli inventari di altri'
version '0.1.0-beta.1'

server_scripts {
    'lib/shared.lua',
    'server/dati.lua',
    'server/gruppi.lua',
    'server/giocatori.lua',
    'server/inventari.lua',
    'server/database.lua',
    'server/veicoli.lua',
    'server/avvio.lua',
}

-- es_extended, qb-core e qbx_core li caricano con @ench_bridge/lib/...
files { 'lib/client.lua', 'lib/shared.lua' }

dependency 'ench_core'
