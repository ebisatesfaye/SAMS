import { useCallback, useEffect, useState } from 'react';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { useNotification } from '../../../hooks/useNotification';
import {
  assignDepartmentHead,
  getDepartmentHeads,
  getDepartments,
  unassignDepartmentHead,
} from '../services/adminService';

export default function DepartmentHeadAssignmentPage() {
  const { showNotification } = useNotification();
  const [heads, setHeads] = useState([]);
  const [departments, setDepartments] = useState([]);
  const [selectedUserId, setSelectedUserId] = useState('');
  const [selectedDepartmentId, setSelectedDepartmentId] = useState('');
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [headList, deptList] = await Promise.all([
        getDepartmentHeads(),
        getDepartments({ isActive: true }),
      ]);
      setHeads(headList);
      setDepartments(deptList);
    } catch (err) {
      setError(err.message || 'Failed to load department head assignments.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  async function handleAssign(event) {
    event.preventDefault();
    if (!selectedUserId || !selectedDepartmentId) return;
    setError('');
    setSubmitting(true);
    try {
      const result = await assignDepartmentHead({
        userId: Number(selectedUserId),
        departmentId: Number(selectedDepartmentId),
      });
      showNotification(
        'success',
        `Assigned ${result.fullName} to ${result.departmentName}.`,
      );
      setSelectedUserId('');
      setSelectedDepartmentId('');
      await loadData();
    } catch (err) {
      const details = err.errors?.length ? err.errors.join(' ') : err.message;
      setError(details || 'Unable to assign Department Head.');
    } finally {
      setSubmitting(false);
    }
  }

  async function handleUnassign(head) {
    setError('');
    try {
      await unassignDepartmentHead(head.userId);
      showNotification('success', `Unassigned ${head.fullName} from department.`);
      await loadData();
    } catch (err) {
      setError(err.message || 'Unable to unassign Department Head.');
    }
  }

  const activeHeads = heads.filter((h) => h.isActive);

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Department Head Assignment"
        subtitle="Assign existing users holding the Department Head role to active university departments."
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <div className="card">
        <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>Assign Department Head</h2>
        {activeHeads.length === 0 || departments.length === 0 ? (
          <AlertBanner
            type="info"
            message="Ensure at least one active Department Head user (in User Management) and one active Department exist before assigning."
          />
        ) : (
          <form onSubmit={handleAssign}>
            <div className="grid-cards">
              <div className="form-field">
                <label htmlFor="headUserSelect">
                  Department Head User <span aria-hidden="true">*</span>
                </label>
                <select
                  id="headUserSelect"
                  value={selectedUserId}
                  onChange={(e) => setSelectedUserId(e.target.value)}
                  required
                >
                  <option value="">Select Department Head...</option>
                  {activeHeads.map((h) => (
                    <option key={h.userId} value={h.userId}>
                      {h.fullName} ({h.email})
                      {h.departmentName ? ` — currently ${h.departmentCode}` : ''}
                    </option>
                  ))}
                </select>
              </div>
              <div className="form-field">
                <label htmlFor="headDeptSelect">
                  Target Department <span aria-hidden="true">*</span>
                </label>
                <select
                  id="headDeptSelect"
                  value={selectedDepartmentId}
                  onChange={(e) => setSelectedDepartmentId(e.target.value)}
                  required
                >
                  <option value="">Select Department...</option>
                  {departments.map((d) => (
                    <option key={d.departmentId} value={d.departmentId}>
                      {d.collegeCode} / {d.departmentCode} — {d.departmentName}
                    </option>
                  ))}
                </select>
              </div>
            </div>
            <Button type="submit" disabled={submitting}>
              {submitting ? 'Assigning...' : 'Assign to Department'}
            </Button>
          </form>
        )}
      </div>

      <div className="card">
        <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>Department Head Users</h2>
        {loading ? (
          <LoadingSpinner label="Loading Department Heads..." />
        ) : (
          <DataTable
            keyField="userId"
            emptyMessage="No users currently hold the Department Head role."
            columns={[
              { key: 'fullName', header: 'Name' },
              { key: 'email', header: 'Email' },
              {
                key: 'departmentName',
                header: 'Assigned Department',
                render: (row) =>
                  row.departmentName ? (
                    `${row.departmentCode} — ${row.departmentName} (${row.collegeName})`
                  ) : (
                    <span style={{ color: 'var(--text-secondary)' }}>Unassigned</span>
                  ),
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
                header: 'Action',
                render: (row) =>
                  row.departmentId ? (
                    <Button variant="secondary" onClick={() => handleUnassign(row)}>
                      Unassign
                    </Button>
                  ) : (
                    <span style={{ color: 'var(--text-secondary)', fontSize: '0.82rem' }}>—</span>
                  ),
              },
            ]}
            rows={heads}
          />
        )}
      </div>
    </section>
  );
}

