<#
.SYNOPSIS
  Creates every Azure resource from the proposal (section 5) in t3-campusbook-rg. Region: France Central (Azure for Students only allows norwayeast, francecentral, swedencentral, westus, belgiumcentral).
  Safe to re-run: "create" commands on existing resources just update them.

.EXAMPLE
  az login
  ./scripts/azure-setup.ps1 -SqlAdminPassword 'xxx' -JwtKey 'xxx (32+ chars)' -SeedPassword 'xxx'

  Costs money (App Service plan B1 + ACR Basic). Stop the apps when not in use:
  az webapp stop -g t3-campusbook-rg -n t3-campusbook-mvc ; az webapp stop -g t3-campusbook-rg -n t3-campusbook-api
#>
param(
    [Parameter(Mandatory)] [string] $SqlAdminPassword,
    [Parameter(Mandatory)] [string] $JwtKey,
    [Parameter(Mandatory)] [string] $SeedPassword,
    [string] $Location = "francecentral",
    [string] $AppLocation = "swedencentral",
    [string] $SqlAdminUser = "campusbookadmin"
)
$ErrorActionPreference = "Stop"

# ASP.NET Identity's default rules; otherwise the demo users are silently not created.
if ($SeedPassword.Length -lt 6 -or $SeedPassword -notmatch '[A-Z]' -or $SeedPassword -notmatch '[a-z]' -or
    $SeedPassword -notmatch '[0-9]' -or $SeedPassword -notmatch '[^a-zA-Z0-9]') {
    throw "SeedPassword needs 6+ chars with an uppercase letter, a lowercase letter, a digit and a symbol (e.g. Campus#2026)."
}

$rg       = "t3-campusbook-rg"
$plan     = "t3-campusbook-plan"
$mvc      = "t3-campusbook-mvc"
$api      = "t3-campusbook-api"
$sqlSrv   = "t3-campusbook-sqlsrv"
$db       = "t3-campusbook-db"
$insights = "t3-campusbook-insights"
$kv       = "t3-campusbook-kv"
$acr      = "t3campusbookacr"

function Run([string]$what, [scriptblock]$cmd) {
    Write-Host "==> $what" -ForegroundColor Cyan
    & $cmd
    if ($LASTEXITCODE -ne 0) { throw "Failed: $what" }
}

# New subscriptions must "register" each service before first use (MissingSubscriptionRegistration).
$providers = "Microsoft.ContainerRegistry", "Microsoft.Sql", "Microsoft.Web", "Microsoft.KeyVault",
             "Microsoft.Insights", "Microsoft.OperationalInsights", "Microsoft.AlertsManagement"
foreach ($p in $providers) {
    if ((az provider show -n $p --query registrationState -o tsv) -ne "Registered") {
        Run "Register $p (can take 1-3 min)" { az provider register -n $p --wait -o none }
    }
}

if ((az group exists -n $rg) -ne "true") { Run "Resource group" { az group create -n $rg -l $Location -o none } }

Run "Container registry" { az acr create -g $rg -n $acr -l $Location --sku Basic --admin-enabled true -o none }

Run "SQL logical server" {
    az sql server create -g $rg -n $sqlSrv -l $Location -u $SqlAdminUser -p $SqlAdminPassword -o none
}
Run "SQL firewall: allow Azure services" {
    az sql server firewall-rule create -g $rg -s $sqlSrv -n AllowAzureServices --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0 -o none
}
$myIp = (Invoke-RestMethod "https://api.ipify.org")
Run "SQL firewall: allow this machine ($myIp)" {
    az sql server firewall-rule create -g $rg -s $sqlSrv -n "dev-$env:USERNAME" --start-ip-address $myIp --end-ip-address $myIp -o none
}
$dbExists = az sql db list -g $rg -s $sqlSrv --query "[?name=='$db'].name" -o tsv
if (-not $dbExists) {
    Write-Host "==> SQL database (trying the free offer: serverless, auto-pause)" -ForegroundColor Cyan
    az sql db create -g $rg -s $sqlSrv -n $db -e GeneralPurpose -f Gen5 -c 2 --compute-model Serverless `
        --use-free-limit --free-limit-exhaustion-behavior AutoPause -o none
    if ($LASTEXITCODE -ne 0) {
        # Only one free DB per subscription (maybe already used in a lab): use Basic (~5 USD/month) instead.
        Run "SQL database (free offer unavailable, using Basic tier)" {
            az sql db create -g $rg -s $sqlSrv -n $db --service-objective Basic -o none
        }
    }
}

Run "Application Insights" {
    az monitor app-insights component create -g $rg -a $insights -l $Location --application-type web -o none
}
$aiConn = az monitor app-insights component show -g $rg -a $insights --query connectionString -o tsv

# Role assignment only if it isn't there yet (safe to re-run).
function Grant([string]$principalId, [string]$role, [string]$scope, [string]$type = "User") {
    if (-not $principalId) { throw "Grant '$role': empty principal id (sign in again with 'az logout; az login')." }
    $has = az role assignment list --assignee $principalId --role $role --scope $scope --query "[0].id" -o tsv
    if (-not $has) {
        Run "Grant '$role'" {
            az role assignment create --assignee-object-id $principalId --assignee-principal-type $type `
                --role $role --scope $scope -o none
        }
        return $true
    }
    return $false
}

if (-not (az keyvault list -g $rg --query "[?name=='$kv'].name" -o tsv)) {
    Run "Key Vault" { az keyvault create -g $rg -n $kv -l $Location --enable-rbac-authorization true -o none }
}
$kvId = az keyvault show -n $kv --query id -o tsv
# Only look ourselves up (needs a fresh sign-in) if no user has Secrets Officer on the vault yet.
$officer = az role assignment list --scope $kvId --role "Key Vault Secrets Officer" --query "[?principalType=='User'] | [0].id" -o tsv
if (-not $officer) {
    $me = az ad signed-in-user show --query id -o tsv
    if (-not $me) { throw "Could not read your Azure user. Run 'az logout; az login' and re-run this script." }
    if (Grant $me "Key Vault Secrets Officer" $kvId "User") { Start-Sleep -Seconds 30 }  # RBAC propagation
}

$conn = "Server=tcp:$sqlSrv.database.windows.net,1433;Database=$db;User ID=$SqlAdminUser;Password=$SqlAdminPassword;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;"
Run "Secret: SqlConnection"   { az keyvault secret set --vault-name $kv -n SqlConnection --value $conn -o none }
Run "Secret: JwtKey"          { az keyvault secret set --vault-name $kv -n JwtKey --value $JwtKey -o none }
Run "Secret: SeedPassword"    { az keyvault secret set --vault-name $kv -n SeedPassword --value $SeedPassword -o none }

# Our student subscription has 0 App Service quota in France Central, so the web apps run in Sweden Central
# (the plan's region). They still talk to SQL / Key Vault / ACR in France Central.
$planExists = az appservice plan list -g $rg --query "[?name=='$plan'].name" -o tsv
if (-not $planExists) {
    Run "App Service plan (Linux B1, $AppLocation)" { az appservice plan create -g $rg -n $plan -l $AppLocation --is-linux --sku B1 -o none }
}

$acrUser = az acr credential show -n $acr --query username -o tsv
$acrPass = az acr credential show -n $acr --query "passwords[0].value" -o tsv

foreach ($app in @($api, $mvc)) {
    $image = if ($app -eq $api) { "campusbook-api:latest" } else { "campusbook-mvc:latest" }
    if (-not (az webapp list -g $rg --query "[?name=='$app'].name" -o tsv)) {
        Run "Web app $app" {
            az webapp create -g $rg -p $plan -n $app --container-image-name $image `
                --container-registry-url "https://$acr.azurecr.io" `
                --container-registry-user $acrUser --container-registry-password $acrPass -o none
        }
    }
    Run "${app}: HTTPS only + managed identity" {
        az webapp update -g $rg -n $app --https-only true -o none
        az webapp identity assign -g $rg -n $app -o none
    }
    $principal = az webapp identity show -g $rg -n $app --query principalId -o tsv
    [void](Grant $principal "Key Vault Secrets User" $kvId "ServicePrincipal")
}

$kvRef = { param($name) "@Microsoft.KeyVault(VaultName=$kv;SecretName=$name)" }

# Values contain ; ( ) | which break az.cmd on Windows, so pass them through JSON files instead.
function Write-JsonFile($obj) {
    $path = Join-Path $env:TEMP ("campusbook-" + [guid]::NewGuid().ToString("N") + ".json")
    [System.IO.File]::WriteAllText($path, ($obj | ConvertTo-Json -Depth 5), (New-Object System.Text.UTF8Encoding $false))
    return $path
}
function Set-AppSettings([string]$app, [hashtable]$settings) {
    $list = @($settings.GetEnumerator() | ForEach-Object { @{ name = $_.Key; value = [string]$_.Value; slotSetting = $false } })
    $file = Write-JsonFile $list
    try { Run "$app settings" { az webapp config appsettings set -g $rg -n $app --settings "@$file" -o none } }
    finally { Remove-Item $file -ErrorAction SilentlyContinue }
}
function Set-ContainerImage([string]$app, [string]$image) {
    $file = Write-JsonFile @{ linuxFxVersion = "DOCKER|$acr.azurecr.io/$image" }
    try { Run "$app image -> $image" { az webapp config set -g $rg -n $app --generic-configurations "@$file" -o none } }
    finally { Remove-Item $file -ErrorAction SilentlyContinue }
}

$registry = @{
    DOCKER_REGISTRY_SERVER_URL      = "https://$acr.azurecr.io"
    DOCKER_REGISTRY_SERVER_USERNAME = $acrUser
    DOCKER_REGISTRY_SERVER_PASSWORD = $acrPass
}

Set-ContainerImage $api "campusbook-api:latest"
Set-AppSettings $api ($registry + @{
    WEBSITES_PORT                          = "8080"
    ASPNETCORE_FORWARDEDHEADERS_ENABLED    = "true"
    ConnectionStrings__CampusBook          = (& $kvRef SqlConnection)
    Jwt__Key                               = (& $kvRef JwtKey)
    APPLICATIONINSIGHTS_CONNECTION_STRING  = $aiConn
})

Set-ContainerImage $mvc "campusbook-mvc:latest"
Set-AppSettings $mvc ($registry + @{
    WEBSITES_PORT                          = "8080"
    ASPNETCORE_FORWARDEDHEADERS_ENABLED    = "true"
    ConnectionStrings__DefaultConnection   = (& $kvRef SqlConnection)
    Jwt__Key                               = (& $kvRef JwtKey)
    Seed__DefaultPassword                  = (& $kvRef SeedPassword)
    Api__BaseUrl                           = "https://$api.azurewebsites.net/"
    APPLICATIONINSIGHTS_CONNECTION_STRING  = $aiConn
})

Write-Host ""
Write-Host "Done. Next: push images (scripts/azure-push-images.ps1 or the Deploy workflow)." -ForegroundColor Green
Write-Host "MVC: https://$mvc.azurewebsites.net"
Write-Host "API: https://$api.azurewebsites.net/swagger"
