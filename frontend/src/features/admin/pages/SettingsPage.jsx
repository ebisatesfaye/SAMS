import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { getSystemSettings } from '../services/adminService';

export default function SettingsPage() {
  const [settings, setSettings] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    getSystemSettings()
      .then((data) => {
        if (active) setSettings(data);
      })
      .catch((err) => {
        if (active) setError(err.message || 'Unable to load system settings.');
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
        title="System Settings"
        subtitle="Runtime environment, security policy parameters, and administrator account settings."
      />

      {error && <AlertBanner type="error" message={error} />}

      {loading ? (
        <LoadingSpinner label="Loading settings..." />
      ) : (
        settings && (
          <div className="grid-cards">
            <div className="card">
              <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>Security & JWT Configuration</h2>
              <p style={{ margin: '0.35rem 0', fontSize: '0.9rem' }}>
                <strong>Environment:</strong> {settings.environment}
              </p>
              <p style={{ margin: '0.35rem 0', fontSize: '0.9rem' }}>
                <strong>JWT Issuer:</strong> {settings.jwtIssuer}
              </p>
              <p style={{ margin: '0.35rem 0', fontSize: '0.9rem' }}>
                <strong>JWT Audience:</strong> {settings.jwtAudience}
              </p>
              <p style={{ margin: '0.35rem 0', fontSize: '0.9rem' }}>
                <strong>Token Lifetime:</strong> {settings.jwtExpirationMinutes} minutes
              </p>
            </div>

            <div className="card">
              <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>Database & Allowed Origins</h2>
              <p style={{ margin: '0.35rem 0', fontSize: '0.9rem' }}>
                <strong>Configured MySQL Version:</strong> {settings.mySqlVersion}
              </p>
              <p style={{ margin: '0.35rem 0', fontSize: '0.9rem' }}>
                <strong>CORS Allowed Origins:</strong>{' '}
                {(settings.allowedCorsOrigins ?? []).join(', ') || 'None'}
              </p>
              <div style={{ marginTop: '1rem' }}>
                <Link to="/profile">
                  <Button variant="secondary">Manage My Profile & Password</Button>
                </Link>
              </div>
            </div>
          </div>
        )
      )}
    </section>
  );
}

