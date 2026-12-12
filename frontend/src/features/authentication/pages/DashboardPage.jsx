import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import FormField from '../../../components/common/FormField';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { useAuth } from '../../../hooks/useAuth';
import { useNotification } from '../../../hooks/useNotification';
import { getApiHealth } from '../../../services/healthService';
import { hasAnyRole, SYSTEM_ROLES } from '../../../utils/roles';
import { changePassword } from '../services/authService';
import { getUsers } from '../services/userService';

const SYSTEM_MODULES = [
  {
    to: '/users',
    title: 'Users & Roles Administration',
    description: 'Create staff accounts, manage active status, and assign System Administrator, Department Head, or Instructor roles.',
    roles: [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR],
  },
  {
    to: '/academic',
    title: 'Academic Structure',
    description: 'Manage colleges, departments, academic years, semesters, student batches, and sections.',
    roles: [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR, SYSTEM_ROLES.DEPARTMENT_HEAD],
  },
  {
    to: '/students',
    title: 'Students & Enrollments',
    description: 'Register students, assign sections, and manage course offering enrollments.',
    roles: [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR, SYSTEM_ROLES.DEPARTMENT_HEAD],
  },
  {
    to: '/courses',
    title: 'Courses & Class Schedules',
    description: 'Manage instructors, course catalog, course offerings, and weekly class schedules.',
    roles: [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR, SYSTEM_ROLES.DEPARTMENT_HEAD, SYSTEM_ROLES.INSTRUCTOR],
  },
  {
    to: '/attendance',
    title: 'Attendance & Reports',
    description: 'Open class attendance sessions, record Present/Absent/Late statuses, and track correction history.',
    roles: [SYSTEM_ROLES.SYSTEM_ADMINISTRATOR, SYSTEM_ROLES.DEPARTMENT_HEAD, SYSTEM_ROLES.INSTRUCTOR],
  },
];

export default function DashboardPage() {
  const { user } = useAuth();
  const { showNotification } = useNotification();
  const userRoles = user?.roles ?? [];

  const [health, setHealth] = useState(null);
  const [healthError, setHealthError] = useState('');
  const [userStats, setUserStats] = useState(null);
  const [loading, setLoading] = useState(true);

  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [passwordError, setPasswordError] = useState('');
  const [changingPassword, setChangingPassword] = useState(false);

  const canViewUsers = hasAnyRole(userRoles, [
    SYSTEM_ROLES.SYSTEM_ADMINISTRATOR,
    SYSTEM_ROLES.DEPARTMENT_HEAD,
  ]);

  useEffect(() => {
    let active = true;

    async function loadDashboard() {
      try {
        const healthRes = await getApiHealth();
        if (active) {
          setHealth(healthRes.data);
        }
      } catch (err) {
        if (active) {
          setHealthError(err.message || 'API health check failed.');
        }
      }

      if (canViewUsers) {
        try {
          const users = await getUsers();
          if (active) {
            setUserStats({
              total: users.length,
              active: users.filter((u) => u.isActive).length,
            });
          }
        } catch {
          // Non-fatal if user summary cannot load
        }
      }

      if (active) {
        setLoading(false);
      }
    }

    loadDashboard();
    return () => {
      active = false;
    };
  }, [canViewUsers]);

  async function handlePasswordSubmit(event) {
    event.preventDefault();
    setPasswordError('');
    setChangingPassword(true);
    try {
      await changePassword({ currentPassword, newPassword, confirmPassword });
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
      showNotification('success', 'Your password has been updated.');
    } catch (err) {
      const detail = err.errors?.length ? err.errors.join(' ') : err.message;
      setPasswordError(detail || 'Failed to update password.');
    } finally {
      setChangingPassword(false);
    }
  }

  const accessibleModules = SYSTEM_MODULES.filter((mod) => hasAnyRole(userRoles, mod.roles));

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="SAMS Dashboard"
        subtitle={`Signed in as ${user?.firstName ? `${user.firstName} ${user.lastName}` : user?.email} (${userRoles.join(', ') || 'Authenticated'})`}
      />

      <div className="grid-cards">
        <div className="card">
          <div style={{ fontSize: '0.82rem', color: 'var(--text-secondary)' }}>API Service</div>
          <div style={{ fontSize: '1.35rem', fontWeight: 700, marginTop: '0.35rem' }}>
            {loading ? 'Checking...' : health?.status ?? 'Unavailable'}
          </div>
        </div>
        <div className="card">
          <div style={{ fontSize: '0.82rem', color: 'var(--text-secondary)' }}>MySQL Database</div>
          <div style={{ fontSize: '1.35rem', fontWeight: 700, marginTop: '0.35rem' }}>
            {loading ? 'Checking...' : health?.databaseStatus ?? 'Unknown'}
          </div>
        </div>
        {canViewUsers && (
          <div className="card">
            <div style={{ fontSize: '0.82rem', color: 'var(--text-secondary)' }}>System Accounts</div>
            <div style={{ fontSize: '1.35rem', fontWeight: 700, marginTop: '0.35rem' }}>
              {userStats ? `${userStats.active} Active / ${userStats.total} Total` : '—'}
            </div>
          </div>
        )}
      </div>

      {loading && <LoadingSpinner label="Loading system status..." />}
      {healthError && <AlertBanner type="warning" message={healthError} />}

      <div className="card">
        <h2 style={{ marginTop: 0, fontSize: '1.08rem' }}>Available Modules</h2>
        <div className="grid-cards">
          {accessibleModules.map((mod) => (
            <div
              key={mod.to}
              style={{
                border: '1px solid var(--border-color)',
                borderRadius: 'var(--radius-sm)',
                padding: '1rem',
                display: 'flex',
                flexDirection: 'column',
                justifyContent: 'space-between',
                gap: '0.75rem',
              }}
            >
              <div>
                <h3 style={{ margin: '0 0 0.35rem', fontSize: '1rem', color: 'var(--hu-green)' }}>
                  {mod.title}
                </h3>
                <p style={{ margin: 0, fontSize: '0.88rem', color: 'var(--text-secondary)' }}>
                  {mod.description}
                </p>
              </div>
              <div>
                <Link to={mod.to}>
                  <Button variant="secondary">Open Module</Button>
                </Link>
              </div>
            </div>
          ))}
        </div>
      </div>

      <div className="card">
        <h2 style={{ marginTop: 0, fontSize: '1.08rem' }}>Account Security — Change Password</h2>
        {passwordError && (
          <div style={{ marginBottom: '1rem' }}>
            <AlertBanner type="error" message={passwordError} onClose={() => setPasswordError('')} />
          </div>
        )}
        <form onSubmit={handlePasswordSubmit} style={{ maxWidth: '460px' }}>
          <FormField
            id="currentPassword"
            label="Current Password"
            type="password"
            value={currentPassword}
            onChange={(e) => setCurrentPassword(e.target.value)}
            required
          />
          <FormField
            id="newPassword"
            label="New Password (min 8 characters)"
            type="password"
            value={newPassword}
            onChange={(e) => setNewPassword(e.target.value)}
            required
          />
          <FormField
            id="confirmPassword"
            label="Confirm New Password"
            type="password"
            value={confirmPassword}
            onChange={(e) => setConfirmPassword(e.target.value)}
            required
          />
          <Button type="submit" disabled={changingPassword}>
            {changingPassword ? 'Updating...' : 'Update Password'}
          </Button>
        </form>
      </div>
    </section>
  );
}
