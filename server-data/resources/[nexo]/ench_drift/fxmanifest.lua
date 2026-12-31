fx_version 'cerulean'
game 'gta5'

name 'ench_drift'
author 'NEXO'
description 'Drift con punteggio'
version '0.2.0-beta.1'

ui_page 'html/index.html'

files {
    'data/cambio.txt',
    'html/index.html',
    'html/style.css',
    'html/script.js', 'html/olografico.js',
    'html/*.woff2',
}

client_script 'dist/ench_drift.Client.net.dll'
server_script 'dist/ench_drift.Server.net.dll'

dependency 'ench_core'
