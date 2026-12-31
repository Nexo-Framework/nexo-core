# Prove del progetto su Windows, come test/run.sh:
#   1. logica pura (test/logic, .NET 10)
#   2. simulatore del server (test/sim, .NET Framework 4.5.2: su Windows gira diretto, senza Mono)
#   3. ponti ESX/QBCore/Qbox e inventari (test/lua, serve Lua 5.4)
# Uso:  powershell -ExecutionPolicy Bypass -File test.ps1 [-SkipLogic] [-SkipSim] [-SkipLua] [-Lua <exe>] [-SimArgs <...>]
# I test SQL (MariaDB vero) restano solo su Linux/WSL: vedi docs/TESTING.md.
param(
    [switch]$SkipLogic,
    [switch]$SkipSim,
    [switch]$SkipLua,
    [string]$Lua,                  # percorso di lua 5.4 (default: .tools/lua54/lua54.exe, poi PATH)
    [Parameter(ValueFromRemainingArguments = $true)][string[]]$SimArgs
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Set-Location -LiteralPath $root

function Find-Dotnet {
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $local = Join-Path $env:USERPROFILE '.dotnet\dotnet.exe'
    if (Test-Path -LiteralPath $local) { return $local }
    throw "dotnet non trovato: installa il .NET SDK (vedi docs/DEV_SETUP.md)"
}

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
    return $null
}

function Invoke-Checked([string]$exe, [string[]]$arguments, [string]$what) {
    & $exe @arguments
    if ($LASTEXITCODE -ne 0) { throw "$what fallito (exit $LASTEXITCODE)" }
}

$dotnet = Find-Dotnet
$failures = New-Object System.Collections.Generic.List[string]

# --- 1. logica pura: src/Logic/*.cs compilato su .NET 10
if (-not $SkipLogic) {
    Write-Host '== logica (test/logic) =='
    Push-Location -LiteralPath (Join-Path $root 'test\logic')
    try {
        $cfg = Join-Path $root 'server-data\resources\[nexo]\ench_jobs\config\lavori.cfg'
        Invoke-Checked $dotnet @('run', '-c', 'Release', '-v', 'q', '--', $cfg) 'test/logic'
    } catch { $failures.Add("logic: $($_.Exception.Message)") } finally { Pop-Location }
}

# --- 2. simulatore del server: stub CitizenFX + DLL vere da server-data/resources/[nexo]
if (-not $SkipSim) {
    Write-Host '== simulatore (test/sim) =='
    $out = Join-Path $root 'test\out'
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    try {
        Invoke-Checked $dotnet @('build', (Join-Path $root 'test\sim\stub'), '-c', 'Release', '-v', 'q', '--nologo', '-o', $out) 'stub'
        Invoke-Checked $dotnet @('build', (Join-Path $root 'test\sim\exe'), '-c', 'Release', '-v', 'q', '--nologo', '-o', $out) 'sim'
        $sim = Join-Path $out 'Sim.exe'
        $res = Join-Path $root 'server-data\resources\[nexo]'
        $a = @($res) + $SimArgs
        if ($IsWindows -or $env:OS -eq 'Windows_NT') {
            Invoke-Checked $sim $a 'simulatore'
        } else {
            Invoke-Checked 'mono' (@($sim) + $a) 'simulatore'
        }
    } catch { $failures.Add("sim: $($_.Exception.Message)") }
}

# --- 3. ponti Lua: FiveM finto in Lua 5.4
if (-not $SkipLua) {
    Write-Host '== ponti Lua (test/lua) =='
    $luaExe = Find-Lua
    if (-not $luaExe) {
        $msg = 'Lua 5.4 non trovato: metti lua54.exe in .tools\lua54\ (vedi docs/TESTING.md) oppure usa -SkipLua'
        Write-Host "SALTATO: $msg"
        $failures.Add("lua: $msg")
    } else {
        Push-Location -LiteralPath (Join-Path $root 'test\lua')
        try {
            foreach ($p in 'aggiorna.lua', 'moduli.lua', 'prova.lua') { Invoke-Checked $luaExe @($p) $p }
        } catch { $failures.Add("lua: $($_.Exception.Message)") } finally { Pop-Location }
    }
}

if ($failures.Count -gt 0) {
    Write-Host ''
    Write-Host 'FALLITO:'
    foreach ($f in $failures) { Write-Host " - $f" }
    exit 1
}
Write-Host ''
Write-Host 'Tutte le prove eseguite sono passate.'
