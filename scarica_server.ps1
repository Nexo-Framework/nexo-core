# Scarica il server FiveM (FiveM/RedM, Windows, Recommended) dalla pagina ufficiale di Cfx.re e lo mette in server\.
# Lo chiama avvia_server.bat quando manca server\FXServer.exe. Se qualcosa non riesce esce con 1 e restano i passi a mano.
# Non lo ridistribuiamo: ognuno lo scarica da Cfx.re. EN: downloads the FiveM server from the official Cfx.re page.
param([switch]$SenzaDomande)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$pagina = 'https://docs.fivem.net/docs/server-download/'
# Estrattore ufficiale di 7-Zip, versione fissa e controllata: il tar di Windows 10 non apre sempre i .7z.
$url7z = 'https://github.com/ip7z/7zip/releases/download/25.01/7zr.exe'
$sha7z = '27cbe3d5804ad09e90bbcaa916da0d5c3b0be9462d0e0fb6cb54be5ed9030875'
$server = Join-Path $PSScriptRoot 'server'
$tmp = Join-Path $PSScriptRoot 'server_download_tmp'
$cfg = Join-Path (Join-Path $PSScriptRoot 'server-data') 'server.cfg'
$inglese = [bool](Select-String -LiteralPath $cfg -Pattern '^\s*setr?\s+ench_lang\s+"?en' -ErrorAction SilentlyContinue)
function T([string]$it, [string]$en) { if ($inglese) { $en } else { $it } }

# Legge dalla pagina ufficiale l'indirizzo della versione Recommended per Windows (non Enhanced, non Latest).
function Trova-Server([string]$html) {
    $m = [regex]::Match($html, '"legacy"\s*:\s*\{\s*"recommended"\s*:\s*\{\s*"windows"\s*:\s*\[\s*(\{[^{}]*\})')
    if (-not $m.Success) { throw (T 'la pagina di Cfx.re e'' cambiata' 'the Cfx.re page has changed') }
    $voce = $m.Groups[1].Value | ConvertFrom-Json
    if ([string]$voce.downloadURL -notmatch '^https://cfx-downloads\.akamaized\.net/[\w./-]+/server\.7z$') { throw (T 'indirizzo del server non riconosciuto' 'unexpected server address') }
    return $voce
}
function Scarica([string]$url, [string]$file) {
    if (Get-Command curl.exe -ErrorAction SilentlyContinue) {
        & curl.exe -fL --retry 3 --connect-timeout 20 --progress-bar -o $file $url
        if ($LASTEXITCODE -ne 0) { throw (T "download non riuscito (curl $LASTEXITCODE)" "download failed (curl $LASTEXITCODE)") }
    } else {
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $file
    }
}
function Pulisci { if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue } }

if (Test-Path -LiteralPath (Join-Path $server 'FXServer.exe')) { exit 0 }
try {
    Write-Host ''
    Write-Host (T '  === SCARICO IL SERVER FIVEM ===' '  === DOWNLOADING THE FIVEM SERVER ===') -ForegroundColor Green
    Write-Host ''
    Write-Host (T '  Manca il programma del server. Lo scarico dal sito ufficiale di Cfx.re' '  The server program is missing. It will be downloaded from the official')
    Write-Host (T '  e lo metto al posto giusto: circa 45 MB, 200 MB una volta estratto.' '  Cfx.re website and put in the right place: about 45 MB, 200 MB extracted.')
    Write-Host (T '  Usandolo accetti le condizioni di Cfx.re: https://fivem.net/terms' '  By using it you accept the Cfx.re terms: https://fivem.net/terms')
    Write-Host ''
    if (-not $SenzaDomande) { [void](Read-Host (T '  Premi INVIO per scaricarlo (chiudi la finestra per annullare)' '  Press ENTER to download it (close the window to cancel)')) }

    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    Pulisci
    New-Item -ItemType Directory -Path $tmp -Force | Out-Null
    $voce = Trova-Server ((Invoke-WebRequest -UseBasicParsing -Uri $pagina -TimeoutSec 40).Content)
    Write-Host (T "  Scarico $($voce.subtitle)..." "  Downloading $($voce.subtitle)...")
    $archivio = Join-Path $tmp 'server.7z'
    Scarica $voce.downloadURL $archivio
    $sette = Join-Path $tmp '7zr.exe'
    Scarica $url7z $sette
    if ((Get-FileHash -LiteralPath $sette -Algorithm SHA256).Hash -ne $sha7z) { throw (T 'l''estrattore scaricato non e'' quello atteso' 'the downloaded extractor is not the expected one') }

    Write-Host (T '  Estraggo i file: puo'' servire un minuto...' '  Extracting files: this can take a minute...')
    $fuori = Join-Path $tmp 'server'
    & $sette x -y "-o$fuori" $archivio | Out-Null
    if ($LASTEXITCODE -ne 0) { throw (T "estrazione non riuscita (7zr $LASTEXITCODE)" "extraction failed (7zr $LASTEXITCODE)") }
    $exe = Join-Path $fuori 'FXServer.exe'
    if (-not (Test-Path -LiteralPath $exe)) { throw (T 'FXServer.exe non trovato nell''archivio' 'FXServer.exe not found in the archive') }
    $firma = [string](Get-AuthenticodeSignature -LiteralPath $exe).Status
    if ($firma -eq 'NotSigned' -or $firma -eq 'HashMismatch') { throw (T "FXServer.exe non e' firmato correttamente ($firma)" "FXServer.exe is not correctly signed ($firma)") }

    # FXServer.exe va per ultimo: se la copia si interrompe, al prossimo avvio si ricomincia.
    if (Test-Path -LiteralPath $server) {
        Get-ChildItem -LiteralPath $fuori -Force | Where-Object { $_.Name -ne 'FXServer.exe' } | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $server -Recurse -Force }
        Copy-Item -LiteralPath $exe -Destination $server -Force
    } else {
        Move-Item -LiteralPath $fuori -Destination $server
    }
    Pulisci
    Write-Host (T '  Fatto: server FiveM pronto.' '  Done: FiveM server ready.') -ForegroundColor Green
    exit 0
} catch {
    Pulisci
    Write-Host ''
    Write-Host (T "  Non sono riuscito a scaricarlo da solo: $($_.Exception.Message)" "  The automatic download did not work: $($_.Exception.Message)") -ForegroundColor Yellow
    exit 1
}
