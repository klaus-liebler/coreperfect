<#
.SYNOPSIS
    Alte Stände und Sicherungen der Anwendungen mit diesem Deploy-Kit aufräumen: auf dem Server (alle Anwendungen auf einmal) und
    die Bauordner auf diesem Rechner. Ohne -Loeschen wird nur angezeigt, was weg käme. Mit -Loeschen kommt erst dieselbe Übersicht,
    dann je Rechner die Frage, die mit „ja“ zu beantworten ist. Regeln: werkzeuge/aufraeumen.sh
.EXAMPLE
    .\deploy\server\aufraeumen.ps1 -Server admin@verein.example.org                # nur zeigen
.EXAMPLE
    .\deploy\server\aufraeumen.ps1 -Server admin@verein.example.org -Loeschen
.EXAMPLE
    .\deploy\server\aufraeumen.ps1 -Lokal -Loeschen                                # nur Bauordner auf diesem Rechner
#>
param(
    # SSH-Ziel benutzer@host bzw. Name aus .ssh\config
    [string] $Server = "",
    # auch die Bauordner deploy\ausgabe der Repositorys neben coreperfect (alles daraus entsteht beim nächsten Ausrollen neu)
    [switch] $Lokal,
    # nur zeigen (Standard, auch ohne diesen Schalter)
    [switch] $NurZeigen,
    [switch] $Loeschen,
    # nur diese Anwendung auf dem Server (Standard: alle)
    [ValidatePattern('^([a-z][a-z0-9_-]*)?$')] [string] $Dienst = "",
    # wie viele nächtliche Sicherungen und wie viele Sicherungen vor Updates je Anwendung bleiben
    [ValidateRange(1, 365)] [int] $Naechte = 7,
    [ValidateRange(1, 365)] [int] $Updates = 2,
    # beiseitegelegte Datenbanken (-DbNeu, -Zurueck) bleiben mindestens so viele Tage
    [ValidateRange(0, 3650)] [int] $DbTage = 7
)
$ErrorActionPreference = "Stop"
if ($NurZeigen -and $Loeschen) { throw "-NurZeigen und -Loeschen schließen sich aus." }
if (-not $Server -and -not $Lokal) { throw "Was aufräumen? -Server <benutzer@host> und/oder -Lokal angeben." }

if ($Server) {
    if ($Server -notmatch '^[A-Za-z0-9][A-Za-z0-9._@-]*$') { throw "-Server: benutzer@host oder Name aus .ssh\config" }
    # Zeilenenden: Git legt .sh je nach Einstellung mit CRLF ab, bash braucht LF
    $datei = Join-Path ([IO.Path]::GetTempPath()) "coreperfect-aufraeumen-$PID.sh"
    $text = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "werkzeuge\aufraeumen.sh")).Replace("`r`n", "`n")
    [IO.File]::WriteAllText($datei, $text, (New-Object Text.UTF8Encoding $false))
    try {
        scp -q $datei "${Server}:/tmp/coreperfect-aufraeumen.sh"
        if ($LASTEXITCODE -ne 0) { throw "Hochladen fehlgeschlagen (SSH-Zugang zu $Server prüfen)." }
    } finally { Remove-Item $datei -ErrorAction SilentlyContinue }
    $optionen = "--naechte $Naechte --updates $Updates --db-tage $DbTage"
    if ($Dienst) { $optionen += " --dienst $Dienst" }
    if ($Loeschen) { $optionen += " --loeschen" }
    ssh -t $Server "sudo bash /tmp/coreperfect-aufraeumen.sh $optionen; c=`$?; rm -f /tmp/coreperfect-aufraeumen.sh; exit `$c"
    if ($LASTEXITCODE -ne 0) { throw "Auf dem Server nicht vollständig aufgeräumt, Meldung oben." }
}

if ($Lokal) {
    $repos = Split-Path (Split-Path (Split-Path $PSScriptRoot))   # Ordner, in dem coreperfect liegt
    Write-Host "`nBauordner unter $repos" -ForegroundColor Cyan
    $ordner = @()
    foreach ($repo in Get-ChildItem $repos -Directory) {
        $ausgabe = Join-Path $repo.FullName "deploy\ausgabe"
        if (-not (Test-Path $ausgabe) -or -not (Test-Path (Join-Path $repo.FullName "deploy\server\deploy.ps1"))) { continue }
        # Nur, was Git ausdrücklich ignoriert, entsteht sicher neu
        cmd /c "git -C `"$($repo.FullName)`" check-ignore -q deploy/ausgabe/x 2>nul"
        if ($LASTEXITCODE -ne 0) { Write-Host "   bleibt  $ausgabe (nicht in .gitignore)"; continue }
        $summe = (Get-ChildItem $ausgabe -Recurse -File -Force | Measure-Object Length -Sum).Sum
        if (-not $summe) { continue }
        Write-Host ("   weg     {0}, {1:N0} MB" -f $ausgabe, ($summe / 1MB))
        $ordner += [pscustomobject]@{ Pfad = $ausgabe; Bytes = $summe }
    }
    $gesamt = ($ordner | Measure-Object Bytes -Sum).Sum
    if (-not $gesamt) { Write-Host "   nichts aufzuräumen" }
    elseif (-not $Loeschen) { Write-Host ("Frei würden: {0:N0} MB. Nichts gelöscht." -f ($gesamt / 1MB)) }
    elseif ((Read-Host "Diese Bauordner leeren? „ja“ eintippen") -eq "ja") {
        foreach ($o in $ordner) { Get-ChildItem $o.Pfad -Force | Remove-Item -Recurse -Force }
        Write-Host ("✓ aufgeräumt: {0:N0} MB" -f ($gesamt / 1MB)) -ForegroundColor Green
    } else { Write-Host "Abgebrochen, nichts gelöscht." }
}
