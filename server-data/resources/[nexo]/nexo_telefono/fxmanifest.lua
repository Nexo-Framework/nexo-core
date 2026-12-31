fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'nexo_telefono'
author 'NEXO'
description 'Il telefono di Nexo tenuto davvero in mano dal personaggio, visibile anche agli altri'
version '1.4.0'

shared_script 'config.lua'
client_scripts {
    'client/geometria.lua',
    'client/stile.lua',
    'client/mano.lua',
    'client/schermo.lua',
    'client/visuale.lua',
    'client/pollice.lua',
    'client/main.lua',
    'client/altri.lua',
}
server_script 'server.lua'

files {
    'stream/nexo_telefono.ytyp',
}
data_file 'DLC_ITYP_REQUEST' 'stream/nexo_telefono.ytyp'

dependencies {
    'ench_core',
    'ench_nui',
}

-- Asset escrow cripta tutti i Lua tranne questi: chi compra puo' cambiare le impostazioni.
escrow_ignore {
    'config.lua',
}
