<p align="center">
  <img src=".github/assets/banner.svg" alt="HunarLink: skills traded on trust, not cash" width="100%"/>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 8"/>
  <img src="https://img.shields.io/badge/ASP.NET_Core-Web_API-5C2D91?logo=dotnet&logoColor=white" alt="ASP.NET Core Web API"/>
  <img src="https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black" alt="React 19"/>
  <img src="https://img.shields.io/badge/TypeScript-strict-3178C6?logo=typescript&logoColor=white" alt="TypeScript"/>
  <img src="https://img.shields.io/badge/SQL_Server-EF_Core-CC2927?logo=microsoftsqlserver&logoColor=white" alt="SQL Server + EF Core"/>
  <img src="https://img.shields.io/badge/tests-138_passing-2BB673?logo=xunit&logoColor=white" alt="138 tests passing"/>
  <img src="https://img.shields.io/badge/FYP-BSCS_2025--26-F2A93B" alt="Final Year Project"/>
</p>

<p align="center">
  <b>A community skill-exchange platform where people trade services using credits instead of cash.</b><br/>
  Post what you need, get bids from neighbours with real track records, and settle in community credits that are
  held safely until the job is confirmed.
</p>

<p align="center">
  <a href="#-features">Features</a> ·
  <a href="#-screenshots">Screenshots</a> ·
  <a href="#-how-it-works">How it works</a> ·
  <a href="#-architecture">Architecture</a> ·
  <a href="#-getting-started">Getting started</a> ·
  <a href="#-roadmap">Roadmap</a> ·
  <a href="#-team">Team</a>
</p>

---

## 💡 The problem

Plenty of people have useful skills (tutoring, design, home repair, IT help), and plenty of people need them.
But today the options are poor:

| Option | What goes wrong |
|---|---|
| 💵 **Cash marketplaces** | Charge fees and need money, so students and neighbours are left out |
| 💬 **WhatsApp groups** | No bidding, no records, no ratings, no trust |
| ⏳ **Time banks** | Coordinated by hand, every hour counts the same, no real bidding |

**HunarLink** gives communities a structured, trusted and cash-free way to exchange skills.

---

## ✨ Features

| | Feature | What it does |
|---|---|---|
| 🔐 | **Secure accounts** | Register, verify with a one-time code (OTP), log in with JWT, reset a forgotten password |
| 👤 | **One account, two roles** | Every member can request help *and* offer skills; being a provider simply means listing a skill |
| 📝 | **Service requests** | Post a request with a category, area and credit budget |
| 🤝 | **Bidding** | Providers bid with an amount and message; requesters compare bids with each provider's rating and completed jobs |
| 🔒 | **Credit escrow** | Credits are **held** when a job is assigned, **released** when the requester confirms, and **refunded** if it is cancelled |
| 📍 | **Job tracking** | A strict Assigned → In progress → Completed flow; out-of-order actions are rejected |
| 💰 | **Credit wallet** | Balance, credits in escrow, 30-day trend, full transaction history, CSV export and member-to-member transfers |
| ⭐ | **Ratings and reviews** | Both sides rate each other after every job, building a visible reputation |
| 🧭 | **Explore** | Filter open requests by area, category, credit range and keyword |
| 🎁 | **Cold-start credits** | 100 welcome credits on verification and a first-job bonus, so new members can start trading |
| 📱 | **Responsive** | One web app that works from desktop down to a 375 px phone |

---

## 📸 Screenshots

<table>
  <tr>
    <td width="50%"><img src=".github/assets/screenshots/landing.jpg" alt="Landing page"/><p align="center"><b>Landing</b>: live platform stats</p></td>
    <td width="50%"><img src=".github/assets/screenshots/dashboard.jpg" alt="Dashboard"/><p align="center"><b>Dashboard</b>: requests, work and activity</p></td>
  </tr>
  <tr>
    <td><img src=".github/assets/screenshots/explore.jpg" alt="Explore"/><p align="center"><b>Explore</b>: filter open requests</p></td>
    <td><img src=".github/assets/screenshots/request-bids.jpg" alt="Request and bids"/><p align="center"><b>Request detail</b>: compare bids and assign</p></td>
  </tr>
  <tr>
    <td><img src=".github/assets/screenshots/job-tracking.jpg" alt="Job tracking"/><p align="center"><b>Job tracking</b>: credits released on confirmation</p></td>
    <td><img src=".github/assets/screenshots/wallet.jpg" alt="Credit wallet"/><p align="center"><b>Credit wallet</b>: balance, escrow, history</p></td>
  </tr>
  <tr>
    <td><img src=".github/assets/screenshots/profile.jpg" alt="Profile"/><p align="center"><b>My profile</b>: skills, stats and reviews</p></td>
    <td><img src=".github/assets/screenshots/rate.jpg" alt="Rate and review"/><p align="center"><b>Rate and review</b></p></td>
  </tr>
</table>

<p align="center">
  <img src=".github/assets/screenshots/mobile-explore.jpg" alt="Explore on a phone" width="220"/>
  &nbsp;&nbsp;
  <img src=".github/assets/screenshots/mobile-my-jobs.jpg" alt="My jobs on a phone" width="220"/>
  <br/><i>The same app on a phone</i>
</p>

---

## 🔄 How it works

```mermaid
flowchart LR
    A([📝 Post a request]) --> B([🤝 Providers bid])
    B --> C{Requester assigns}
    C -->|credits HELD| D([🔧 Provider works])
    D --> E{Requester confirms}
    E -->|credits RELEASED| F([⭐ Both rate each other])
    C -. cancel .-> R([↩️ Credits REFUNDED])
    D -. back out .-> R
```

Every credit movement (hold, release, refund, transfer, bonus) is written to the ledger **in the same database
transaction** as the status change, and optimistic concurrency tokens stop races. In testing, six simultaneous
"confirm" requests on one job produce exactly **one** payment; the other five get `HTTP 409`.

---

## 🏗 Architecture

```mermaid
flowchart TB
    subgraph Client["🌐 Presentation"]
        UI["React 19 + TypeScript (Vite)<br/>CSS Modules design system"]
    end
    subgraph Api["⚙️ HunarLink.Api (ASP.NET Core 8)"]
        CTRL["Thin controllers<br/>JWT auth · FluentValidation · global error middleware"]
    end
    subgraph App["🧠 HunarLink.Application"]
        SVC["Services: Auth · Requests · Bids · Tracking · Cancellation<br/>Wallet · Ratings · Profile · Dashboard · Explore"]
    end
    subgraph Infra["🗄 HunarLink.Infrastructure"]
        REPO["EF Core repositories · BCrypt · JWT · seeding"]
    end
    DB[("SQL Server")]
    BOT["🤖 Hunar Bot (planned)<br/>calls the same services"]

    UI -- REST / JSON --> CTRL --> SVC --> REPO --> DB
    BOT -.-> SVC
```

A clean, layered monolith: **Domain → Application → Infrastructure → Api**, plus a dependency-free **Shared**
project. Controllers stay thin, business rules live in Application services, and expected failures become
consistent `ApiResponse<T>` errors with the right HTTP status.

### Tech stack

| Layer | Technology |
|---|---|
| Frontend | React 19, TypeScript, Vite, React Router, Axios, CSS Modules |
| Backend | ASP.NET Core 8 Web API, FluentValidation, JWT bearer auth, BCrypt |
| Data | Microsoft SQL Server, Entity Framework Core (Code First migrations) |
| Testing | xUnit, Moq, Swagger / OpenAPI |

### Project structure

```
HunarLink/
├── src/
│   ├── HunarLink.Domain           # entities and enums, no dependencies
│   ├── HunarLink.Application      # DTOs, services, validators (one folder per feature)
│   ├── HunarLink.Infrastructure   # EF Core, repositories, JWT, BCrypt, migrations, seeder
│   ├── HunarLink.Shared           # ApiResponse<T>, exceptions, constants
│   └── HunarLink.Api              # controllers, middleware, Program.cs
├── tests/
│   └── HunarLink.Application.Tests
├── frontend/                      # React + TypeScript web app
└── docs/                          # SRS, wireframes, approvals, screenshots
```

---

## 🚀 Getting started

**Prerequisites:** .NET 8 SDK, Node.js 20+, SQL Server (LocalDB works out of the box on Windows).

```bash
# 1. Backend: set a JWT secret, then run (migrations and demo data apply automatically)
cd src/HunarLink.Api
dotnet user-secrets init
dotnet user-secrets set "Jwt:Secret" "<a long random string, 32+ characters>"
dotnet run                       # API on http://localhost:5115, Swagger at /swagger

# 2. Frontend (second terminal)
cd frontend
npm install
cp .env.example .env             # points at http://localhost:5115/api
npm run dev                      # app on http://localhost:5173
```

**Visual Studio:** open `HunarLink.sln`, keep `HunarLink.Api` as the startup project and press **F5**.
It starts the React dev server for you and serves the whole app from one debug session.

### Demo accounts

All seeded accounts use the password `Passw0rd!`.

| Email | Role |
|---|---|
| `ayesha@example.com` | Member: posts requests, lists tutoring and design skills |
| `bilal@example.com` | Member: home-repair skills, so can bid |
| `admin@hunarlink.app` | Admin |

> There is no SMS or email gateway in scope, so one-time codes are written to the API console log.

### Run the tests

```bash
dotnet test
```

---

## 🗺 Roadmap

- [x] Registration, OTP verification, login, password reset
- [x] Profiles and skills (one account for requesting and providing)
- [x] Service requests, bidding and bid assignment
- [x] Job tracking with credit escrow and release
- [x] Cancellation and refunds
- [x] Credit wallet, transaction history and transfers
- [x] Ratings and reviews
- [x] Explore with area, category and credit filters
- [x] Responsive layout for phones
- [ ] Admin panel with monitoring and rule-based fraud flags
- [ ] Hunar Bot: guided workflow assistant (AI-assisted first, rule-based fallback)
- [ ] Notifications and settings

---

## 👥 Team

<table>
  <tr>
    <td align="center" width="50%">
      <b>Saad Ali</b><br/>
      <sub>BSCS-01009</sub><br/>
      Backend, database and workflow logic
    </td>
    <td align="center" width="50%">
      <b>Ansar Hussain</b><br/>
      <sub>BSCS-01017</sub><br/>
      UI / UX, testing and documentation
    </td>
  </tr>
</table>

<p align="center">
  Supervised by <b>Sir Jahanzaib</b>, Senior Lecturer<br/>
  School of Computing &amp; Information Sciences (SoCIS), Sohail University<br/>
  <sub>Final Year Project · BSCS · 2025–2026</sub>
</p>

<p align="center"><sub>More technical detail for contributors is in <a href="CLAUDE.md">CLAUDE.md</a>.</sub></p>
