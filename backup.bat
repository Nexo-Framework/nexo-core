@echo off
rem Copia configurazione, moduli e dati dei giocatori in backups\ (non resources\[terzi]: pesa e non cambia). Con doppio clic o a ogni avvio del server.
rem ATTENZIONE: la copia contiene anche secrets.cfg, quindi non va condivisa.
setlocal
cd /d "%~dp0"
set "EN="
findstr /R /I /C:"^setr* *ench_lang *.en" "server-data\server.cfg" >nul 2>nul && set "EN=1"
set "BENE=Backup fatto"
set "MALE=Backup NON riuscito"
if defined EN set "BENE=Backup done"
if defined EN set "MALE=Backup FAILED"
for /f %%i in ('powershell -NoProfile -Command "Get-Date -Format yyyy-MM-dd_HH-mm-ss"') do set "QUANDO=%%i"
robocopy "server-data" "backups\%QUANDO%" /E /XD cache crashes logs "[terzi]" /R:1 /W:1 /NFL /NDL /NJH /NJS /NP >nul
if errorlevel 8 (echo %MALE%) else (echo %BENE%: backups\%QUANDO%)
rem Tiene i 15 piu' recenti fra quelli con la data nel nome; le altre cartelle (copie fatte a mano) non si toccano
for /f "skip=15 delims=" %%d in ('dir /b /ad /o-n "backups\20??-??-??_??-??-??" 2^>nul') do rd /s /q "backups\%%d"
if not "%~1"=="auto" pause
