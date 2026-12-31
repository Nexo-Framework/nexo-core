# Prepara NEXO Core Legacy per chi scarica la beta: controlla cosa serve e mette sul Desktop
# una sola icona, "Avvia Nexo Core Legacy". Quella per entrare in gioco ("NEXO Core Legacy - FiveM") sta in questa cartella.
# Se cancelli l'icona dal Desktop non torna: per riaverla apri prepara_server.bat.
# Uso: powershell -ExecutionPolicy Bypass -File prepara_server.ps1 [-Tranquillo] [-CartellaCollegamenti <cartella>]
param(
    [switch]$Tranquillo,
    [string]$CartellaCollegamenti = [Environment]::GetFolderPath('Desktop')
)
$ErrorActionPreference = 'Stop'
$radice = $PSScriptRoot
# Versione nuova accanto alla cartella? Si copia prima di partire.
$aggiorna = Join-Path $radice 'aggiorna.ps1'
if (Test-Path -LiteralPath $aggiorna) { try { & $aggiorna } catch { Write-Host $_.Exception.Message } }
# Lingua: "setr ench_lang" in server-data\server.cfg
$inglese = [bool](Select-String -LiteralPath (Join-Path $radice 'server-data\server.cfg') -Pattern '^\s*setr?\s+ench_lang\s+"?en' -ErrorAction SilentlyContinue)
function T([string]$it, [string]$en) { if ($inglese) { $en } else { $it } }
$icona = Join-Path $radice 'nexo.ico'
$avvio = Join-Path $radice 'avvia_server.bat'
$fxserver = Join-Path $radice 'server\FXServer.exe'
$segreto = Join-Path $radice 'server-data\secrets.cfg'

# --- Cosa serve ---
$haServer = Test-Path -LiteralPath $fxserver
$haChiave = Test-Path -LiteralPath $segreto
$fiveM = Join-Path $env:LOCALAPPDATA 'FiveM\FiveM.exe'
if (-not (Test-Path -LiteralPath $fiveM)) {
    # Se il client e' installato in un'altra cartella, lo dice il gestore del protocollo fivem://
    foreach ($k in @(
        'HKCU:\Software\Classes\fivem\shell\open\command',
        'HKLM:\Software\Classes\fivem\shell\open\command',
        'Registry::HKEY_CLASSES_ROOT\fivem\shell\open\command'
    )) {
        try {
            $cmd = (Get-ItemProperty -LiteralPath $k -ErrorAction Stop).'(default)'
            if ($cmd -match '"([^"]*FiveM\.exe)"') { $fiveM = $Matches[1]; break }
        } catch { }
    }
}
$haFiveM = Test-Path -LiteralPath $fiveM

if (-not $Tranquillo) {
    Write-Host (T '== NEXO Core Legacy: preparazione del server ==' '== NEXO Core Legacy: server setup ==')
    Write-Host ''
    Write-Host (T 'Cosa deve avere chi avvia il server:' 'What you need to run the server:')
    if ($haServer) {
        Write-Host '  [ok] server\FXServer.exe (FiveM Legacy)'
    } else {
        Write-Host (T '  [NO] server\FXServer.exe manca: scarica server.7z (FiveM/RedM, Windows) da https://docs.fivem.net/docs/server-download/' '  [NO] server\FXServer.exe is missing: download server.7z (FiveM/RedM, Windows) from https://docs.fivem.net/docs/server-download/')
        Write-Host (T '       e scompatta TUTTO il contenuto nella cartella server\ qui accanto.' '       and extract EVERYTHING into the server\ folder next to this file.')
    }
    if ($haChiave) {
        Write-Host (T '  [ok] server-data\secrets.cfg (chiave e admin)' '  [ok] server-data\secrets.cfg (key and admins)')
    } else {
        Write-Host (T '  [--] server-data\secrets.cfg: lo crea avvia_server.bat al primo avvio (serve una chiave gratuita da https://portal.cfx.re)' '  [--] server-data\secrets.cfg: avvia_server.bat creates it on first start (you need a free key from https://portal.cfx.re)')
    }
    if ($haFiveM) {
        Write-Host (T "  [ok] Client FiveM: $fiveM" "  [ok] FiveM client: $fiveM")
    } else {
        Write-Host (T '  [--] Client FiveM Legacy non trovato in %LOCALAPPDATA%\FiveM: installalo per giocare (serve anche GTA V Legacy)' '  [--] FiveM Legacy client not found in %LOCALAPPDATA%\FiveM: install it to play (GTA V Legacy is needed too)')
    }
    Write-Host (T '  [ok] Windows con PowerShell: non servono .NET SDK, Node, Python, MariaDB ne compilazione' '  [ok] Windows with PowerShell: no .NET SDK, Node, Python, MariaDB or compiling needed')
    Write-Host ''
}

# --- Collegamenti sul Desktop ---
if (-not (Test-Path -LiteralPath $CartellaCollegamenti)) {
    New-Item -ItemType Directory -Path $CartellaCollegamenti -Force | Out-Null
}
$ws = New-Object -ComObject WScript.Shell
$fatti = @()
$suffisso = ''

# Fino al 28/12/2026 il server si chiamava Nexo Legacy: toglie le icone vecchie, solo se aprono questa cartella.
foreach ($vecchia in Get-ChildItem -LiteralPath $CartellaCollegamenti -Filter '*Nexo Legacy*.lnk') {
    $mia = $ws.CreateShortcut($vecchia.FullName).TargetPath -eq $avvio
    if ($mia -or $vecchia.BaseName -eq "NEXO Legacy - FiveM ($(Split-Path -Leaf $radice))") { Remove-Item -LiteralPath $vecchia.FullName }
}

if (Test-Path -LiteralPath $avvio) {
    $nome = T 'Avvia Nexo Core Legacy' 'Start Nexo Core Legacy'
    $lnk = Join-Path $CartellaCollegamenti "$nome.lnk"
    # Un altro server NEXO su questo PC usa gia' quell'icona? Resta sua, e questa prende il nome della cartella.
    if (Test-Path -LiteralPath $lnk) {
        $altro = $ws.CreateShortcut($lnk).TargetPath
        if ($altro -and $altro -ne $avvio -and (Test-Path -LiteralPath $altro)) {
            $suffisso = " ($(Split-Path -Leaf $radice))"
            $nome = "$nome$suffisso"
            $lnk = Join-Path $CartellaCollegamenti "$nome.lnk"
        }
    }
    # Gia' messa una volta da questa cartella e poi cancellata? Resta cancellata.
    $segno = Join-Path $radice '.icona-desktop'
    $cancellata = $Tranquillo -and -not (Test-Path -LiteralPath $lnk) -and (Test-Path -LiteralPath $segno) -and ([IO.File]::ReadAllText($segno) -eq $avvio)
    $sc = $ws.CreateShortcut($lnk)
    $sc.TargetPath = $avvio
    $sc.WorkingDirectory = $radice
    $sc.Description = (T 'Avvia il server NEXO Core Legacy (FXServer)' 'Starts the NEXO Core Legacy server (FXServer)')
    $sc.WindowStyle = 1
    if (Test-Path -LiteralPath $icona) { $sc.IconLocation = "$icona,0" }
    if (-not $cancellata) {
        $sc.Save()
        [IO.File]::WriteAllText($segno, $avvio)
        $fatti += $nome
    }
}

if ($haFiveM) {
    $nome = "NEXO Core Legacy - FiveM"
    $lnk = Join-Path $radice "$nome.lnk"
    $sc = $ws.CreateShortcut($lnk)
    $sc.TargetPath = $fiveM
    $sc.Arguments = '"fivem://connect/127.0.0.1:30120"'
    $sc.WorkingDirectory = Split-Path -Parent $fiveM
    $sc.Description = (T 'Apre FiveM e si collega a NEXO (127.0.0.1:30120)' 'Opens FiveM and connects to NEXO (127.0.0.1:30120)')
    if (Test-Path -LiteralPath $icona) { $sc.IconLocation = "$icona,0" }
    $sc.Save()
} elseif (-not $Tranquillo) {
    Write-Host (T 'Nota: il collegamento FiveM verra creato appena installi il client FiveM (rilancia prepara_server.bat o avvia_server.bat).' 'Note: the FiveM shortcut is created once the FiveM client is installed (run prepara_server.bat or avvia_server.bat again).')
    Write-Host ''
}

# Fa ricaricare subito le icone a Esplora risorse (se non riesce, pazienza).
try {
    Add-Type -Namespace Nexo -Name Shell -MemberDefinition '[DllImport("shell32.dll")] public static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);' -ErrorAction Stop
    [Nexo.Shell]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)
} catch { }

if ($Tranquillo) {
    if ($fatti.Count -gt 0) {
        Write-Host (T "[NEXO] Collegamenti pronti sul Desktop: $($fatti -join ', ')" "[NEXO] Shortcuts ready on the Desktop: $($fatti -join ', ')")
    }
    if (-not $haFiveM) {
        Write-Host (T '[NEXO] Client FiveM non trovato: il collegamento FiveM verra creato al prossimo avvio dopo l''installazione.' '[NEXO] FiveM client not found: its shortcut is created on the next start after you install it.')
    }
} else {
    if ($fatti.Count -gt 0) {
        Write-Host (T 'Collegamenti sul Desktop con l''icona NEXO:' 'Desktop shortcuts with the NEXO icon:')
        foreach ($f in $fatti) { Write-Host "  - $f" }
    } else {
        Write-Host (T 'Nessun collegamento creato.' 'No shortcut created.')
    }
    Write-Host ''
    Write-Host (T 'Prossimo passo: doppio clic su "Avvia Nexo Core Legacy" (oppure su avvia_server.bat).' 'Next step: double-click "Start Nexo Core Legacy" (or avvia_server.bat).')
}
