import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import { NavIcon } from '../../../components/common/NavIcons';
import PageHeader from '../../../components/common/PageHeader';
import { useAuth } from '../../../hooks/useAuth';
import { getApiHealth } from '../../../services/healthService';
import { hasAnyRole, SYSTEM_ROLES } from '../../../utils/roles';
import { getAdminDashboard } from '../../admin/services/adminService';

const NON_ADMIN_MODULES = [
  {
    to: '/academic',
    title: 'Academic Structure',
    description: 'Manage batches, semesters, and sections within your department.',
    roles: [SYSTEM_ROLES.DEPARTMENT_HEAD],
  },
  {
    to: '/students',
    title: 'Students & Enrollments',
    description: 'Register students, assign sections, and manage course enrollments.',
    roles: [SYSTEM_ROLES.DEPARTMENT_HEAD],
  },
  {
    to: '/courses',
    title: 'Courses & Class Schedules',
    description: 'Manage courses, offerings, instructors, and weekly class schedules.',
    roles: [SYSTEM_ROLES.DEPARTMENT_HEAD, SYSTEM_ROLES.INSTRUCTOR],
  },
  {
    to: '/attendance',
    title: 'Attendance & Reports',
    description: 'Start attendance sessions, mark Present/Absent/Late, and review history.',
    roles: [SYSTEM_ROLES.DEPARTMENT_HEAD, SYSTEM_ROLES.INSTRUCTOR],
  },
  {
    to: '/profile',
    title: 'My Profile & Security',
    description: 'Update your personal details and change your account password.',
    roles: [],
  },
];

function formatActivityTime(timestampUtc) {
  const date = new Date(timestampUtc);
  const now = new Date();
  const isToday = date.toDateString() === now.toDateString();
  return isToday
    ? date.toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' })
    : date.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
}

export default function DashboardPage() {
  const { user } = useAuth();
  const userRoles = user?.roles ?? [];
  const isAdmin = userRoles.includes(SYSTEM_ROLES.SYSTEM_ADMINISTRATOR);
  const displayName = user?.firstName ? `${user.firstName} ${user.lastName}` : user?.email;

  const [adminData, setAdminData] = useState(null);
  const [health, setHealth] = useState(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let active = true;

    async function load() {
      try {
        if (isAdmin) {
          const data = await getAdminDashboard();
          if (active) setAdminData(data);
        } else {
          const res = await getApiHealth();
          if (active) setHealth(res.data);
        }
      } catch (err) {
        if (active) setError(err.message || 'Unable to load dashboard data.');
      } finally {
        if (active) setLoading(false);
      }
    }

    load();
    return () => {
      active = false;
    };
  }, [isAdmin]);

  if (!isAdmin) {
    const allowedModules = NON_ADMIN_MODULES.filter((m) => hasAnyRole(userRoles, m.roles));
    return (
      <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
        <PageHeader
          title="SAMS Dashboard"
          subtitle={`Welcome back, ${displayName} (${userRoles.join(', ') || 'Authenticated'})`}
        />
        {error && <AlertBanner type="warning" message={error} />}
        {loading && <LoadingSpinner label="Checking system connectivity..." />}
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
        </div>
        <div className="card">
          <h2 style={{ marginTop: 0, fontSize: '1.08rem' }}>Available Modules</h2>
          <div className="grid-cards">
            {allowedModules.map((mod) => (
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
                  <h3 style={{ margin: '0 0 0.35rem', fontSize: '1rem', color: 'var(--nav-bg-mid)' }}>
                    {mod.title}
                  </h3>
                  <p style={{ margin: 0, fontSize: '0.88rem', color: 'var(--text-secondary)' }}>
                    {mod.description}
                  </p>
                </div>
                <Link to={mod.to}>
                  <Button variant="secondary">Open Module</Button>
                </Link>
              </div>
            ))}
          </div>
        </div>
      </section>
    );
  }

  const dbConnected = adminData?.institution?.databaseStatus === 'Connected';

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="System Administrator Dashboard"
        subtitle={`Welcome back, ${displayName}!`}
      />

      {error && <AlertBanner type="error" message={error} />}
      {loading && <LoadingSpinner label="Loading System Administrator overview..." />}

      <div className="kpi-grid">
        <div className="kpi-card kpi-blue">
          <div className="kpi-icon">
            <NavIcon name="users" size={24} />
          </div>
          <div>
            <div className="kpi-value">{adminData?.totalStudents ?? 0}</div>
            <div className="kpi-label">Total Students</div>
          </div>
        </div>

        <div className="kpi-card kpi-green">
          <div className="kpi-icon">
            <NavIcon name="college" size={24} />
          </div>
          <div>
            <div className="kpi-value">{adminData?.totalDepartments ?? 0}</div>
            <div className="kpi-label">Total Departments</div>
            <div className="kpi-sub">
              {adminData ? `${adminData.activeDepartments} active · ${adminData.totalColleges} colleges` : ''}
            </div>
          </div>
        </div>

        <div className="kpi-card kpi-amber">
          <div className="kpi-icon">
            <NavIcon name="profile" size={24} />
          </div>
          <div>
            <div className="kpi-value">{adminData?.totalUsers ?? 0}</div>
            <div className="kpi-label">Total Users</div>
            <div className="kpi-sub">
              {adminData ? `${adminData.activeUsers} active accounts` : ''}
            </div>
          </div>
        </div>

        <div className="kpi-card kpi-purple">
          <div className="kpi-icon">
            <NavIcon name="courses" size={24} />
          </div>
          <div>
            <div className="kpi-value">{adminData?.totalCourses ?? 0}</div>
            <div className="kpi-label">Total Courses</div>
          </div>
        </div>
      </div>

      <div className="dashboard-split">
        <div className="card">
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'space-between',
              marginBottom: '0.9rem',
            }}
          >
            <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
              <span style={{ color: 'var(--nav-active)' }}>
                <NavIcon name="clock" size={20} />
              </span>
              <h2 style={{ margin: 0, fontSize: '1.08rem' }}>Recent Activities</h2>
            </div>
            <Link
              to="/notifications"
              style={{ fontSize: '0.86rem', fontWeight: 600, color: 'var(--nav-active)' }}
            >
              View All →
            </Link>
          </div>

          <DataTable
            keyField="timestampUtc"
            emptyMessage="No recent system activities recorded yet."
            columns={[
              {
                key: 'timestampUtc',
                header: 'Time',
                render: (row) => (
                  <span style={{ color: 'var(--text-secondary)', whiteSpace: 'nowrap' }}>
                    {formatActivityTime(row.timestampUtc)}
                  </span>
                ),
              },
              { key: 'activity', header: 'Activity' },
              { key: 'actorOrSubject', header: 'User / Subject' },
              { key: 'details', header: 'Details' },
            ]}
            rows={adminData?.recentActivities ?? []}
          />
        </div>

        <div className="card">
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', marginBottom: '0.9rem' }}>
            <span style={{ color: 'var(--nav-active)' }}>
              <NavIcon name="info" size={20} />
            </span>
            <h2 style={{ margin: 0, fontSize: '1.08rem' }}>Institution Information</h2>
          </div>

          <div style={{ textAlign: 'center', padding: '0.5rem 0 1rem', borderBottom: '1px solid var(--border-color)' }}>
            <img
              src="/sams-crest.svg"
              alt="Haramaya University Crest"
              style={{ width: '76px', height: '76px', marginBottom: '0.4rem' }}
            />
            <div style={{ fontWeight: 800, fontSize: '1.02rem' }}>
              {adminData?.institution?.institutionName ?? 'Haramaya University'}
            </div>
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem', marginTop: '0.9rem', fontSize: '0.9rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between' }}>
              <span style={{ color: 'var(--text-secondary)' }}>System Name:</span>
              <strong>{adminData?.institution?.systemName ?? 'SAMS'}</strong>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between' }}>
              <span style={{ color: 'var(--text-secondary)' }}>Version:</span>
              <strong>{adminData?.institution?.version ?? 'v1.0.0'}</strong>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <span style={{ color: 'var(--text-secondary)' }}>Database:</span>
              <span style={{ fontWeight: 700, color: dbConnected ? 'var(--success)' : 'var(--danger)' }}>
                <span
                  className="status-dot"
                  style={{ backgroundColor: dbConnected ? '#16a34a' : '#dc2626' }}
                />
                {adminData?.institution?.databaseStatus ?? (loading ? 'Checking...' : 'Unavailable')}
              </span>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between' }}>
              <span style={{ color: 'var(--text-secondary)' }}>Colleges / Depts:</span>
              <strong>
                {adminData ? `${adminData.activeColleges} / ${adminData.activeDepartments}` : '—'}
              </strong>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between' }}>
              <span style={{ color: 'var(--text-secondary)' }}>Last Checked:</span>
              <span>
                {adminData?.institution?.checkedAtUtc
                  ? new Date(adminData.institution.checkedAtUtc).toLocaleString()
                  : '—'}
              </span>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
}
