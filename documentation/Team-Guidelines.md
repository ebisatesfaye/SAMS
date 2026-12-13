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

# HARAMAYA UNIVERSITY
## Department of Software Engineering
# STUDENT ATTENDANCE MANAGEMENT SYSTEM (SAMS)
## TEAM MEMBER RESPONSIBILITIES AND IMPLEMENTATION DISTRIBUTION

### 1. Project Technology Stack

All team members must follow the same approved technology stack:

- Frontend: React.js + Vite
- Backend: ASP.NET Core Web API (C#)
- ORM: Entity Framework Core
- Database: MySQL Server
- Authentication: JWT (JSON Web Token)
- API Communication: REST API
- Version Control: Git and GitHub

### 2. Team Structure and Module Distribution

The project is divided into five major implementation modules. Each member is responsible for implementing the frontend and backend of their assigned module.

---

### MEMBER 1 – TEAM LEAD
**Module: Authentication and User Management**

**Assigned Database Tables:**
1. Users
2. Roles
3. UserRoles

**Responsibilities:**

1. Implement user authentication and login functionality.
2. Implement secure password hashing and verification.
3. Implement JWT token generation and validation.
4. Implement role-based authorization.
5. Implement user registration and management.
6. Implement user profile retrieval and updating.
7. Implement user activation and deactivation.
8. Implement role creation, retrieval, and assignment.
9. Implement password change functionality.
10. Ensure secure access to protected system endpoints.

**Frontend Responsibilities:**
- Login page.
- User management page.
- Create and edit user forms.
- Role management page.
- User role assignment interface.
- User profile page.

**Additional Team Lead Responsibilities:**
- Coordinate overall project development.
- Maintain the project architecture and coding standards.
- Manage the GitHub repository and branches.
- Coordinate database structure and migration changes.
- Review team members' code and pull requests.
- Resolve integration conflicts.
- Conduct integration testing.
- Ensure all modules work together correctly.

---

### MEMBER 2 – ACADEMIC STRUCTURE MANAGEMENT
**Module: College, Department, Academic Year, Semester, Batch and Section Management**

**Assigned Database Tables:**
1. Colleges
2. Departments
3. AcademicYears
4. Semesters
5. Batches
6. Sections

**Responsibilities:**

1. Implement college registration and management.
2. Implement department registration and management.
3. Associate departments with their respective colleges.
4. Implement academic year management.
5. Implement semester management.
6. Associate semesters with academic years and departments.
7. Implement batch creation and management.
8. Associate batches with departments and academic years.
9. Implement section creation and management.
10. Associate sections with their respective batches.
11. Implement activation and deactivation of academic structures.
12. Validate relationships between academic entities.

**Frontend Responsibilities:**
- College management page.
- Department management page.
- Academic year management page.
- Semester management page.
- Batch management page.
- Section management page.

---

### MEMBER 3 – STUDENT AND ENROLLMENT MANAGEMENT
**Module: Student Registration and Course Enrollment**

**Assigned Database Tables:**
1. Students
2. Enrollments

**Responsibilities:**

1. Implement student registration.
2. Implement student information management.
3. Implement student search and filtering.
4. Implement student profile viewing and updating.
5. Implement student activation and deactivation.
6. Associate students with their respective sections.
7. Implement student enrollment in course offerings.
8. Implement enrollment status management.
9. Support enrollment statuses: Enrolled, Dropped, and Completed.
10. Prevent duplicate enrollment of a student in the same course offering.
11. Display student enrollment history.

**Frontend Responsibilities:**
- Student registration page.
- Student list and management page.
- Student profile page.
- Student editing page.
- Student enrollment page.
- Enrollment history page.

---

### MEMBER 4 – COURSE AND CLASS SCHEDULE MANAGEMENT
**Module: Instructor, Course, Course Offering and Class Schedule Management**

**Assigned Database Tables:**
1. Instructors
2. Courses
3. CourseOfferings
4. CourseOfferingInstructors
5. ClassSchedules

**Responsibilities:**

1. Implement instructor registration and management.
2. Associate instructors with system users.
3. Associate instructors with their respective departments.
4. Implement course registration and management.
5. Associate courses with departments.
6. Implement course offering creation and management.
7. Associate course offerings with courses, semesters, and sections.
8. Implement instructor assignment to course offerings.
9. Support multiple instructors for one course offering.
10. Identify the primary instructor when applicable.
11. Implement class schedule creation and management.
12. Configure class days, start times, end times, rooms, and effective dates.
13. Validate class scheduling information.

**Frontend Responsibilities:**
- Instructor management page.
- Course management page.
- Course offering management page.
- Instructor assignment page.
- Class schedule management page.
- Course and schedule viewing pages.

---

### MEMBER 5 – ATTENDANCE MANAGEMENT
**Module: Student Attendance Recording and Monitoring**

**Assigned Database Tables:**
1. AttendanceSessions
2. AttendanceRecords
3. AttendanceChanges

**Responsibilities:**

1. Implement attendance session creation.
2. Associate attendance sessions with class schedules and instructors.
3. Implement attendance session opening and completion.
4. Retrieve enrolled students for a particular course offering.
5. Implement attendance marking.
6. Support attendance statuses: Present, Absent, and Late.
7. Prevent duplicate attendance records within the same session.
8. Implement attendance record viewing and filtering.
9. Implement attendance correction and updating.
10. Maintain attendance change history.
11. Record the user responsible for each attendance modification.
12. Implement attendance summaries and reports.
13. Calculate student attendance percentages.
14. Ensure attendance can only be recorded for valid enrollments and sessions.

**Frontend Responsibilities:**
- Attendance dashboard.
- Attendance session management page.
- Student attendance marking page.
- Attendance records page.
- Attendance correction interface.
- Attendance history page.
- Attendance reports page.

---

## 3. Summary of Database Table Distribution

| Member | Assigned Module | Number of Tables |
|---|---|---:|
| Member 1 – Team Lead | Authentication and User Management | 3 |
| Member 2 | Academic Structure Management | 6 |
| Member 3 | Student and Enrollment Management | 2 |
| Member 4 | Course and Class Schedule Management | 5 |
| Member 5 | Attendance Management | 3 |
| **Total** | **Five Modules** | **19** |

## 4. General Responsibilities for All Team Members

Every team member must:

1. Implement both frontend and backend functionality for their assigned module.
2. Follow the approved database design and entity relationships.
3. Use ASP.NET Core Web API for backend development.
4. Use Entity Framework Core for database operations.
5. Use React.js for frontend development.
6. Follow the established project folder structure and coding conventions.
7. Implement input validation and appropriate error handling.
8. Use DTOs for API requests and responses.
9. Integrate their module with the shared authentication and authorization system.
10. Test their module before submitting it for integration.
11. Commit code using meaningful Git commit messages.
12. Document implemented APIs and important functionality.
13. Communicate with the team lead before making changes to shared database structures.

## 5. GitHub Collaboration and Branch Management

The project will use the following Git branches:

- `main` – Stable and final project version.
- `develop` – Integration branch for completed modules.
- `feature/authentication` – Member 1.
- `feature/academic` – Member 2.
- `feature/students` – Member 3.
- `feature/courses` – Member 4.
- `feature/attendance` – Member 5.

**Git collaboration rules:**

1. Each member must work on their assigned feature branch.
2. No member should commit directly to the main branch.
3. Completed work must be submitted through a Pull Request to the develop branch.
4. Pull Requests must be reviewed before merging.
5. Members should pull the latest develop branch before starting new work.
6. Database structure changes must be coordinated with the team lead.
7. Members must avoid modifying another member's assigned module without agreement.

## 6. Important Database and Integration Rules

To maintain consistency across all modules:

1. The approved 19-table database design must be preserved.
2. A Section belongs to a Batch through `BatchId`.
3. Students reference Sections through `SectionId`.
4. CourseOfferings reference Sections through `SectionId`.
5. AttendanceRecords reference Enrollments through `EnrollmentId`, not directly through `StudentId`.
6. UserRoles and CourseOfferingInstructors use composite primary keys.
7. Each instructor is associated with a system User account.
8. All modules must use the same MySQL database and shared EF Core data-access architecture.
9. All protected endpoints must use the central JWT authentication system.
10. No member should independently redesign or rename approved database tables or attributes.

## 7. Final Objective

The five members are expected to develop their assigned modules independently while maintaining consistent integration with the overall Student Attendance Management System.

The team lead will coordinate development, database consistency, authentication integration, code review, and final system integration.

**The final deliverable must be a fully integrated, functional, secure, and user-friendly Student Attendance Management System for Haramaya University.**