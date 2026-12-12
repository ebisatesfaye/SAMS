# SAMS Git Workflow

**Repository Name:** `SAMS`

---

## 1. Branch Structure

| Branch | Purpose | Protection Rule |
| :--- | :--- | :--- |
| `main` | Production-ready, tested releases | No direct commits; Team Lead merges from `develop` |
| `develop` | Shared team integration branch | No direct commits (PR only, except authorized shared setup) |
| `feature/authentication` | Member 1 — Auth & Users | Branched from `develop` |
| `feature/academic` | Member 2 — Academic Structure | Branched from `develop` |
| `feature/students` | Member 3 — Students & Enrollments | Branched from `develop` |
| `feature/courses` | Member 4 — Courses & Schedules | Branched from `develop` |
| `feature/attendance` | Member 5 — Attendance & Reports | Branched from `develop` |

---

## 2. Initial Setup & Cloning

```bash
git clone <repository-url> SAMS
cd SAMS
git checkout develop
git pull origin develop
```

Switch to your assigned feature branch:

```bash
git checkout feature/academic
git merge develop
```

---

## 3. Commit Message Convention

Follow Conventional Commits:

- `feat: <short description>` — new feature or endpoint
- `fix: <short description>` — bug fix
- `refactor: <short description>` — code restructuring without behavior change
- `docs: <short description>` — documentation updates
- `chore: <short description>` — configuration, dependencies, tooling
- `test: <short description>` — unit/integration tests

---

## 4. Pull Request Workflow

1. Pull the latest `develop` and merge onto your feature branch:
   ```bash
   git checkout develop
   git pull origin develop
   git checkout feature/<your-module>
   git merge develop
   ```
2. Run verification checks:
   - `dotnet build` and `dotnet test` in `backend/`
   - `npm run build` in `frontend/`
3. Push your branch and open a Pull Request targeting `develop`.
4. Request review from at least one team member (and the Team Lead for shared/cross-module changes).
5. Address review comments and merge only after approval.
