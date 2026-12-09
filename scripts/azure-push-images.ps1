<#
.SYNOPSIS
  Builds both images with local Docker Desktop, pushes them to ACR and restarts the web apps.
  (Azure for Students blocks "az acr build" with TasksOperationsNotAllowed, so we build locally.)
  Run from the repo root after scripts/azure-setup.ps1:  ./scripts/azure-push-images.ps1
#>
# "Continue": docker/az write progress to stderr, which Windows PowerShell would treat as fatal
# when output is redirected. Real failures are caught with $LASTEXITCODE below.
$ErrorActionPreference = "Continue"
$rg  = "t3-campusbook-rg"
$acr = "t3campusbookacr"
$registry = "$acr.azurecr.io"

docker info *> $null
if ($LASTEXITCODE -ne 0) { throw "Docker Desktop is not running. Start it, wait until it says 'Engine running', then re-run." }

az acr login -n $acr
if ($LASTEXITCODE -ne 0) { throw "Could not log in to $registry" }

foreach ($app in "api", "mvc") {
    $proj = if ($app -eq "api") { "Api" } else { "Mvc" }
    $image = "$registry/campusbook-${app}:latest"
    Write-Host "==> Building $image" -ForegroundColor Cyan
    docker build --platform linux/amd64 -f "src/CampusBook.$proj/Dockerfile" -t $image .
    if ($LASTEXITCODE -ne 0) { throw "Build failed: $app" }
    Write-Host "==> Pushing $image" -ForegroundColor Cyan
    docker push $image
    if ($LASTEXITCODE -ne 0) { throw "Push failed: $app" }
}

az webapp restart -g $rg -n t3-campusbook-api
az webapp restart -g $rg -n t3-campusbook-mvc
Write-Host ""
Write-Host "Pushed and restarted. First start can take ~2-3 min (image pull + migrations)." -ForegroundColor Green
Write-Host "MVC: https://t3-campusbook-mvc.azurewebsites.net"
Write-Host "API: https://t3-campusbook-api.azurewebsites.net/swagger"
