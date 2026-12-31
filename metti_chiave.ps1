# Mette la chiave Cfx.re in server-data\secrets.cfg senza aprire file. Lo chiama avvia_server.bat a ogni avvio:
# se la chiave c'e' gia' non fa niente. Con -Cambia (cambia_chiave.bat) ne chiede una nuova.
# La chiave non viene mai mostrata ne' scritta altrove. EN: asks for the Cfx.re key and saves it, only when missing.
param([switch]$Cambia)
$ErrorActionPreference = 'Stop'
$dati = Join-Path $PSScriptRoot 'server-data'
$segreto = Join-Path $dati 'secrets.cfg'
$esempio = Join-Path $dati 'secrets.cfg.example'
$portale = 'https://portal.cfx.re/login?return=%252Fservers%252Fregistration-keys%253Fmodal%253Dcreate'
$inglese = [bool](Select-String -LiteralPath (Join-Path $dati 'server.cfg') -Pattern '^\s*setr?\s+ench_lang\s+"?en' -ErrorAction SilentlyContinue)
function T([string]$it, [string]$en) { if ($inglese) { $en } else { $it } }

# Trova la chiave anche se e' stata copiata con spazi, virgolette o la riga intera.
function Trova-Chiave([string]$testo) {
    if ($testo -match '(?<!\w)cfxk_\w{1,60}_\w{1,20}(?!\w)') { return $Matches[0] }
    if ($testo -match '^\s*"?([A-Za-z0-9]{32})"?\s*$') { return $Matches[1] }
    return ''
}
function Leggi-Appunti {
    try { return [string](Get-Clipboard -Raw -ErrorAction Stop) } catch { return '' }
}

# Aggiornamenti a server acceso: aggiorna.ps1 resta in ascolto in questa stessa finestra e si spegne con il server.
if (-not $Cambia) {
    $aggiorna = Join-Path $PSScriptRoot 'aggiorna.ps1'
    try { if (Test-Path -LiteralPath $aggiorna) { Start-Process -FilePath 'powershell' -ArgumentList "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File `"$aggiorna`" -Guarda" -NoNewWindow } } catch { }
}

try {
    $origine = if (Test-Path -LiteralPath $segreto) { $segreto } else { $esempio }
    $testo = [IO.File]::ReadAllText($origine)
    $riga = [regex]'(?m)^[ \t]*sv_licenseKey\b[^\r\n]*'
    $ora = $riga.Match($testo).Value -replace '^\s*sv_licenseKey\s*', '' -replace '["\s]', ''
    if (-not $Cambia -and $ora -and $ora -ne 'METTI_QUI_LA_CHIAVE') { exit 0 }

    Write-Host ''
    Write-Host (T '  === MANCA SOLO LA CHIAVE DEL SERVER ===' '  === ONLY THE SERVER KEY IS MISSING ===') -ForegroundColor Green
    Write-Host ''
    Write-Host (T '  E'' gratuita e la crei sul sito di FiveM (Cfx.re). Fai cosi:' '  It is free and you create it on the FiveM (Cfx.re) website:')
    Write-Host ''
    Write-Host (T '  1. Premi INVIO qui: si apre la pagina giusta nel browser.' '  1. Press ENTER here: the right page opens in your browser.')
    Write-Host (T '  2. Entra con il tuo account Cfx.re, oppure creane uno.' '  2. Sign in with your Cfx.re account, or create one.')
    Write-Host (T '  3. Dai un nome al server e premi "Generate Key".' '  3. Give the server a name and press "Generate Key".')
    Write-Host (T '  4. Apri il server appena creato e premi "Copy Key".' '  4. Open the server you just created and press "Copy Key".')
    Write-Host (T '  5. Torna in questa finestra e premi di nuovo INVIO.' '  5. Come back to this window and press ENTER again.')
    Write-Host ''
    Write-Host (T '  Non devi aprire nessun file: la chiave la salvo io.' '  You do not need to open any file: the key is saved for you.')
    Write-Host (T '  Una chiave vale per un solo server acceso. Non darla a nessuno.' '  One key works for one running server. Never share it.')
    Write-Host ''
    $scritto = [string](Read-Host (T '  Premi INVIO per aprire la pagina' '  Press ENTER to open the page'))
    $chiave = Trova-Chiave $scritto
    if (-not $chiave) {
        try { Start-Process $portale } catch { Write-Host (T '  Il browser non si apre: vai tu su https://portal.cfx.re' '  The browser did not open: go to https://portal.cfx.re') -ForegroundColor Yellow }
        for ($i = 0; $i -lt 10 -and -not $chiave; $i++) {
            Write-Host ''
            $scritto = [string](Read-Host (T '  Hai premuto "Copy Key"? Allora premi INVIO' '  Did you press "Copy Key"? Then press ENTER'))
            if (-not $scritto.Trim()) { $scritto = Leggi-Appunti }
            $chiave = Trova-Chiave $scritto
            if (-not $chiave) {
                Write-Host (T '  Non trovo la chiave: di solito comincia con cfxk_' '  I cannot find the key: it usually starts with cfxk_') -ForegroundColor Yellow
                Write-Host (T '  Sul sito premi "Copy Key", torna qui e premi INVIO. Per smettere chiudi la finestra.' '  On the website press "Copy Key", come back and press ENTER. To stop, close this window.')
            }
        }
    }
    if (-not $chiave) { exit 1 }

    $nuova = 'sv_licenseKey "' + $chiave + '"'
    if ($riga.IsMatch($testo)) { $testo = $riga.Replace($testo, $nuova, 1) } else { $testo = $nuova + "`r`n" + $testo }
    [IO.File]::WriteAllText($segreto, $testo, (New-Object Text.UTF8Encoding($false)))
    Write-Host ''
    Write-Host (T '  Fatto: chiave salvata.' '  Done: key saved.') -ForegroundColor Green
    Write-Host ''
    exit 0
} catch {
    Write-Host (T "  Non riesco a salvare la chiave: $($_.Exception.Message)" "  Could not save the key: $($_.Exception.Message)") -ForegroundColor Red
    exit 1
}
