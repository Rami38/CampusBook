# Azure deployment

Owner: Yacoub (DevOps). Help on DB migrations: Youcef.

## One-time setup

```powershell
az login
./scripts/azure-setup.ps1 -SqlAdminPassword '<strong pwd>' -JwtKey '<32+ chars>' -SeedPassword '<pwd for seeded users>'
./scripts/azure-push-images.ps1
```

`azure-setup.ps1` creates:

1. Resource group `t3-campusbook-rg`; all resources in **France Central** (our Azure for Students subscription blocks Canada Central)
2. ACR `t3campusbookacr` (Basic, admin user on so App Service can pull)
3. SQL server `t3-campusbook-sqlsrv` + DB `t3-campusbook-db` (serverless, Azure SQL free offer, auto-pauses when the free limit is reached). Firewall: Azure services + the IP of the machine running the script.
4. Application Insights `t3-campusbook-insights`
5. Key Vault `t3-campusbook-kv` (RBAC) with secrets `SqlConnection`, `JwtKey`, `SeedPassword`
6. Linux App Service plan `t3-campusbook-plan` (B1, **Sweden Central**: the subscription has 0 App Service quota in France Central) with web apps `t3-campusbook-api` and `t3-campusbook-mvc`, each with a managed identity that can read Key Vault secrets. App settings use Key Vault references, so no secret is stored in App Service or GitHub.

Both apps run migrations on startup, so the first start creates all the tables and seed data.

## Every deploy after that

Either run `./scripts/azure-push-images.ps1` (builds in Azure, no local Docker needed), or use the **Deploy to Azure** GitHub Action (runs on push to `main` once these repo secrets exist):

| Secret | How to get it |
|---|---|
| `ACR_USERNAME` / `ACR_PASSWORD` | `az acr credential show -n t3campusbookacr` |
| `AZURE_WEBAPP_PUBLISH_PROFILE_API` | `az webapp deployment list-publishing-profiles -g t3-campusbook-rg -n t3-campusbook-api --xml` |
| `AZURE_WEBAPP_PUBLISH_PROFILE_MVC` | same with `t3-campusbook-mvc` |

Publishing profiles need "SCM Basic Auth" on: `az resource update -g t3-campusbook-rg --namespace Microsoft.Web --resource-type basicPublishingCredentialsPolicies --name scm --parent sites/<app> --set properties.allow=true`.

## Adding a teammate's IP to the SQL firewall

```powershell
az sql server firewall-rule create -g t3-campusbook-rg -s t3-campusbook-sqlsrv -n <name> --start-ip-address <ip> --end-ip-address <ip>
```

## Saving credits

- Budget alert: Portal > Cost Management > Budgets > add one on the subscription (e.g. $20, email at 50% / 80% / 100%).
- Stop the web apps when not demoing: `az webapp stop -g t3-campusbook-rg -n t3-campusbook-mvc` (and `-api`). The B1 plan still bills while stopped; to stop billing entirely, scale the plan to F1 or delete the plan after the course.
- If Azure breaks on demo day: `docker compose up --build` locally (see README).

## Troubleshooting

- **App shows "Application Error"**: Portal > web app > Log stream, or `az webapp log tail -g t3-campusbook-rg -n <app>`.
- **Key Vault reference not resolved** (setting shows red in Portal > Configuration): the identity's role assignment can take a few minutes; restart the app.
- **Can't connect to SQL from your laptop**: add your IP to the firewall (above).
