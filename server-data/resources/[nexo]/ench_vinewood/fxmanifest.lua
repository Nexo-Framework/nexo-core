fx_version 'cerulean'
game 'gta5'

name 'ench_vinewood'
author 'NEXO (base e modelli: Ricky-VinewoodSign di R1CKY6, GPL-3.0)'
description 'Insegna Vinewood: testo, colore, immagini o video. Si cambia da F10 > Insegna. Licenza GPL-3.0, separata dal resto del server.'
version '0.2.0-beta.1'

-- Risorsa facoltativa e aperta: licenza e provenienza dei modelli sono in LICENSE e LEGGIMI.md.
-- EN: optional open resource, GPL-3.0: see LICENSE and LEGGIMI.md.
lua54 'yes'

shared_script 'regole.lua'
client_script 'client.lua'
server_script 'server.lua'

files {
    'dui.html',
    'media/*',
    'stream/**/*.ytyp',
}

data_file 'DLC_ITYP_REQUEST' 'stream/**/*.ytyp'
