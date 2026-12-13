import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { getDepartmentHeadDashboard } from '../services/departmentHeadService';

export default function DeptNotificationsPage() {
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    getDepartmentHeadDashboard()
      .then((res) => { if (active) setData(res); })
      .catch((err) => { if (active) setError(err.message || 'Unable to load notifications.'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Department Notifications & Activity Log"
        subtitle="Department alerts and recent academic & attendance activity."
      />

      {error && <AlertBanner type="error" message={error} />}

      {loading ? (
        <LoadingSpinner label="Loading department notifications..." />
      ) : (
        <>
          <div className="card">
            <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>Department Alerts</h2>
            {(data?.notifications ?? []).length === 0 ? (
              <AlertBanner type="success" message="All active course offerings in your department have instructors and enrollments." />
            ) : (
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
                {data.notifications.map((n) => (
                  <div key={n.id} className={`alert-banner alert-${n.severity === 'warning' ? 'warning' : 'info'}`}>
                    <div><strong>{n.title}:</strong> {n.message}</div>
                    <Link to={n.targetRoute}><Button variant="secondary">Open</Button></Link>
                  </div>
                ))}
              </div>
            )}
          </div>

          <div className="card">
            <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>Recent Department Activities</h2>
            <DataTable
              keyField="timestampUtc"
              emptyMessage="No recent activities recorded in your department yet."
              columns={[
                { key: 'timestampUtc', header: 'Time', render: (r) => new Date(r.timestampUtc).toLocaleString() },
                { key: 'activity', header: 'Activity' },
                { key: 'actorOrSubject', header: 'User / Subject' },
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

