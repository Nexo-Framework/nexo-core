fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'nexo_mappa'
author 'NEXO'
description 'Mappa interattiva sul tablet (tasto M): satellite o disegnata, luoghi di ogni modalita\', codici postali, zone di emergenza'
version '1.0.0'

-- Pagina costruita da web/mappa con "npm.cmd run build:mappa".
ui_page 'ui/index.html'
files { 'ui/index.html', 'ui/*.png', 'ui/assets/*', 'ui/foto/*' }

shared_script 'config.lua'
client_script 'client.lua'
server_scripts { 'luoghi.lua', 'server.lua' }

dependencies { 'ench_core', 'ench_nui' }
