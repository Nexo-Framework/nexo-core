# Prova di carico del server (M10.5): compila il simulatore e lancia molti giocatori finti in Full RP.
# Uso:  powershell -ExecutionPolicy Bypass -File test/load.ps1 [-Players 40] [-Seconds 60]
param(
    [int]$Players = 40,
    [int]$Seconds = 60
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root

function Find-Dotnet {
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $local = Join-Path $env:USERPROFILE '.dotnet\dotnet.exe'
    if (Test-Path -LiteralPath $local) { return $local }
    throw "dotnet non trovato: installa il .NET SDK (vedi docs/DEV_SETUP.md)"
}

$dotnet = Find-Dotnet
$out = Join-Path $root 'test\out'
New-Item -ItemType Directory -Force -Path $out | Out-Null
& $dotnet build (Join-Path $root 'test\sim\stub') -c Release -v q --nologo -o $out
if ($LASTEXITCODE -ne 0) { throw "stub fallito (exit $LASTEXITCODE)" }
& $dotnet build (Join-Path $root 'test\sim\exe') -c Release -v q --nologo -o $out
if ($LASTEXITCODE -ne 0) { throw "sim fallito (exit $LASTEXITCODE)" }
$sim = Join-Path $out 'Sim.exe'
$res = Join-Path $root 'server-data\resources\[nexo]'
if ($IsWindows -or $env:OS -eq 'Windows_NT') {
    & $sim $res load $Players $Seconds
} else {
    & mono $sim $res load $Players $Seconds
}
exit $LASTEXITCODE
