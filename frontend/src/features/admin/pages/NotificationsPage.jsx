import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { getAdminDashboard } from '../services/adminService';

export default function NotificationsPage() {
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    getAdminDashboard()
      .then((res) => {
        if (active) setData(res);
      })
      .catch((err) => {
        if (active) setError(err.message || 'Unable to load system notifications.');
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
        title="System Notifications & Activity Log"
        subtitle="Live administrative alerts and recent database-backed system events."
      />

      {error && <AlertBanner type="error" message={error} />}

      {loading ? (
        <LoadingSpinner label="Loading notifications..." />
      ) : (
        <>
          <div className="card">
            <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>Operational Alerts</h2>
            {(data?.notifications ?? []).length === 0 ? (
              <AlertBanner type="success" message="All active colleges, departments, and accounts are properly configured." />
            ) : (
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
                {data.notifications.map((n) => (
                  <div
                    key={n.id}
                    className={`alert-banner alert-${n.severity === 'warning' ? 'warning' : 'info'}`}
                  >
                    <div>
                      <strong>{n.title}:</strong> {n.message}
                    </div>
                    <Link to={n.targetRoute}>
                      <Button variant="secondary">Resolve</Button>
                    </Link>
                  </div>
                ))}
              </div>
            )}
          </div>

          <div className="card">
            <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>Recent System Activities</h2>
            <DataTable
              keyField="timestampUtc"
              emptyMessage="No recorded administrative activities yet."
              columns={[
                {
                  key: 'timestampUtc',
                  header: 'Time (UTC)',
                  render: (row) => new Date(row.timestampUtc).toLocaleString(),
                },
                { key: 'activity', header: 'Activity' },
                { key: 'actorOrSubject', header: 'Subject' },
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

