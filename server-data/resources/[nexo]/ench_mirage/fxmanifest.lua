fx_version 'cerulean'
game 'gta5'

name 'ench_mirage'
author 'NEXO'
description 'Cambio della Mirage: automatico o manuale con frizione, 300 km/h, impennate'
version '1.0.0'

ui_page 'html/index.html'

files {
    'data/mirage.txt',
    'html/index.html',
    'html/style.css',
    'html/script.js',
    'html/*.woff2',
}

client_script 'dist/ench_mirage.Client.net.dll'
server_script 'dist/ench_mirage.Server.net.dll'

dependency 'ench_core'
