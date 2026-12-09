# CampusBook

Booking site for students and staff at the college: reserve a room (study room, computer lab, meeting room) or borrow equipment (laptop, projector, camera, tripod) for a time slot. Two bookings can never overlap on the same resource.

**Course:** 420-U54-LA · **Team 3 (Youstacoub)**

| Member | Role |
|---|---|
| Yacoub Bakayoko | DevOps & Docs |
| Youcef Si-Ramdane | Backend |
| Mustafa Amin | Frontend |

## Live on Azure

- **App:** https://t3-campusbook-mvc.azurewebsites.net
- **API docs (Swagger):** https://t3-campusbook-api.azurewebsites.net/swagger
- **Report:** [docs/report/420U54L-FinalProject-Team3.pdf](docs/report/420U54L-FinalProject-Team3.pdf)

## Architecture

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
                                                                          ReservationService, ResourceService)
```

| Project | What goes there |
|---|---|
| `src/CampusBook.Core` | Entities, DTOs, repository interfaces, **all business rules** (`ReservationService`, `ResourceService`). No EF, no ASP.NET. |
| `src/CampusBook.Data` | `CampusBookDbContext`, seed data, migrations, repository implementations. `AddCampusBook()` registers everything for DI. |
| `src/CampusBook.Api` | Thin controllers + JWT auth + Swagger. Core exceptions become 400 / 403 / 404 / 409. |
| `src/CampusBook.Mvc` | Identity login, views, `CampusBookApiClient` (typed HttpClient that adds the JWT). Never touches booking tables directly. |
| `tests/CampusBook.Tests` | xUnit tests (conflict rules, cancel/archive, etc.). |

**Conflict rule** (`ReservationService.Overlaps`): a booking is refused if the resource already has an *active* booking where `newStart < existingEnd && newEnd > existingStart`. Back-to-back is allowed; cancelled, rejected and archived bookings do not count. New requests are pending until an admin approves or rejects them. Pending requests hold their slot until a decision is made. Members can cancel their own bookings; admins can cancel any booking. A cancelled booking cannot be cancelled again.

**Nothing is deleted:** retired resources/categories get an `EndDate`; bookings get `CancelledAt` / `ArchivedAt`.

## Getting started (local)

Requirements: .NET 10 SDK, SQL Server LocalDB (comes with Visual Studio) **or** Docker.

### 1. Secrets (once per machine, never committed)

```powershell
# same JWT key in both projects, 32+ characters
dotnet user-secrets set "Jwt:Key" "put-a-long-random-string-here-32-chars-min" --project src/CampusBook.Api
dotnet user-secrets set "Jwt:Key" "put-a-long-random-string-here-32-chars-min" --project src/CampusBook.Mvc
# password for the seeded users
dotnet user-secrets set "Seed:DefaultPassword" "Passw0rd!" --project src/CampusBook.Mvc
```

### 2. Run

Start the API first, then the MVC app (two terminals, or "Multiple startup projects" in Visual Studio / Rider):

```powershell
dotnet run --project src/CampusBook.Api --launch-profile https   # https://localhost:7044/swagger
dotnet run --project src/CampusBook.Mvc --launch-profile https   # https://localhost:7280
```

Both apps apply their migrations on startup and create the `CampusBook` database in LocalDB.

Seeded logins (password = your `Seed:DefaultPassword`):

| Email | Role |
|---|---|
| admin@campusbook.test | Admin |
| member1@campusbook.test, member2@…, member3@… | Member |

Seed data: buildings A and B, 8 rooms, 12 equipment items, sample bookings on Dec 8–9 (including back-to-back ones on A-101 and a cancelled one).

### Testing the API alone in Swagger

In Development, `POST /api/dev/token?role=Admin` (or `Member`) returns a token. Click **Authorize** in Swagger and paste it.

### Run everything with Docker

```powershell
Copy-Item .env.example .env   # then edit the values
docker compose up --build
```

MVC: http://localhost:5000 · API/Swagger: http://localhost:5001/swagger · SQL: `localhost,14333` (sa).

The first start takes 1–2 minutes (SQL Server boots, then migrations + seed data). On a fresh database the API and MVC race to create it; the loser exits and Docker restarts it automatically, so a "Database already exists" line in the logs is expected. Log in with the seeded users and your `SEED_PASSWORD`. Stop with `docker compose down` (add `-v` to wipe the local database).

### Tests

```powershell
dotnet test
```

### Adding a migration (after changing an entity)

```powershell
dotnet ef migrations add <Name> --project src/CampusBook.Data
```

## Azure

All resources are in `t3-campusbook-rg`, region France Central (Canada Central is blocked on Azure for Students): see [docs/azure-deployment.md](docs/azure-deployment.md).

| Resource | Name |
|---|---|
| MVC web app | `t3-campusbook-mvc` |
| API web app | `t3-campusbook-api` |
| SQL server / DB | `t3-campusbook-sqlsrv` / `t3-campusbook-db` |
| Application Insights | `t3-campusbook-insights` |
| Key Vault | `t3-campusbook-kv` |
| Container Registry | `t3campusbookacr` |

## How we work (Git)

- `main` is always deployable. **Never push directly to `main`**: open a PR, CI must pass, one teammate approves.
- Branch names: `feature/<short-name>`, `fix/<short-name>`, `docs/<short-name>` (e.g. `feature/admin-resources`).
- Small PRs, merged often. Pull `main` before starting anything.
- Link the issue in the PR (`Closes #12`).
