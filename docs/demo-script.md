# CampusBook: Demo script (~12 minutes)

Team 3 · Yacoub (DevOps & Docs) · Youcef (Backend) · Mustafa (Frontend)

## Before the demo (30 min before)

- [ ] Latest `main` is deployed (`./scripts/azure-push-images.ps1`) and both apps are **started**:
      `az webapp start -g t3-campusbook-rg -n t3-campusbook-api` (and `-mvc`).
- [ ] Open https://t3-campusbook-api.azurewebsites.net/health (wakes the API, must return `ok`) and https://t3-campusbook-mvc.azurewebsites.net (wakes the MVC). The first load after a stop can take 1–2 min.
- [ ] **Browser 1** (normal window): logged in as `member1@campusbook.test`.
- [ ] **Browser 2** (private window): logged in as `member2@campusbook.test`.
- [ ] **Browser 3** (other browser or profile): logged in as `admin@campusbook.test`.
- [ ] Tabs ready: GitHub repo (PR list + Actions), Azure Portal on `t3-campusbook-rg`, Swagger, a terminal in the repo folder.
- [ ] Pick a demo slot in the future that nobody booked, e.g. **next Monday 10:00–11:00** on **A-101**.
- [ ] Fallback ready (see the end): Docker Desktop running, `.env` filled in.

Password for all seeded users: the `SeedPassword` we put in Key Vault.

---

## 1. Intro: 1 min (Yacoub)

> CampusBook lets students and staff book rooms and borrow equipment for a time slot. The one rule that matters: two bookings can never overlap on the same resource. Members search and book; admins manage resources and approve, cancel or archive bookings. Nothing is ever deleted.

Show the architecture diagram from the report: MVC → JWT → API → Core → Data → Azure SQL.

## 2. Member flow: 3 min (Mustafa)

Browser 1 (member1):

1. **Book** → filter *Category = Study Room, Building = A*, set **From/To = Monday 10:00–11:00** → Search.
   - Only resources free for that whole slot appear.
2. Click **Book** on **A-101** → "Booking request submitted for approval".
3. **My bookings** → the booking shows **Pending**.

Browser 2 (member2):

4. Search the **same slot** → **A-101 is no longer in the list**: a pending booking already holds the slot.
5. Search **11:00–12:00** → A-101 is back: **back-to-back is allowed**.

**Conflict live (the money shot):**

6. In both browsers, search **Monday 14:00–15:00**, so both see A-101 with a Book button.
7. Click **Book** in Browser 2 first → success.
8. Click **Book** in Browser 1 → **error: "A-101 is already booked during that time."** The page was stale, but the API (HTTP 409) refused it.

> Youcef: this check lives in `ReservationService` in the Core project: `newStart < existingEnd && newEnd > existingStart`. And if two requests arrive at the exact same millisecond, the check and the insert run in a serializable SQL transaction, so only one can win. We have a test that does exactly that.

## 3. Admin flow: 3 min (Mustafa, then Youcef)

Browser 3 (admin):

1. **All bookings** → the pending requests from step 2 → **Approve** member1's 10:00 booking, **Reject** the other one.
2. Back in Browser 1, **My bookings** → **Approved**. Rejected slots become free again.
3. **Calendar** → month view of all active bookings.
4. **Manage resources** → **Edit** a resource (change capacity) → saved. **Retire** a resource → it disappears from member searches, but its old bookings are kept.
5. Member cancels: Browser 1 → **My bookings** → **Cancel** → status *Cancelled*, slot free again.

> Nothing is deleted: retired resources get an EndDate, bookings get CancelledAt/ArchivedAt or Rejected.

## 4. API and security: 2 min (Youcef)

1. Open **Swagger** (https://t3-campusbook-api.azurewebsites.net/swagger): show the endpoints, their descriptions and response codes.
2. **Try it out** on `GET /api/resources` without a token → **401 Unauthorized**.
3. Explain:
   - MVC signs in with ASP.NET Identity, creates a short-lived JWT (user id + role) and sends it as `Authorization: Bearer` on every call.
   - `[Authorize(Roles = "Admin")]` → a member calling an admin endpoint gets **403**; cancelling someone else's booking → **403**; overlap → **409**.
4. Terminal: `dotnet test` → **58 tests passed** (or show the green CI run on GitHub). Point at `Create_ConcurrentOverlappingRequests_OnlyOneSucceeds` and the API tests for 401/403/409.

## 5. Azure and DevOps: 2.5 min (Yacoub)

1. **Portal → `t3-campusbook-rg`**: 2 web apps, App Service plan, SQL server + DB, Key Vault, Container Registry, Application Insights.
2. **Web app → Configuration**: settings are **Key Vault references** (green "Resolved"). No secret in GitHub or in App Service; the app reads them with its **managed identity**.
3. **Key Vault → Access control**: the two web apps have *Key Vault Secrets User*.
4. **Container Registry → Repositories**: `campusbook-api` and `campusbook-mvc` images. The apps run as Docker containers.
5. **Application Insights → Live metrics** (click around the site while it's open) or *Failures / Performance*.
6. **GitHub**: Issues as user stories, PRs with green CI (build + tests + Docker build), CodeRabbit review.
7. Problems we solved (one sentence each): region blocked → France/Sweden Central; ACR Tasks blocked → local Docker build; logins lost on restart → data-protection keys stored in SQL.

## 6. Wrap-up: 0.5 min (Yacoub)

> What's next: email notifications on approval, unique category names, time zones. Questions?

---

## Likely questions (who answers)

| Question | Answer (who) |
|---|---|
| Why is the conflict check in Core and not the controller? | Same rule for MVC, Swagger and tests; Core has no web or EF dependency, so it's unit-tested directly. (Youcef) |
| What if two people book at the same time? | Serializable transaction + retry on deadlock; one gets 409. Test `Create_ConcurrentOverlappingRequests_OnlyOneSucceeds`. (Youcef) |
| How does the API know who the user is? | JWT from the MVC app, `sub` = user id, `role` = Admin/Member, signed with the key from Key Vault. (Youcef) |
| Where are the secrets? | User Secrets locally, Key Vault on Azure, read through managed identity + Key Vault references. (Yacoub) |
| Why Sweden Central / France Central and not Canada? | Azure for Students blocks Canada Central and has 0 App Service quota in France Central. (Yacoub) |
| Why is a booking pending? | Admin approval step. Pending already holds the slot so nobody can take it while the admin decides. (Mustafa) |
| How much does it cost? | B1 plan + Basic SQL + Basic ACR, stopped when not used, budget alert on. (Yacoub) |

---

## Fallback: if Azure is down

```powershell
cd C:\Users\Yacoub\source\repos\CampusBook
docker compose up --build
```

MVC: http://localhost:5000 · Swagger: http://localhost:5001/swagger. Same seed data and logins (password = `SEED_PASSWORD` in `.env`). Run the same script; for the Azure part, show the screenshots from the report.
