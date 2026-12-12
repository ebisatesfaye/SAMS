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

### 3.2 Authentication & Roles (Member 1)
- **POST** `/api/auth/login` — Authenticates active users against `Users` and `UserRoles` via EF Core and returns a signed JWT Bearer token.
- **GET** `/api/auth/me` — Protected endpoint returning current JWT claims (`[Authorize]`).
- **GET** `/api/roles` — Protected endpoint (`AdminOnly`) listing system roles (`System Administrator`, `Department Head`, `Instructor`) from MySQL.

### 3.3 Module Endpoint Prefixes (Reserved for Team Members)
- **Academic Structure (Member 2):** `/api/colleges`, `/api/departments`, `/api/academic-years`, `/api/semesters`, `/api/batches`, `/api/sections`
- **Students & Enrollments (Member 3):** `/api/students`, `/api/enrollments`
- **Courses & Schedules (Member 4):** `/api/instructors`, `/api/courses`, `/api/course-offerings`, `/api/class-schedules`
- **Attendance (Member 5):** `/api/attendance-sessions`, `/api/attendance-records`, `/api/attendance-changes`
