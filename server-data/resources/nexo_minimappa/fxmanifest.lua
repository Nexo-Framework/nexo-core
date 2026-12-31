fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'nexo_minimappa'
author 'NEXO'
description 'Minimappa satellitare rotonda con radar, accesa modalita\' per modalita\''
version '2.0.0'

ui_page 'ui/index.html'
files {
    'ui/index.html',
    'ui/foto/*.webp',
}

client_scripts {
    'config.lua',
    'client.lua',
}
