#!/bin/sh
# Prove della logica del server (Linux, servono Mono, dotnet SDK e lua5.4).
set -e
cd "$(dirname "$0")"; mkdir -p out
dotnet build sim/stub -c Release -v q --nologo -o out >/dev/null
dotnet build sim/exe -c Release -v q --nologo -o out | grep -E "error" || true
mono out/Sim.exe "../server-data/resources/[nexo]" "$@"
(cd lua; lua5.4 manifest.lua; lua5.4 aggiorna.lua; lua5.4 moduli.lua; lua5.4 prova.lua) # ponti ESX, QBCore, Qbox e inventari; con NEXO_SQL=1 anche il database (vedi lua/prova_sql.lua)
cd logic; dotnet run -c Release -v q -- "../../server-data/resources/[nexo]/ench_jobs/config/lavori.cfg"
