import { Navigate, Route, Routes } from 'react-router-dom';
import AppLayout from '../components/layout/AppLayout';
import AcademicPage from '../features/academic/pages/AcademicPage';
import CollegesManagementPage from '../features/admin/pages/CollegesManagementPage';
import DepartmentHeadAssignmentPage from '../features/admin/pages/DepartmentHeadAssignmentPage';
import DepartmentsManagementPage from '../features/admin/pages/DepartmentsManagementPage';
import NotificationsPage from '../features/admin/pages/NotificationsPage';
import SettingsPage from '../features/admin/pages/SettingsPage';
import AttendancePage from '../features/attendance/pages/AttendancePage';
import DashboardPage from '../features/authentication/pages/DashboardPage';
import LoginPage from '../features/authentication/pages/LoginPage';
import NotFoundPage from '../features/authentication/pages/NotFoundPage';
import ProfilePage from '../features/authentication/pages/ProfilePage';
import RolesManagementPage from '../features/authentication/pages/RolesManagementPage';
import UsersManagementPage from '../features/authentication/pages/UsersManagementPage';
import CoursesPage from '../features/courses/pages/CoursesPage';
import StudentsPage from '../features/students/pages/StudentsPage';
import { useAuth } from '../hooks/useAuth';
import { SYSTEM_ROLES } from '../utils/roles';
import ProtectedRoute from './ProtectedRoute';

export default function AppRoutes() {
  const { isAuthenticated } = useAuth();

  return (
    <Routes>
      <Route
        path="/login"
        element={isAuthenticated ? <Navigate to="/dashboard" replace /> : <LoginPage />}
      />

      <Route element={<ProtectedRoute />}>
        <Route element={<AppLayout />}>
          <Route path="/" element={<Navigate to="/dashboard" replace />} />
          <Route path="/dashboard" element={<DashboardPage />} />
          <Route path="/profile" element={<ProfilePage />} />

          <Route element={<ProtectedRoute allowedRoles={[SYSTEM_ROLES.SYSTEM_ADMINISTRATOR]} />}>
            <Route path="/users" element={<UsersManagementPage />} />
            <Route path="/roles" element={<RolesManagementPage />} />
            <Route path="/colleges" element={<CollegesManagementPage />} />
            <Route path="/departments" element={<DepartmentsManagementPage />} />
            <Route path="/department-heads" element={<DepartmentHeadAssignmentPage />} />
            <Route path="/notifications" element={<NotificationsPage />} />
            <Route path="/settings" element={<SettingsPage />} />
          </Route>

          <Route
            element={
              <ProtectedRoute
                allowedRoles={[SYSTEM_ROLES.SYSTEM_ADMINISTRATOR, SYSTEM_ROLES.DEPARTMENT_HEAD]}
              />
            }
          >
            <Route path="/academic" element={<AcademicPage />} />
            <Route path="/students" element={<StudentsPage />} />
          </Route>

          <Route
            element={
              <ProtectedRoute
                allowedRoles={[
                  SYSTEM_ROLES.SYSTEM_ADMINISTRATOR,
                  SYSTEM_ROLES.DEPARTMENT_HEAD,
                  SYSTEM_ROLES.INSTRUCTOR,
                ]}
              />
            }
          >
            <Route path="/courses" element={<CoursesPage />} />
            <Route path="/attendance" element={<AttendancePage />} />
          </Route>

          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Route>
    </Routes>
  );
}
