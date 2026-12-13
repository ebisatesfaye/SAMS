import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../hooks/useAuth';
import { SYSTEM_ROLES } from '../../utils/roles';
import { NavIcon } from '../common/NavIcons';

export default function Navbar({ onToggleSidebar, notifications = [] }) {
  const { user } = useAuth();
  const [openNotif, setOpenNotif] = useState(false);
  const roles = user?.roles ?? [];
  const isAdmin = roles.includes(SYSTEM_ROLES.SYSTEM_ADMINISTRATOR);
  const isDeptHead = !isAdmin && roles.includes(SYSTEM_ROLES.DEPARTMENT_HEAD);
  const isInstructor = !isAdmin && !isDeptHead && roles.includes(SYSTEM_ROLES.INSTRUCTOR);
  const notificationsRoute = isAdmin
    ? '/notifications'
    : isDeptHead
      ? '/dept/notifications'
      : '/instructor/notifications';
  const notificationsTitle = isAdmin
    ? 'System Alerts'
    : isDeptHead
      ? 'Department Alerts'
      : 'Instructor Alerts';

  const formattedDate = new Date().toLocaleDateString('en-US', {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
  });

  return (
    <header className="app-topbar">
      <div className="topbar-left">
        <button
          type="button"
          className="menu-toggle"
          onClick={onToggleSidebar}
          aria-label="Toggle navigation menu"
        >
          <NavIcon name="menu" size={18} />
        </button>
      </div>

      <div className="topbar-right">
        {(isAdmin || isDeptHead || isInstructor) && (
          <div style={{ position: 'relative' }}>
            <button
              type="button"
              className="bell-button"
              onClick={() => setOpenNotif((prev) => !prev)}
              aria-label="Notifications"
            >
              <NavIcon name="bell" size={18} />
              {notifications.length > 0 && (
                <span className="bell-badge">{notifications.length}</span>
              )}
            </button>

            {openNotif && (
              <div className="notif-popover">
                <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '0.6rem' }}>
                  <strong style={{ fontSize: '0.9rem' }}>
                    {notificationsTitle}
                  </strong>
                  <Link
                    to={notificationsRoute}
                    onClick={() => setOpenNotif(false)}
                    style={{ fontSize: '0.8rem', color: 'var(--nav-active)', fontWeight: 600 }}
                  >
                    View All
                  </Link>
                </div>
                {notifications.length === 0 ? (
                  <p style={{ margin: 0, fontSize: '0.84rem', color: 'var(--text-secondary)' }}>
                    No active alerts.
                  </p>
                ) : (
                  <div style={{ display: 'flex', flexDirection: 'column', gap: '0.5rem' }}>
                    {notifications.map((n) => (
                      <Link
                        key={n.id}
                        to={n.targetRoute}
                        onClick={() => setOpenNotif(false)}
                        style={{
                          padding: '0.55rem 0.65rem',
                          borderRadius: 'var(--radius-sm)',
                          background: n.severity === 'warning' ? 'var(--warning-bg)' : '#f8fafc',
                          border: '1px solid var(--border-color)',
                        }}
                      >
                        <div style={{ fontWeight: 600, fontSize: '0.82rem' }}>{n.title}</div>
                        <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>{n.message}</div>
                      </Link>
                    ))}
                  </div>
                )}
              </div>
            )}
          </div>
        )}

        <div className="date-pill">
          <NavIcon name="calendar" size={16} />
          <span>{formattedDate}</span>
        </div>
      </div>
    </header>
  );
}
