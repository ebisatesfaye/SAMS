# SAMS API Documentation

## 1. Base URLs (Local Development)

- **ASP.NET Core Web API:** `http://localhost:5050/api`
- **Swagger UI:** `http://localhost:5050/swagger`

---

## 2. Standard Public Response Format

All ASP.NET Core endpoints return a consistent JSON envelope:

### Success Response
```json
{
  "success": true,
  "message": "Operation completed successfully",
  "data": {}
}
```

### Error Response
```json
{
  "success": false,
  "message": "Validation failed",
  "errors": [
    "Field X is required."
  ]
}
```

### HTTP Status Codes
- `200 OK`: Successful read/update/operation
- `201 Created`: Resource created
- `400 Bad Request`: Validation or malformed request error
- `401 Unauthorized`: Missing, invalid, or expired JWT
- `403 Forbidden`: Authenticated user lacks required role
- `404 Not Found`: Requested resource does not exist
- `409 Conflict`: Unique constraint or database integrity conflict
- `500 Internal Server Error`: Unexpected server error

---

## 3. Initial Foundation Endpoints

### 3.1 Health Check (Public)
- **GET** `/api/health`
- Verifies that the ASP.NET Core API is running and checks MySQL database connectivity via Entity Framework Core (`SAMSDbContext.Database.CanConnectAsync`).

### 3.2 Authentication, Users & Roles (Member 1)
- **POST** `/api/auth/login` — Authenticates active users against `Users` and `UserRoles` via EF Core and returns a signed JWT Bearer token.
- **GET** `/api/auth/me` — Protected endpoint returning current authenticated user's profile (`[Authorize]`).
- **PUT** `/api/auth/me` — Updates the authenticated user's own `FirstName`, `MiddleName`, `LastName`, and `PhoneNumber` (`[Authorize]`).
- **POST** `/api/auth/change-password` — Changes the authenticated user's password after verifying the current password (`[Authorize]`).
- **GET** `/api/users` — Lists users with optional `search`, `roleId`, and `isActive` query filters (`AdminOnly` sees all; `Department Head` sees their own department).
- **GET** `/api/users/{id}` — Gets a user by ID (`AdminOnly` or same-department `Department Head`).
- **POST** `/api/users` — Creates a new user with hashed password (`AdminOnly`).
- **PUT** `/api/users/{id}` — Updates user profile details (`AdminOnly`).
- **PATCH** `/api/users/{id}/activate` — Activates a user account (`AdminOnly`).
- **PATCH** `/api/users/{id}/deactivate` — Deactivates a user account (`AdminOnly`, protects self and last active System Administrator).
- **GET** `/api/roles` — Lists predefined system roles (`AdminOnly`).
- **GET** `/api/roles/summary` — Lists system roles with total and active assigned user counts (`AdminOnly`).
- **GET** `/api/users/{id}/roles` — Lists roles assigned to a user (`AdminOnly` or same-department `Department Head`).
- **POST** `/api/users/{id}/roles` — Assigns a predefined role to a user (`AdminOnly`).
- **DELETE** `/api/users/{id}/roles/{roleId}` — Removes a role from a user (`AdminOnly`, protects self-removal and last active System Administrator).

### 3.3 System Administrator — Colleges, Departments, Dept Head Assignment & Dashboard (`AdminOnly`)
- **GET** `/api/colleges` (`?search=&isActive=`) / **GET** `/api/colleges/{id}` — Lists or retrieves colleges.
- **POST** `/api/colleges` / **PUT** `/api/colleges/{id}` — Creates or updates colleges (unique `CollegeCode`).
- **PATCH** `/api/colleges/{id}/activate` / **PATCH** `/api/colleges/{id}/deactivate` — Activates or deactivates a college.
- **GET** `/api/departments` (`?collegeId=&search=&isActive=`) / **GET** `/api/departments/{id}` — Lists or retrieves departments with college & assigned head info.
- **POST** `/api/departments` / **PUT** `/api/departments/{id}` — Creates or updates departments under a college (unique `CollegeId + DepartmentCode`).
- **PATCH** `/api/departments/{id}/activate` / **PATCH** `/api/departments/{id}/deactivate` — Activates or deactivates a department.
- **GET** `/api/department-heads` / **POST** `/api/department-heads/assign` / **DELETE** `/api/department-heads/{userId}` — Lists Department Head users and assigns/unassigns them to active departments.
- **GET** `/api/admin/dashboard` — Returns live database counts (`Students`, `Colleges`, `Departments`, `Users`, `Courses`), real recent activities, operational alerts, and institution health metadata.
- **GET** `/api/admin/settings` — Returns non-sensitive runtime configuration metadata.

### 3.4 Academic Years & Department Head Module
- **GET** `/api/academic-years` (`DepartmentLeadership`) / **POST** `/api/academic-years` (`AdminOnly`) — Lists academic years (department heads read existing years managed by System Administrators).
- **GET** `/api/department-head/dashboard` (`DepartmentHeadOnly`) — Returns department-scoped KPIs (`TotalStudents`, `TotalCourses`, `ActiveClasses`, `AttendanceRate`, `ActiveSections`), department metadata, recent real activities, and alerts.
- **Batches (`DepartmentHeadOnly`):** `GET/POST /api/department-head/batches`, `PUT /api/department-head/batches/{id}`, `PATCH /api/department-head/batches/{id}/activate|deactivate`.
- **Sections (`DepartmentHeadOnly`):** `GET/POST /api/department-head/sections` (`?batchId=`), `PUT /api/department-head/sections/{id}`, `PATCH /api/department-head/sections/{id}/activate|deactivate`.
- **Semesters (`DepartmentHeadOnly`):** `GET/POST /api/department-head/semesters`, `PUT /api/department-head/semesters/{id}`, `PATCH /api/department-head/semesters/{id}/activate|deactivate`.
- **Students (`DepartmentHeadOnly`):** `GET/POST /api/department-head/students` (`?search=&sectionId=&isActive=`), `PUT /api/department-head/students/{id}`, `PATCH /api/department-head/students/{id}/activate|deactivate`, `POST /api/department-head/students/bulk-import`.
- **Instructors (`DepartmentHeadOnly`):** `GET/POST /api/department-head/instructors` (`?search=&isActive=`), `PUT /api/department-head/instructors/{id}`, `PATCH /api/department-head/instructors/{id}/activate|deactivate` (auto-provisions User + `Instructor` role on creation).
- **Courses & Offerings (`DepartmentHeadOnly`):** `GET/POST/PUT /api/department-head/courses`, `PATCH /api/department-head/courses/{id}/activate|deactivate`; `GET/POST/PUT /api/department-head/course-offerings`, `PATCH /api/department-head/course-offerings/{id}/activate|deactivate`.
- **Instructor Assignments & Enrollments (`DepartmentHeadOnly`):** `POST /api/department-head/course-offerings/{offeringId}/instructors`, `DELETE /api/department-head/course-offerings/{offeringId}/instructors/{instructorId}`, `GET/POST /api/department-head/course-offerings/{offeringId}/enrollments`, `POST /api/department-head/course-offerings/{offeringId}/enrollments/enroll-section`, `PATCH /api/department-head/course-offerings/{offeringId}/enrollments/{enrollmentId}/status`.
- **Attendance Monitoring (`DepartmentHeadOnly`, read-only):** `GET /api/department-head/attendance/summary`, `GET /api/department-head/attendance/sessions`, `GET /api/department-head/attendance/sessions/{sessionId}`.

### 3.5 Instructor Module (`InstructorOnly`)
- **GET** `/api/instructor/dashboard` — Returns instructor-scoped KPIs (`MyCourses`, `TotalStudents`, `UpcomingClassesCount`, `OpenSessionsCount`, `AttendanceRatePercent`), profile summary, upcoming scheduled class meetings, recent activities, and alerts.
- **Assigned Courses & Students:** `GET /api/instructor/courses` (`?semesterId=&search=&isActive=`), `GET /api/instructor/courses/{courseOfferingId}` (full course offering details, co-instructors, schedules, enrolled students), `GET /api/instructor/students` (`?courseOfferingId=&search=`), `GET /api/instructor/students/{enrollmentId}/history` (session-by-session attendance history for an enrolled student).
- **Class Schedules:** `GET /api/instructor/schedules` (`?courseOfferingId=&dayOfWeek=&isActive=`), `POST /api/instructor/schedules`, `PUT /api/instructor/schedules/{scheduleId}`, `PATCH /api/instructor/schedules/{scheduleId}/activate|deactivate`.
- **Attendance Sessions, History & Corrections:**
  - `POST /api/instructor/attendance/sessions` — Opens an attendance session for an assigned schedule + date and initializes all enrolled students as `Present`.
  - `GET /api/instructor/attendance/sessions` (`?courseOfferingId=&fromDate=&toDate=&status=`) — Lists attendance sessions for assigned offerings.
  - `GET /api/instructor/attendance/sessions/{sessionId}` — Retrieves full session roster and per-record `AttendanceChanges` audit log.
  - `PUT /api/instructor/attendance/sessions/{sessionId}/records` — Updates `Present`/`Absent`/`Late` statuses + remarks and optionally completes the session.
  - `POST /api/instructor/attendance/sessions/{sessionId}/complete` — Completes an open session.
  - `PATCH /api/instructor/attendance/records/{recordId}/correct` — Updates an existing `AttendanceRecord` with a required `ChangeReason` and appends an immutable `AttendanceChange` audit log.
  - `GET /api/instructor/attendance/summary` (`?courseOfferingId=&semesterId=`) — Returns attendance summaries and per-student breakdown across assigned courses.

### 3.6 Module Endpoint Prefixes (Reserved for Team Members)
- **Academic Structure (Member 2):** `/api/semesters`, `/api/batches`, `/api/sections`
- **Students & Enrollments (Member 3):** `/api/students`, `/api/enrollments`
- **Courses & Schedules (Member 4):** `/api/instructors`, `/api/courses`, `/api/course-offerings`, `/api/class-schedules`
- **Attendance (Member 5):** `/api/attendance-sessions`, `/api/attendance-records`, `/api/attendance-changes`
