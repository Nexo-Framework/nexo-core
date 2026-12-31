fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'nexo_sporgenza'
author 'NEXO'
description 'Sporgersi con Q ed E mentre si mira, riparo sul tasto sopra TAB'
version '1.1.0'

shared_script 'config.lua'
client_scripts {
    'client/telecamera.lua',
    'client/main.lua',
}
server_script 'server.lua'

dependency 'ench_core'

-- Asset escrow cripta tutti i Lua tranne questi: chi compra puo' cambiare le impostazioni.
escrow_ignore {
    'config.lua',
}
