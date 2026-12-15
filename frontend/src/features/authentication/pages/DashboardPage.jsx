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
import { getDepartmentHeadDashboard } from '../../department-head/services/departmentHeadService';
import { getInstructorDashboard } from '../../instructor/services/instructorService';

const INSTRUCTOR_MODULES = [
  {
    to: '/instructor/courses',
    title: 'My Courses',
    description: 'View your assigned course offerings and enrolled student rosters.',
    roles: [SYSTEM_ROLES.INSTRUCTOR],
  },
  {
    to: '/instructor/classes',
    title: 'My Classes & Schedules',
    description: 'Create and update weekly class schedules for your assigned offerings.',
    roles: [SYSTEM_ROLES.INSTRUCTOR],
  },
  {
    to: '/instructor/attendance',
    title: 'Attendance & Corrections',
    description: 'Start attendance sessions, mark Present/Absent/Late, and review history.',
    roles: [SYSTEM_ROLES.INSTRUCTOR],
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

function formatMonthDayParts(dateStr) {
  const parts = String(dateStr || '').split('-');
  if (parts.length !== 3) return { month: '—', day: '—' };
  const date = new Date(Number(parts[0]), Number(parts[1]) - 1, Number(parts[2]));
  return {
    month: date.toLocaleDateString('en-US', { month: 'short' }),
    day: date.toLocaleDateString('en-US', { day: '2-digit' }),
  };
}

export default function DashboardPage() {
  const { user } = useAuth();
  const userRoles = user?.roles ?? [];
  const isAdmin = userRoles.includes(SYSTEM_ROLES.SYSTEM_ADMINISTRATOR);
  const isDeptHead = !isAdmin && userRoles.includes(SYSTEM_ROLES.DEPARTMENT_HEAD);
  const isInstructor = !isAdmin && !isDeptHead && userRoles.includes(SYSTEM_ROLES.INSTRUCTOR);
  const displayName = user?.firstName ? `${user.firstName} ${user.lastName}` : user?.email;

  const [adminData, setAdminData] = useState(null);
  const [deptData, setDeptData] = useState(null);
  const [instData, setInstData] = useState(null);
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
        } else if (isDeptHead) {
          const data = await getDepartmentHeadDashboard();
          if (active) setDeptData(data);
        } else if (isInstructor) {
          const data = await getInstructorDashboard();
          if (active) setInstData(data);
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
  }, [isAdmin, isDeptHead, isInstructor]);

  if (isDeptHead) {
    return (
      <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
        <PageHeader
          title="Department Head Dashboard"
          subtitle={`Welcome back, ${displayName}!`}
        />

        {error && <AlertBanner type="error" message={error} />}
        {loading && <LoadingSpinner label="Loading Department Head overview..." />}

        <div className="kpi-grid">
          <div className="kpi-card kpi-blue">
            <div className="kpi-icon">
              <NavIcon name="users" size={24} />
            </div>
            <div>
              <div className="kpi-value">{deptData?.totalStudents ?? 0}</div>
              <div className="kpi-label">Total Students</div>
              <div className="kpi-sub">
                {deptData ? `${deptData.activeStudents} active` : ''}
              </div>
            </div>
          </div>

          <div className="kpi-card kpi-green">
            <div className="kpi-icon">
              <NavIcon name="college" size={24} />
            </div>
            <div>
              <div className="kpi-value">{deptData?.totalCourses ?? 0}</div>
              <div className="kpi-label">Total Courses</div>
              <div className="kpi-sub">
                {deptData ? `${deptData.totalInstructors} instructors` : ''}
              </div>
            </div>
          </div>

          <div className="kpi-card kpi-amber">
            <div className="kpi-icon">
              <NavIcon name="calendar" size={24} />
            </div>
            <div>
              <div className="kpi-value">{deptData?.activeClasses ?? 0}</div>
              <div className="kpi-label">Active Classes</div>
            </div>
          </div>

          <div className="kpi-card kpi-purple">
            <div className="kpi-icon">
              <NavIcon name="attendance" size={24} />
            </div>
            <div>
              <div className="kpi-value">
                {deptData ? `${deptData.attendanceRatePercent}%` : '0%'}
              </div>
              <div className="kpi-label">Attendance Rate</div>
            </div>
          </div>
        </div>

        <div className="dashboard-split">
          <div className="card">
            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: '0.9rem' }}>
              <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
                <span style={{ color: 'var(--nav-active)' }}>
                  <NavIcon name="clock" size={20} />
                </span>
                <h2 style={{ margin: 0, fontSize: '1.08rem' }}>Recent Activities</h2>
              </div>
            </div>

            <DataTable
              keyField="timestampUtc"
              emptyMessage="No recent department activities recorded yet."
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
              rows={deptData?.recentActivities ?? []}
            />
          </div>

          <div className="card">
            <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', marginBottom: '0.9rem' }}>
              <span style={{ color: 'var(--nav-active)' }}>
                <NavIcon name="info" size={20} />
              </span>
              <h2 style={{ margin: 0, fontSize: '1.08rem' }}>Department Information</h2>
            </div>

            <div style={{ textAlign: 'center', padding: '0.5rem 0 1rem', borderBottom: '1px solid var(--border-color)' }}>
              <div
                style={{
                  width: '68px',
                  height: '68px',
                  borderRadius: '14px',
                  margin: '0 auto 0.5rem',
                  background: '#e8f1ff',
                  color: '#1d4ed8',
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'center',
                }}
              >
                <NavIcon name="department" size={34} />
              </div>
              <div style={{ fontWeight: 800, fontSize: '1.06rem' }}>
                {deptData?.department?.departmentName ?? 'Assigned Department'}
              </div>
              <div style={{ fontSize: '0.84rem', color: 'var(--text-secondary)' }}>Department</div>
            </div>

            <div style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem', marginTop: '0.9rem', fontSize: '0.9rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <span style={{ color: 'var(--text-secondary)' }}>College:</span>
                <strong>{deptData?.department?.collegeName ?? '—'}</strong>
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <span style={{ color: 'var(--text-secondary)' }}>Department Head:</span>
                <strong>{deptData?.department?.departmentHeadName ?? displayName}</strong>
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <span style={{ color: 'var(--text-secondary)' }}>Total Students:</span>
                <strong>{deptData?.department?.totalStudents ?? 0}</strong>
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <span style={{ color: 'var(--text-secondary)' }}>Total Courses:</span>
                <strong>{deptData?.department?.totalCourses ?? 0}</strong>
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <span style={{ color: 'var(--text-secondary)' }}>Active Sections:</span>
                <strong>{deptData?.department?.activeSections ?? 0}</strong>
              </div>
            </div>
          </div>
        </div>
      </section>
    );
  }

  if (isInstructor) {
    const profileMeta = instData?.profile
      ? [
          instData.profile.employeeNumber ? `ID: ${instData.profile.employeeNumber}` : '',
          instData.profile.departmentName || '',
        ]
          .filter(Boolean)
          .join(' • ')
      : '';

    return (
      <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
        <PageHeader
          title="Instructor Dashboard"
          subtitle={`Welcome back, ${instData?.profile?.fullName ?? displayName}!${profileMeta ? ` (${profileMeta})` : ''}`}
          action={
            <div className="quick-actions-bar">
              <Link to="/instructor/attendance">
                <Button>Start Attendance</Button>
              </Link>
              <Link to="/instructor/classes">
                <Button variant="secondary">My Schedules</Button>
              </Link>
              <Link to="/instructor/reports">
                <Button variant="secondary">Reports</Button>
              </Link>
            </div>
          }
        />

        {error && <AlertBanner type="error" message={error} />}
        {loading && <LoadingSpinner label="Loading Instructor overview..." />}

        {instData?.openSessionsCount > 0 && (
          <div className="alert-banner alert-warning">
            <span>
              You have <strong>{instData.openSessionsCount}</strong> open attendance session(s) awaiting completion.
            </span>
            <Link to="/instructor/attendance?status=Open">
              <Button variant="secondary" style={{ fontSize: '0.82rem', padding: '0.35rem 0.75rem' }}>
                Resume Open Sessions
              </Button>
            </Link>
          </div>
        )}

        <div className="kpi-grid">
          <Link to="/instructor/courses" className="kpi-card-link">
            <div className="kpi-card kpi-blue">
              <div className="kpi-icon">
                <NavIcon name="courses" size={24} />
              </div>
              <div>
                <div className="kpi-value">{instData?.myCourses ?? 0}</div>
                <div className="kpi-label">My Courses</div>
                <div className="kpi-sub">{instData?.profile?.departmentName || 'Assigned offerings'}</div>
              </div>
            </div>
          </Link>

          <Link to="/instructor/students" className="kpi-card-link">
            <div className="kpi-card kpi-green">
              <div className="kpi-icon">
                <NavIcon name="users" size={24} />
              </div>
              <div>
                <div className="kpi-value">{instData?.totalStudents ?? 0}</div>
                <div className="kpi-label">Total Students</div>
                <div className="kpi-sub">Active enrollments</div>
              </div>
            </div>
          </Link>

          <Link to="/instructor/classes" className="kpi-card-link">
            <div className="kpi-card kpi-amber">
              <div className="kpi-icon">
                <NavIcon name="calendar" size={24} />
              </div>
              <div>
                <div className="kpi-value">{instData?.upcomingClassesCount ?? 0}</div>
                <div className="kpi-label">Upcoming Classes</div>
                <div className="kpi-sub">Next 14 days</div>
              </div>
            </div>
          </Link>

          <Link to="/instructor/reports" className="kpi-card-link">
            <div className="kpi-card kpi-purple">
              <div className="kpi-icon">
                <NavIcon name="attendance" size={24} />
              </div>
              <div>
                <div className="kpi-value">
                  {instData ? `${instData.attendanceRatePercent}%` : '0%'}
                </div>
                <div className="kpi-label">Attendance Rate</div>
                <div className="kpi-sub">
                  {instData ? `${instData.openSessionsCount} open session(s)` : ''}
                </div>
              </div>
            </div>
          </Link>
        </div>

        <div className="dashboard-split">
          <div className="card">
            <div style={{ display: 'flex', alignItems: 'center', marginBottom: '0.9rem' }}>
              <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
                <span style={{ color: 'var(--nav-active)' }}>
                  <NavIcon name="clock" size={20} />
                </span>
                <h2 style={{ margin: 0, fontSize: '1.08rem' }}>Recent Activities</h2>
              </div>
            </div>

            <DataTable
              keyField={(row, idx) => `${row.timestampUtc}-${row.activity}-${idx}`}
              emptyMessage="No recent teaching or attendance activities recorded yet."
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
                { key: 'actorOrSubject', header: 'Subject' },
                { key: 'details', header: 'Details' },
              ]}
              rows={instData?.recentActivities ?? []}
            />
          </div>

          <div className="card">
            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: '0.9rem' }}>
              <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
                <span style={{ color: 'var(--nav-active)' }}>
                  <NavIcon name="calendar" size={20} />
                </span>
                <h2 style={{ margin: 0, fontSize: '1.08rem' }}>Upcoming Classes</h2>
              </div>
              <Link to="/instructor/classes" style={{ fontSize: '0.86rem', fontWeight: 600, color: 'var(--nav-active)' }}>
                View All →
              </Link>
            </div>

            {!instData?.upcomingClasses?.length ? (
              <p style={{ margin: 0, color: 'var(--text-secondary)', fontSize: '0.9rem' }}>
                No upcoming scheduled classes in the next 14 days. Create schedules under My Classes.
              </p>
            ) : (
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
                {instData.upcomingClasses.slice(0, 5).map((cls) => {
                  const dateParts = formatMonthDayParts(cls.nextDate);
                  const targetUrl = cls.existingSessionId
                    ? `/instructor/attendance?sessionId=${cls.existingSessionId}`
                    : `/instructor/attendance?scheduleId=${cls.scheduleId}&date=${cls.nextDate}`;
                  return (
                    <div
                      key={`${cls.scheduleId}-${cls.nextDate}`}
                      style={{
                        display: 'flex',
                        alignItems: 'center',
                        gap: '0.85rem',
                        padding: '0.65rem 0.75rem',
                        borderRadius: 'var(--radius-sm)',
                        background: '#f8fafc',
                        border: '1px solid var(--border-color)',
                      }}
                    >
                      <div
                        style={{
                          minWidth: '48px',
                          textAlign: 'center',
                          padding: '0.35rem 0.4rem',
                          borderRadius: '8px',
                          background: '#e8f1ff',
                          color: '#1d4ed8',
                        }}
                      >
                        <div style={{ fontSize: '0.7rem', fontWeight: 700, textTransform: 'uppercase' }}>{dateParts.month}</div>
                        <div style={{ fontSize: '1.08rem', fontWeight: 800, lineHeight: 1.1 }}>{dateParts.day}</div>
                      </div>
                      <div style={{ flex: 1, minWidth: 0 }}>
                        <div style={{ fontWeight: 700, fontSize: '0.95rem', color: 'var(--text-primary)' }}>
                          {cls.courseTitle}
                        </div>
                        <div style={{ fontSize: '0.82rem', color: 'var(--text-secondary)' }}>
                          {cls.courseCode} • {cls.sectionName}
                        </div>
                        <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)', marginTop: '0.15rem' }}>
                          {cls.startTime.slice(0, 5)} – {cls.endTime.slice(0, 5)}
                          {cls.room ? ` • ${cls.room}` : ''}
                          {cls.existingSessionStatus ? ` • ${cls.existingSessionStatus}` : ''}
                        </div>
                      </div>
                      <Link to={targetUrl}>
                        <Button variant={cls.hasSessionOnNextDate ? 'secondary' : 'primary'} style={{ fontSize: '0.78rem', padding: '0.35rem 0.65rem' }}>
                          {cls.hasSessionOnNextDate ? 'Open' : 'Take'}
                        </Button>
                      </Link>
                    </div>
                  );
                })}
              </div>
            )}
          </div>
        </div>
      </section>
    );
  }

  if (!isAdmin) {
    const allowedModules = INSTRUCTOR_MODULES.filter((m) => hasAnyRole(userRoles, m.roles));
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
