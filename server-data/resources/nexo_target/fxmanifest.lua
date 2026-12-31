fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'nexo_target'
author 'NEXO'
description 'Nexo Target: pallino sui punti interattivi, selezione con lo sguardo e scheda con il tasto'
version '1.1.0'

ui_page 'ui/index.html'
files {
    'ui/index.html',
    'ui/assets/*',
    'img/*.png',
}

client_scripts {
    'config.lua',
    'client.lua',
}
