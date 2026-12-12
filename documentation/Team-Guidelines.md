# SAMS Team Guidelines

**Institution:** Haramaya University — Department of Software Engineering  
**Team:** 5 Developers

---

## 1. Core Principles

1. **Architecture Respect:** All requests flow `React -> ASP.NET Core Web API -> Entity Framework Core -> MySQL`. Never connect React directly to MySQL.
2. **Schema Stability:** The 19-table database schema is approved and frozen for module development. Do not rename tables/columns, add `Description` attributes, add/drop foreign keys, or alter relationships independently.
3. **Database Migration Ownership:** Only the **Team Lead (Member 1)** creates, reviews, and approves EF Core migrations (`SAMS.Infrastructure/Persistence/Migrations`).
4. **Secret Hygiene:** Never commit `.env`, `appsettings.Development.json`, MySQL passwords, or JWT signing keys.

---

## 2. Coding Standards

### C# / ASP.NET Core & Entity Framework Core
- **PascalCase** for classes, interfaces (`I`-prefixed), methods, properties, enums, and namespaces (`SAMS.*`).
- **camelCase** for local variables and method parameters; `_camelCase` for private readonly fields.
- Keep controllers thin; place business logic in `SAMS.Application` services and EF Core queries in `SAMS.Infrastructure/Persistence/Repositories`.
- Place Fluent API mappings in `SAMS.Infrastructure/Persistence/Configurations/` rather than cluttering `SAMSDbContext.OnModelCreating`.
- Never return `User` entities containing `PasswordHash` directly from controllers; always map to DTOs.

### React / Frontend
- **PascalCase** for React components and component filenames (`PageHeader.jsx`).
- **camelCase** for hooks (`useAuth.js`), services, utilities, and variables.
- One component per file inside its appropriate `common/`, `layout/`, or `features/<module>/` folder.
- Reuse the single Axios instance (`src/services/apiClient.js`) and shared UI components (`DataTable`, `FormField`, `AlertBanner`, `LoadingSpinner`).

---

## 3. REST API Conventions

- Use plural kebab-case resource names: `/api/academic-years`, `/api/course-offerings`, `/api/attendance-sessions`.
- Return `ApiResponse<T>` for every endpoint.
- Use accurate HTTP status codes (`200`, `201`, `400`, `401`, `403`, `404`, `409`, `500`).

---

## 4. Database Rules

- Use development seed/test data only — never store real student personal data in seed scripts or test fixtures.
- Preserve audit trails: `AttendanceChanges` must record every status change (`PreviousStatus`, `NewStatus`, `ChangeReason`, `ChangedByUserId`) rather than silently overwriting history.
- Do not add `UserId` to `Students` or `BatchId` to `Students`/`CourseOfferings` — batch membership is resolved through `Section`.

---

## 5. Pull Request Rules

- All work happens on `feature/<module>` branches branched from `develop`.
- Minimum **1 peer/Team Lead review** required before merging into `develop`.
- Verify backend (`dotnet build`, `dotnet test`) and frontend (`npm run build`) pass before opening a PR.
- Keep PRs scoped to your assigned module; discuss cross-module DTO or interface changes in advance with the Team Lead.
