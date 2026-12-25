# Prepara NEXO Legacy per chi scarica la beta: controlla cosa serve e crea sul Desktop
# i collegamenti con l'icona NEXO ("Avvia server NEXO" e "NEXO Legacy - FiveM").
# Uso: powershell -ExecutionPolicy Bypass -File prepara_server.ps1 [-Tranquillo] [-CartellaCollegamenti <cartella>]
param(
    [switch]$Tranquillo,
    [string]$CartellaCollegamenti = [Environment]::GetFolderPath('Desktop')
)
$ErrorActionPreference = 'Stop'
$radice = $PSScriptRoot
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
    Write-Host (T '== NEXO Legacy: preparazione del server ==' '== NEXO Legacy: server setup ==')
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

if (Test-Path -LiteralPath $avvio) {
    $nome = T 'Avvia server NEXO' 'Start NEXO server'
    $lnk = Join-Path $CartellaCollegamenti "$nome.lnk"
    $sc = $ws.CreateShortcut($lnk)
    $sc.TargetPath = $avvio
    $sc.WorkingDirectory = $radice
    $sc.Description = (T 'Avvia il server NEXO Legacy (FXServer)' 'Starts the NEXO Legacy server (FXServer)')
    $sc.WindowStyle = 1
    if (Test-Path -LiteralPath $icona) { $sc.IconLocation = "$icona,0" }
    $sc.Save()
    $fatti += $nome
}

if ($haFiveM) {
    $lnk = Join-Path $CartellaCollegamenti 'NEXO Legacy - FiveM.lnk'
    $sc = $ws.CreateShortcut($lnk)
    $sc.TargetPath = $fiveM
    $sc.Arguments = '"fivem://connect/127.0.0.1:30120"'
    $sc.WorkingDirectory = Split-Path -Parent $fiveM
    $sc.Description = (T 'Apre FiveM e si collega a NEXO (127.0.0.1:30120)' 'Opens FiveM and connects to NEXO (127.0.0.1:30120)')
    if (Test-Path -LiteralPath $icona) { $sc.IconLocation = "$icona,0" }
    $sc.Save()
    $fatti += 'NEXO Legacy - FiveM'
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
    Write-Host (T 'Prossimo passo: doppio clic su "Avvia server NEXO" (oppure su avvia_server.bat).' 'Next step: double-click "Start NEXO server" (or avvia_server.bat).')
}
