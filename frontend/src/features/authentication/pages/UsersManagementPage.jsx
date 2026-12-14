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

const EMAIL_REGEX = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

function validateUserForm(form, isEditMode) {
  const errors = {};
  const firstName = form.firstName.trim();
  const middleName = form.middleName.trim();
  const lastName = form.lastName.trim();
  const email = form.email.trim();
  const phone = form.phoneNumber.trim();

  if (!firstName) errors.firstName = 'First name is required.';
  else if (firstName.length > 50) errors.firstName = 'First name must not exceed 50 characters.';

  if (middleName.length > 50) errors.middleName = 'Middle name must not exceed 50 characters.';

  if (!lastName) errors.lastName = 'Last name is required.';
  else if (lastName.length > 50) errors.lastName = 'Last name must not exceed 50 characters.';

  if (!email) errors.email = 'Email is required.';
  else if (!EMAIL_REGEX.test(email)) errors.email = 'Enter a valid email address.';
  else if (email.length > 150) errors.email = 'Email must not exceed 150 characters.';

  if (phone.length > 20) errors.phoneNumber = 'Phone number must not exceed 20 characters.';

  if (!isEditMode) {
    if (!form.password) errors.password = 'Initial password is required.';
    else if (form.password.length < 8) errors.password = 'Initial password must be at least 8 characters.';
  }

  return errors;
}

function mapServerErrorsToFields(serverErrors = [], fallbackMessage = '') {
  const mapped = {};
  const messages = [...serverErrors, fallbackMessage].filter(Boolean);
  messages.forEach((msg) => {
    const lower = msg.toLowerCase();
    if (lower.includes('first name')) mapped.firstName = mapped.firstName || msg;
    if (lower.includes('middle name')) mapped.middleName = mapped.middleName || msg;
    if (lower.includes('last name')) mapped.lastName = mapped.lastName || msg;
    if (lower.includes('email')) mapped.email = mapped.email || msg;
    if (lower.includes('phone')) mapped.phoneNumber = mapped.phoneNumber || msg;
    if (lower.includes('password')) mapped.password = mapped.password || msg;
    if (lower.includes('department')) mapped.departmentId = mapped.departmentId || msg;
  });
  return mapped;
}

export default function UsersManagementPage() {
  const { user: currentUser } = useAuth();
  const { showNotification } = useNotification();

  const [users, setUsers] = useState([]);
  const [roles, setRoles] = useState([]);
  const [departments, setDepartments] = useState([]);
  const [loading, setLoading] = useState(true);
  const [pageError, setPageError] = useState('');
  const [modalOpen, setModalOpen] = useState(false);
  const [modalError, setModalError] = useState('');
  const [fieldErrors, setFieldErrors] = useState({});
  const [submitting, setSubmitting] = useState(false);
  const [editingUserId, setEditingUserId] = useState(null);
  const [form, setForm] = useState(EMPTY_FORM);
  const [filters, setFilters] = useState({ search: '', roleId: '', isActive: '' });

  const loadData = useCallback(async (activeFilters = filters) => {
    setLoading(true);
    setPageError('');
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
      setPageError(err.message || 'Failed to load users and roles.');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => {
    loadData(filters);
  }, [loadData, filters]);

  const closeModal = useCallback(() => {
    if (submitting) return;
    setModalOpen(false);
    setEditingUserId(null);
    setForm(EMPTY_FORM);
    setModalError('');
    setFieldErrors({});
  }, [submitting]);

  useEffect(() => {
    if (!modalOpen) return undefined;

    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    function handleKeyDown(event) {
      if (event.key === 'Escape' && !submitting) {
        closeModal();
      }
    }

    document.addEventListener('keydown', handleKeyDown);
    return () => {
      document.body.style.overflow = previousOverflow;
      document.removeEventListener('keydown', handleKeyDown);
    };
  }, [modalOpen, submitting, closeModal]);

  function openCreateModal() {
    setEditingUserId(null);
    setForm(EMPTY_FORM);
    setModalError('');
    setFieldErrors({});
    setModalOpen(true);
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
    setModalError('');
    setFieldErrors({});
    setModalOpen(true);
  }

  function updateField(name, value) {
    setForm((prev) => ({ ...prev, [name]: value }));
    if (fieldErrors[name]) {
      setFieldErrors((prev) => {
        const next = { ...prev };
        delete next[name];
        return next;
      });
    }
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
    if (submitting) return;

    setModalError('');
    const validationErrors = validateUserForm(form, Boolean(editingUserId));
    if (Object.keys(validationErrors).length > 0) {
      setFieldErrors(validationErrors);
      setModalError('Please correct the highlighted fields before continuing.');
      return;
    }

    setFieldErrors({});
    setSubmitting(true);

    const parsedDept = form.departmentId.trim() ? Number(form.departmentId.trim()) : null;

    try {
      if (editingUserId) {
        await updateUser(editingUserId, {
          firstName: form.firstName.trim(),
          middleName: form.middleName.trim() || null,
          lastName: form.lastName.trim(),
          email: form.email.trim(),
          phoneNumber: form.phoneNumber.trim() || null,
          departmentId: parsedDept,
        });
        showNotification('success', 'User updated successfully.');
      } else {
        await createUser({
          firstName: form.firstName.trim(),
          middleName: form.middleName.trim() || null,
          lastName: form.lastName.trim(),
          email: form.email.trim(),
          phoneNumber: form.phoneNumber.trim() || null,
          password: form.password,
          departmentId: parsedDept,
          roleIds: form.roleIds,
        });
        showNotification('success', 'User created successfully.');
      }

      setModalOpen(false);
      setEditingUserId(null);
      setForm(EMPTY_FORM);
      setModalError('');
      setFieldErrors({});
      await loadData();
    } catch (err) {
      const serverFields = mapServerErrorsToFields(err.errors, err.message);
      if (Object.keys(serverFields).length > 0) {
        setFieldErrors(serverFields);
      }
      const details = err.errors?.length ? err.errors.join(' ') : err.message;
      setModalError(details || 'Unable to save user.');
    } finally {
      setSubmitting(false);
    }
  }

  async function handleToggleActive(target) {
    setPageError('');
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
      setPageError(err.message || 'Unable to update user status.');
    }
  }

  async function handleAssignRole(userId, roleId) {
    if (!roleId) return;
    setPageError('');
    try {
      await assignRoleToUser(userId, Number(roleId));
      showNotification('success', 'Role assigned successfully.');
      await loadData();
    } catch (err) {
      setPageError(err.message || 'Unable to assign role.');
    }
  }

  async function handleRemoveRole(userId, roleId) {
    setPageError('');
    try {
      await removeRoleFromUser(userId, roleId);
      showNotification('success', 'Role removed successfully.');
      await loadData();
    } catch (err) {
      setPageError(err.message || 'Unable to remove role.');
    }
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Users & Roles Administration"
        subtitle="Create staff accounts, manage activation status, and assign system roles."
      />

      {pageError && <AlertBanner type="error" message={pageError} onClose={() => setPageError('')} />}

      <div className="card">
        <div
          style={{
            display: 'flex',
            flexWrap: 'wrap',
            justifyContent: 'space-between',
            alignItems: 'center',
            gap: '0.85rem',
            marginBottom: '1rem',
          }}
        >
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.85rem', flexWrap: 'wrap' }}>
            <h2 style={{ margin: 0, fontSize: '1.12rem' }}>System Users</h2>
            <Button onClick={openCreateModal}>
              + Create User
            </Button>
          </div>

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

      {modalOpen && (
        <div
          className="modal-backdrop"
          role="presentation"
          onClick={(e) => {
            if (e.target === e.currentTarget && !submitting) {
              closeModal();
            }
          }}
        >
          <div
            className="modal-dialog"
            role="dialog"
            aria-modal="true"
            aria-labelledby="user-modal-title"
          >
            <div className="modal-header">
              <h2 id="user-modal-title">
                {editingUserId ? `Edit User #${editingUserId}` : 'Create New User'}
              </h2>
              <button
                type="button"
                className="modal-close"
                aria-label="Close modal"
                disabled={submitting}
                onClick={closeModal}
              >
                <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                  <line x1="18" y1="6" x2="6" y2="18" />
                  <line x1="6" y1="6" x2="18" y2="18" />
                </svg>
              </button>
            </div>

            <form className="modal-body" onSubmit={handleSubmit} noValidate>
              {modalError && (
                <div style={{ marginBottom: '1rem' }}>
                  <AlertBanner type="error" message={modalError} onClose={() => setModalError('')} />
                </div>
              )}

              <div className="grid-cards">
                <FormField
                  id="firstName"
                  label="First Name"
                  value={form.firstName}
                  onChange={(e) => updateField('firstName', e.target.value)}
                  error={fieldErrors.firstName}
                  disabled={submitting}
                  required
                />
                <FormField
                  id="middleName"
                  label="Middle Name"
                  value={form.middleName}
                  onChange={(e) => updateField('middleName', e.target.value)}
                  error={fieldErrors.middleName}
                  disabled={submitting}
                />
                <FormField
                  id="lastName"
                  label="Last Name"
                  value={form.lastName}
                  onChange={(e) => updateField('lastName', e.target.value)}
                  error={fieldErrors.lastName}
                  disabled={submitting}
                  required
                />
                <FormField
                  id="email"
                  label="Email"
                  type="email"
                  value={form.email}
                  onChange={(e) => updateField('email', e.target.value)}
                  error={fieldErrors.email}
                  disabled={submitting}
                  required
                />
                <FormField
                  id="phoneNumber"
                  label="Phone Number"
                  value={form.phoneNumber}
                  onChange={(e) => updateField('phoneNumber', e.target.value)}
                  error={fieldErrors.phoneNumber}
                  disabled={submitting}
                />

                <div className="form-field">
                  <label htmlFor="departmentId">Department (optional)</label>
                  <select
                    id="departmentId"
                    value={form.departmentId}
                    onChange={(e) => updateField('departmentId', e.target.value)}
                    disabled={submitting}
                  >
                    <option value="">Institution-wide (None)</option>
                    {departments.map((d) => (
                      <option key={d.departmentId} value={d.departmentId}>
                        {d.collegeCode} / {d.departmentCode} — {d.departmentName}
                      </option>
                    ))}
                  </select>
                  {fieldErrors.departmentId && (
                    <span className="form-error">{fieldErrors.departmentId}</span>
                  )}
                </div>

                {!editingUserId && (
                  <FormField
                    id="password"
                    label="Initial Password (min 8 chars)"
                    type="password"
                    value={form.password}
                    onChange={(e) => updateField('password', e.target.value)}
                    error={fieldErrors.password}
                    disabled={submitting}
                    required
                  />
                )}
              </div>

              {!editingUserId && roles.length > 0 && (
                <div style={{ marginBottom: '0.75rem' }}>
                  <div style={{ fontSize: '0.86rem', fontWeight: 600, marginBottom: '0.45rem' }}>
                    Initial Roles
                  </div>
                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: '1rem' }}>
                    {roles.map((role) => (
                      <label
                        key={role.roleId}
                        style={{ display: 'inline-flex', alignItems: 'center', gap: '0.4rem', cursor: 'pointer' }}
                      >
                        <input
                          type="checkbox"
                          disabled={submitting}
                          checked={form.roleIds.includes(role.roleId)}
                          onChange={() => toggleFormRole(role.roleId)}
                        />
                        <span>{role.roleName}</span>
                      </label>
                    ))}
                  </div>
                </div>
              )}

              <div className="modal-footer">
                <Button type="button" variant="secondary" disabled={submitting} onClick={closeModal}>
                  Cancel
                </Button>
                <Button type="submit" disabled={submitting}>
                  {submitting
                    ? editingUserId
                      ? 'Saving Changes...'
                      : 'Creating User...'
                    : editingUserId
                      ? 'Save Changes'
                      : 'Create User'}
                </Button>
              </div>
            </form>
          </div>
        </div>
      )}
    </section>
  );
}
