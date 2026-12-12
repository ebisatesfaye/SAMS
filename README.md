# Student Attendance Management System (SAMS)

**Institution:** Haramaya University  
**Department:** Software Engineering  
**Team Size:** 5 Developers

---

## 1. Project Overview

The **Student Attendance Management System (SAMS)** is a modular, full-stack web application built for Haramaya University to manage academic structures, users, students, instructors, courses, class schedules, attendance sessions, attendance records, and attendance audit history.

This repository contains the initialized project foundation designed so all five team members can develop their assigned modules independently with minimal merge conflicts and clear architectural boundaries.

---

## 2. Technology Stack

| Layer | Technology |
| :--- | :--- |
| **Frontend** | React.js, Vite, JavaScript (JSX), React Router, Axios, CSS |
| **Backend API** | ASP.NET Core Web API (.NET 9 / C#), JWT Auth, Swagger / OpenAPI |
| **ORM / Data Access** | Entity Framework Core 9 (`Pomelo.EntityFrameworkCore.MySql`) |
| **Database** | MySQL Server 8.0.16+ (managed via EF Core Migrations) |
| **Collaboration** | Git, GitHub, Environment Variables / User Secrets, Postman-compatible REST APIs |

---

## 3. Architecture Overview

SAMS uses a clean, direct three-layer architecture:

```text
React Frontend (Vite + Axios)
        │  HTTPS / JSON + JWT Bearer Token
        ▼
ASP.NET Core Web API (SAMS.API / SAMS.Application / SAMS.Core / SAMS.Infrastructure)
        │  Entity Framework Core (Pomelo.EntityFrameworkCore.MySql)
        ▼
MySQL Server 8.0.16+ (19 Approved Tables + SQL Constraints)
```

- **React** communicates **only** with the **ASP.NET Core Web API**.
- **ASP.NET Core Web API** owns authentication, authorization, business rules, input validation, API response formatting, and data access via `SAMSDbContext`.
- **Entity Framework Core** (`Pomelo.EntityFrameworkCore.MySql`) manages relational mappings, migrations, and MySQL queries.

---

## 4. Repository Structure

```text
SAMS/
├── backend/                  # ASP.NET Core Clean Architecture solution (SAMS.sln)
│   ├── SAMS.API/             # Public REST API, controllers, middleware, Swagger
│   ├── SAMS.Application/     # Application services, DTOs, validators, mappings, interfaces
│   ├── SAMS.Core/            # 19 domain entities, enums, core DTOs, core interfaces
│   ├── SAMS.Infrastructure/  # SAMSDbContext, EF Core configurations, migrations, repositories, JWT auth
│   └── SAMS.Tests/           # Unit and integration tests
├── frontend/                 # React + Vite JSX application
│   └── src/                  # Layout, shared components, context, routes, 5 feature modules
├── documentation/            # Architecture, API, Git workflow, team & module docs
├── .gitignore
└── README.md
```

---

## 5. Prerequisites

Ensure the following tools are installed locally before setting up the project:

- **Git** (2.40+)
- **.NET SDK** (9.0+)
- **Node.js** (20 LTS+ recommended) and **npm**
- **MySQL Server** (8.0.16+ required for `CHECK` constraints and stored generated columns)

---

## 6. Environment Configuration

Never commit secrets, passwords, `.env` files, or `appsettings.Development.json` to Git.

1. **ASP.NET Core (`backend/SAMS.API` User Secrets or untracked `appsettings.Development.json`)**
   ```powershell
   cd backend\SAMS.API
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=sams_db;User=sams_user;Password=<YOUR_MYSQL_PASSWORD>;"
   dotnet user-secrets set "JwtSettings:SecretKey" "<YOUR_32+_CHAR_JWT_SIGNING_SECRET>"
   ```
   Or set environment variables:
   - `ConnectionStrings__DefaultConnection`
   - `JwtSettings__SecretKey`
   - `Database__MySqlVersion` (default: `8.0.36`)
   - `Cors__AllowedOrigins__0` (default: `http://localhost:5173`)

2. **Frontend (`frontend/.env`)**
   ```bash
   cp frontend/.env.example frontend/.env
   ```
   Configure `VITE_API_BASE_URL` (default: `http://localhost:5050/api`).

---

## 7. Database Initialization (EF Core Migrations)

1. Ensure MySQL Server 8.0.16+ is running and create the database (or allow EF Core to create it if your MySQL user has `CREATE` privileges).
2. Restore the local `dotnet-ef` tool and apply the initial migration (includes all 19 approved tables, foreign keys, composite keys, unique constraints, indexes, `CHECK` constraints, single-current `AcademicYear` guard, and initial 3 roles):
   ```powershell
   cd backend
   dotnet tool restore
   dotnet ef database update --project SAMS.Infrastructure --startup-project SAMS.API
   ```
   *(Only the Team Lead creates and merges new EF Core migrations.)*

---

## 8. Running the Application

Open two terminals from the repository root:

### Terminal 1 — ASP.NET Core Web API
```powershell
cd backend
dotnet restore
dotnet run --project SAMS.API
```
Runs by default on `http://localhost:5050`.
- Swagger UI: `http://localhost:5050/swagger`
- Health check (verifies API + MySQL connectivity via EF Core): `GET http://localhost:5050/api/health`

### Terminal 2 — React Frontend
```powershell
cd frontend
npm install
npm run dev
```
Runs by default on `http://localhost:5173`.

---

## 9. Team Collaboration Instructions

- Review [Architecture.md](documentation/Architecture.md), [Team-Guidelines.md](documentation/Team-Guidelines.md), [Git-Workflow.md](documentation/Git-Workflow.md), and [Module-Responsibilities.md](documentation/Module-Responsibilities.md) before writing code.
- Always branch off the latest `develop` branch using your assigned `feature/<module>` branch.
- Do not modify the 19-table schema, shared relationships, or cross-module contracts without Team Lead approval.
