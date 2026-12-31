fx_version 'cerulean'
game 'gta5'

name 'ench_loading'
author 'NEXO'
description 'Schermata di caricamento (Svelte 5)'
version '0.2.0-beta.1'

loadscreen 'ui/index.html'
loadscreen_cursor 'yes'
-- La schermata si chiude da sola quando il gioco ha finito di caricare: niente "Loading game" lasciato sopra il gioco.
-- EN: the loading screen closes by itself once the game has finished loading (no "Loading game" label left on screen).

files {
    'ui/index.html',
    'ui/config.js',
    'ui/assets/*',
}
