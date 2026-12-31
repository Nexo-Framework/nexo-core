fx_version 'cerulean'
game 'gta5'

name 'ench_camera'
author 'NEXO'
description 'Visuali: prima persona con mirino, telecamera dell auto, visuale dall alto e i loro valori (F10 > Visuali)'
version '0.2.0-beta.1'

client_script 'dist/ench_camera.Client.net.dll'
server_script 'dist/ench_camera.Server.net.dll'

files { 'data/mirini.txt' }

dependency 'ench_core'
