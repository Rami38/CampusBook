# CampusBook: Final Report

**Course:** 420-U54-LA · **Team 3 (Youstacoub)** · December 2026

| Member | Student # | Role |
|---|---|---|
| Yacoub Bakayoko | 2431671 | DevOps & Docs |
| Youcef Si-Ramdane | 2330097 | Backend |
| Mustafa Amin | 2432352 | Frontend |

**Live site:** https://t3-campusbook-mvc.azurewebsites.net
**API (Swagger):** https://t3-campusbook-api.azurewebsites.net/swagger
**Repository:** https://github.com/Rami38/CampusBook

---

## 1. What CampusBook does

CampusBook is a booking site for students and staff at the college. A member can reserve a room (study room, computer lab, meeting room) or borrow equipment (laptop, projector, camera, tripod) for a time slot.

**Member flow**
- Log in (or register) on the MVC site.
- Search resources by category, building, minimum capacity and time slot. With a time slot, only resources that are free for the whole slot are shown.
- Book a slot. The request is created as **Pending** until an admin approves it.
- See their own bookings with their status (Pending / Approved / Rejected / Cancelled) and cancel an upcoming one.

**Admin flow**
- Add, edit and retire resources and categories.
- See every booking in a list and in a month calendar.
- Approve or reject pending requests, cancel any booking, archive old ones.

**The main rule:** two bookings can never overlap on the same resource. A booking is refused (HTTP 409) if the resource already has an active booking where

```
newStart < existingEnd  &&  newEnd > existingStart
```

Back-to-back bookings (one ends at 10:00, the next starts at 10:00) are allowed. Cancelled, rejected and archived bookings don't block anything.

**Nothing is deleted.** Retired resources and categories get an `EndDate`; bookings get `CancelledAt`, `ArchivedAt` or a `Rejected` status. They are hidden from the normal views but stay in the database.

**Seed data:** 2 buildings (A and B), 7 categories, 20 resources (8 rooms, 12 equipment items), 1 admin, 3 members and sample bookings, including back-to-back bookings on A-101 and a cancelled one.

---

## 2. Architecture

```
Browser ──HTTPS──▶ CampusBook.Mvc ──HTTPS + Authorization: Bearer <JWT>──▶ CampusBook.Api
                   (ASP.NET Identity login,                               (checks JWT + role,
                    creates the JWT)                                        401 / 403)
                        │                                                        │
                        ▼                                                        ▼
                  Identity tables  ◀──────────── same Azure SQL DB ──────────▶ CampusBook.Data (EF Core, repositories)
                                                                                 │
                                                                                 ▼
                                                                          CampusBook.Core (entities, rules,
                                                                          Reservation/Resource/CategoryService)
```

| Project | Responsibility |
|---|---|
| `CampusBook.Core` | Entities, DTOs, repository interfaces and **all business rules** (`ReservationService`, `ResourceService`, `CategoryService`). No EF Core, no ASP.NET. |
| `CampusBook.Data` | `CampusBookDbContext`, seed data, migrations, repository implementations, DI registration (`AddCampusBook()`). |
| `CampusBook.Api` | Thin controllers, JWT validation, role checks, Swagger. Core exceptions are mapped to 400 / 403 / 404 / 409 `ProblemDetails`. |
| `CampusBook.Mvc` | ASP.NET Identity (login, register, roles), Razor views, typed `HttpClient` that adds the JWT to every API call. It never touches the booking tables directly. |
| `CampusBook.Tests` | xUnit unit tests and API integration tests. |

**Why this split:** controllers only receive requests and return results, so the same rules apply whether a booking comes from the website, Swagger or a test. The Core project can be tested without a database or a web server.

### Authentication and authorization

1. The user signs in on the MVC app with ASP.NET Identity (cookie).
2. For each API call, a `DelegatingHandler` (`ApiTokenHandler`) asks `JwtTokenService` for a short-lived JWT with the user's id (`sub`) and role (`role`), signed with the shared key, and puts it in `Authorization: Bearer`.
3. The API validates issuer, audience, lifetime and signature. Endpoints use `[Authorize]` and `[Authorize(Roles = "Admin")]`.
4. No token → **401**. Member calling an admin endpoint, or cancelling someone else's booking → **403**.

### Booking approval and the double-booking race

- New bookings are **Pending** and already hold the slot, so nobody else can grab it while the admin decides. Rejecting frees the slot.
- Two people pressing "Book" at the same instant could both pass the overlap check before either saves. We close this race by running the check and the insert inside a **Serializable** SQL transaction, wrapped in EF Core's execution strategy. SQL Server makes one of the two transactions wait or fail with a deadlock (error 1205); the retry policy retries it, it then sees the first booking and returns 409. A test fires two overlapping bookings concurrently and checks that exactly one succeeds.

### API endpoints

| Method | Route | Who |
|---|---|---|
| GET | `/api/resources?categoryId&buildingId&minCapacity&from&to` | Member, Admin |
| GET | `/api/resources/{id}` | Member, Admin |
| POST / PUT | `/api/resources`, `/api/resources/{id}` | Admin |
| POST | `/api/resources/{id}/retire` | Admin |
| GET | `/api/buildings`, `/api/categories?includeRetired` | Member, Admin |
| POST / PUT | `/api/categories`, `/api/categories/{id}` | Admin |
| POST | `/api/categories/{id}/retire` | Admin |
| GET | `/api/reservations/mine` | Member, Admin |
| GET | `/api/reservations?includeArchived` | Admin |
| POST | `/api/reservations` | Member, Admin |
| POST | `/api/reservations/{id}/approve`, `/reject` | Admin |
| POST | `/api/reservations/{id}/cancel` | Owner or Admin |
| POST | `/api/reservations/{id}/archive` | Admin |
| GET | `/health` | Anyone (used to check the deploy) |

Every endpoint is documented in Swagger from XML comments, with its possible response codes. In Development only, `POST /api/dev/token?role=Admin` returns a test token for Swagger.

![Swagger UI of the deployed API](screenshots/swagger.png)

---

## 3. Azure deployment

All resources are in the resource group **`t3-campusbook-rg`**.

| Need | Azure service | Name | Region |
|---|---|---|---|
| Host the MVC app | App Service (Linux container) | `t3-campusbook-mvc` | Sweden Central |
| Host the Web API | App Service (Linux container) | `t3-campusbook-api` | Sweden Central |
| App Service plan | B1 Linux | `t3-campusbook-plan` | Sweden Central |
| Database | Azure SQL Database (Basic) | `t3-campusbook-db` on `t3-campusbook-sqlsrv` | France Central |
| Monitoring | Application Insights | `t3-campusbook-insights` | France Central |
| Secrets | Key Vault (RBAC) | `t3-campusbook-kv` | France Central |
| Docker images | Container Registry (Basic) | `t3campusbookacr` | France Central |

The resource group itself shows **Canada Central** in the Portal: it was created there before we hit the region block. A resource group's location only stores its metadata; the resources inside it run in the regions above.

![Resources in t3-campusbook-rg (Azure Portal)](screenshots/azure-resource-group.png)

### How it is deployed

- Both apps are Docker images (`campusbook-api`, `campusbook-mvc`) built from multi-stage Dockerfiles and pushed to ACR. Each App Service pulls its image on restart.
- `scripts/azure-setup.ps1` creates every resource and is safe to re-run (it checks what already exists). `scripts/azure-push-images.ps1` builds, pushes and restarts both apps.
- Both apps apply their EF Core migrations on startup, so a fresh database gets its tables and seed data automatically.
- `/health` on the API and the home page on the MVC are used to check that a deploy is up.

### Secrets

No password, connection string or key is in GitHub.

- **Locally:** .NET User Secrets (`Jwt:Key`, `Seed:DefaultPassword`) or a git-ignored `.env` for Docker Compose.
- **On Azure:** the secrets `SqlConnection`, `JwtKey` and `SeedPassword` live in Key Vault. Each web app has a **system-assigned managed identity** with the *Key Vault Secrets User* role, and its app settings are **Key Vault references** (`@Microsoft.KeyVault(VaultName=t3-campusbook-kv;SecretName=JwtKey)`). The Portal shows them as "Resolved".
- The SQL firewall only allows Azure services and the IP addresses of our own machines.
- Both apps are HTTPS-only.

Status of the Key Vault references on the live apps (from Azure's `configreferences/appsettings` endpoint; names only, no secret values):

| Web app | App setting | Key Vault secret | Status | Identity |
|---|---|---|---|---|
| `t3-campusbook-api` | `ConnectionStrings__CampusBook` | `SqlConnection` | Resolved | System-assigned |
| `t3-campusbook-api` | `Jwt__Key` | `JwtKey` | Resolved | System-assigned |
| `t3-campusbook-mvc` | `ConnectionStrings__DefaultConnection` | `SqlConnection` | Resolved | System-assigned |
| `t3-campusbook-mvc` | `Jwt__Key` | `JwtKey` | Resolved | System-assigned |
| `t3-campusbook-mvc` | `Seed__DefaultPassword` | `SeedPassword` | Resolved | System-assigned |

### CI

GitHub Actions (`.github/workflows/ci.yml`) runs on every pull request: restore, build, `dotnet test`, then builds both Docker images. `main` is protected by convention: every change went through a pull request with a passing CI run, and CodeRabbit added an automatic review.

![GitHub Actions: CI and deploy runs on main](screenshots/github-actions.png)

### Problems we hit and how we solved them

| Problem | Fix |
|---|---|
| `RequestDisallowedByAzure`: Azure for Students blocks Canada Central (our planned region). | Moved everything to France Central, one of the 5 allowed regions. |
| `MissingSubscriptionRegistration` on a new subscription. | The setup script registers the resource providers (Web, Sql, KeyVault, ContainerRegistry, Insights…) first. |
| App Service quota is 0 in France Central (B1 and F1). | Put the App Service plan in Sweden Central. The apps still use SQL, Key Vault and ACR in France Central. |
| SQL free offer not available on our subscription. | The script falls back to the Basic tier (~5 USD/month). |
| `TasksOperationsNotAllowed`: ACR Tasks (`az acr build`) are blocked on student subscriptions. | Build the images with local Docker (`--platform linux/amd64`) and push them. |
| `az.cmd` on Windows breaks on `;` `(` `)` `\|` inside Key Vault references and connection strings. | Pass app settings and the container image to `az` through JSON files. |
| Demo users were silently not created on Azure. | The seed password had no symbol, which ASP.NET Identity's default rules reject. The script now validates the password before running. |
| Users were logged out and the login/register forms failed after every restart. | ASP.NET data-protection keys were stored inside the container and lost on restart. They are now stored in the database (`DataProtectionKeys` table). |

### Cost control

- Cheapest tiers that work: B1 plan, Basic SQL, Basic ACR.
- Budget alert on the subscription (Cost Management).
- Web apps stopped when we are not demoing; the plan and DB can be deleted after the course.

---

## 4. Testing

**58 automated tests**, all passing, run on every pull request.

| Area | Tests | Examples |
|---|---|---|
| Conflict rule & bookings (`ReservationServiceTests`) | 27 | overlap rule truth table, back-to-back allowed, same time on another resource allowed, booking over a cancelled one allowed, end before start, in the past, longer than 8 h, retired resource, member can't cancel someone else's booking, admin can, archive keeps the row, pending → approved / rejected, **two concurrent overlapping requests → only one succeeds** |
| Resources (`ResourceServiceTests`) | 13 | search filters, free-slot search, retired resources hidden, retired category can't be used, retire never deletes |
| Categories (`CategoryServiceTests`) | 10 | create/update validation, retire sets the end date once, unknown id → 404 |
| API end to end (`ApiIntegrationTests`, `WebApplicationFactory`) | 8 | no token → **401**, member on admin endpoint → **403**, admin creates resource → **201**, overlapping booking → **409**, back-to-back → **201**, approval needs admin |

Unit tests use EF Core InMemory and a fake clock, so they don't depend on the current date. Integration tests start the real API in memory with a test JWT key.

**Manual tests on Azure:** login as admin and member, register a new account, search, book, conflict message, cancel, admin approve/reject, Swagger with and without a token (401), Key Vault references resolved, `/health` returns 200.

The CI runs shown in section 3 run all of these tests on every pull request and every merge to `main`.

---

## 5. How we worked

- **GitHub Issues** as user stories with acceptance criteria, labelled (`frontend`, `backend`, `devops`, `docs`, `priority-high`) and assigned.
- **Feature branches + pull requests** (`feature/…`, `fix/…`, `docs/…`), linked to their issue with `Closes #n`. CI must pass before merging; a teammate reviews.
- **Split:** Youcef: Core services, conflict and race logic, tests. Mustafa: MVC views (member pages, admin resources, bookings, calendar, approval). Yacoub: repo setup, CI, Docker, Azure, Key Vault, deployment scripts, Swagger docs, report.

### Plan vs. reality

| Week | Planned | What happened |
|---|---|---|
| 12–13 (Nov 17–25) | Scaffold, Identity + JWT, member flow | We started late; the skeleton (projects, Identity + JWT, conflict rule, seed data) was set up in one go at the start of the work. |
| 14 (Nov 28–Dec 2) | Admin flow, ≥ 15 tests, Docker, Azure live | Admin pages, 58 tests, Docker images and the Azure deployment were all done, but later than Dec 2 because of the Azure for Students restrictions above. |
| 15 (Dec 5–9) | Freeze, report, demo | Category service, race-condition fix, booking approval, login fix, report and demo. |

---

## 6. Known limitations and what we would do next

- Two categories can have the same name (no uniqueness check).
- Booking status is stored as text (`Pending` / `Approved` / `Rejected`); an enum would be safer.
- No email notification when a booking is approved or rejected.
- Times are stored as entered (no time-zone handling); fine for a single campus.
- The GitHub "Deploy" workflow is ready but we deploy with the script, because ACR Tasks are blocked and publish profiles need extra setup on our subscription.
- *(Team: list any frontend issue still open at the freeze here, e.g. #13 book from the details page, #16 past vs upcoming.)*

---

## 7. AI disclosure

- **DAFi:** transcription and summary of the in-class project briefing, used as our reference for the requirements.
- **Claude (Anthropic):** help with the proposal draft, the repository skeleton, the Azure setup scripts and troubleshooting, code review of pull requests, and the first draft of this report and the demo script. Everything was reviewed, tested and edited by the team.
- **CodeRabbit:** automatic review comments on pull requests.

*(Team: adjust this section so it matches exactly what each of us used.)*
