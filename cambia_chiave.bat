@echo off
rem Cambia la chiave Cfx.re del server. EN: changes the server's Cfx.re key.
title NEXO Core Legacy - chiave
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0metti_chiave.ps1" -Cambia
pause
