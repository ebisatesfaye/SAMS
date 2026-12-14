import { useCallback, useEffect, useState } from 'react';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import FormField from '../../../components/common/FormField';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import Modal from '../../../components/common/Modal';
import PageHeader from '../../../components/common/PageHeader';
import { useNotification } from '../../../hooks/useNotification';
import {
  activateDepartment,
  createDepartment,
  deactivateDepartment,
  getColleges,
  getDepartments,
  updateDepartment,
} from '../services/adminService';

const EMPTY_FORM = { collegeId: '', departmentCode: '', departmentName: '' };

export default function DepartmentsManagementPage() {
  const { showNotification } = useNotification();
  const [colleges, setColleges] = useState([]);
  const [departments, setDepartments] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [editingId, setEditingId] = useState(null);
  const [formOpen, setFormOpen] = useState(false);
  const [form, setForm] = useState(EMPTY_FORM);
  const [filters, setFilters] = useState({ collegeId: '', search: '', isActive: '' });

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [collegeList, deptList] = await Promise.all([
        getColleges(),
        getDepartments(filters),
      ]);
      setColleges(collegeList);
      setDepartments(deptList);
    } catch (err) {
      setError(err.message || 'Failed to load departments.');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  function closeForm() {
    setFormOpen(false);
    setEditingId(null);
    setForm(EMPTY_FORM);
    setError('');
  }

  function startCreate() {
    setError('');
    setEditingId(null);
    setForm(EMPTY_FORM);
    setFormOpen(true);
  }

  function startEdit(dept) {
    setError('');
    setEditingId(dept.departmentId);
    setForm({
      collegeId: String(dept.collegeId),
      departmentCode: dept.departmentCode ?? '',
      departmentName: dept.departmentName ?? '',
    });
    setFormOpen(true);
  }

  async function handleSubmit(event) {
    event.preventDefault();
    setError('');
    setSubmitting(true);
    try {
      const payload = {
        collegeId: Number(form.collegeId),
        departmentCode: form.departmentCode,
        departmentName: form.departmentName,
      };
      if (editingId) {
        await updateDepartment(editingId, payload);
        showNotification('success', 'Department updated successfully.');
      } else {
        await createDepartment(payload);
        showNotification('success', 'Department registered successfully.');
      }
      closeForm();
      await loadData();
    } catch (err) {
      const details = err.errors?.length ? err.errors.join(' ') : err.message;
      setError(details || 'Unable to save department.');
    } finally {
      setSubmitting(false);
    }
  }

  async function handleToggleActive(dept) {
    setError('');
    try {
      if (dept.isActive) {
        await deactivateDepartment(dept.departmentId);
        showNotification('success', `Deactivated ${dept.departmentName}.`);
      } else {
        await activateDepartment(dept.departmentId);
        showNotification('success', `Activated ${dept.departmentName}.`);
      }
      await loadData();
    } catch (err) {
      setError(err.message || 'Unable to update department status.');
    }
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Department Management"
        subtitle="Register departments under colleges and maintain department status."
        action={<Button onClick={startCreate}>Create Department</Button>}
      />

      {error && !formOpen && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <Modal
        open={formOpen}
        title={editingId ? `Edit Department #${editingId}` : 'Create Department'}
        onClose={closeForm}
      >
        {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}
        <form onSubmit={handleSubmit}>
          <div className="grid-cards">
            <div className="form-field">
              <label htmlFor="deptCollege">
                College <span aria-hidden="true">*</span>
              </label>
              <select
                id="deptCollege"
                value={form.collegeId}
                onChange={(e) => setForm((p) => ({ ...p, collegeId: e.target.value }))}
                required
              >
                <option value="">Select a college...</option>
                {colleges
                  .filter((c) => c.isActive || String(c.collegeId) === form.collegeId)
                  .map((c) => (
                    <option key={c.collegeId} value={c.collegeId}>
                      {c.collegeCode} — {c.collegeName}
                    </option>
                  ))}
              </select>
            </div>
            <FormField
              id="departmentCode"
              label="Department Code (max 20 chars)"
              value={form.departmentCode}
              onChange={(e) => setForm((p) => ({ ...p, departmentCode: e.target.value }))}
              placeholder="e.g. SWE"
              required
            />
            <FormField
              id="departmentName"
              label="Department Name"
              value={form.departmentName}
              onChange={(e) => setForm((p) => ({ ...p, departmentName: e.target.value }))}
              placeholder="e.g. Software Engineering"
              required
            />
          </div>
          <div style={{ display: 'flex', gap: '0.75rem' }}>
            <Button type="submit" disabled={submitting}>
              {submitting ? 'Saving...' : editingId ? 'Save Changes' : 'Create Department'}
            </Button>
            <Button variant="secondary" onClick={closeForm} disabled={submitting}>
              Cancel
            </Button>
          </div>
        </form>
      </Modal>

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
          <h2 style={{ margin: 0, fontSize: '1.06rem' }}>Departments</h2>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.6rem' }}>
            <input
              type="search"
              aria-label="Search departments"
              placeholder="Search code, name, college..."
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
              aria-label="Filter by college"
              value={filters.collegeId}
              onChange={(e) => setFilters((p) => ({ ...p, collegeId: e.target.value }))}
              style={{
                padding: '0.45rem 0.65rem',
                borderRadius: 'var(--radius-sm)',
                border: '1px solid var(--border-color)',
              }}
            >
              <option value="">All Colleges</option>
              {colleges.map((c) => (
                <option key={c.collegeId} value={c.collegeId}>
                  {c.collegeCode} — {c.collegeName}
                </option>
              ))}
            </select>
            <select
              aria-label="Filter departments by status"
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
          <LoadingSpinner label="Loading departments..." />
        ) : (
          <DataTable
            keyField="departmentId"
            emptyMessage="No departments found."
            columns={[
              { key: 'departmentCode', header: 'Code' },
              { key: 'departmentName', header: 'Department Name' },
              {
                key: 'college',
                header: 'College',
                render: (row) => `${row.collegeCode} — ${row.collegeName}`,
              },
              {
                key: 'assignedHeadName',
                header: 'Department Head',
                render: (row) =>
                  row.assignedHeadName ?? (
                    <span style={{ color: 'var(--text-secondary)' }}>Unassigned</span>
                  ),
              },
              { key: 'userCount', header: 'Users' },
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
                  <div style={{ display: 'flex', gap: '0.45rem' }}>
                    <Button variant="secondary" onClick={() => startEdit(row)}>
                      Edit
                    </Button>
                    <Button variant="secondary" onClick={() => handleToggleActive(row)}>
                      {row.isActive ? 'Deactivate' : 'Activate'}
                    </Button>
                  </div>
                ),
              },
            ]}
            rows={departments}
          />
        )}
      </div>
    </section>
  );
}

