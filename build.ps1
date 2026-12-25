# Ricompila tutto, come build.sh: tutti i progetti C# (src/*/*/*.csproj) e la NUI (web/).
# Uso:  powershell -ExecutionPolicy Bypass -File build.ps1 [-NoWeb] [-WebOnly] [-NoInstall]
# Serve il .NET SDK (dotnet) e, per la NUI, Node/npm. Spesso npm.ps1 e' bloccato
# dalla policy: lo script chiama sempre npm.cmd.
param(
    [switch]$NoWeb,      # salta la NUI
    [switch]$WebOnly,    # ricompila solo la NUI
    [switch]$NoInstall   # non lancia "npm ci" prima della build web
)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

function Find-Dotnet {
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $local = Join-Path $env:USERPROFILE '.dotnet\dotnet.exe'
    if (Test-Path -LiteralPath $local) { return $local }
    throw "dotnet non trovato: installa il .NET SDK (vedi docs/DEV_SETUP.md)"
}

function Find-Npm {
    $cmd = Get-Command npm.cmd -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    throw "npm.cmd non trovato: installa Node.js (vedi docs/DEV_SETUP.md)"
}

function Invoke-Checked([string]$exe, [string[]]$arguments, [string]$what) {
    & $exe @arguments
    if ($LASTEXITCODE -ne 0) { throw "$what fallito (exit $LASTEXITCODE)" }
}

# --- C#: ogni progetto scrive direttamente in server-data/resources/[nexo]/<risorsa>/dist/
if (-not $WebOnly) {
    $dotnet = Find-Dotnet
    $projects = Get-ChildItem -Path 'src' -Recurse -Filter '*.csproj' | Sort-Object FullName
    if ($projects.Count -eq 0) { throw "Nessun .csproj trovato in src/" }
    Write-Host "== C#: $($projects.Count) progetti =="
    foreach ($p in $projects) {
        $rel = $p.FullName.Substring($PSScriptRoot.Length + 1)
        Write-Host "-- $rel"
        Invoke-Checked $dotnet @('build', $p.FullName, '-c', 'Release', '-v', 'q', '--nologo') $rel
    }
}

# --- NUI: tre bundle (ench_nui/ui, ench_nui/ui/screen, ench_loading/ui)
if (-not $NoWeb) {
    $npm = Find-Npm
    Push-Location -LiteralPath (Join-Path $PSScriptRoot 'web')
    try {
        if (-not $NoInstall -and -not (Test-Path -LiteralPath 'node_modules')) {
            Write-Host '== npm ci =='
            Invoke-Checked $npm @('ci', '--no-fund', '--no-audit') 'npm ci'
        }
        Write-Host '== npm run build =='
        Invoke-Checked $npm @('run', 'build') 'npm run build'
    } finally { Pop-Location }
}

Write-Host 'Build completata.'
