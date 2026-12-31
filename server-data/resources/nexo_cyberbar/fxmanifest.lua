fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'nexo_cyberbar'
author 'NEXO'
description 'Cyber Bar NEXO 6: lavoro cyber, bancone drink e frigo dei dipendenti'
version '1.1.0'

shared_scripts {
    'config.lua',
}

client_scripts {
    'client.lua',
}

server_scripts {
    'server.lua',
}

-- Bancone delle bevande: pagina costruita da web/bancone con "npm.cmd run build:bancone".
ui_page 'ui/index.html'
files { 'ui/index.html', 'ui/assets/*' }

dependencies {
    'ench_nui',
    'ench_core',
    'nexo_target',
}
