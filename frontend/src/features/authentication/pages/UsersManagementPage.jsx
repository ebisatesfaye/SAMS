import { useCallback, useEffect, useState } from 'react';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import FormField from '../../../components/common/FormField';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { useAuth } from '../../../hooks/useAuth';
import { useNotification } from '../../../hooks/useNotification';
import { getDepartments } from '../../admin/services/adminService';
import {
  activateUser,
  assignRoleToUser,
  createUser,
  deactivateUser,
  getRoles,
  getUsers,
  removeRoleFromUser,
  updateUser,
} from '../services/userService';

const EMPTY_FORM = {
  firstName: '',
  middleName: '',
  lastName: '',
  email: '',
  phoneNumber: '',
  password: '',
  departmentId: '',
  roleIds: [],
};

export default function UsersManagementPage() {
  const { user: currentUser } = useAuth();
  const { showNotification } = useNotification();

  const [users, setUsers] = useState([]);
  const [roles, setRoles] = useState([]);
  const [departments, setDepartments] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [editingUserId, setEditingUserId] = useState(null);
  const [form, setForm] = useState(EMPTY_FORM);
  const [filters, setFilters] = useState({ search: '', roleId: '', isActive: '' });

  const loadData = useCallback(async (activeFilters = filters) => {
    setLoading(true);
    setError('');
    try {
      const [usersData, rolesData, deptData] = await Promise.all([
        getUsers(activeFilters),
        getRoles(),
        getDepartments(),
      ]);
      setUsers(usersData);
      setRoles(rolesData);
      setDepartments(deptData);
    } catch (err) {
      setError(err.message || 'Failed to load users and roles.');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => {
    loadData(filters);
  }, [loadData, filters]);

  function resetForm() {
    setEditingUserId(null);
    setForm(EMPTY_FORM);
  }

  function startEdit(target) {
    setEditingUserId(target.userId);
    setForm({
      firstName: target.firstName ?? '',
      middleName: target.middleName ?? '',
      lastName: target.lastName ?? '',
      email: target.email ?? '',
      phoneNumber: target.phoneNumber ?? '',
      password: '',
      departmentId: target.departmentId ? String(target.departmentId) : '',
      roleIds: target.roles?.map((r) => r.roleId) ?? [],
    });
  }

  function toggleFormRole(roleId) {
    setForm((prev) => ({
      ...prev,
      roleIds: prev.roleIds.includes(roleId)
        ? prev.roleIds.filter((id) => id !== roleId)
        : [...prev.roleIds, roleId],
    }));
  }

  async function handleSubmit(event) {
    event.preventDefault();
    setError('');
    setSubmitting(true);

    const parsedDept = form.departmentId.trim() ? Number(form.departmentId.trim()) : null;

    try {
      if (editingUserId) {
        await updateUser(editingUserId, {
          firstName: form.firstName,
          middleName: form.middleName || null,
          lastName: form.lastName,
          email: form.email,
          phoneNumber: form.phoneNumber || null,
          departmentId: parsedDept,
        });
        showNotification('success', 'User updated successfully.');
      } else {
        await createUser({
          firstName: form.firstName,
          middleName: form.middleName || null,
          lastName: form.lastName,
          email: form.email,
          phoneNumber: form.phoneNumber || null,
          password: form.password,
          departmentId: parsedDept,
          roleIds: form.roleIds,
        });
        showNotification('success', 'User created successfully.');
      }

      resetForm();
      await loadData();
    } catch (err) {
      const details = err.errors?.length ? err.errors.join(' ') : err.message;
      setError(details || 'Unable to save user.');
    } finally {
      setSubmitting(false);
    }
  }

  async function handleToggleActive(target) {
    setError('');
    try {
      if (target.isActive) {
        await deactivateUser(target.userId);
        showNotification('success', `Deactivated ${target.email}.`);
      } else {
        await activateUser(target.userId);
        showNotification('success', `Activated ${target.email}.`);
      }
      await loadData();
    } catch (err) {
      setError(err.message || 'Unable to update user status.');
    }
  }

  async function handleAssignRole(userId, roleId) {
    if (!roleId) return;
    setError('');
    try {
      await assignRoleToUser(userId, Number(roleId));
      showNotification('success', 'Role assigned successfully.');
      await loadData();
    } catch (err) {
      setError(err.message || 'Unable to assign role.');
    }
  }

  async function handleRemoveRole(userId, roleId) {
    setError('');
    try {
      await removeRoleFromUser(userId, roleId);
      showNotification('success', 'Role removed successfully.');
      await loadData();
    } catch (err) {
      setError(err.message || 'Unable to remove role.');
    }
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Users & Roles Administration"
        subtitle="Create staff accounts, manage activation status, and assign system roles."
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <div className="card">
        <h2 style={{ marginTop: 0, fontSize: '1.08rem' }}>
          {editingUserId ? `Edit User #${editingUserId}` : 'Create New User'}
        </h2>
        <form onSubmit={handleSubmit}>
          <div className="grid-cards">
            <FormField
              id="firstName"
              label="First Name"
              value={form.firstName}
              onChange={(e) => setForm((p) => ({ ...p, firstName: e.target.value }))}
              required
            />
            <FormField
              id="middleName"
              label="Middle Name"
              value={form.middleName}
              onChange={(e) => setForm((p) => ({ ...p, middleName: e.target.value }))}
            />
            <FormField
              id="lastName"
              label="Last Name"
              value={form.lastName}
              onChange={(e) => setForm((p) => ({ ...p, lastName: e.target.value }))}
              required
            />
            <FormField
              id="email"
              label="Email"
              type="email"
              value={form.email}
              onChange={(e) => setForm((p) => ({ ...p, email: e.target.value }))}
              required
            />
            <FormField
              id="phoneNumber"
              label="Phone Number"
              value={form.phoneNumber}
              onChange={(e) => setForm((p) => ({ ...p, phoneNumber: e.target.value }))}
            />
            <div className="form-field">
              <label htmlFor="departmentId">Department (optional)</label>
              <select
                id="departmentId"
                value={form.departmentId}
                onChange={(e) => setForm((p) => ({ ...p, departmentId: e.target.value }))}
              >
                <option value="">Institution-wide (None)</option>
                {departments.map((d) => (
                  <option key={d.departmentId} value={d.departmentId}>
                    {d.collegeCode} / {d.departmentCode} — {d.departmentName}
                  </option>
                ))}
              </select>
            </div>
            {!editingUserId && (
              <FormField
                id="password"
                label="Initial Password (min 8 chars)"
                type="password"
                value={form.password}
                onChange={(e) => setForm((p) => ({ ...p, password: e.target.value }))}
                required
              />
            )}
          </div>

          {!editingUserId && roles.length > 0 && (
            <div style={{ marginBottom: '1rem' }}>
              <div style={{ fontSize: '0.86rem', fontWeight: 600, marginBottom: '0.4rem' }}>
                Assign Initial Roles
              </div>
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: '1rem' }}>
                {roles.map((role) => (
                  <label key={role.roleId} style={{ display: 'inline-flex', alignItems: 'center', gap: '0.4rem' }}>
                    <input
                      type="checkbox"
                      checked={form.roleIds.includes(role.roleId)}
                      onChange={() => toggleFormRole(role.roleId)}
                    />
                    <span>{role.roleName}</span>
                  </label>
                ))}
              </div>
            </div>
          )}

          <div style={{ display: 'flex', gap: '0.75rem' }}>
            <Button type="submit" disabled={submitting}>
              {submitting ? 'Saving...' : editingUserId ? 'Save Changes' : 'Create User'}
            </Button>
            {editingUserId && (
              <Button variant="secondary" onClick={resetForm}>
                Cancel Edit
              </Button>
            )}
          </div>
        </form>
      </div>

      <div className="card">
        <div
          style={{
            display: 'flex',
            flexWrap: 'wrap',
            justifyContent: 'space-between',
            alignItems: 'center',
            gap: '0.75rem',
            marginBottom: '1rem',
          }}
        >
          <h2 style={{ margin: 0, fontSize: '1.08rem' }}>System Users</h2>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.6rem' }}>
            <input
              type="search"
              aria-label="Search users"
              placeholder="Search name or email..."
              value={filters.search}
              onChange={(e) => setFilters((p) => ({ ...p, search: e.target.value }))}
              style={{
                padding: '0.45rem 0.7rem',
                borderRadius: 'var(--radius-sm)',
                border: '1px solid var(--border-color)',
                minWidth: '210px',
              }}
            />
            <select
              aria-label="Filter by role"
              value={filters.roleId}
              onChange={(e) => setFilters((p) => ({ ...p, roleId: e.target.value }))}
              style={{
                padding: '0.45rem 0.65rem',
                borderRadius: 'var(--radius-sm)',
                border: '1px solid var(--border-color)',
              }}
            >
              <option value="">All Roles</option>
              {roles.map((r) => (
                <option key={r.roleId} value={r.roleId}>
                  {r.roleName}
                </option>
              ))}
            </select>
            <select
              aria-label="Filter by status"
              value={filters.isActive}
              onChange={(e) => setFilters((p) => ({ ...p, isActive: e.target.value }))}
              style={{
                padding: '0.45rem 0.65rem',
                borderRadius: 'var(--radius-sm)',
                border: '1px solid var(--border-color)',
              }}
            >
              <option value="">All Statuses</option>
              <option value="true">Active Only</option>
              <option value="false">Inactive Only</option>
            </select>
          </div>
        </div>
        {loading ? (
          <LoadingSpinner label="Loading users..." />
        ) : (
          <DataTable
            keyField="userId"
            emptyMessage="No users found."
            columns={[
              {
                key: 'fullName',
                header: 'Name',
                render: (row) => `${row.firstName} ${row.middleName ? `${row.middleName} ` : ''}${row.lastName}`,
              },
              { key: 'email', header: 'Email' },
              {
                key: 'departmentId',
                header: 'Department',
                render: (row) => {
                  if (!row.departmentId) return 'Institution-wide';
                  const match = departments.find((d) => d.departmentId === row.departmentId);
                  return match ? `${match.departmentCode} — ${match.departmentName}` : `Dept #${row.departmentId}`;
                },
              },
              {
                key: 'roles',
                header: 'Assigned Roles',
                render: (row) => {
                  const assignedIds = (row.roles ?? []).map((r) => r.roleId);
                  const availableRoles = roles.filter((r) => !assignedIds.includes(r.roleId));
                  return (
                    <div style={{ display: 'flex', flexDirection: 'column', gap: '0.4rem' }}>
                      <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.35rem' }}>
                        {(row.roles ?? []).length === 0 ? (
                          <span style={{ color: 'var(--text-secondary)', fontSize: '0.82rem' }}>None</span>
                        ) : (
                          row.roles.map((role) => (
                            <span
                              key={role.roleId}
                              className="badge"
                              style={{ display: 'inline-flex', alignItems: 'center', gap: '0.3rem' }}
                            >
                              {role.roleName}
                              <button
                                type="button"
                                aria-label={`Remove ${role.roleName} from ${row.email}`}
                                onClick={() => handleRemoveRole(row.userId, role.roleId)}
                                style={{
                                  border: 'none',
                                  background: 'transparent',
                                  cursor: 'pointer',
                                  fontWeight: 700,
                                  padding: 0,
                                  color: 'inherit',
                                }}
                              >
                                ×
                              </button>
                            </span>
                          ))
                        )}
                      </div>
                      {availableRoles.length > 0 && (
                        <select
                          aria-label={`Assign role to ${row.email}`}
                          defaultValue=""
                          onChange={(e) => {
                            handleAssignRole(row.userId, e.target.value);
                            e.target.value = '';
                          }}
                          style={{ padding: '0.25rem 0.4rem', fontSize: '0.8rem', maxWidth: '190px' }}
                        >
                          <option value="">+ Assign role...</option>
                          {availableRoles.map((r) => (
                            <option key={r.roleId} value={r.roleId}>
                              {r.roleName}
                            </option>
                          ))}
                        </select>
                      )}
                    </div>
                  );
                },
              },
              {
                key: 'isActive',
                header: 'Status',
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
                key: 'actions',
                header: 'Actions',
                render: (row) => (
                  <div style={{ display: 'flex', gap: '0.45rem', flexWrap: 'wrap' }}>
                    <Button variant="secondary" onClick={() => startEdit(row)}>
                      Edit
                    </Button>
                    <Button
                      variant="secondary"
                      disabled={row.userId === currentUser?.userId && row.isActive}
                      onClick={() => handleToggleActive(row)}
                    >
                      {row.isActive ? 'Deactivate' : 'Activate'}
                    </Button>
                  </div>
                ),
              },
            ]}
            rows={users}
          />
        )}
      </div>
    </section>
  );
}
