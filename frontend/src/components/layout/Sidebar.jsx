import { Link, NavLink } from 'react-router-dom';
import { useAuth } from '../../hooks/useAuth';
import { hasAnyRole, SYSTEM_ROLES } from '../../utils/roles';
import { NavIcon } from '../common/NavIcons';

const NAV_ITEMS = [
  { to: '/dashboard', label: 'Dashboard', icon: 'dashboard', roles: [] },
  { to: '/users', label: 'User Management', icon: 'users', roles: [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR] },
  { to: '/roles', label: 'Role Management', icon: 'roles', roles: [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR] },
  { to: '/colleges', label: 'College Management', icon: 'college', roles: [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR] },
  { to: '/departments', label: 'Department Management', icon: 'department', roles: [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR] },
  { to: '/department-heads', label: 'Department Head Assignment', icon: 'head', roles: [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR] },
  { to: '/academic', label: 'Academic Structure', icon: 'department', roles: [SYSTEM_ROLES.DEPARTMENT_HEAD] },
  { to: '/students', label: 'Students & Enrollments', icon: 'users', roles: [SYSTEM_ROLES.DEPARTMENT_HEAD] },
  { to: '/courses', label: 'Courses & Schedules', icon: 'courses', roles: [SYSTEM_ROLES.DEPARTMENT_HEAD, SYSTEM_ROLES.INSTRUCTOR] },
  { to: '/attendance', label: 'Attendance', icon: 'attendance', roles: [SYSTEM_ROLES.DEPARTMENT_HEAD, SYSTEM_ROLES.INSTRUCTOR] },
  { to: '/notifications', label: 'Notifications', icon: 'bell', roles: [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR] },
  { to: '/settings', label: 'Settings', icon: 'settings', roles: [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR] },
  { to: '/profile', label: 'My Profile', icon: 'profile', roles: [] },
];

export default function Sidebar({ isOpen, onClose }) {
  const { user, logout } = useAuth();
  const userRoles = user?.roles ?? [];
  const fullName = user?.firstName ? `${user.firstName} ${user.lastName}` : user?.email || 'User';
  const initials = user?.firstName
    ? `${user.firstName[0] ?? ''}${user.lastName?.[0] ?? ''}`.toUpperCase()
    : 'SU';

  return (
    <aside className={`app-sidebar ${isOpen ? 'open' : ''}`} aria-label="Main navigation">
      <div className="sidebar-top">
        <div className="sidebar-brand">
          <img src="/sams-crest.svg" alt="Haramaya University Crest" />
          <div className="sidebar-brand-text">
            <span className="brand-uni">Haramaya University</span>
            <strong className="brand-code">SAMS</strong>
            <span className="brand-sub">Student Attendance Management System</span>
          </div>
        </div>

        <Link to="/profile" onClick={onClose} className="sidebar-user-card">
          <div className="sidebar-avatar">{initials}</div>
          <div className="sidebar-user-meta">
            <strong>{fullName}</strong>
            <span>{userRoles.join(', ') || 'Authenticated'}</span>
          </div>
        </Link>

        <nav className="sidebar-nav">
          {NAV_ITEMS.filter((item) => hasAnyRole(userRoles, item.roles)).map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              onClick={onClose}
              className={({ isActive }) => `sidebar-link ${isActive ? 'active' : ''}`}
            >
              <NavIcon name={item.icon} size={17} />
              <span>{item.label}</span>
            </NavLink>
          ))}
        </nav>
      </div>

      <div className="sidebar-bottom">
        <button type="button" className="sidebar-link" onClick={logout}>
          <NavIcon name="logout" size={17} />
          <span>Logout</span>
        </button>
      </div>
    </aside>
  );
}
