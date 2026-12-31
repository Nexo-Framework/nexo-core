@echo off
setlocal
title NEXO Core Legacy
cd /d "%~dp0"
set "EN="
findstr /R /I /C:"^setr* *ench_lang *.en" "server-data\server.cfg" >nul 2>nul && set "EN=1"
rem Cartella incompleta: file aperto da dentro lo ZIP, oppure estratta solo una parte. EN: incomplete folder.
set "MANCA="
for %%f in ("server-data\server.cfg" "server-data\secrets.cfg.example" "server-data\resources\[nexo]\ench_core\fxmanifest.lua" "metti_chiave.ps1" "scarica_server.ps1" "backup.bat") do if not exist "%%~f" set "MANCA=%%~f"
if defined MANCA (
  echo.
  echo   NEXO NON PUO' PARTIRE DA QUI: in questa cartella ci sono solo alcuni file.
  echo   Sei in: "%~dp0"
  echo.
  echo   Cosa fare:
  echo   1. Chiudi questa finestra e trova lo ZIP completo di NEXO che hai scaricato.
  echo   2. Clic destro sullo ZIP, "Estrai tutto", in una cartella nuova.
  echo   3. Apri avvia_server.bat dalla cartella estratta, non da dentro lo ZIP.
  echo.
  echo   EN: NEXO cannot start from here, some files are missing. Right-click the full NEXO ZIP,
  echo   choose "Extract All" into a new folder and open avvia_server.bat from there, not inside the ZIP.
  echo.
  echo   Manca / Missing: "%MANCA%"
  echo.
  echo   Premi un tasto per chiudere. EN: press any key to close.
  pause >nul
  exit /b 1
)
rem Ogni avvio rifa i collegamenti sul Desktop con l'icona NEXO (Avvia Nexo Core Legacy e NEXO Core Legacy - FiveM).
if exist "prepara_server.ps1" powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0prepara_server.ps1" -Tranquillo
rem Server FiveM estratto accanto alla cartella di Nexo invece che dentro: lo sposta al posto giusto. EN: moves a FiveM server extracted next to this folder.
if not exist "server" if exist "..\server\FXServer.exe" if exist "..\server\citizen" (
  echo Sposto il server FiveM nella cartella giusta...
  move "..\server" "server" >nul 2>nul
  rem Cartella aperta in un'altra finestra: non si sposta, si copia. EN: folder in use, copy it instead.
  if not exist "server\FXServer.exe" xcopy "..\server" "server" /E /I /Q /Y >nul
)
rem Se manca il server FiveM lo scarica dal sito ufficiale; se non riesce spiega come farlo a mano. EN: downloads the FiveM server if missing.
if not exist "server\FXServer.exe" powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scarica_server.ps1"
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
  start "" "https://docs.fivem.net/docs/server-download/"
  pause
  exit /b 1
)
rem Se manca la chiave la chiede qui e la salva da solo, senza aprire file. EN: asks for the key if missing.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0metti_chiave.ps1"
if errorlevel 1 (
  if defined EN (echo The server did not start: the key is missing. Open this file again to retry.) else echo Il server non e' partito: manca la chiave. Riapri questo file per riprovare.
  pause
  exit /b 1
)
call "%~dp0backup.bat" auto
cd server-data
"..\server\FXServer.exe" +exec server.cfg
echo.
if defined EN (echo The server is stopped. If it says the key is not valid, open cambia_chiave.bat.) else echo Il server e' spento. Se dice che la chiave non e' valida, apri cambia_chiave.bat.
pause
