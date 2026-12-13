import { useCallback, useEffect, useState } from 'react';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { useNotification } from '../../../hooks/useNotification';
import {
  assignRoleToUser,
  getRoleSummaries,
  getUsers,
  removeRoleFromUser,
} from '../services/userService';

const ROLE_DESCRIPTIONS = {
  'System Administrator': 'Manages institutional structure (colleges, departments), user accounts, role assignments, and system security.',
  'Department Head': 'Manages department academic structure (batches, semesters, sections), courses, instructors, student enrollments, and attendance monitoring.',
  Instructor: 'Manages assigned course schedules, records attendance sessions, submits audit-tracked corrections, and downloads reports.',
};

export default function RolesManagementPage() {
  const { showNotification } = useNotification();
  const [summaries, setSummaries] = useState([]);
  const [users, setUsers] = useState([]);
  const [selectedRoleId, setSelectedRoleId] = useState(null);
  const [selectedUserId, setSelectedUserId] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [roleData, userData] = await Promise.all([getRoleSummaries(), getUsers()]);
      setSummaries(roleData);
      setUsers(userData);
      setSelectedRoleId((prev) => prev ?? roleData[0]?.roleId ?? null);
    } catch (err) {
      setError(err.message || 'Failed to load roles.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const activeRole = summaries.find((r) => r.roleId === selectedRoleId);
  const usersInRole = users.filter((u) => u.roles?.some((r) => r.roleId === selectedRoleId));
  const usersNotInRole = users.filter((u) => !u.roles?.some((r) => r.roleId === selectedRoleId));

  async function handleAssignSelectedUser(event) {
    event.preventDefault();
    if (!selectedRoleId || !selectedUserId) return;
    setError('');
    try {
      await assignRoleToUser(Number(selectedUserId), selectedRoleId);
      setSelectedUserId('');
      showNotification('success', `Assigned ${activeRole?.roleName} role.`);
      await loadData();
    } catch (err) {
      setError(err.message || 'Unable to assign role.');
    }
  }

  async function handleRemoveUserRole(userId) {
    if (!selectedRoleId) return;
    setError('');
    try {
      await removeRoleFromUser(userId, selectedRoleId);
      showNotification('success', `Removed ${activeRole?.roleName} role.`);
      await loadData();
    } catch (err) {
      setError(err.message || 'Unable to remove role.');
    }
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Role Management"
        subtitle="Inspect predefined system roles, view active account counts, and manage role memberships."
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      {loading ? (
        <LoadingSpinner label="Loading system roles..." />
      ) : (
        <>
          <div className="card">
            <h2 style={{ marginTop: 0, fontSize: '1.08rem' }}>System Roles</h2>
            <DataTable
              keyField="roleId"
              columns={[
                { key: 'roleName', header: 'Role Name' },
                {
                  key: 'description',
                  header: 'Access Scope',
                  render: (row) => (
                    <span style={{ color: 'var(--text-secondary)', fontSize: '0.86rem' }}>
                      {ROLE_DESCRIPTIONS[row.roleName] ?? 'System role'}
                    </span>
                  ),
                },
                { key: 'activeUsers', header: 'Active Users' },
                { key: 'totalUsers', header: 'Total Assigned' },
                {
                  key: 'action',
                  header: 'Members',
                  render: (row) => (
                    <Button
                      variant={selectedRoleId === row.roleId ? 'primary' : 'secondary'}
                      onClick={() => setSelectedRoleId(row.roleId)}
                    >
                      {selectedRoleId === row.roleId ? 'Selected' : 'Manage Members'}
                    </Button>
                  ),
                },
              ]}
              rows={summaries}
            />
          </div>

          {activeRole && (
            <div className="card">
              <h2 style={{ marginTop: 0, fontSize: '1.08rem' }}>
                Members with Role: {activeRole.roleName}
              </h2>

              {usersNotInRole.length > 0 && (
                <form
                  onSubmit={handleAssignSelectedUser}
                  style={{ display: 'flex', flexWrap: 'wrap', gap: '0.75rem', marginBottom: '1rem' }}
                >
                  <select
                    aria-label="Select user to assign role"
                    value={selectedUserId}
                    onChange={(e) => setSelectedUserId(e.target.value)}
                    style={{
                      padding: '0.55rem 0.75rem',
                      borderRadius: 'var(--radius-sm)',
                      border: '1px solid var(--border-color)',
                      minWidth: '260px',
                    }}
                    required
                  >
                    <option value="">Select user to assign {activeRole.roleName}...</option>
                    {usersNotInRole.map((u) => (
                      <option key={u.userId} value={u.userId}>
                        {u.firstName} {u.lastName} ({u.email})
                      </option>
                    ))}
                  </select>
                  <Button type="submit">Assign Role</Button>
                </form>
              )}

              <DataTable
                keyField="userId"
                emptyMessage={`No users currently hold the ${activeRole.roleName} role.`}
                columns={[
                  {
                    key: 'name',
                    header: 'User',
                    render: (row) => `${row.firstName} ${row.lastName}`,
                  },
                  { key: 'email', header: 'Email' },
                  {
                    key: 'status',
                    header: 'Account Status',
                    render: (row) => (
                      <span
                        className="badge"
                        style={
                          row.isActive
                            ? { backgroundColor: 'var(--success-bg)', color: 'var(--success)' }
                            : { backgroundColor: 'var(--danger-bg)', color: 'var(--danger)' }
                        }
                      >
                        {row.isActive ? 'Active' : 'Inactive'}
                      </span>
                    ),
                  },
                  {
                    key: 'remove',
                    header: 'Action',
                    render: (row) => (
                      <Button variant="secondary" onClick={() => handleRemoveUserRole(row.userId)}>
                        Remove Role
                      </Button>
                    ),
                  },
                ]}
                rows={usersInRole}
              />
            </div>
          )}
        </>
      )}
    </section>
  );
}

