# Ambiente di sviluppo

Serve solo a chi modifica il codice C# o l'interfaccia. Per avviare il server basta il `README.md`.

| Strumento | A cosa serve | Note |
|---|---|---|
| .NET SDK 10 | compilare i progetti C# e le prove | https://dotnet.microsoft.com/download |
| Node.js 20 o più nuovo | compilare l'interfaccia in `web/` | https://nodejs.org |
| Lua 5.4 | prove dei ponti | `lua54.exe` in `.tools\lua54\`, nel PATH, oppure `test.ps1 -Lua <percorso>`; `-SkipLua` le salta |
| MariaDB e Python con PyMySQL | solo `test-sql.ps1` | in `.tools\mariadb` e `.tools\python`, oppure `-MariaDb` e `-Python` |

Dalla cartella del progetto:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1            # tutto; -NoWeb solo C#, -WebOnly solo interfaccia
powershell -ExecutionPolicy Bypass -File test.ps1             # logica, simulatore, ponti Lua
powershell -ExecutionPolicy Bypass -File test-sql.ps1         # ponti con MariaDB vero
powershell -ExecutionPolicy Bypass -File prepara_release.ps1  # zip della release
```

Su Linux: `sh build.sh` e `sh test/run.sh` (servono anche Mono e lua5.4).

Anteprima dell'interfaccia nel browser: `cd web`, poi `npm.cmd run dev` e http://localhost:5173.

| Problema | Rimedio |
|---|---|
| Windows blocca `npm.ps1` | usa `npm.cmd` |
| `dotnet non trovato` | gli script cercano nel PATH e in `%USERPROFILE%\.dotnet` |
| Il server si chiude con `Ctrl-C pressed` | è partito con l'input chiuso: usa una finestra normale |
