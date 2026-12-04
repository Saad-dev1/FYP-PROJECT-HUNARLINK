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
| Account | Email                  | Notes |
|---------|-------------------------|-------|
| Member  | ayesha@example.com      | Requests services; also lists Tutoring/Design skills on a fresh seed |
| Member  | bilal@example.com       | Has Home Repair skills, so can bid |
| Admin   | admin@hunarlink.app     | |

**Presentation demo data:** `scripts/reset-demo-data.sql` wipes every member
account and its data (keeps admin, categories, areas) and builds a two-person
story: **Saad Ali** (`saad@gmail.com`) and **Ansar Hussain**
(`ansar@gmail.com`), both `Passw0rd!`, each requesting and providing. It sets
up one job of every state for a live demo (awaiting confirmation, assigned,
open with a bid, open without bids, cancelled + refund, a rating left to give)
and checks wallet balances against the ledger before committing. Re-run it to
restore the demo after a presentation:
`sqlcmd -S "(localdb)\MSSQLLocalDB" -d "Hunar-Link" -E -b -f 65001 -i scripts\reset-demo-data.sql`.
Restart the API afterwards if LocalDB had been stopped (a running API keeps
LocalDB's old pipe address and fails every DB call with a 500). If Claude
runs sqlcmd from its own sandboxed shell, the LocalDB process it starts can
block the user's Visual Studio/terminal from starting LocalDB ("SQL Server
process failed to start"); run `sqllocaldb stop MSSQLLocalDB` from that shell
when done, or have the user run the script from their own terminal.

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

Also done, full-stack (API + React):
- **Job Tracking + credit release** (`/jobs/:id`, FR-6/FR-7, wireframe w-track) —
  `TrackingService` (`Features/Tracking`) + `TrackingController`:
  `GET /api/jobs/{id}/tracking`, `POST .../start` (provider, Assigned →
  InProgress), `POST .../mark-complete` (provider; sets
  `CompletionRequestedAtUtc` — "awaiting confirmation" is InProgress with that
  timestamp set, so the status enum keeps its strict three-step order), and
  `POST .../confirm` (requester; InProgress → Completed **and** the provider's
  wallet is credited with an `Earn` `CreditTransaction` in the same
  `SaveChanges`, completing the escrow started at assignment). Out-of-sequence
  calls, wrong-role calls and a second confirm (no double payment) are rejected
  with 409/403. Four nullable timestamps were added to `ServiceRequest`
  (`AssignedAtUtc`, `StartedAtUtc`, `CompletionRequestedAtUtc`,
  `CompletedAtUtc`) for the progress bar; `AssignBidAsync` now stamps
  `AssignedAtUtc`. My Jobs' "Update status" links here for Assigned/InProgress
  rows. Unit-tested in `TrackingServiceTests`. The wireframe's "Raise a
  dispute" button is intentionally omitted (automated dispute resolution is out
  of scope).

⚠️ **One migration to apply:** `20261202055213_AddJobTrackingTimestamps` (the
four columns above) — run `dotnet ef database update -p
../HunarLink.Infrastructure -s .` from `src/HunarLink.Api`. Seeded
Assigned/InProgress demo requests have null timestamps; the page falls back to
generic step labels for those.

Also done, full-stack (API + React): **one account type for requesting and
providing.** Requester/Provider are no longer chosen at signup. Every normal
user is a `Member` (`UserRole` is now `Member`/`Admin`) who can do both; what a
person is on a given job (Requester or Provider) is per-job, and the
`Role` on My Jobs rows says which. Dashboard shows "My active requests" and
"My work" together; My Jobs merges both sides in each tab. Being a provider is
**having at least one skill**: `/profile` (`ProfilePage`, API under
`/api/me/profile` and `/api/me/skills`, `Features/Profile`) lets a member edit
their name/default area and add/edit/remove skills (max 10, no duplicates), and
`PlaceBidAsync`/`GetBidContextAsync` refuse to bid without one (Place Bid then
links to `/profile`). Migration `MergeRequesterProviderIntoMember` rewrites
existing `Requester`/`Provider` users to `Member`; it runs automatically on API
startup (the seeder migrates). The register request no longer has a `role`.

Also done, full-stack (API + React): **cancellation + refund** and
**cold-start credits**.
- `POST /api/requests/{id}/cancel` (`Features/Cancellation`): the requester may
  cancel while Open (no credits held, bidders are told) or Assigned (escrow is
  refunded); the assigned provider may back out while Assigned or InProgress
  (not once they've marked it done). A requester can NOT cancel once work has
  started (no automated disputes in scope). The refund is a `Refund`
  `CreditTransaction` committed in the same `SaveChanges` as the status change;
  the concurrency tokens on `Status`/`Wallet.Balance` stop a racing double
  cancel from refunding twice. Tracking shows a Cancelled state (who, why,
  refunded) and a Cancel / Back out control; open requests get "Cancel request".
- `CreditPolicy` (`Application/Common`): `WelcomeCredits` (100) granted once
  when an account is first verified (`User.WelcomeCreditsGrantedAtUtc` makes it
  idempotent; password reset on an already-verified member never grants it) and
  `FirstJobBonus` (20) added to a provider's wallet when their first job is
  confirmed, only if that job was worth at least `FirstJobMinimumCredits` (20)
  so token jobs can't farm it. Both are ledger entries (`AdminAdjustment`).
- Migration `AddCancellationAndWelcomeCredits` (4 nullable columns); like the
  others it runs automatically on API startup.

Also done: **My Profile redesign.** `/profile` is now read-only by default
with "Edit profile" (name, default area, a new `User.Bio` "about me", max 500
chars) and "Edit skills" buttons that switch each section into edit mode, plus
a stats row (rating, jobs completed, requests posted, skills), the member's
received reviews, and a link to their public provider profile. Migration
`AddUserBio` adds the column (auto-applied on startup).

Also done: **UI polish pass** (audited in the browser at desktop and phone
widths). Top bar pins the credit chip + account menu to the right edge and
the chip now shows on every page (`GET /api/me/balance`; `AppShell` fetches it
when the page doesn't pass one). Explore's result count sits above both
columns so the filter card aligns with the first card, the filter card is
sticky on desktop, and on phones filters collapse behind a "Filters" toggle
above the list. My Jobs rows become stacked cards on phones. Row actions use
one pill style. Fixed-width page caps were removed so pages fill the content
area.

Also done: **visual refresh** (from a reference mockup the user shared).
Category icon tiles (`components/ui/CategoryIcon.tsx`, one icon + tint per
predefined category) on Explore and Dashboard rows; Explore has category tabs
above the list and meta rows with icons; dark profile hero with verified
badge, icon chips and an outlined Edit button; stat cards with icon circles;
sidebar with gradient active item and footer; top-bar search with a working
Ctrl/Cmd+K shortcut. Deliberately NOT copied from the mockup: a PKR wallet
badge (no real money), a support-team card, and a notification bell (no
notifications module yet).

Also done, full-stack (API + React):
- **Rate & Review** (`/jobs/:id/rate`, FR-9/UC-10, wireframe w-rate) —
  `GET/POST /api/jobs/{id}/rating` (`Features/Ratings`). Once a job is
  Completed, each party (requester and assigned provider) can rate the other
  1-5 stars with an optional comment, once per job (also a unique index). Only
  the two parties may rate; the ratee gets an activity entry. My Jobs'
  Completed tab shows "Rate" (or "Rated ✓") via `JobItemDto.CanRate/HasRated`;
  Job Tracking links to it after completion. Ratings feed the reputation on
  bids, profiles and the dashboard.
- **Credit Wallet** (`/wallet`, FR-7/FR-8/UC-8/UC-9, wireframe w-wallet) —
  `Features/CreditWallet` (namespace is `CreditWallet`, not `Wallet`, which
  clashes with the entity): `GET /api/wallet` (balance, escrow held, month net,
  30-day earned/spent, trend), `GET /api/wallet/transactions?skip&take`
  (paged history, signed amounts), `POST /api/wallet/transfer` (send credits by
  email/phone: both wallets, both ledger entries and both notifications commit
  in one save; max `CreditPolicy.MaxTransferAmount`; recipient must be an
  active, verified Member; unknown/ineligible recipients all look like "not
  found"). The page has a balance hero, transfer form, history with load-more,
  client-side CSV export, a 30-day trend, and the top-bar credit chip links to
  it. `CreditMath` holds the shared signed-amount/trend helpers.
  Not built from the wireframe: "Request credits" (no such flow in scope).

Also done, full-stack (API + React): **service type, on-site visits and chat**.
- `ServiceRequest.ServiceMode` (`Physical`/`Digital`), chosen on Post Request
  and shown on Explore/request detail.
- Visit charge: `Bid.VisitCharge` is part of the bid (max
  `CreditPolicy.MaxVisitCharge`, physical jobs only). Assigning a physical job
  sets a 4-digit `ArrivalCode` shown to the requester; the provider enters it
  (`POST /api/jobs/{id}/arrive`) before they can start. If the job then doesn't
  go ahead (either side cancels, or a revised quote is rejected) the provider
  keeps the visit charge and the rest is refunded.
- Revised quote: one per job, after arrival (`POST .../revise-quote`); the
  requester accepts (difference held or refunded) or rejects (job cancelled,
  visit charge paid) via `.../revise-quote/accept|reject`. Fields live on
  `ServiceRequest` (`RevisedCreditAmount`, `OriginalCreditAmount`,
  `RevisionStatus`, ...). Accepting updates the assigned bid's amount.
- Chat (`Features/Chat`, `/messages`): a conversation is (request, provider);
  providers can message any request before bidding ("Ask a question" on
  Explore), requesters can message bidders. Polls every 4 s (no SignalR).
  Photos: a camera button attaches an image, resized in the browser to a
  JPEG data URL (max 1280px) and stored in `ChatMessage.ImageDataUrl`
  (migration `AddChatImage`, also hand-written).
- Migration `AddVisitQuoteChatAndServiceMode` was written by hand (the API was
  running, and `dotnet-ef` isn't installed), with the snapshot updated to match.
  It applies on API startup like the others. No unit tests were added for these
  three features yet.

**Not started:** Admin panel (with the fraud-detection queue), Hunar Bot,
Notifications and Settings screens. `/admin` is still the
`PlaceholderDashboard` so an Admin login lands somewhere real.

**Next screen to build:** Admin panel (`w-admin`, FR-10) — flagged-items queue
(duplicate-transaction / circular-transfer rules), users/requests/bids/
transactions monitoring. Confirm with the user before assuming.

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
