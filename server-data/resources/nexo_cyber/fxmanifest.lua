fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'nexo_cyber'
author 'NEXO'
description 'Cyber Bar: ogni TV e ogni computer mostra una modalita\' ed e\' il suo ingresso'
version '1.5.1'

client_scripts {
    'schermi.lua',
    'moto.lua',
    'animati.lua',
    'client.lua',
}

-- Schermi e loghi Nexo 6 animati: pagina costruita da web/schermi con "npm.cmd run build:schermi".
files { 'ui/animati/index.html', 'ui/animati/nexo6.png', 'ui/animati/foto/*.jpg', 'ui/animati/assets/*.js', 'ui/animati/assets/*.css', 'ui/animati/assets/*.woff2' }

dependencies {
    'ench_nui',
    'patoche_cyberbar_map',
}
