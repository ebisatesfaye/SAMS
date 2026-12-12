# SAMS System Architecture

## 1. Architectural Overview

The Student Attendance Management System (SAMS) implements a Clean Architecture backend in ASP.NET Core with direct Entity Framework Core persistence to MySQL and a React SPA frontend:

```text
┌──────────────────────────────────────────────────────────────────┐
│  1. React Frontend (Vite + React Router + Axios)                 │
│     Public SPA — Communicates exclusively with ASP.NET Core API  │
└───────────────────────────────┬──────────────────────────────────┘
                                │ HTTP/HTTPS + JSON + JWT Bearer
                                ▼
┌──────────────────────────────────────────────────────────────────┐
│  2. ASP.NET Core Web API                                         │
│     • SAMS.API (Controllers, Middleware, Swagger, JWT, CORS)     │
│     • SAMS.Application (Services, DTOs, Validators, Interfaces)  │
│     • SAMS.Core (19 Domain Entities, Enums, Core DTOs)           │
│     • SAMS.Infrastructure (SAMSDbContext, EF Configs,            │
│       Repositories, Migrations, JWT & PBKDF2 Auth)               │
└───────────────────────────────┬──────────────────────────────────┘
                                │ Entity Framework Core (Microting MySQL)
                                ▼
┌──────────────────────────────────────────────────────────────────┐
│  3. MySQL Server 8.0.16+ (19 Approved Tables + SQL Constraints)  │
└──────────────────────────────────────────────────────────────────┘
```

---

## 2. Layer Responsibilities

### 2.1 React Frontend (`frontend/`)
- Renders the responsive UI and manages client-side routing via React Router.
- Uses a single centralized Axios instance (`src/services/apiClient.js`) configured via `VITE_API_BASE_URL`.
- Attaches JWT access tokens to outgoing requests to ASP.NET Core and never connects directly to MySQL.

### 2.2 `SAMS.Core`
- Contains the 19 domain entity classes, domain enums (`SystemRole`, `EnrollmentStatus`, `SessionStatus`, `AttendanceStatus`), `ApiResponse<T>`, and core interfaces (`IDateTimeProvider`, `ICurrentUserService`).
- Has zero external ORM or web-framework dependencies.

### 2.3 `SAMS.Application`
- Owns business services (`AuthService`, `RoleService`, `HealthService`), DTOs, input validators, mappings, and repository/data-access interfaces (`IUserRepository`, `IRoleRepository`, `IDatabaseHealthChecker`).

### 2.4 `SAMS.Infrastructure`
- Implements `SAMSDbContext` using `Microting.EntityFrameworkCore.MySql` with Fluent API `IEntityTypeConfiguration<T>` classes under `Persistence/Configurations/`.
- Owns EF Core migrations (`Persistence/Migrations/`), `DbSeeder`, repository implementations, `JwtTokenService`, and `Pbkdf2PasswordHasher`.

### 2.5 `SAMS.API`
- Exposes versioned REST endpoints, Swagger/OpenAPI documentation, JWT Bearer authentication, role-based authorization policies (`AdminOnly`, `DepartmentLeadership`, `AcademicStaff`), CORS restrictions, and `GlobalExceptionMiddleware`.

---

## 3. Database Integrity & Constraints

- All 19 approved tables and 25 relationships are modeled in `SAMSDbContext` using `DeleteBehavior.Restrict` for academic/attendance history and `DeleteBehavior.Cascade` only on dependent join records (`UserRoles.UserId` and `CourseOfferingInstructors.CourseOfferingId`).
- MySQL 8.0.16+ `CHECK` constraints enforce `EndDate > StartDate` (`AcademicYears`, `Semesters`), `CreditHours > 0` (`Courses`), `DayOfWeek BETWEEN 1 AND 7`, `EndTime > StartTime`, and `EffectiveTo >= EffectiveFrom` (`ClassSchedules`), plus valid status strings on `Enrollments`, `AttendanceSessions`, `AttendanceRecords`, and `AttendanceChanges`.
- A custom SQL migration adds the stored generated column `CurrentYearGuard` with unique index `UQ_AcademicYears_SingleCurrent` on `AcademicYears` to guarantee at most one current academic year at the database level.

---

## 4. Security Boundaries

1. **Public Surface:** Only the React SPA and ASP.NET Core API are user-facing; MySQL is reachable only from the ASP.NET Core backend.
2. **Credential Hygiene:** `PasswordHash`, JWT signing keys, and MySQL connection credentials are never returned in API responses or committed to Git.
3. **CORS Restriction:** ASP.NET Core restricts cross-origin requests to `Cors:AllowedOrigins` (default `http://localhost:5173`).
