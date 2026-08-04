# CLAUDE.md

Context file for Claude (or any dev) picking this repo up in a future session.
Read this before touching code.

## What this is

HunarLink — "A Community Skill Exchange and Credit-Based Service Platform with
Workflow Assistant." An FYP (final year project) for BSCS students Saad Ali
and Ansar Hussain. Full requirements live in the source docs the team
supplied:

- `docs/HunarLink_SRS_v1_1.docx` — System Requirements Specification. This is
  the authoritative source for functional requirements (FR-1..FR-12), the
  data model (Section 9), and use cases (Section 8). When in doubt about what
  a feature should do, check here first.
- `docs/HunarLink_HighFidelity_UI.html` — 42 high-fidelity wireframes (22 web
  + 20 mobile screens) with the actual design system (colors, type, spacing).
  This is the single source of visual truth — don't invent new tokens, pull
  from this file's `:root` CSS variables.
- `docs/FYP_Topic_Approval_Form.pdf` — approved scope. Notably: **no real
  money, no blockchain, no native mobile app, no custom LLM/NLP** — Hunar Bot
  is rule-based/API-assisted only and must always go through the same backend
  workflows a human user would trigger.
- `docs/HunarLink_Checkpoint2_Deliverables_v1_6.docx` — checkpoint template
  the students submit against. Its "Notes on Ownership" section requires
  disclosing AI assistance — if you (Claude) write substantial code here, the
  students should say so in that section, not hide it.

## Tech stack (decided, don't relitigate without discussion)

- **Backend:** ASP.NET Core Web API (.NET 8), Entity Framework Core
  (Code First), SQL Server. Monolith — one solution, layered class libraries,
  no microservices, no CQRS/MediatR. JWT bearer auth. BCrypt for password
  hashing (not ASP.NET Core Identity's full membership system — kept the User
  entity a plain POCO instead of inheriting IdentityUser, since Identity's
  generic constraints add ceremony this project doesn't need).
- **Frontend:** React + TypeScript (Vite), plain CSS Modules using the design
  tokens ported into `frontend/src/styles/theme.css`. No Tailwind, no UI
  library — the brief already has a bespoke design system, so we replicate it
  exactly rather than reinvent one. **One responsive web app** — the "mobile"
  wireframes are a breakpoint of this same app, not a separate build.
- **Architecture:** `Domain` → `Application` → `Infrastructure` → `Api`, plus
  a dependency-free `Shared` project. Application depends only on Domain +
  Shared; Infrastructure implements Application's interfaces; Api wires
  everything together in `Program.cs`. Standard repository pattern only where
  it earns its keep (currently: `IUserRepository` for auth) — don't wrap
  every entity in a generic repository "just in case."

## ⚠️ Known limitation from how this was built

This solution was built in a sandbox with no .NET SDK preinstalled and,
more importantly, **no reachable route to `api.nuget.org`** (blocked at the
network layer, not a missing tool). Here's exactly what that means and what
was actually verified, rather than just claimed:

- **Frontend (`frontend/`):** fully built and verified — every screen,
  including the newer Landing/Register/OTP Verify pages added in a later
  session. `npx tsc -b` (zero type errors), `npx vite build` (successful
  production bundle), and `npx oxlint` (0 errors, 2 pre-existing fast-refresh
  warnings unrelated to auth) all ran for real.
- **`HunarLink.Domain` and `HunarLink.Shared`:** the .NET SDK *was* installed
  in both sandbox sessions (Ubuntu ships `dotnet-sdk-8.0` in its own package
  repos), and both projects **compiled successfully with `dotnet build`** in
  the first session — verified for real, because neither has any external
  NuGet dependency. In the follow-up session that added Register/OTP, the
  same `api.nuget.org` block reappeared (403 Forbidden) before `dotnet
  restore` could even resolve these two zero-dependency projects, so that
  specific compiler run wasn't repeated — nothing in the diff to Domain
  (new `User.OtpCode`/`OtpExpiresAtUtc`/`OtpSentAtUtc` properties) or Shared
  (`ConflictAppException`) is syntactically novel enough to worry about, but
  treat it as unverified until you run it yourself.
- **`HunarLink.Application`, `HunarLink.Infrastructure`, `HunarLink.Api`,
  and the test project:** all reference real NuGet packages (FluentValidation,
  EF Core, JWT libraries, BCrypt, xUnit, etc.) that could not be downloaded
  in either sandbox session — `dotnet restore` failed with NU1301/`403
  Forbidden` against `api.nuget.org` regardless of SDK version. This is a
  network allowlist restriction in these specific environments, not a
  problem with the code. These three projects (plus the Register/OTP
  additions to Application/Infrastructure/Api in the second session) were
  hand-written and carefully reviewed but **not compiler-verified**.

**First thing to do in a real dev environment (where nuget.org is reachable, e.g. your own machine):**
```bash
cd HunarLink
dotnet restore
dotnet build
```
Fix whatever surfaces — most likely candidates: a package version bump
(versions pinned in each `.csproj` were current as of early 2026 but may
have moved on) or a small namespace/using typo. Nothing here is
architecturally risky, just unverified by a compiler so far.

## Running it like an MVC project (single F5, one project owns the UI)

`HunarLink.Api` proxies to `frontend/` during development using
[`Microsoft.AspNetCore.SpaProxy`](https://www.nuget.org/packages/Microsoft.AspNetCore.SpaProxy).
There is no `frontend.esproj` project — the `Microsoft.VisualStudio.JavaScript.Sdk`
it depends on isn't reliably available across Visual Studio installs, so the
frontend is just a plain folder with its own `package.json`, run independently
(`npm install && npm run dev`) rather than as a project VS loads. Concretely:

- `HunarLink.Api.csproj` references `Microsoft.AspNetCore.SpaProxy` and sets
  `SpaProxyServerUrl` (Vite's default, `http://localhost:5173`) and
  `SpaProxyLaunchCommand` (`npm run dev`) directly as MSBuild properties —
  no `.esproj` needed for either.
- `HunarLink.sln` does not list `frontend/` as a project; it's just a folder
  on disk next to `src/`.
- `Properties/launchSettings.json` sets
  `ASPNETCORE_HOSTINGSTARTUPASSEMBLIES=Microsoft.AspNetCore.SpaProxy`, which
  activates the proxy.

**In Visual Studio:** open `HunarLink.sln`, set `HunarLink.Api` as the
startup project (the default), hit F5. SpaProxy spawns `npm run dev` as a
child process on first request and transparently forwards every non-API
request to it — you get one running app, one debug session, React's hot
reload still works underneath. No manual multi-startup config, no manually
opening a second terminal for `npm run dev`.

**From the CLI**, it's the same idea, just start the dev server yourself
first since there's no IDE to spawn it for you:
```bash
cd frontend && npm run dev &          # leave running
cd src/HunarLink.Api && dotnet run    # http://localhost:5115 now serves the whole app
```

**Production / single deployable** (no proxy, no Node process at runtime —
just static files): build the frontend and copy its output into `wwwroot`;
`Program.cs`'s `MapFallbackToFile("index.html")` serves it directly, and
`ASPNETCORE_HOSTINGSTARTUPASSEMBLIES` is only set in the dev launch profiles,
so SpaProxy never activates outside Development.
```bash
cd frontend && npm run build && cp -r dist/. ../src/HunarLink.Api/wwwroot
```

**If SpaProxy doesn't behave exactly as described** — its wiring is
sensitive to the installed Visual Studio/SDK version, and I could not
install Visual Studio in the sandbox this was built in to confirm the exact
behavior end to end. The fallback is simply: run `npm run dev` yourself in a
terminal, then F5 `HunarLink.Api` — functionally identical, just one extra
terminal window instead of Visual Studio managing it for you.

## How to run

### Backend
```bash
cd src/HunarLink.Api
dotnet user-secrets init
dotnet user-secrets set "Jwt:Secret" "<a long random string, 32+ chars>"
# Point ConnectionStrings:DefaultConnection at your SQL Server instance
# (appsettings.json ships a LocalDB default that works out of the box on Windows)
dotnet ef migrations add InitialCreate -p ../HunarLink.Infrastructure -s .
dotnet ef database update -p ../HunarLink.Infrastructure -s .
dotnet run
```
Swagger comes up at `/swagger` in Development. On first run, `DbSeeder`
creates predefined Categories/Locations and three demo accounts (see below).

### Frontend
```bash
cd frontend
npm install
cp .env.example .env   # defaults to http://localhost:5115/api
npm run dev
```

### Demo accounts (seeded automatically, password for all: `Passw0rd!`)
| Role      | Email                  |
|-----------|-------------------------|
| Requester | ayesha@example.com      |
| Provider  | bilal@example.com       |
| Admin     | admin@hunarlink.app     |

## Current status

**Done:** solution structure (all 5 projects + test project), full Domain
entity set matching SRS Section 9, and the full auth flow end-to-end:
**Landing** (marketing screen at `/`), **Register** (`/register` →
`POST /api/auth/register`, creates an unverified user + wallet, issues a
4-digit OTP), **OTP Verify** (`/verify` → `POST /api/auth/verify-otp`,
auto-advancing/auto-submitting digit boxes, resend with cooldown via
`POST /api/auth/resend-otp`, verifying logs the user straight in), and
**Login** (`/login` → `POST /api/auth/login` → EF Core → JWT → role-based
redirect). Unit tests cover `AuthService` for all four flows (login,
register, verify, resend — happy paths + failure cases).

Since there's no real SMS/email gateway in the approved scope, OTPs are
logged via `ILogger` (same pattern `DbSeeder` already uses for demo
passwords) rather than actually sent anywhere — check the API console
output to get the code during a demo/test run.

Also done, full-stack (API + React), end to end:
- **Forgot Password** (`/forgot-password`) — `POST /api/auth/forgot-password`
  (issues a 4-digit reset code, reusing the OTP fields on `User`; the response
  is identical whether or not the account exists, to prevent account
  enumeration) and `POST /api/auth/reset-password` (verifies the code, sets the
  new password, and marks the account verified). Two-step React page reusing
  `AuthLayout`. Unit-tested in `AuthServiceTests`.
- **Dashboard** (`/dashboard` + `/provider/dashboard`) — `GET /api/dashboard`,
  role-aware: credit balance, stat tiles (open/active/rating), a balance-trend
  sparkline reconstructed from recent transactions, the user's active requests,
  and a recent-activity feed. Served by `DashboardService` over five focused
  read repositories.
- **Explore** (`/explore`) — `GET /api/explore/filters` and
  `GET /api/explore/requests?locationId=&categoryId=&maxCredits=&search=`.
  Filter panel (area select, category chips, credit slider, debounced search)
  driving a live open-requests list, excluding the caller's own requests.

The new screens live behind a shared `AppShell` (dark sidebar + topbar) under
`frontend/src/components/layout/`, with reusable `Coin`/`Chip`/`StatusPill`/
`Sparkline` primitives under `components/ui/`. The sidebar shows the full nav
but only Dashboard/Explore are wired; the rest are flagged "Soon". The Explore
"Place bid" button is intentionally disabled — bidding is the separate
`w-placebid` screen, not in this scope.

⚠️ **One migration to apply before running these:** a `CreditBudget`
`decimal(18,2)` column was added to `ServiceRequests` (the wireframes show a
credit budget on every request; the entity didn't model it). The migration
`20260729140000_AddServiceRequestCreditBudget` is committed but **not yet
applied to any database** — run `dotnet ef database update -p
../HunarLink.Infrastructure -s .` from `src/HunarLink.Api`. `DbSeeder` was also
re-enabled and extended (it was fully commented out): it now migrates + seeds
categories, locations, three demo accounts, plus demo requests/bids/
transactions/ratings/activity so Dashboard and Explore have real data. Every
step is idempotent and guarded, safe on every startup.

Also done, full-stack (API + React), end to end:
- **Post Request** (`/requests/new`, FR-3, wireframe w-post) —
  `GET /api/requests/form-options` (predefined categories + areas) and
  `POST /api/requests` (creates an Open `ServiceRequest` for the caller; title/
  area/category/budget validated by `CreateRequestValidator`). Two-column form
  + tips card + escrow banner, matching the wireframe. Sidebar "Post request"
  is now wired.
- **View Bids / Request detail** (`/requests/:id`, FR-4, wireframe w-bids) —
  `GET /api/requests/{id}` returns the request plus every bid, each carrying a
  provider reputation summary (avg rating, rating count, completed-job count)
  and a computed "Best value" flag (lowest open ask). Visible to the owner and
  to any provider who bid; anyone else gets 403. `POST /api/requests/{id}/assign`
  runs the assignment workflow (UC-6): request → Assigned, chosen bid →
  Accepted, the rest → Rejected, **and the bid's credits are debited from the
  requester's wallet as one atomic `Spend` `CreditTransaction`** (FR-7 —
  "credits held, not spent, until assign") with a balance guard and an activity
  entry for both parties. Owner-only, Open-only. Dashboard active-request rows
  now link here. All of `RequestService` is unit-tested
  (`tests/.../Features/Requests/RequestServiceTests.cs`).

No schema change was needed for either module — they reuse the existing
`ServiceRequest`/`Bid`/`Wallet`/`CreditTransaction`/`ActivityLog` tables and
the `AssignedBidId` column, so there's **no new migration** to apply.

Also done, full-stack (API + React), end to end:
- **Place Bid** (`/requests/:id/bid`, FR-4, wireframe w-placebid) —
  `GET /api/requests/{id}/bid-context` (request summary, the open competing
  bid amounts, the caller's own reputation/balance standing) and
  `POST /api/requests/{id}/bids` (creates a `Submitted` `Bid`; one bid per
  provider per request, enforced before hitting the unique index). Explore's
  "Place bid" button now routes here (no longer disabled).
- **Provider Profile** (`/providers/:id`, FR-2/FR-9, wireframe w-provider) —
  `GET /api/providers/{id}` returns a provider's reputation (average rating +
  count), completed-job count, area + "member since" year (from
  `User.DefaultLocation`/`CreatedAtUtc`), their `SkillProfile` entries as chips,
  and their individual received `Rating`s as a review list. Read-only, reached
  via "View profile" on a bid card (View Bids screen). `SkillProfile` had no
  repository/service/seed data before this — added `ISkillProfileRepository`
  and seeded three demo skills for Bilal. `IRatingRepository` gained
  `GetReceivedRatingsAsync` (individual reviews; the existing methods only
  returned aggregates). No "on-time %" field exists anywhere in the SRS data
  model or Domain, so that wireframe stat was intentionally dropped rather
  than inventing a column for it.
- **My Jobs** (`/jobs`, FR-4/FR-6, wireframe w-myjobs) — `GET /api/jobs`
  returns three role-aware tabs (Active / Bids sent / Completed), each a list
  of `{requestId, bidId, title, counterparty, credits, status}` rows; the
  counterparty and credits are the *other* party and the *assigned* bid
  amount once one exists, falling back to the request's budget beforehand.
  `POST /api/jobs/bids/{bidId}/withdraw` sets a still-`Submitted` bid to
  `Withdrawn` (own-bid-only, logged to `ActivityLog`) — the "Withdraw" row
  action on the "Bids sent" tab. "Update status" (Active tab) and "Rate"
  (Completed tab) are rendered disabled with a tooltip, since their target
  screens (Job Tracking, Rate & Review) aren't built yet — confirmed with the
  user rather than assumed. Sidebar "My jobs" is now wired.

**Not started:** Wallet screen, Ratings (Rate & Review), Admin panel, Hunar
Bot, Job Tracking. `/admin` is still the `PlaceholderDashboard` so an Admin
login lands somewhere real.

**Next screen to build:** Job Tracking (`w-track`, FR-6/UC-7) and Rate &
Review (`w-rate`, FR-9/UC-10) are the natural follow-ons — My Jobs' "Update
status" and "Rate" actions link to them once they exist. Confirm with the
user before assuming.

## Conventions

- One feature = one folder under `Application/Features/<FeatureName>` with
  `DTOs/` and `Services/` inside it. Mirror this in the frontend under
  `frontend/src/features/<featureName>/`.
- Every entity inherits `Domain.Common.BaseEntity` (`Id`, `CreatedAtUtc`,
  `UpdatedAtUtc`) — don't redeclare these.
- Controllers stay thin: validate (FluentValidation) → call one Application
  service method → wrap result in `ApiResponse<T>`. No business logic in
  controllers.
- Expected failures throw `AppException` subclasses (see
  `HunarLink.Shared.Exceptions`); the global `ExceptionHandlingMiddleware`
  turns these into the right HTTP status + `ApiResponse<T>` body. Don't
  return raw `BadRequest()`/`Unauthorized()` from a controller for a business
  rule — throw instead, so the shape stays consistent everywhere.
- Frontend API calls go through `src/api/httpClient.ts` (adds the JWT header
  automatically) and `extractErrorMessage()` for consistent error text — new
  API modules should follow the pattern in `src/api/authApi.ts`.
- Don't add Tailwind, MUI, Bootstrap, or any component library — this project
  uses CSS Modules against the ported design tokens in `theme.css`.
