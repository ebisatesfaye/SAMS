import { useEffect, useState } from 'react';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import FormField from '../../../components/common/FormField';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { useAuth } from '../../../hooks/useAuth';
import { useNotification } from '../../../hooks/useNotification';
import {
  changePassword,
  fetchCurrentUser,
  updateCurrentProfile,
} from '../services/authService';

export default function ProfilePage() {
  const { updateStoredUser } = useAuth();
  const { showNotification } = useNotification();

  const [profile, setProfile] = useState(null);
  const [loading, setLoading] = useState(true);
  const [profileError, setProfileError] = useState('');
  const [savingProfile, setSavingProfile] = useState(false);

  const [firstName, setFirstName] = useState('');
  const [middleName, setMiddleName] = useState('');
  const [lastName, setLastName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');

  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [passwordError, setPasswordError] = useState('');
  const [changingPassword, setChangingPassword] = useState(false);

  useEffect(() => {
    let active = true;
    fetchCurrentUser()
      .then((data) => {
        if (!active || !data) return;
        setProfile(data);
        setFirstName(data.firstName ?? '');
        setMiddleName(data.middleName ?? '');
        setLastName(data.lastName ?? '');
        setPhoneNumber(data.phoneNumber ?? '');
      })
      .catch((err) => {
        if (active) setProfileError(err.message || 'Unable to load profile.');
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, []);

  async function handleProfileSubmit(event) {
    event.preventDefault();
    setProfileError('');
    setSavingProfile(true);
    try {
      const updated = await updateCurrentProfile({
        firstName,
        middleName: middleName || null,
        lastName,
        phoneNumber: phoneNumber || null,
      });
      setProfile(updated);
      updateStoredUser(updated);
      showNotification('success', 'Your profile details were updated.');
    } catch (err) {
      const detail = err.errors?.length ? err.errors.join(' ') : err.message;
      setProfileError(detail || 'Failed to update profile.');
    } finally {
      setSavingProfile(false);
    }
  }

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

  if (loading) {
    return <LoadingSpinner label="Loading your profile..." />;
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="My Profile & Security"
        subtitle="View your account details, update personal contact information, and change your password."
      />

      {profile && (
        <div className="card">
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '1.5rem', fontSize: '0.92rem' }}>
            <div>
              <strong>Email:</strong> {profile.email}
            </div>
            <div>
              <strong>Department ID:</strong> {profile.departmentId ?? 'Institution-wide'}
            </div>
            <div>
              <strong>Roles:</strong>{' '}
              {(profile.roles ?? []).map((r) => (
                <span key={r.roleId} className="badge" style={{ marginRight: '0.35rem' }}>
                  {r.roleName}
                </span>
              ))}
            </div>
          </div>
        </div>
      )}

      <div className="card">
        <h2 style={{ marginTop: 0, fontSize: '1.08rem' }}>Profile Information</h2>
        {profileError && (
          <div style={{ marginBottom: '1rem' }}>
            <AlertBanner type="error" message={profileError} onClose={() => setProfileError('')} />
          </div>
        )}
        <form onSubmit={handleProfileSubmit} style={{ maxWidth: '520px' }}>
          <FormField
            id="profileFirstName"
            label="First Name"
            value={firstName}
            onChange={(e) => setFirstName(e.target.value)}
            required
          />
          <FormField
            id="profileMiddleName"
            label="Middle Name"
            value={middleName}
            onChange={(e) => setMiddleName(e.target.value)}
          />
          <FormField
            id="profileLastName"
            label="Last Name"
            value={lastName}
            onChange={(e) => setLastName(e.target.value)}
            required
          />
          <FormField
            id="profilePhoneNumber"
            label="Phone Number"
            value={phoneNumber}
            onChange={(e) => setPhoneNumber(e.target.value)}
          />
          <Button type="submit" disabled={savingProfile}>
            {savingProfile ? 'Saving...' : 'Save Profile'}
          </Button>
        </form>
      </div>

      <div className="card">
        <h2 style={{ marginTop: 0, fontSize: '1.08rem' }}>Change Password</h2>
        {passwordError && (
          <div style={{ marginBottom: '1rem' }}>
            <AlertBanner type="error" message={passwordError} onClose={() => setPasswordError('')} />
          </div>
        )}
        <form onSubmit={handlePasswordSubmit} style={{ maxWidth: '520px' }}>
          <FormField
            id="profileCurrentPassword"
            label="Current Password"
            type="password"
            value={currentPassword}
            onChange={(e) => setCurrentPassword(e.target.value)}
            required
          />
          <FormField
            id="profileNewPassword"
            label="New Password (min 8 characters)"
            type="password"
            value={newPassword}
            onChange={(e) => setNewPassword(e.target.value)}
            required
          />
          <FormField
            id="profileConfirmPassword"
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

