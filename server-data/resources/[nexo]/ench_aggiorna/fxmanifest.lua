fx_version 'cerulean'
game 'gta5'
lua54 'yes'

name 'ench_aggiorna'
author 'NEXO'
description 'Applica gli aggiornamenti e riavvia le risorse a server acceso: F10 > Risorse, o "aggiorna" nella finestra del server'
version '0.2.0-beta.1'

-- Senza dipendenze: deve restare in piedi mentre ench_core si riavvia. Solo lato server.
server_script 'server.lua'
