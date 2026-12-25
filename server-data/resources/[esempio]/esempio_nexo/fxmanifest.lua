-- Risorsa di esempio di NEXO (M10.2): si attiva togliendo il cancelletto a "ensure esempio_nexo" in server.cfg.
-- Non tocca src/: usa solo export, avvisi e la RPC esterna descritti in FRAMEWORK.md e in docs/templates/.
fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'esempio_nexo'
author 'NEXO'
description 'Risorsa di esempio: export di ench_core, avvisi nexo:*, app del telefono con RPC esterna'
version '0.1.0-beta.1'

server_scripts { 'server/main.lua' }

dependency 'ench_core'
dependency 'ench_nui'
