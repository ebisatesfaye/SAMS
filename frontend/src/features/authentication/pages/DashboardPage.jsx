import { useEffect, useState } from 'react';
import AlertBanner from '../../../components/common/AlertBanner';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { useAuth } from '../../../hooks/useAuth';
import { getApiHealth } from '../../../services/healthService';

const MODULE_ROWS = [
  { module: 'Authentication & Users', owner: 'Member 1 (Team Lead)', branch: 'feature/authentication', status: 'Foundation Ready' },
  { module: 'Academic Structure', owner: 'Member 2', branch: 'feature/academic', status: 'Foundation Ready' },
  { module: 'Students & Enrollments', owner: 'Member 3', branch: 'feature/students', status: 'Foundation Ready' },
  { module: 'Courses & Schedules', owner: 'Member 4', branch: 'feature/courses', status: 'Foundation Ready' },
  { module: 'Attendance & Reports', owner: 'Member 5', branch: 'feature/attendance', status: 'Foundation Ready' },
];

export default function DashboardPage() {
  const { user } = useAuth();
  const [health, setHealth] = useState(null);
  const [healthError, setHealthError] = useState('');
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let active = true;
    getApiHealth()
      .then((res) => {
        if (active) setHealth(res.data);
      })
      .catch((err) => {
        if (active) setHealthError(err.message || 'API health check failed.');
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, []);

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="SAMS Dashboard"
        subtitle={`Signed in as ${user?.email ?? 'Developer'} (${(user?.roles ?? []).join(', ') || 'Authenticated'})`}
      />

      <div className="grid-cards">
        <div className="card">
          <div style={{ fontSize: '0.82rem', color: 'var(--text-secondary)' }}>ASP.NET Core API</div>
          <div style={{ fontSize: '1.35rem', fontWeight: 700, marginTop: '0.35rem' }}>
            {loading ? 'Checking...' : health?.status ?? 'Unavailable'}
          </div>
        </div>
        <div className="card">
          <div style={{ fontSize: '0.82rem', color: 'var(--text-secondary)' }}>ORM Provider</div>
          <div style={{ fontSize: '1.05rem', fontWeight: 700, marginTop: '0.35rem' }}>
            {loading ? 'Checking...' : health?.ormProvider ?? 'Entity Framework Core'}
          </div>
        </div>
        <div className="card">
          <div style={{ fontSize: '0.82rem', color: 'var(--text-secondary)' }}>MySQL Database</div>
          <div style={{ fontSize: '1.35rem', fontWeight: 700, marginTop: '0.35rem' }}>
            {loading ? 'Checking...' : health?.databaseStatus ?? 'Unknown'}
          </div>
        </div>
      </div>

      {loading && <LoadingSpinner label="Checking backend connectivity..." />}
      {healthError && <AlertBanner type="warning" message={healthError} />}

      <div className="card">
        <h2 style={{ marginTop: 0, fontSize: '1.08rem' }}>Team Module Ownership</h2>
        <DataTable
          keyField="module"
          columns={[
            { key: 'module', header: 'Module' },
            { key: 'owner', header: 'Assigned Developer' },
            { key: 'branch', header: 'Feature Branch' },
            {
              key: 'status',
              header: 'Status',
              render: (row) => <span className="badge">{row.status}</span>,
            },
          ]}
          rows={MODULE_ROWS}
        />
      </div>
    </section>
  );
}
