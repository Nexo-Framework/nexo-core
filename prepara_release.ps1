# Crea la release pulita di NEXO (la stessa che scarica la ricetta txAdmin).
# Uso:  powershell -ExecutionPolicy Bypass -File prepara_release.ps1 [-SkipBuild] [-OutDir release]
# Output: <OutDir>\NEXO-<VERSION>\ e <OutDir>\NEXO-<VERSION>.zip (piu' il file .sha256).
# Non copia mai secrets.cfg, backups, cache, db, dati dei giocatori, server/ ne' strumenti di sviluppo.
param(
    [switch]$SkipBuild,
    [string]$OutDir = 'release'
)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

function Fail([string]$message) { throw $message }

if (-not (Test-Path -LiteralPath 'VERSION')) { Fail 'VERSION mancante' }
$version = (Get-Content -LiteralPath 'VERSION' -Raw -Encoding UTF8).Trim()
if ($version -notmatch '^[0-9A-Za-z._-]+$') { Fail "VERSION non valida: $version" }

$recipeFile = Join-Path $PSScriptRoot 'txadmin\recipe.yaml'
$recipeCfg = Join-Path $PSScriptRoot 'txadmin\server.cfg'
foreach ($f in @('txadmin\recipe.yaml', 'txadmin\server.cfg', 'docs\templates\RELEASE_README.md', 'server-data\server.cfg', 'server-data\sicurezza.cfg', 'server-data\compat.cfg', 'server-data\secrets.cfg.example')) {
    if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $f))) { Fail "File mancante: $f" }
}
$cfgText = Get-Content -LiteralPath $recipeCfg -Raw -Encoding UTF8
foreach ($needle in @('{{svLicense}}', '{{maxClients}}', '{{serverEndpoints}}', '{{addPrincipalsMaster}}')) {
    if ($cfgText -notmatch [regex]::Escape($needle)) { Fail "txadmin\server.cfg: manca il segnaposto $needle" }
}

if (-not $SkipBuild) {
    Write-Host '== build =='
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'build.ps1')
    if ($LASTEXITCODE -ne 0) { Fail "build.ps1 fallito (exit $LASTEXITCODE)" }
}

# Le mappe di altri autori non sono nel progetto: docs/MAPPE.md.
$resources = @('[nexo]', '[compat]', '[esempio]', 'nexo_target', 'nexo_regole_pvp', 'nexo_zone', 'nexo_mappa', 'nexo_minimappa', 'nexo_effetti', 'nexo_effetti_gara', 'nexo_livree', 'nexo_corpi', 'nexo_consumi', 'nexo_visuali', 'nexo_cyber', 'nexo_cyberbar', 'nexo_internetcafe', 'nexo_rbring')
foreach ($res in $resources) {
    if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot "server-data\resources\$res"))) { Fail "Risorsa mancante: $res" }
}
foreach ($f in @(
    'server-data\resources\[nexo]\ench_core\dist\ench_core.Server.net.dll',
    'server-data\resources\[nexo]\ench_core\dist\ench_core.Client.net.dll',
    'server-data\resources\[nexo]\ench_nui\dist\ench_nui.Server.net.dll',
    'server-data\resources\[nexo]\ench_nui\ui\index.html',
    'server-data\resources\[nexo]\ench_loading\ui\index.html')) {
    if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $f))) { Fail "File compilato mancante: $f (togli -SkipBuild o lancia build.ps1)" }
}

$outRoot = if ([System.IO.Path]::IsPathRooted($OutDir)) { $OutDir } else { Join-Path $PSScriptRoot $OutDir }
$stage = Join-Path $outRoot "NEXO-$version"
$zip = Join-Path $outRoot "NEXO-$version.zip"
$shaFile = "$zip.sha256"
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
if (Test-Path -LiteralPath $shaFile) { Remove-Item -LiteralPath $shaFile -Force }
New-Item -ItemType Directory -Path $stage -Force | Out-Null

$skipDirs = @('obj', 'bin', 'node_modules', '.git', 'cache', 'db', 'backups', '.tools')
$skipFiles = @('secrets.cfg', 'secrets.cfg.example', '.replxx_history', 'note_giocatori.csv', '*.log', '*.pdb', '*.tmp', 'backup-*.txt', '.DS_Store', 'Thumbs.db')

function Copy-CleanTree([string]$source, [string]$dest) {
    New-Item -ItemType Directory -Path $dest -Force | Out-Null
    foreach ($item in Get-ChildItem -LiteralPath $source -Force) {
        if ($item.PSIsContainer) {
            if ($skipDirs -contains $item.Name) { continue }
            Copy-CleanTree $item.FullName (Join-Path $dest $item.Name)
        } else {
            $copy = $true
            foreach ($pattern in $skipFiles) { if ($item.Name -like $pattern) { $copy = $false; break } }
            if ($copy) { Copy-Item -LiteralPath $item.FullName -Destination (Join-Path $dest $item.Name) -Force }
        }
    }
}

foreach ($f in @('server.cfg', 'sicurezza.cfg', 'compat.cfg', 'secrets.cfg.example')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "server-data\$f") -Destination (Join-Path $stage $f) -Force
}
# La mappa arenax5 e' in [terzi]: senza la risorsa la sua riga non serve.
$cfgStage = Join-Path $stage 'server.cfg'
[System.IO.File]::WriteAllLines($cfgStage, [string[]](Get-Content -LiteralPath $cfgStage -Encoding UTF8 | Where-Object { $_ -notmatch '^ensure arenax5' }), (New-Object System.Text.UTF8Encoding $false))
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'docs\templates\moduli.cfg') -Destination (Join-Path $stage 'moduli.cfg') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'docs\MAPPE.md') -Destination (Join-Path $stage 'MAPPE.md') -Force
foreach ($f in @('LICENSE', 'LICENZE_TERZI.md')) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot $f) -Destination (Join-Path $stage $f) -Force }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'VERSION') -Destination (Join-Path $stage 'VERSION') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'docs\templates\RELEASE_README.md') -Destination (Join-Path $stage 'LEGGIMI-RELEASE.md') -Force

$resDest = Join-Path $stage 'resources'
New-Item -ItemType Directory -Path $resDest -Force | Out-Null
foreach ($res in $resources) {
    Copy-CleanTree (Join-Path $PSScriptRoot "server-data\resources\$res") (Join-Path $resDest $res)
}

$required = @(
    'server.cfg', 'sicurezza.cfg', 'compat.cfg', 'moduli.cfg', 'secrets.cfg.example', 'LEGGIMI-RELEASE.md', 'VERSION',
    'resources\[nexo]\ench_core\dist\ench_core.Server.net.dll',
    'resources\[nexo]\ench_core\dist\ench_core.Client.net.dll',
    'resources\[nexo]\ench_nui\dist\ench_nui.Server.net.dll',
    'resources\[nexo]\ench_nui\ui\index.html',
    'resources\[nexo]\ench_loading\ui\index.html')
foreach ($f in $required) {
    if (-not (Test-Path -LiteralPath (Join-Path $stage $f))) { Fail "Release incompleta: manca $f" }
}
if ((Get-Content -LiteralPath (Join-Path $stage 'server.cfg') -Raw) -match 'sv_licenseKey') { Fail 'server.cfg nella release contiene sv_licenseKey: togli la chiave dal file versionato' }

$bad = @()
foreach ($item in Get-ChildItem -LiteralPath $stage -Recurse -Force) {
    $rel = $item.FullName.Substring($stage.Length + 1)
    if ($item.PSIsContainer) {
        if ($skipDirs -contains $item.Name) { $bad += $rel }
    } elseif ($item.Name -eq 'secrets.cfg' -or $item.Name -eq 'note_giocatori.csv' -or $item.Name -like 'backup-*.txt' -or $item.Name -like '*.log' -or $item.Name -like '*.pdb') {
        $bad += $rel
    }
}
if ($bad.Count -gt 0) { Fail ('File vietati nella release: ' + ($bad -join ', ')) }

# Zip scritto a mano con percorsi "/" (non "\" di ZipFile su Windows): txAdmin lo scompatta anche su Linux.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zipStream = [System.IO.File]::Open($zip, [System.IO.FileMode]::Create)
try {
    $archive = New-Object System.IO.Compression.ZipArchive -ArgumentList @($zipStream, [System.IO.Compression.ZipArchiveMode]::Create, $false)
    try {
        foreach ($file in Get-ChildItem -LiteralPath $stage -Recurse -File | Sort-Object FullName) {
            $rel = $file.FullName.Substring($stage.Length + 1).Replace('\', '/')
            $entry = $archive.CreateEntry($rel, [System.IO.Compression.CompressionLevel]::Optimal)
            $entryStream = $entry.Open()
            try {
                $inputStream = [System.IO.File]::OpenRead($file.FullName)
                try { $inputStream.CopyTo($entryStream) } finally { $inputStream.Dispose() }
            } finally { $entryStream.Dispose() }
        }
    } finally { $archive.Dispose() }
} finally { $zipStream.Dispose() }
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath $shaFile -Encoding ASCII -Value ("{0}  {1}" -f $hash, (Split-Path $zip -Leaf))

$recipe = Get-Content -LiteralPath $recipeFile -Raw -Encoding UTF8
if ($recipe -match 'Nexo-Framework/nexo-core') { Write-Host 'Nota: txadmin\recipe.yaml contiene ancora Nexo-Framework/nexo-core da sostituire con il repository GitHub pubblico.' }
if ($recipe -notmatch [regex]::Escape($version) -or $recipe -notmatch [regex]::Escape("NEXO-$version.zip")) {
    Write-Warning "txadmin\recipe.yaml non cita la versione ${version}: aggiorna version, URL e nome dello zip prima di pubblicare."
}

$files = Get-ChildItem -LiteralPath $stage -Recurse -File
$sizeMB = [Math]::Round((($files | Measure-Object Length -Sum).Sum) / 1MB, 2)
$zipMB = [Math]::Round((Get-Item -LiteralPath $zip).Length / 1MB, 2)
Write-Host "Release NEXO $version creata."
Write-Host "Cartella: $stage ($($files.Count) file, $sizeMB MB)"
Write-Host "Zip:      $zip ($zipMB MB)"
Write-Host "SHA256:   $hash"
