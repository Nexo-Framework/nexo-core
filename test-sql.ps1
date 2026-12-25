# Prova del database con un MariaDB vero su Windows (equivalente di NEXO_SQL=1 test/run.sh su Linux).
# Usa MariaDB e Python portatili in .tools\ (vedi docs/TESTING.md): se la porta non e' gia' in ascolto,
# avvia un mariadbd temporaneo con i dati in %TEMP%\nexo_mariadb_data e lo ferma alla fine.
# Non tocca nessun database esistente: sql.py ricrea solo "nexo_prova".
# Uso:  powershell -ExecutionPolicy Bypass -File test-sql.ps1 [-Port 3307] [-Lua <exe>] [-Python <exe>] [-MariaDb <cartella>]
param(
    [int]$Port = 3307,
    [string]$Lua,
    [string]$Python,
    [string]$MariaDb
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Set-Location -LiteralPath $root

function Find-Lua {
    if ($Lua) {
        if (Test-Path -LiteralPath $Lua) { return (Resolve-Path -LiteralPath $Lua).Path }
        throw "Lua non trovato in $Lua"
    }
    foreach ($name in @('lua54.exe', 'lua5.4.exe', 'lua.exe')) {
        $local = Join-Path $root ".tools\lua54\$name"
        if (Test-Path -LiteralPath $local) { return $local }
    }
    foreach ($name in @('lua5.4', 'lua54', 'lua')) {
        $cmd = Get-Command $name -ErrorAction SilentlyContinue
        if ($cmd) { return $cmd.Source }
    }
    throw 'Lua 5.4 non trovato: metti lua54.exe in .tools\lua54\ (vedi docs/TESTING.md)'
}

function Test-Port([int]$p) {
    return ((Get-NetTCPConnection -LocalPort $p -State Listen -ErrorAction SilentlyContinue | Measure-Object).Count -gt 0)
}

$luaExe = Find-Lua
if ($Python) {
    $pythonExe = (Resolve-Path -LiteralPath $Python).Path
} else {
    $pythonExe = Join-Path $root '.tools\python\python.exe'
}
if (-not (Test-Path -LiteralPath $pythonExe)) { throw "Python non trovato in $pythonExe (vedi docs/TESTING.md)" }
if ($MariaDb) {
    $mariaDir = (Resolve-Path -LiteralPath $MariaDb).Path
} else {
    $mariaDir = Join-Path $root '.tools\mariadb'
}
$mariadbd = Join-Path $mariaDir 'bin\mariadbd.exe'
$installDb = Join-Path $mariaDir 'bin\mariadb-install-db.exe'
if (-not (Test-Path -LiteralPath $mariadbd) -or -not (Test-Path -LiteralPath $installDb)) {
    throw "MariaDB non trovato in $mariaDir (vedi docs/TESTING.md)"
}

& $pythonExe -c 'import pymysql' 2>$null
if ($LASTEXITCODE -ne 0) { throw "pymysql non trovato in $pythonExe (vedi docs/TESTING.md)" }

$mariaProc = $null
$pyProc = $null
$relay = Join-Path $env:TEMP 'nexo_sql_relay'
$exitCode = 1
try {
    if (-not (Test-Port $Port)) {
        $data = Join-Path $env:TEMP 'nexo_mariadb_data'
        $ini = Join-Path $data 'my.ini'
        if (-not (Test-Path -LiteralPath (Join-Path $data 'mysql'))) {
            if (Test-Path -LiteralPath $data) { Remove-Item -LiteralPath $data -Recurse -Force }
            $initOut = Join-Path $env:TEMP 'nexo_mariadb_init.txt'
            & $installDb '-d' $data '-P' "$Port" *> $initOut
            if ($LASTEXITCODE -ne 0) { throw "mariadb-install-db fallito (exit $LASTEXITCODE): $initOut" }
        }
        $mariaOut = Join-Path $env:TEMP 'nexo_mariadb_out.log'
        $mariaErr = Join-Path $env:TEMP 'nexo_mariadb_err.log'
        $argLine = '--defaults-file="' + $ini + '" --skip-grant-tables --console'
        $mariaProc = Start-Process -FilePath $mariadbd -ArgumentList $argLine -RedirectStandardOutput $mariaOut -RedirectStandardError $mariaErr -PassThru -WindowStyle Hidden
        for ($i = 0; $i -lt 75 -and -not (Test-Port $Port); $i++) { Start-Sleep -Milliseconds 200 }
        if (-not (Test-Port $Port)) { throw "MariaDB non risponde sulla porta $Port (vedi $mariaErr)" }
    }

    if (Test-Path -LiteralPath $relay) { Remove-Item -LiteralPath $relay -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $relay | Out-Null
    $env:NEXO_SQL = '1'
    $env:NEXO_SQL_DIR = $relay
    $env:NEXO_SQL_HOST = '127.0.0.1'
    $env:NEXO_SQL_PORT = "$Port"
    $env:NEXO_SQL_USER = 'root'
    $env:NEXO_SQL_PASSWORD = ''

    $sqlPy = Join-Path $root 'test\lua\sql.py'
    $pyOut = Join-Path $env:TEMP 'nexo_sql_py_out.log'
    $pyErr = Join-Path $env:TEMP 'nexo_sql_py_err.log'
    $pyArgLine = '"' + $sqlPy + '" --dir "' + $relay + '"'
    $pyProc = Start-Process -FilePath $pythonExe -ArgumentList $pyArgLine -RedirectStandardOutput $pyOut -RedirectStandardError $pyErr -PassThru -WindowStyle Hidden
    $ready = Join-Path $relay 'ready'
    for ($i = 0; $i -lt 150 -and -not (Test-Path -LiteralPath $ready) -and -not $pyProc.HasExited; $i++) { Start-Sleep -Milliseconds 100 }
    if (-not (Test-Path -LiteralPath $ready)) {
        $detail = ''
        if ((Test-Path -LiteralPath $pyErr) -and (Get-Item -LiteralPath $pyErr).Length -gt 0) { $detail = (Get-Content -LiteralPath $pyErr -Raw).Trim() }
        throw "sql.py non parte: $detail"
    }

    Push-Location -LiteralPath (Join-Path $root 'test\lua')
    try {
        & $luaExe 'prova.lua'
        $exitCode = $LASTEXITCODE
    } finally {
        Pop-Location
    }
} finally {
    if ($pyProc) {
        $stop = Join-Path $relay 'stop'
        try { [System.IO.File]::WriteAllText($stop, "stop`n") } catch { }
        if (-not $pyProc.WaitForExit(3000)) { Stop-Process -Id $pyProc.Id -Force -ErrorAction SilentlyContinue }
    }
    if ($mariaProc -and -not $mariaProc.HasExited) {
        Stop-Process -Id $mariaProc.Id -Force -ErrorAction SilentlyContinue
        try { $mariaProc.WaitForExit(5000) | Out-Null } catch { }
    }
    foreach ($n in @('NEXO_SQL', 'NEXO_SQL_DIR', 'NEXO_SQL_HOST', 'NEXO_SQL_PORT', 'NEXO_SQL_USER', 'NEXO_SQL_PASSWORD')) {
        Remove-Item -Path "Env:$n" -ErrorAction SilentlyContinue
    }
    if (Test-Path -LiteralPath $relay) { Remove-Item -LiteralPath $relay -Recurse -Force -ErrorAction SilentlyContinue }
}

if ($exitCode -eq 0) {
    Write-Host ''
    Write-Host 'Prova SQL (MariaDB) superata.'
} else {
    Write-Host ''
    Write-Host "Prova SQL (MariaDB) FALLITA (exit $exitCode)."
}
exit $exitCode
