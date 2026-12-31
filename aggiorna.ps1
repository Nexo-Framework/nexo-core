# Aggiorna NEXO Core Legacy: se accanto alla cartella c'e' "nexo-legacy-aggiornamento.zip" ne copia dentro i file.
# Lo chiama prepara_server.ps1 a ogni avvio. Non tocca mai chiave, dati dei giocatori, server FiveM e file .bat;
# ogni file sostituito finisce prima in aggiornamenti\prima-<data>.
# Con -Guarda (lo accende metti_chiave.ps1) resta attivo finche' il server e' acceso e copia i file quando lo chiede
# la risorsa ench_aggiorna: F10 > Risorse > Applica, oppure "aggiorna" nella finestra del server.
param([string]$Radice = $PSScriptRoot, [switch]$Guarda)
$ErrorActionPreference = 'Stop'
$sopra = Split-Path -Parent $Radice
$pacco = Join-Path $sopra 'nexo-legacy-aggiornamento.zip'
$fatto = Join-Path $sopra 'nexo-legacy-aggiornamento-fatto.zip'
$fx = [IO.Path]::Combine($Radice, 'server', 'FXServer.exe')
$dati = Join-Path $Radice 'server-data'
$intoccabili = '^(server|backups|aggiornamenti)[\\/]|^server-data[\\/]((secrets|moduli)\.cfg$|db[\\/]|cache[\\/]|txData[\\/])|[\\/]ench_aggiorna[\\/]coda[\\/][^\\/]+(?<!LEGGIMI)\.txt$|^[^\\/]+\.bat$'
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Server-Acceso { [bool](Get-Process -Name 'FXServer*' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $fx }) }

# Risorse accese da server.cfg e moduli.cfg, nell'ordine in cui partono.
function Leggi-Avvio {
    $nomi = New-Object Collections.Generic.List[string]
    foreach ($cfg in 'server.cfg', 'moduli.cfg') {
        $f = Join-Path $dati $cfg
        if (-not [IO.File]::Exists($f)) { continue }
        foreach ($riga in [IO.File]::ReadAllLines($f)) {
            if ($riga -match '^\s*(ensure|start)\s+"?([\w.-]+)"?\s*(#.*)?$' -and -not $nomi.Contains($Matches[2])) { $nomi.Add($Matches[2]) }
        }
    }
    , $nomi.ToArray()
}

function Uguali([string]$a, [string]$b) {
    if ((New-Object IO.FileInfo $a).Length -ne (New-Object IO.FileInfo $b).Length) { return $false }
    [Convert]::ToBase64String([IO.File]::ReadAllBytes($a)) -eq [Convert]::ToBase64String([IO.File]::ReadAllBytes($b))
}

# Copia i file dell'aggiornamento. A server acceso ($vivo) rifiuta i pacchetti con modelli 3D: FiveM li legge dal disco mentre si gioca.
function Applica([bool]$vivo) {
    $ora = Get-Date -Format 'yyyyMMdd-HHmmss'
    $estratto = Join-Path $sopra "nexo-legacy-aggiornamento-$ora"
    $vecchi = [IO.Path]::Combine($Radice, 'aggiornamenti', "prima-$ora")
    $conserva = {
        param([string]$file, [string]$relativo)
        $copia = [IO.Path]::Combine($vecchi, $relativo)
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($copia))
        [IO.File]::Copy($file, $copia, $true)
    }
    try {
        [IO.Compression.ZipFile]::ExtractToDirectory($pacco, $estratto)
        $nuovo = [IO.Path]::Combine($estratto, 'nexo-legacy')
        if (-not [IO.File]::Exists([IO.Path]::Combine($nuovo, 'VERSION'))) { throw 'il file dell''aggiornamento e'' incompleto' }
        # index.html per ultimo: finche' non cambia, le pagine usano ancora i file vecchi.
        $file = [IO.Directory]::GetFiles($nuovo, '*', 'AllDirectories') | Sort-Object { $_ -like '*index.html' }, { $_ }
        # File di dati (data, config, server.cfg) gia' arrivati uguali con l'aggiornamento di prima: se qui sono diversi li ha cambiati chi gestisce il server, e restano suoi.
        $gia = @{}
        if ([IO.File]::Exists($fatto)) {
            $zip = [IO.Compression.ZipFile]::OpenRead($fatto)
            try {
                foreach ($voce in $zip.Entries) {
                    $nome = $voce.FullName.Replace('\', '/')
                    if ($nome -notmatch '^nexo-legacy/server-data/(server\.cfg$|resources/\[nexo\]/[^/]+/(data|config)/.+)') { continue }
                    $flusso = $voce.Open(); $memoria = New-Object IO.MemoryStream
                    try { $flusso.CopyTo($memoria); $gia[$nome.Substring(12)] = [Convert]::ToBase64String($memoria.ToArray()) } finally { $flusso.Dispose() }
                }
            } finally { $zip.Dispose() }
        }
        # Prima l'elenco di cio' che cambia davvero, poi le copie.
        $cambia = @(foreach ($f in $file) {
            $rel = $f.Substring($nuovo.Length + 1)
            if ($rel -match $intoccabili) { continue }
            $qui = [IO.Path]::Combine($Radice, $rel)
            if ([IO.File]::Exists($qui)) {
                if (Uguali $f $qui) { continue }
                $chiave = $rel.Replace('\', '/')
                if ($gia.ContainsKey($chiave) -and $gia[$chiave] -eq [Convert]::ToBase64String([IO.File]::ReadAllBytes($f))) { continue }
            }
            $rel
        })
        if ($vivo -and ($cambia -match '[\\/]stream[\\/]')) { throw 'contiene modelli 3D, si applica da solo al prossimo riavvio del server' }
        $avvioPrima = Leggi-Avvio
        $risorse = New-Object Collections.Generic.List[string]
        foreach ($rel in $cambia) {
            $qui = [IO.Path]::Combine($Radice, $rel)
            if ([IO.File]::Exists($qui)) { & $conserva $qui $rel }
            [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($qui))
            [IO.File]::Copy([IO.Path]::Combine($nuovo, $rel), $qui, $true)
            if ($rel.Replace('\', '/') -match '^server-data/resources/(?:\[[^\]/]+\]/)*([^/\[]+)/' -and -not $risorse.Contains($Matches[1])) { $risorse.Add($Matches[1]) }
        }
        # Le pagine hanno nomi che cambiano a ogni versione: quelle vecchie si tolgono, altrimenti ogni giocatore le scarica.
        foreach ($risorsa in 'ench_nui', 'ench_loading') {
            $relUi = [IO.Path]::Combine('server-data', 'resources', '[nexo]', $risorsa, 'ui')
            if (-not [IO.File]::Exists([IO.Path]::Combine($nuovo, $relUi, 'index.html'))) { continue }
            foreach ($f in [IO.Directory]::GetFiles([IO.Path]::Combine($Radice, $relUi), '*', 'AllDirectories')) {
                $rel = $f.Substring($Radice.Length + 1)
                if ([IO.File]::Exists([IO.Path]::Combine($nuovo, $rel))) { continue }
                & $conserva $f $rel
                [IO.File]::Delete($f)
            }
        }
        if ([IO.File]::Exists($fatto)) { [IO.File]::Delete($fatto) }
        [IO.File]::Move($pacco, $fatto)
        $avvioDopo = Leggi-Avvio
        # Cio' che un server gia' acceso non rilegge.
        $poi = @()
        if ($cambia -match '^server-data[\\/][^\\/]+\.cfg$') { $poi += 'server.cfg' }
        foreach ($r in 'ench_loading', 'ench_aggiorna') { if ($risorse.Contains($r)) { $poi += $r } }
        @{
            Testo = "Aggiornamento fatto: $($cambia.Count) file. Chiave e dati non toccati; i file di prima sono in aggiornamenti\prima-$ora."
            File = $cambia.Count; Cambiate = $risorse.ToArray(); Ordine = $avvioDopo
            Nuove = @($avvioDopo | Where-Object { $avvioPrima -notcontains $_ }); Riavvio = $poi
        }
    } finally {
        if ([IO.Directory]::Exists($estratto)) { [IO.Directory]::Delete($estratto, $true) }
    }
}

if (-not $Guarda) {
    if (-not (Test-Path -LiteralPath $pacco)) { return }
    if (Server-Acceso) { Write-Host 'Aggiornamento rimandato: il server e'' gia'' acceso in un''altra finestra.'; return }
    Write-Host 'Aggiorno Nexo Core Legacy...'
    try { Write-Host (Applica $false).Testo } catch {
        Write-Host "Aggiornamento non riuscito: $($_.Exception.Message)"
        Write-Host 'Il server parte lo stesso. Riapri questo file per riprovare.'
    }
    return
}

# ---------------------------------------------------------------- a server acceso
$coda = [IO.Path]::Combine($dati, 'resources', '[nexo]', 'ench_aggiorna', 'coda')
[void][IO.Directory]::CreateDirectory($coda)
$fStato = Join-Path $coda 'stato.txt'; $fRichiesta = Join-Path $coda 'richiesta.txt'; $fEsito = Join-Path $coda 'esito.txt'
$utf8 = New-Object Text.UTF8Encoding($false)
function Scrivi([string]$f, [string]$testo) {
    for ($i = 0; $i -lt 5; $i++) { try { [IO.File]::WriteAllText($f, $testo, $utf8); return } catch { Start-Sleep -Milliseconds 200 } }
}
function Adesso { [DateTimeOffset]::UtcNow.ToUnixTimeSeconds() }
function Impronta { if ([IO.File]::Exists($pacco)) { $i = New-Object IO.FileInfo $pacco; "$($i.Length)-$($i.LastWriteTimeUtc.Ticks)" } else { '' } }

Scrivi $fRichiesta '-'   # una richiesta rimasta da ieri non vale piu'
$limite = (Get-Date).AddMinutes(15)
while (-not (Server-Acceso)) { if ((Get-Date) -gt $limite) { return }; Start-Sleep -Seconds 2 }
$prima = ''; $giro = 0; $fallite = 0
while ($true) {
    if ($giro % 5 -eq 0) {
        # Due letture di fila senza server: e' spento davvero.
        if (Server-Acceso) { $fallite = 0 } else { $fallite++; if ($fallite -ge 2) { return } }
        # Pronto solo quando il file ha smesso di crescere: puo' essere ancora in copia.
        $ora = Impronta
        $pronto = if ($ora -and $ora -eq $prima) { 1 } else { 0 }
        $prima = $ora
        Scrivi $fStato "ora=$(Adesso)`npronto=$pronto`nordine=$((Leggi-Avvio) -join ',')`n"
    }
    $giro++
    $id = ''
    try { if ([IO.File]::Exists($fRichiesta)) { $id = [IO.File]::ReadAllText($fRichiesta).Trim() } } catch { }
    if ($id -match '^\d+-\d+$') {
        Scrivi $fRichiesta '-'
        try {
            $e = Applica $true
            $testo = "id=$id`nesito=ok`ntesto=$($e.Testo)`ncambiate=$($e.Cambiate -join ',')`nnuove=$($e.Nuove -join ',')`nordine=$($e.Ordine -join ',')`nriavvio=$($e.Riavvio -join ', ')`nfine=1`n"
        } catch { $testo = "id=$id`nesito=errore`ntesto=$($_.Exception.Message -replace '[\r\n]+', ' ')`nfine=1`n" }
        Scrivi $fEsito $testo
        $prima = ''; $giro = 0
    }
    Start-Sleep -Seconds 1
}
