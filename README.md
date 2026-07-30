# HunarLink

A community skill exchange and credit-based service platform with a guided
workflow assistant (Hunar Bot). Final Year Project — BSCS.

> **New to this repo?** Read [`CLAUDE.md`](./CLAUDE.md) first — it has the
> full architecture rationale, known limitations, run instructions, and demo
> credentials. This README is just a quick pointer.

## Structure

```
HunarLink/
├── HunarLink.sln
├── src/
│   ├── HunarLink.Domain          # entities, enums — no dependencies
│   ├── HunarLink.Application     # DTOs, service interfaces/implementations, validation
│   ├── HunarLink.Infrastructure  # EF Core, JWT, password hashing, repositories
│   ├── HunarLink.Shared          # ApiResponse<T>, exceptions, constants
│   └── HunarLink.Api             # ASP.NET Core Web API (controllers, Program.cs)
├── tests/
│   └── HunarLink.Application.Tests
├── frontend/                     # React + TypeScript (Vite), one responsive web app
└── docs/                         # SRS, approved wireframes, topic approval form
```

## Status

✅ Landing, Register, OTP Verify, Login — full auth flow, end to end
✅ Forgot Password, Dashboard, Explore — full stack (API + React), end to end
✅ Post Request, View Bids / Request detail (with assign workflow) — full stack, end to end
⬜ Everything else in the SRS — see CLAUDE.md's "Current status" section

> ⚠️ Dashboard/Explore added a `CreditBudget` column to `ServiceRequests` —
> run `dotnet ef database update` (below) before first use. See CLAUDE.md's
> "Current status" for the one migration to apply and the extended demo seed.

## Quick start

**Visual Studio:** open `HunarLink.sln`, make sure `HunarLink.Api` is the
startup project (default), hit F5. It launches the React dev server for you
and proxies to it — one app, one debug session, same feel as F5-ing an MVC
project. See CLAUDE.md's "Running it like an MVC project" section for how
this is wired and what to do if it doesn't behave as expected.

**CLI:**
```bash
# Terminal 1 — frontend
cd frontend
npm install
cp .env.example .env
npm run dev

# Terminal 2 — backend (also seeds the demo accounts below on first run)
cd src/HunarLink.Api
dotnet user-secrets init
dotnet user-secrets set "Jwt:Secret" "<32+ char random string>"
dotnet ef database update -p ../HunarLink.Infrastructure -s .
dotnet run
```

Demo login: `ayesha@example.com` / `Passw0rd!` (see CLAUDE.md for all three seeded roles).
