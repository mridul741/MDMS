# MDMS — Meter Data Management System (Phase 1)

Phase 1 foundation for **MDMS**: a read-only ASP.NET Core MVC Frontend + ASP.NET Core Web API Backend backed by **PostgreSQL** and **Entity Framework Core (Npgsql)**.

---

## Repository Structure

```text
MDMS/
├── Frontend/                  # ASP.NET Core MVC + Razor Views (Member 2)
├── Backend/                   # Clean-Architecture Web API + PostgreSQL (Member 1)
│   ├── MDMS.Backend.slnx
│   ├── MDMS.Domain/           # Entities, enums, domain rules
│   ├── MDMS.Application/      # Read service interfaces & DTOs
│   ├── MDMS.Infrastructure/   # MdmsDbContext, EF Core migrations, DbSeeder, read services
│   └── MDMS.API/              # Thin GET controllers, Swagger, exception middleware
├── Tests/
├── .gitignore
└── README.md
```

**Dependency Rule:** `Frontend` communicates **only** via HTTP `GET` to `MDMS.API` and never references `MDMS.Infrastructure` or PostgreSQL directly.

---

## Backend Setup & Run Guide

### Prerequisites
- **.NET 10 SDK** (`dotnet --version`)
- **PostgreSQL 16/17** running locally on `localhost:5432` with an empty database named `mdms_dev`
- **EF Core CLI** (`dotnet tool install --global dotnet-ef --version 10.0.0`)

### 1. Configure PostgreSQL Connection String (User Secrets)
Never commit real credentials. Copy `Backend/MDMS.API/appsettings.Development.example.json` as a reference and set your local connection string via .NET User Secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=mdms_dev;Username=postgres;Password=YOUR_PASSWORD" --project Backend/MDMS.API/MDMS.API.csproj
```

Alternatively, set the `ConnectionStrings__DefaultConnection` environment variable.

### 2. Apply EF Core Migrations
```powershell
dotnet ef database update --project Backend/MDMS.Infrastructure --startup-project Backend/MDMS.API
```

### 3. Build & Run the Backend API
```powershell
dotnet build Backend/MDMS.Backend.slnx
dotnet run --project Backend/MDMS.API/MDMS.API.csproj
```
- On startup in `Development`, `MDMS.API` automatically runs pending migrations and executes the idempotent `DbSeeder` (4 Zones, 53 Users, 60 Meters, 1,948 Readings, 576 Bills, 5,360 BillDays, 24 Alerts, 20 Notifications, 35 AuditLogs).
- Swagger UI is available at `/swagger` (e.g. `https://localhost:<port>/swagger` or `http://localhost:<port>/swagger`).

---

## Phase 1 Read-Only GET API Contract

| Area | Endpoint | Query Parameters |
| :--- | :--- | :--- |
| Health | `GET /api/health` | — |
| End-User | `GET /api/dashboard/end-user` | `customerId` (optional) |
| End-User | `GET /api/bills` | `customerId`, `status` (`Paid`/`Pending`/`Overdue`), `page`, `pageSize` |
| End-User | `GET /api/bills/{id}` | — |
| End-User | `GET /api/meters/{id}/readings` | `range` (`Day`/`Week`/`Month`), `startDate`, `endDate` |
| End-User | `GET /api/notifications` | `userId`, `unreadOnly` (`true`/`false`) |
| Shared | `GET /api/settings/profile` | `userId` (optional) |
| Zone Admin | `GET /api/dashboard/zone` | `zoneId` (optional) |
| Zone / Enterprise | `GET /api/meters` | `scope` (`zone`), `zoneId`, `search`, `status`, `page`, `pageSize` |
| Zone / Enterprise | `GET /api/meters/{id}` | — |
| Zone Admin | `GET /api/customers` | `zoneId`, `search`, `page`, `pageSize` |
| Zone Admin | `GET /api/customers/{id}` | — |
| Zone / Enterprise | `GET /api/alerts` | `scope` (`zone`), `zoneId`, `severity`, `status`, `page`, `pageSize` |
| Zone Admin | `GET /api/settings/zone` | `zoneId` (optional) |
| Enterprise Admin | `GET /api/dashboard/enterprise` | — |
| Enterprise Admin | `GET /api/zones` & `GET /api/zones/{id}` | — |
| Enterprise Admin | `GET /api/users` | `year` (optional) |
| Enterprise Admin | `GET /api/audit-logs` | `user`, `status`, `fromDate`, `toDate`, `page`, `pageSize` |
| Enterprise Admin | `GET /api/settings/enterprise` | — |
