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
  activateCollege,
  createCollege,
  deactivateCollege,
  getColleges,
  updateCollege,
} from '../services/adminService';

const EMPTY_FORM = { collegeCode: '', collegeName: '' };

export default function CollegesManagementPage() {
  const { showNotification } = useNotification();
  const [colleges, setColleges] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [editingId, setEditingId] = useState(null);
  const [formOpen, setFormOpen] = useState(false);
  const [form, setForm] = useState(EMPTY_FORM);
  const [filters, setFilters] = useState({ search: '', isActive: '' });

  const loadColleges = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await getColleges(filters);
      setColleges(data);
    } catch (err) {
      setError(err.message || 'Failed to load colleges.');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => {
    loadColleges();
  }, [loadColleges]);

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

  function startEdit(college) {
    setError('');
    setEditingId(college.collegeId);
    setForm({
      collegeCode: college.collegeCode ?? '',
      collegeName: college.collegeName ?? '',
    });
    setFormOpen(true);
  }

  async function handleSubmit(event) {
    event.preventDefault();
    setError('');
    setSubmitting(true);
    try {
      if (editingId) {
        await updateCollege(editingId, form);
        showNotification('success', 'College updated successfully.');
      } else {
        await createCollege(form);
        showNotification('success', 'College registered successfully.');
      }
      closeForm();
      await loadColleges();
    } catch (err) {
      const details = err.errors?.length ? err.errors.join(' ') : err.message;
      setError(details || 'Unable to save college.');
    } finally {
      setSubmitting(false);
    }
  }

  async function handleToggleActive(college) {
    setError('');
    try {
      if (college.isActive) {
        await deactivateCollege(college.collegeId);
        showNotification('success', `Deactivated ${college.collegeName}.`);
      } else {
        await activateCollege(college.collegeId);
        showNotification('success', `Activated ${college.collegeName}.`);
      }
      await loadColleges();
    } catch (err) {
      setError(err.message || 'Unable to update college status.');
    }
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="College Management"
        subtitle="Register, update, and manage university colleges."
        action={<Button onClick={startCreate}>Create College</Button>}
      />

      {error && !formOpen && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <Modal
        open={formOpen}
        title={editingId ? `Edit College #${editingId}` : 'Create College'}
        onClose={closeForm}
      >
        {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}
        <form onSubmit={handleSubmit}>
          <div className="grid-cards">
            <FormField
              id="collegeCode"
              label="College Code (max 20 chars)"
              value={form.collegeCode}
              onChange={(e) => setForm((p) => ({ ...p, collegeCode: e.target.value }))}
              placeholder="e.g. CCI"
              required
            />
            <FormField
              id="collegeName"
              label="College Name"
              value={form.collegeName}
              onChange={(e) => setForm((p) => ({ ...p, collegeName: e.target.value }))}
              placeholder="e.g. College of Computing and Informatics"
              required
            />
          </div>
          <div style={{ display: 'flex', gap: '0.75rem' }}>
            <Button type="submit" disabled={submitting}>
              {submitting ? 'Saving...' : editingId ? 'Save Changes' : 'Create College'}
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
          <h2 style={{ margin: 0, fontSize: '1.06rem' }}>Registered Colleges</h2>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.6rem' }}>
            <input
              type="search"
              aria-label="Search colleges"
              placeholder="Search code or name..."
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
              aria-label="Filter colleges by status"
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
          <LoadingSpinner label="Loading colleges..." />
        ) : (
          <DataTable
            keyField="collegeId"
            emptyMessage="No colleges found."
            columns={[
              { key: 'collegeCode', header: 'Code' },
              { key: 'collegeName', header: 'College Name' },
              { key: 'departmentCount', header: 'Departments' },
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
            rows={colleges}
          />
        )}
      </div>
    </section>
  );
}

