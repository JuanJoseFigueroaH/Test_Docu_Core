# DocuCore - Dynamic Document Management System

A complete document management solution that supports configurable record types with dynamic fields, digital document management, advanced search, and schema evolution without data loss.

## Quick Start (Docker — Recommended)

**One command** to build and start the entire application:

```bash
docker compose up --build
```

That's it. Wait for all services to become healthy (~60–90 seconds on first run).

### Prerequisites

| Requirement | Minimum |
|---|---|
| Docker Engine | 24+ with Compose V2 |
| RAM | 4 GB (6 GB recommended) |
| CPU Architecture | x86_64 / amd64 |
| Disk | ~3 GB (images + volumes) |

> **ARM64 / Apple Silicon:** SQL Server 2022 does not have an official ARM64 image. Use Azure SQL Edge or Docker Desktop's Rosetta emulation.

### Ports

| Service | URL | Description |
|---|---|---|
| Frontend | http://localhost:4200 | Angular SPA (nginx) |
| API / Swagger | http://localhost:8080 | .NET 8 API + Swagger UI at root |
| SQL Server | localhost:1433 | SA password from `.env` |
| Redis | localhost:6379 | Cache |

### Test Users (JWT Authentication)

| Username | Password | Role | Permissions |
|---|---|---|---|
| `admin` | `Admin1234!` | Admin | Full access |
| `editor` | `Editor1234!` | Editor | Create, edit, upload, search |
| `reader` | `Reader1234!` | Reader | Read-only, search, download |

Log in via Swagger UI at http://localhost:8080 or POST to `/api/v1/auth/login`.

### Environment Configuration

```bash
cp .env.example .env
```

Configurable variables (see `.env.example`):

| Variable | Default | Description |
|---|---|---|
| `SQL_SA_PASSWORD` | `DocuCore_Pass123!` | SQL Server SA password |
| `SQL_PORT` | `1433` | SQL Server host port |
| `REDIS_PORT` | `6379` | Redis host port |
| `API_PORT` | `8080` | API host port |
| `FRONTEND_PORT` | `4200` | Frontend host port |
| `JWT_SECRET` | `DocuCore_DevOnly_Secret_Key_Min32Chars!` | JWT signing key |

> **Security:** Default passwords are for development only. Do NOT use in production.

### Load 200,000 Test Records (Requirement B)

This is a **separate command** to avoid running on every startup:

```bash
docker compose --profile load-data up docucore-load-data
```

Expected time: 3–8 minutes depending on hardware.

### Stop and Clean Up

```bash
docker compose down
docker compose down -v
```

---

## Local Development (Without Docker)

### Prerequisites
- .NET 8 SDK
- Docker & Docker Compose (for SQL Server + Redis)
- Node.js 22+ (for frontend)

### Start Infrastructure Only
```bash
docker compose up -d docucore-sqlserver docucore-redis
```

### Run Backend
```bash
cd Test_Docu_Core_Backend
dotnet build
dotnet run --project src/DocuCore.Api
```

### Run Frontend
```bash
cd Test_Docu_Core_Frontend
npm install
npm start
```

### Run Tests
```bash
cd Test_Docu_Core_Backend
dotnet test
dotnet test --filter "Category=Integration"
```

---

## API Endpoints

| Method | Endpoint | Description |
|---|---|---|
| POST | /api/v1/auth/login | Get JWT token |
| GET | /api/v1/auth/me | Current user info |
| GET | /api/v1/record-types | List record types |
| GET | /api/v1/record-types/{id} | Get record type with versions |
| POST | /api/v1/record-types | Create record type |
| POST | /api/v1/record-types/{id}/versions | Create new version (draft) |
| POST | /api/v1/record-types/{id}/versions/preview | Preview changes |
| POST | /api/v1/record-types/{id}/versions/publish | Publish draft version |
| GET | /api/v1/record-types/{id}/versions/history | Version history |
| GET | /api/v1/records | List records |
| GET | /api/v1/records/{id} | Get record with field values |
| POST | /api/v1/records | Create record (atomic consecutive) |
| POST | /api/v1/records/search | Advanced search with dynamic filters |
| POST | /api/v1/records/{id}/documents | Upload PDF document |
| GET | /api/v1/records/{id}/documents | List documents |
| GET | /api/v1/records/{id}/documents/{docId} | Document metadata |
| GET | /api/v1/records/{id}/documents/{docId}/download | Download PDF |
| GET | /health | All health checks |
| GET | /health/live | Liveness probe |
| GET | /health/ready | Readiness probe (SQL + Redis) |

Full interactive documentation available via **Swagger UI** at http://localhost:8080.
