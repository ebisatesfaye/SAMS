import { Link, NavLink } from 'react-router-dom';
import { useAuth } from '../../hooks/useAuth';
import { hasAnyRole, SYSTEM_ROLES } from '../../utils/roles';
import { NavIcon } from '../common/NavIcons';

const ADMIN_ITEMS = [
  { to: '/dashboard', label: 'Dashboard', icon: 'dashboard' },
  { to: '/users', label: 'User Management', icon: 'users' },
  { to: '/colleges', label: 'College Management', icon: 'college' },
  { to: '/departments', label: 'Department Management', icon: 'department' },
  { to: '/department-heads', label: 'Department Head Assignment', icon: 'head' },
  { to: '/profile', label: 'My Profile', icon: 'profile' },
];

const DEPT_HEAD_ITEMS = [
  { to: '/dashboard', label: 'Dashboard', icon: 'dashboard' },
  { to: '/dept/academic', label: 'Batches, Sections & Semesters', icon: 'department' },
  { to: '/dept/students', label: 'Students', icon: 'users' },
  { to: '/dept/instructors', label: 'Instructors', icon: 'head' },
  { to: '/dept/courses', label: 'Courses & Offerings', icon: 'courses' },
  { to: '/dept/attendance', label: 'Attendance & Reports', icon: 'attendance' },
  { to: '/profile', label: 'Settings & Profile', icon: 'settings' },
];

const INSTRUCTOR_ITEMS = [
  { to: '/dashboard', label: 'Dashboard', icon: 'dashboard' },
  { to: '/instructor/courses', label: 'My Courses', icon: 'courses' },
  { to: '/instructor/classes', label: 'My Classes', icon: 'calendar' },
  { to: '/instructor/attendance', label: 'Attendance', icon: 'attendance' },
  { to: '/instructor/students', label: 'My Students', icon: 'users' },
  { to: '/instructor/reports', label: 'Reports', icon: 'chart' },
  { to: '/profile', label: 'Settings & Profile', icon: 'settings' },
];

export default function Sidebar({ isOpen, isCollapsed, onClose }) {
  const { user, logout } = useAuth();
  const userRoles = user?.roles ?? [];
  const fullName = user?.firstName ? `${user.firstName} ${user.lastName}` : user?.email || 'User';
  const initials = user?.firstName
    ? `${user.firstName[0] ?? ''}${user.lastName?.[0] ?? ''}`.toUpperCase()
    : 'SU';

  let navItems = INSTRUCTOR_ITEMS;
  if (hasAnyRole(userRoles, [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR])) {
    navItems = ADMIN_ITEMS;
  } else if (hasAnyRole(userRoles, [SYSTEM_ROLES.DEPARTMENT_HEAD])) {
    navItems = DEPT_HEAD_ITEMS;
  }

  return (
    <aside
      id="sams-sidebar"
      className={`app-sidebar ${isOpen ? 'open' : ''} ${isCollapsed ? 'collapsed' : ''}`}
      aria-label="Main navigation"
    >
      <div className="sidebar-top">
        <div className="sidebar-brand">
          <img src="/sams-crest.svg" alt="Haramaya University Crest" />
          <div className="sidebar-brand-text">
            <span className="brand-uni">Haramaya University</span>
            <strong className="brand-code">SAMS</strong>
            <span className="brand-sub">Student Attendance Management System</span>
          </div>
        </div>

        <Link
          to="/profile"
          onClick={onClose}
          className="sidebar-user-card"
          title={isCollapsed ? fullName : undefined}
        >
          <div className="sidebar-avatar">{initials}</div>
          <div className="sidebar-user-meta">
            <strong>{fullName}</strong>
            <span>{userRoles.join(', ') || 'Authenticated'}</span>
          </div>
        </Link>

        <nav className="sidebar-nav">
          {navItems.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              onClick={onClose}
              title={isCollapsed ? item.label : undefined}
              className={({ isActive }) => `sidebar-link ${isActive ? 'active' : ''}`}
            >
              <NavIcon name={item.icon} size={17} />
              <span>{item.label}</span>
            </NavLink>
          ))}
        </nav>
      </div>

      <div className="sidebar-bottom">
        <button
          type="button"
          className="sidebar-link"
          onClick={logout}
          title={isCollapsed ? 'Logout' : undefined}
        >
          <NavIcon name="logout" size={17} />
          <span>Logout</span>
        </button>
      </div>
    </aside>
  );
}
