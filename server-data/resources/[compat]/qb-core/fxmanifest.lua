fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'qb-core'
author 'NEXO'
description 'Ponte: fa funzionare su NEXO gli script scritti per QBCore. Codice nostro, non e\' QBCore'
-- Il numero dichiara a quale versione di QBCore assomigliano le funzioni: altri script lo controllano.
version '1.3.0'

shared_scripts { '@ench_bridge/lib/shared.lua', 'shared/locale.lua', 'shared/comune.lua', 'shared/veicoli.lua' }
server_scripts { 'server/giocatore.lua', 'server/main.lua' }
client_scripts { '@ench_bridge/lib/client.lua', 'client/main.lua', 'client/gioco.lua' }

files { 'shared/locale.lua' }

dependency 'ench_bridge'
