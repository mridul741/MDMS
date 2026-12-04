# MDMS — Meter Data Management System (Phase 2)

Phase 2 operational release for **MDMS**: ASP.NET Core MVC Frontend + ASP.NET Core Web API Backend backed by **PostgreSQL**, **Entity Framework Core (Npgsql)**, **ASP.NET Core Identity**, and **JWT Bearer Authentication**.

---

## Repository Structure

```text
MDMS/
├── Frontend/MDMS.Frontend/    # ASP.NET Core MVC + Razor Views (Member 2)
├── Backend/                   # Clean-Architecture Web API + PostgreSQL (Member 1)
│   ├── MDMS.Backend.slnx
│   ├── MDMS.Domain/           # Entities, enums, concurrency tokens, ImportJob/Row
│   ├── MDMS.Application/      # Auth/CRUD/Operations interfaces, DTOs, settings
│   ├── MDMS.Infrastructure/   # IdentityDbContext, migrations, DbSeeder, JWT/SMTP, QuestPDF/CSV
│   └── MDMS.API/              # [Authorize] controllers, role policies, ProblemDetails, CORS
├── Tests/MDMS.API.Tests/      # Automated xUnit + WebApplicationFactory security/rule tests
├── .gitignore
└── README.md
```

**Dependency Rule:** `Frontend` communicates **only** via HTTP + Bearer JWT to `MDMS.API` and never connects directly to PostgreSQL.

---

## Backend Setup & Run Guide (Phase 2)

### Prerequisites

- **.NET 10 SDK** (`dotnet --version`)
- **PostgreSQL 16/17** running locally on `localhost:5432`
- **EF Core CLI** (`dotnet tool install --global dotnet-ef --version 10.0.0`)

### 1. Configure Secrets (Database, JWT & SMTP)

Never commit real credentials. Use `Backend/MDMS.API/appsettings.Development.example.json` as a reference and set your local secrets via .NET User Secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=mdms_dev;Username=postgres;Password=YOUR_PASSWORD" --project Backend/MDMS.API/MDMS.API.csproj
dotnet user-secrets set "JwtSettings:Issuer" "MDMS.API" --project Backend/MDMS.API/MDMS.API.csproj
dotnet user-secrets set "JwtSettings:Audience" "MDMS.Frontend" --project Backend/MDMS.API/MDMS.API.csproj
dotnet user-secrets set "JwtSettings:SigningKey" "YOUR_STRONG_SECRET_KEY_AT_LEAST_32_CHARS" --project Backend/MDMS.API/MDMS.API.csproj
dotnet user-secrets set "JwtSettings:AccessTokenMinutes" "30" --project Backend/MDMS.API/MDMS.API.csproj
```

_(Optional SMTP secrets: `SmtpSettings:Host`, `Port`, `SenderEmail`, `Username`, `Password`. When unconfigured in `Development`, `SmtpEmailService` safely simulates email delivery in logs without throwing.)_
_(Optional SMTP secrets: `SmtpSettings:Host`, `Port`, `SenderEmail`, `Username`, `Password`. When unconfigured in `Development`, `SmtpEmailService` simulates email delivery in logs and stores messages in the Development-only Temp Dev Mailbox at `GET /api/auth/dev-mailbox` / `http://localhost:5200/dev-mailbox`.)_

### 2. Apply EF Core Migrations

```powershell
dotnet ef database update --project Backend/MDMS.Infrastructure --startup-project Backend/MDMS.API
```

### 3. Build, Test & Run

```powershell
dotnet build Backend/MDMS.Backend.slnx
dotnet test Tests/MDMS.API.Tests/MDMS.API.Tests.csproj
dotnet run --project Backend/MDMS.API/MDMS.API.csproj --urls http://localhost:5010
```

### Seeded Development Identity Accounts (Password: `Mdms@1234`)

| Role                   | Email                                                                     | Scope                     |
| :--------------------- | :------------------------------------------------------------------------ | :------------------------ |
| Enterprise Admin       | `enterprise.admin@mdms.local`                                             | All zones                 |
| Zone Admin (North)     | `zone.north@mdms.local`                                                   | Zone 1 (`ZN-001`)         |
| Zone Admin (South)     | `zone.south@mdms.local`                                                   | Zone 2 (`ZN-002`)         |
| Zone Admin (East)      | `zone.east@mdms.local`                                                    | Zone 3 (`ZN-003`)         |
| Zone Admin (West)      | `zone.west@mdms.local`                                                    | Zone 4 (`ZN-004`)         |
| Customer (Active)      | `customer01@mdms.local` .. `customer48@mdms.local` (all active customers) | Own account/bills/meters  |
| Customer (Deactivated) | `customer24@mdms.local`                                                   | Rejected on login (`403`) |

---

## Frontend Setup & Run Guide (Phase 2)

`Frontend/MDMS.Frontend` is configured in `appsettings.Development.json` to call `http://localhost:5010/`.

1. **Optional: Configure Google Maps API Key** (otherwise the Enterprise Zone Map automatically uses Leaflet + OpenStreetMap):
   ```powershell
   dotnet user-secrets set "Maps:GoogleMapsApiKey" "YOUR_GOOGLE_MAPS_API_KEY" --project Frontend/MDMS.Frontend/MDMS.Frontend.csproj
   ```
2. **Build & Run the Frontend MVC App:**
   ```powershell
   dotnet build Frontend/MDMS.Frontend/MDMS.Frontend.csproj
   dotnet run --project Frontend/MDMS.Frontend/MDMS.Frontend.csproj --urls http://localhost:5200
   ```
3. **Sign In & Phase 2 Features:**
   - Open `http://localhost:5200/login`.
   - Sign in with any seeded account above (e.g., `enterprise.admin@mdms.local`, `zone.north@mdms.local`, or `customer01@mdms.local`, password `Mdms@1234`).
   - `MDMS.Frontend` stores the Backend JWT securely in the server-side Cookie session and attaches `Authorization: Bearer <token>` on every API call via `JwtDelegatingHandler`.
   - Includes unified role-driven `_Layout.cshtml`, dark mode toggle, responsive mobile sidebar, live header notification bell with Mark-as-Read persistence (`/notifications/feed`), Enterprise Zone Map (Google Maps + Leaflet/OSM fallback), server-side tables, Zone Admin CSV import/export, bulk deactivation, Bill/AuditLog PDFs, and shared `/profile` security settings.
   - Utility routes: `/forgot-password`, `/check-email`, `/reset-password/{token}`, `/password-updated`, `/profile`, `/maintenance`, `/access-denied`.
   - Utility routes: `/forgot-password`, `/check-email`, `/dev-mailbox` (Development only), `/reset-password/{token}`, `/password-updated`, `/profile`, `/maintenance`, `/access-denied`.

---

## Phase 2 API Endpoints

| Area              | Endpoints                                                                                                                                                | Policy / Scope                                     |
| :---------------- | :------------------------------------------------------------------------------------------------------------------------------------------------------- | :------------------------------------------------- |
| Health            | `GET /api/health`                                                                                                                                        | `AllowAnonymous`                                   |
| Auth              | `POST /api/auth/login`, `forgot-password`, `reset-password`                                                                                              | `AllowAnonymous`                                   |
| Auth              | `POST /api/auth/login`, `forgot-password`, `reset-password`, `GET /api/auth/dev-mailbox` (Dev only)                                                      | `AllowAnonymous`                                   |
| Auth              | `POST /api/auth/logout`, `change-password`                                                                                                               | `[Authorize]`                                      |
| Dashboards        | `GET /api/dashboard/end-user`, `zone`, `enterprise`                                                                                                      | Role + Zone scoped                                 |
| Zones & Map       | `GET/POST /api/zones`, `GET/PUT /api/zones/{id}`, `PATCH /api/zones/{id}/status`, `GET /api/zones/map`                                                   | `EnterpriseOnly` (`map`: `ZoneAdminOrEnterprise`)  |
| Customers         | `GET/POST /api/customers`, `GET/PUT /api/customers/{id}`, `PATCH /api/customers/{id}/status`, `POST /api/customers/bulk-deactivate`                      | `ZoneAdminOrEnterprise` (create: `ZoneAdmin` only) |
| Meters            | `GET/POST /api/meters`, `GET/PUT /api/meters/{id}`, `PATCH /api/meters/{id}/status`, `POST /api/meters/bulk-deactivate`, `GET /api/meters/{id}/readings` | Role + Zone/Owner scoped                           |
| Users             | `GET /api/users`, `PUT /api/users/{id}`, `PATCH /api/users/{id}/status`                                                                                  | `EnterpriseOnly`                                   |
| Bills             | `GET /api/bills`, `GET /api/bills/{id}`, `GET /api/bills/{id}/pdf`                                                                                       | Owner / Zone / Enterprise scoped                   |
| CSV Import/Export | `POST /api/imports/{customers\|meters}/{preview\|commit}`, `GET /api/exports/{meters\|customers\|audit-logs}`                                            | `ZoneAdmin` (imports) / Scoped (exports)           |
| Reports           | `GET /api/reports/consumption`, `GET /api/reports/audit-logs?format=pdf\|csv`                                                                            | `ZoneAdminOrEnterprise` / `EnterpriseOnly`         |
| Notifications     | `GET /api/notifications`, `PATCH /api/notifications/{id}/read`, `POST /api/notifications/read-all`                                                       | Authenticated user                                 |
| Settings          | `GET/PUT /api/settings/profile`, `zone`, `enterprise`                                                                                                    | User / Zone / Enterprise scoped                    |
