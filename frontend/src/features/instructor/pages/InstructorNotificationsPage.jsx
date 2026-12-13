import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import AlertBanner from '../../../components/common/AlertBanner';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { getInstructorDashboard } from '../services/instructorService';

export default function InstructorNotificationsPage() {
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    getInstructorDashboard()
      .then((res) => {
        if (active) setData(res);
      })
      .catch((err) => {
        if (active) setError(err.message || 'Unable to load notifications.');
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
        title="Instructor Notifications & Activity Log"
        subtitle="Review open attendance sessions, upcoming schedule reminders, and recent course activity."
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}
      {loading ? (
        <LoadingSpinner label="Loading notifications..." />
      ) : (
        <>
          <div className="card">
            <h2 style={{ margin: '0 0 0.9rem', fontSize: '1.05rem' }}>Active Alerts</h2>
            {!data?.notifications?.length ? (
              <p style={{ margin: 0, color: 'var(--text-secondary)' }}>
                No active alerts. All attendance sessions and schedules are up to date.
              </p>
            ) : (
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem' }}>
                {data.notifications.map((n) => (
                  <Link
                    key={n.id}
                    to={n.targetRoute}
                    style={{
                      padding: '0.75rem 0.9rem',
                      borderRadius: 'var(--radius-sm)',
                      background: n.severity === 'warning' ? 'var(--warning-bg)' : '#eff6ff',
                      border: '1px solid var(--border-color)',
                      display: 'block',
                    }}
                  >
                    <div style={{ fontWeight: 700, fontSize: '0.94rem' }}>{n.title}</div>
                    <div style={{ fontSize: '0.86rem', color: 'var(--text-secondary)', marginTop: '0.15rem' }}>
                      {n.message}
                    </div>
                  </Link>
                ))}
              </div>
            )}
          </div>

          <div className="card">
            <h2 style={{ margin: '0 0 0.9rem', fontSize: '1.05rem' }}>Recent Activity History</h2>
            <DataTable
              keyField="timestampUtc"
              emptyMessage="No recent activities recorded yet."
              columns={[
                {
                  key: 'timestampUtc',
                  header: 'Date & Time',
                  render: (row) => new Date(row.timestampUtc).toLocaleString(),
                },
                { key: 'activity', header: 'Activity' },
                { key: 'actorOrSubject', header: 'Course / Student' },
                { key: 'details', header: 'Details' },
              ]}
              rows={data?.recentActivities ?? []}
            />
          </div>
        </>
      )}
    </section>
  );
}

