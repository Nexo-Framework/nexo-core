@echo off
setlocal
title NEXO Legacy
cd /d "%~dp0"
set "EN="
findstr /R /I /C:"^setr* *ench_lang *.en" "server-data\server.cfg" >nul 2>nul && set "EN=1"
rem Ogni avvio rifa i collegamenti sul Desktop con l'icona NEXO (Avvia server NEXO e NEXO Legacy - FiveM).
if exist "prepara_server.ps1" powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0prepara_server.ps1" -Tranquillo
if not exist "server\FXServer.exe" (
  if defined EN (
    echo server\FXServer.exe is missing
    echo Download server.7z from https://docs.fivem.net/docs/server-download/ - choose FiveM/RedM, Windows, Recommended
    echo and extract EVERYTHING into the "server" folder next to this file.
  ) else (
    echo Manca server\FXServer.exe
    echo Scarica server.7z da https://docs.fivem.net/docs/server-download/ - scegli FiveM/RedM, Windows, Recommended
    echo e scompatta TUTTO il contenuto nella cartella "server" qui accanto.
  )
  pause
  exit /b 1
)
if not exist "server-data\secrets.cfg" (
  copy "server-data\secrets.cfg.example" "server-data\secrets.cfg" >nul
  if defined EN (echo I created server-data\secrets.cfg: write your key between the quotes, save, close and start again.) else echo Ho creato server-data\secrets.cfg: scrivi la chiave tra le virgolette, salva, chiudi e riavvia.
  notepad "server-data\secrets.cfg"
  exit /b 1
)
findstr /C:"METTI_QUI_LA_CHIAVE" "server-data\secrets.cfg" >nul 2>nul
if not errorlevel 1 (
  if defined EN (
    echo The key in server-data\secrets.cfg has not been set yet:
    echo replace METTI_QUI_LA_CHIAVE with your key from https://portal.cfx.re, save, close and start again.
  ) else (
    echo La chiave in server-data\secrets.cfg non e' ancora stata messa:
    echo sostituisci METTI_QUI_LA_CHIAVE con la tua chiave di https://portal.cfx.re, salva, chiudi e riavvia.
  )
  notepad "server-data\secrets.cfg"
  exit /b 1
)
call "%~dp0backup.bat" auto
cd server-data
"..\server\FXServer.exe" +exec server.cfg
pause
