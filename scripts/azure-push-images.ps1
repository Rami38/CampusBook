<#
.SYNOPSIS
  Builds both images in Azure (no local Docker needed), pushes them to ACR and restarts the web apps.
  Run from the repo root after scripts/azure-setup.ps1:  ./scripts/azure-push-images.ps1
#>
$ErrorActionPreference = "Stop"
$rg  = "t3-campusbook-rg"
$acr = "t3campusbookacr"

az acr build -r $acr -t campusbook-api:latest -f src/CampusBook.Api/Dockerfile .
if ($LASTEXITCODE -ne 0) { throw "API image build failed" }
az acr build -r $acr -t campusbook-mvc:latest -f src/CampusBook.Mvc/Dockerfile .
if ($LASTEXITCODE -ne 0) { throw "MVC image build failed" }

az webapp restart -g $rg -n t3-campusbook-api
az webapp restart -g $rg -n t3-campusbook-mvc
Write-Host "Pushed and restarted. First start can take ~1-2 min (migrations run on startup)." -ForegroundColor Green
