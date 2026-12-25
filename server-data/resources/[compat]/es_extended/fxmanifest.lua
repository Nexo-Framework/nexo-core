fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'es_extended'
author 'NEXO'
description 'Ponte: fa funzionare su NEXO gli script scritti per ESX. Codice nostro, non e\' ESX'
-- Il numero dichiara a quale versione di ESX assomigliano le funzioni: ox_inventory e altri lo controllano.
version '1.16.3'

shared_scripts { '@ench_bridge/lib/shared.lua', 'locale.lua', 'comune.lua' }
server_scripts { 'server/giocatore.lua', 'server/main.lua', 'server/mondo.lua' }
client_scripts { '@ench_bridge/lib/client.lua', 'client/main.lua', 'client/gioco.lua' }

files { 'imports.lua', 'locale.lua' }

dependency 'ench_bridge'
