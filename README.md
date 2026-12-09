# MDMS — Meter Data Management System (Phase 3)

Phase 3 release for **MDMS**: ASP.NET Core MVC Frontend (`MDMS.Frontend`), ASP.NET Core Web API (`MDMS.API`), and .NET Worker Service (`MDMS.Worker`) backed by **PostgreSQL**, **RabbitMQ**, **Entity Framework Core (Npgsql)**, **ASP.NET Core Identity**, and **JWT Bearer Authentication**.

---

## Repository Structure

```text
MDMS/
├── Frontend/MDMS.Frontend/    # ASP.NET Core MVC + Razor Views (MDMS.Web)
├── Backend/
│   ├── MDMS.Backend.slnx
│   ├── MDMS.Domain/           # Entities, enums, concurrency tokens
│   ├── MDMS.Application/      # Service interfaces, DTOs, RabbitMQ/JWT/SMTP settings
│   ├── MDMS.Infrastructure/   # EF Core DbContext, migrations, DbSeeder, RabbitMqPublisher, Billing, Payments
│   ├── MDMS.API/              # [Authorize] REST API, role policies, ProblemDetails, CORS
│   └── MDMS.Worker/           # Standalone RabbitMQ consumer processing bulk meter commands
├── Tests/MDMS.API.Tests/      # Automated xUnit + WebApplicationFactory Phase 3 tests
├── docker-compose.yml         # 5-service stack (postgres, rabbitmq, mdms-api, mdms-worker, mdms-web)
├── .dockerignore
└── README.md
```

**Dependency Rule:** `MDMS.Frontend` communicates **only** via HTTP + Bearer JWT (`JwtDelegatingHandler`) to `MDMS.API` and never connects directly to PostgreSQL or RabbitMQ.

---

## Quick Start — 5-Service Docker Compose (`docker-compose.yml`)

Services orchestrated on the shared `mdms-network` bridge network:
- **`postgres`** (`postgres:16-alpine`, named volume `mdms_postgres_data`, healthcheck, port `5432`)
- **`rabbitmq`** (`rabbitmq:4-management`, healthcheck, ports `5672` & `15672` Management UI)
- **`mdms-api`** (`Backend/MDMS.API/Dockerfile`, port `5010:8080`)
- **`mdms-worker`** (`Backend/MDMS.Worker/Dockerfile`, RabbitMQ consumer)
- **`mdms-web`** (`Frontend/MDMS.Frontend/Dockerfile`, port `5200:8080`)

### Build, Start & Stop Commands

```powershell
# Stop any standalone containers using ports 5432/5672/15672 first (if running)
docker stop meter-postgres rabbitmq

# Build and start all 5 services
docker compose up --build

# Stop and remove containers (preserves mdms_postgres_data volume)
docker compose down
```

- **Web UI:** `http://localhost:5200`
- **Swagger / API:** `http://localhost:5010/swagger`
- **RabbitMQ Management UI:** `http://localhost:15672` (`guest` / `guest`)

### Key Environment Variables (`docker-compose.yml`)

- `ConnectionStrings__DefaultConnection`: PostgreSQL connection string (`Host=postgres;Port=5432;Database=mdms_db;Username=postgres;Password=...`)
- `JwtSettings__Issuer`, `JwtSettings__Audience`, `JwtSettings__SigningKey` (32+ chars), `JwtSettings__AccessTokenMinutes`
- `RabbitMq__Enabled`, `RabbitMq__Host` (`rabbitmq`), `RabbitMq__Port` (`5672`), `RabbitMq__Username`, `RabbitMq__Password`, `RabbitMq__ExchangeName`, `RabbitMq__QueueName`, `RabbitMq__RoutingKey`, `RabbitMq__MaxRetryAttempts`
- `BackendApi__BaseUrl`: `http://mdms-api:8080/` (used by `mdms-web`)
- `Cors__AllowedOrigins__0`, `Cors__AllowedOrigins__1`: allowed frontend origins (`http://localhost:5200`, `http://mdms-web:8080`)
- `Razorpay__KeyId`, `Razorpay__KeySecret` *(optional)*: Razorpay Test Mode credentials (`rzp_test_...`) for online test checkout (leave unset to use the built-in simulated `MockPaymentService`)

---

## Local Development & Automated Tests

### Prerequisites
- **.NET 10 SDK** (`dotnet --version`)
- **Docker Desktop** (or local PostgreSQL 16 + RabbitMQ 4)

### Build & Run Tests
```powershell
dotnet build Backend/MDMS.Backend.slnx
dotnet build Frontend/MDMS.Frontend/MDMS.Frontend.csproj
dotnet test Tests/MDMS.API.Tests/MDMS.API.Tests.csproj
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

## API Endpoints

| Area                 | Endpoints                                                                                                                                                | Policy / Scope                                              |
| :------------------- | :------------------------------------------------------------------------------------------------------------------------------------------------------- | :---------------------------------------------------------- |
| Health               | `GET /api/health`                                                                                                                                        | `AllowAnonymous`                                            |
| Auth                 | `POST /api/auth/login`, `forgot-password`, `reset-password`, `GET /api/auth/dev-mailbox` (Dev only)                                                      | `AllowAnonymous`                                            |
| Auth                 | `POST /api/auth/logout`, `change-password`                                                                                                               | `[Authorize]`                                               |
| Dashboards           | `GET /api/dashboard/end-user`, `zone`, `enterprise`                                                                                                      | Role + Zone scoped                                          |
| Zones & Map          | `GET/POST /api/zones`, `GET/PUT /api/zones/{id}`, `PATCH /api/zones/{id}/status`, `GET /api/zones/map`                                                   | `EnterpriseOnly` (`map`: `ZoneAdminOrEnterprise`)           |
| Customers            | `GET/POST /api/customers`, `GET/PUT /api/customers/{id}`, `PATCH /api/customers/{id}/status`, `POST /api/customers/bulk-deactivate`                      | `ZoneAdminOrEnterprise` (create: `ZoneAdmin` only)          |
| Meters               | `GET/POST /api/meters`, `GET/PUT /api/meters/{id}`, `PATCH /api/meters/{id}/status`, `POST /api/meters/bulk-deactivate`, `GET /api/meters/{id}/readings` | Role + Zone/Owner scoped                                    |
| Bulk Commands        | `POST /api/meter-commands/bulk`, `GET /api/meter-commands/{requestId}`, `GET /api/meter-commands/{requestId}/commands`                                   | `ZoneAdminOrEnterprise` (Zone Admin zone-scoped)            |
| Fixed-Tariff Billing | `POST /api/billing/generate`, `GET /api/bills`, `GET /api/bills/{id}`, `GET /api/bills/{id}/pdf`                                                         | `ZoneAdminOrEnterprise` (`generate`) / Role-scoped (`GET`)  |
| Dummy Payments       | `POST /api/bills/{id}/payments/mock`                                                                                                                     | `EndUserOnly` (bill owner only; blocks repeat paid)         |
| Payments & Receipts  | `POST /api/bills/{id}/payments/mock`, `GET /api/bills/{id}/payments/receipt`, `POST /api/bills/{id}/payments/razorpay/{order\|verify}`                | `EndUserOnly` (bill owner only; blocks repeat paid)         |
| Threshold Alerts     | `GET /api/alerts`                                                                                                                                        | Customer (own meters) / ZoneAdmin / Enterprise              |
| CSV Import/Export    | `POST /api/imports/{customers\|meters}/{preview\|commit}`, `GET /api/exports/{meters\|customers\|audit-logs}`                                            | `ZoneAdmin` (imports) / Scoped (exports)                    |
| Reports              | `GET /api/reports/consumption`, `GET /api/reports/audit-logs?format=pdf\|csv`                                                                            | `ZoneAdminOrEnterprise` / `EnterpriseOnly`                  |
| Notifications        | `GET /api/notifications`, `PATCH /api/notifications/{id}/read`, `POST /api/notifications/read-all`                                                       | Authenticated user                                          |
| Settings             | `GET/PUT /api/settings/profile`, `zone`, `enterprise`                                                                                                    | User / Zone / Enterprise scoped                             |
