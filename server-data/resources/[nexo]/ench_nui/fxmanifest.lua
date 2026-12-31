fx_version 'cerulean'
game 'gta5'

name 'ench_nui'
author 'NEXO'
description 'Interfaccia unica: HUD, modalita, personaggi, inventario, telefono, chat, admin'
version '0.2.0-beta.1'

client_script 'dist/ench_nui.Client.net.dll'
server_script 'dist/ench_nui.Server.net.dll'

dependency 'ench_core'

ui_page 'ui/index.html'

files {
    'data/pausa.json',
    'data/banners/*.jpg',
    'oggetti/*',
    'ui/index.html',
    'ui/assets/*',
    'ui/screen/index.html',
    'ui/screen/assets/*',
}

-- Su Legacy va acceso a mano (su Enhanced e' gia' attivo): le callback rispondono solo alla nostra pagina.
nui_callback_strict_mode 'true'
