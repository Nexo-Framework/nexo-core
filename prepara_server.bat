@echo off
setlocal
title NEXO Core Legacy - preparazione
cd /d "%~dp0"
where powershell >nul 2>nul
if errorlevel 1 (
  echo PowerShell non trovato: questo server richiede Windows 10 o 11. EN: PowerShell not found, Windows 10 or 11 is required.
  pause
  exit /b 1
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0prepara_server.ps1"
echo.
pause
