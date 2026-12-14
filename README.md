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
| **Backend API** | ASP.NET Core Web API (.NET 11 / C#), JWT Auth, Swagger / OpenAPI |
| **ORM / Data Access** | Entity Framework Core 11 (`Microting.EntityFrameworkCore.MySql`) |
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
        │  Entity Framework Core (Microting.EntityFrameworkCore.MySql)
        ▼
MySQL Server 8.0.16+ (19 Approved Tables + SQL Constraints)
```

- **React** communicates **only** with the **ASP.NET Core Web API**.
- **ASP.NET Core Web API** owns authentication, authorization, business rules, input validation, API response formatting, and data access via `SAMSDbContext`.
- **Entity Framework Core** (`Microting.EntityFrameworkCore.MySql`) manages relational mappings, migrations, and MySQL queries.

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
├── run-backend.sh            # One-command backend launcher (macOS/Linux)
├── .gitignore
└── README.md
```

---

## 5. Prerequisites

Ensure the following tools are installed locally before setting up the project:

- **Git** (2.40+)
- **.NET SDK** (11.0.101)
- **Node.js** (20 LTS+ recommended) and **npm**
- **MySQL Server** (8.0.16+ required for `CHECK` constraints and stored generated columns)

---

## 6. Environment Configuration

Never commit secrets, passwords, `.env` files, or `appsettings.Development.json` to Git.

1. **Create the MySQL database and API user** (local Linux MySQL install):
   ```bash
   sudo mysql
   ```
   Run these SQL statements in the MySQL prompt, replacing the example password:
   ```sql
   CREATE DATABASE sams_db CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
   CREATE USER 'sams_user'@'localhost' IDENTIFIED BY '123456';
   GRANT ALL PRIVILEGES ON sams_db.* TO 'sams_user'@'localhost';
   ```
   If `sams_db` or `sams_user` already exists, skip its `CREATE` statement. MySQL should accept connections on port `3306`.
   To test the application user's connection from a terminal:
   ```bash
   mysql -h 127.0.0.1 -P 3306 -u sams_user -p sams_db
   ```
   Enter the password when prompted.

2. **Configure the backend connection** with User Secrets from the repository root. Replace the password with the one used when creating the MySQL user:
   ```bash
   cd backend/SAMS.API
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1;Port=3306;Database=sams_db;User=sams_user;Password=123456;"
   dotnet user-secrets set "JwtSettings:SecretKey" "uNDJsoE4ckqDJepko2G85xLrFquhQ45cn/Y6Q9CvgP/4skjPz8jjEq+O9MezBKZ2"
   cd ../..
   ```
   User Secrets are stored outside the repository. For remote MySQL, change `Server` to its hostname or IP and configure MySQL/network access for the API host. Alternatively, use these environment variables:
   - `ConnectionStrings__DefaultConnection`
   - `JwtSettings__SecretKey`
   - `Database__MySqlVersion` (default: `8.0.36`)
   - `Cors__AllowedOrigins__0` (default: `http://localhost:5173`)

3. **Frontend (`frontend/.env`)**
   ```bash
   cp frontend/.env.example frontend/.env
   ```
   Configure `VITE_API_BASE_URL` (default: `http://localhost:5050/api`).

---

## 7. Database Initialization (EF Core Migrations)

After configuring MySQL above, apply the initial migration once to create the schema. The configured user needs privileges to create and modify tables:
   ```powershell
   cd backend
   dotnet tool restore
   dotnet ef database update --project SAMS.Infrastructure --startup-project SAMS.API
   ```
   On macOS/Linux, run the same commands in a terminal. *(Only the Team Lead creates and merges new EF Core migrations.)*

---

## 8. Running the Application

After initial setup, start the backend from the repository root with one command:

```bash
./run-backend.sh
```
The script restores/builds as needed and runs the API on `http://localhost:5050`. On Windows, run `dotnet run --project backend/SAMS.API --launch-profile http` from the repository root instead.
- In the Development environment, startup imports colleges and departments from `documentation/SeedData.json` and creates three demo courses and ten demo students per department, with the required academic year, batch, and section records. Seeding is idempotent, can be disabled with `SeedData:Enabled=false`, and is not run in Production.
- Swagger UI: `http://localhost:5050/swagger`
- Health check (verifies API + MySQL connectivity via EF Core): `GET http://localhost:5050/api/health`

Run the frontend separately in another terminal:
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
