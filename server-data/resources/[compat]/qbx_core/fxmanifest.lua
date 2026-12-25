fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'qbx_core'
author 'NEXO'
description 'Ponte: fa funzionare su NEXO gli script scritti per Qbox. Codice nostro, non e\' Qbox'
-- Il numero dichiara a quale versione di Qbox assomigliano le funzioni: altri script lo controllano.
version '1.24.0'

shared_scripts { '@ench_bridge/lib/shared.lua', 'comune.lua' }
server_script 'server/main.lua'
client_scripts { '@ench_bridge/lib/client.lua', 'client/main.lua' }

files { 'modules/lib.lua', 'modules/playerdata.lua' }

-- Usa le schede giocatore di qb-core: cosi' uno script Qbox e uno QBCore vedono sempre gli stessi dati.
dependencies { 'ench_bridge', 'qb-core' }
