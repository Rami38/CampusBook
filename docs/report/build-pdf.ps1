# Builds the report PDF from report.html with Microsoft Edge (headless).
#   ./docs/report/build-pdf.ps1
# Output: docs/report/420U54L-FinalProject-Team3.pdf
$ErrorActionPreference = "Stop"
$here = $PSScriptRoot
$edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe",
          "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw "Microsoft Edge not found." }

$html = (Resolve-Path (Join-Path $here "report.html")).Path
$pdf  = Join-Path $here "420U54L-FinalProject-Team3.pdf"
$profile = Join-Path $env:TEMP "campusbook-report-edge"
$url = "file:///" + ($html -replace '\\', '/')

Start-Process -FilePath $edge -Wait -WindowStyle Hidden -ArgumentList @(
    "--headless=new", "--disable-gpu", "--user-data-dir=`"$profile`"",
    "--no-pdf-header-footer", "--virtual-time-budget=5000",
    "--print-to-pdf=`"$pdf`"", $url)

if (-not (Test-Path $pdf)) { throw "PDF was not created." }
Write-Host "Created $pdf"
