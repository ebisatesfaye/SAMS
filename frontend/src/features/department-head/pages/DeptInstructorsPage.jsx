import { useCallback, useEffect, useState } from 'react';
import ActionMenu from '../../../components/common/ActionMenu';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import FormField from '../../../components/common/FormField';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import Modal from '../../../components/common/Modal';
import PageHeader from '../../../components/common/PageHeader';
import { useNotification } from '../../../hooks/useNotification';
import { useRowHighlight } from '../../../hooks/useRowHighlight';
import {
  createInstructor,
  getInstructors,
  toggleInstructorActive,
  updateInstructor,
} from '../services/departmentHeadService';

const EMPTY_FORM = {
  firstName: '',
  middleName: '',
  lastName: '',
  email: '',
  phoneNumber: '',
  employeeNumber: '',
  hireDate: '',
  initialPassword: '',
};

export default function DeptInstructorsPage() {
  const { showNotification } = useNotification();
  const [instructors, setInstructors] = useState([]);
  const [loading, setLoading] = useState(true);
  const { containerRef: tableRef, highlightedIds, highlightRows } = useRowHighlight(!loading);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');
  const [showForm, setShowForm] = useState(false);
  const [editId, setEditId] = useState(null);
  const [form, setForm] = useState(EMPTY_FORM);
  const [filters, setFilters] = useState({ search: '', isActive: '' });

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await getInstructors(filters);
      setInstructors(data);
    } catch (err) {
      setError(err.message || 'Unable to load department instructors.');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  function openRegisterForm() {
    setError('');
    if (showForm && !editId) {
      setShowForm(false);
      return;
    }
    setEditId(null);
    setForm(EMPTY_FORM);
    setShowForm(true);
  }

  function closeForm() {
    setError('');
    setEditId(null);
    setForm(EMPTY_FORM);
    setShowForm(false);
  }

  async function handleSubmit(e) {
    e.preventDefault();
    setError('');
    setSubmitting(true);
    try {
      let createdInstructorId = null;
      if (editId) {
        await updateInstructor(editId, {
          firstName: form.firstName,
          middleName: form.middleName || null,
          lastName: form.lastName,
          email: form.email,
          phoneNumber: form.phoneNumber || null,
          employeeNumber: form.employeeNumber,
          hireDate: form.hireDate || null,
        });
        showNotification('success', 'Instructor updated successfully.');
      } else {
        const created = await createInstructor({
          firstName: form.firstName,
          middleName: form.middleName || null,
          lastName: form.lastName,
          email: form.email,
          phoneNumber: form.phoneNumber || null,
          employeeNumber: form.employeeNumber,
          hireDate: form.hireDate || null,
          initialPassword: form.initialPassword || null,
        });
        createdInstructorId = created?.instructorId ?? null;
        showNotification('success', 'Instructor registered and user account created.');
      }
      setEditId(null);
      setForm(EMPTY_FORM);
      setShowForm(false);
      if (createdInstructorId) {
        highlightRows([createdInstructorId]);
        if (filters.search.trim() || filters.isActive === 'false') {
          setFilters({ search: '', isActive: '' });
        } else {
          await loadData();
        }
      } else {
        await loadData();
      }
    } catch (err) {
      setError(err.errors?.join(' ') || err.message);
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Department Instructors"
        subtitle="Register instructors (automatically provisioning their Instructor user account) and manage status."
        action={<Button onClick={openRegisterForm}>Register Instructor</Button>}
      />

      {!showForm && error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <Modal
        isOpen={showForm}
        title={editId ? `Edit Instructor #${editId}` : 'Register Instructor'}
        onClose={closeForm}
      >
        {error && (
          <div style={{ marginBottom: '1rem' }}>
            <AlertBanner type="error" message={error} onClose={() => setError('')} />
          </div>
        )}
        <form onSubmit={handleSubmit}>
          <div className="grid-cards">
            <FormField id="instFirst" label="First Name" value={form.firstName} onChange={(e) => setForm((p) => ({ ...p, firstName: e.target.value }))} required />
            <FormField id="instMiddle" label="Middle Name" value={form.middleName} onChange={(e) => setForm((p) => ({ ...p, middleName: e.target.value }))} />
            <FormField id="instLast" label="Last Name" value={form.lastName} onChange={(e) => setForm((p) => ({ ...p, lastName: e.target.value }))} required />
            <FormField id="instEmail" label="Email" type="email" value={form.email} onChange={(e) => setForm((p) => ({ ...p, email: e.target.value }))} required />
            <FormField id="instPhone" label="Phone Number" value={form.phoneNumber} onChange={(e) => setForm((p) => ({ ...p, phoneNumber: e.target.value }))} />
            <FormField id="instEmp" label="Employee Number" value={form.employeeNumber} onChange={(e) => setForm((p) => ({ ...p, employeeNumber: e.target.value }))} placeholder="e.g. EMP-SWE-101" required />
            <FormField id="instHire" label="Hire Date (optional)" type="date" value={form.hireDate} onChange={(e) => setForm((p) => ({ ...p, hireDate: e.target.value }))} />
            {!editId && (
              <FormField
                id="instPwd"
                label="Initial Password (min 8 chars, optional)"
                type="password"
                value={form.initialPassword}
                onChange={(e) => setForm((p) => ({ ...p, initialPassword: e.target.value }))}
                placeholder="Leave blank to auto-generate"
              />
            )}
          </div>
          <div style={{ display: 'flex', gap: '0.6rem' }}>
            <Button type="submit" disabled={submitting}>
              {submitting ? 'Saving...' : editId ? 'Save Instructor' : 'Register Instructor'}
            </Button>
            <Button variant="secondary" onClick={closeForm}>
              Cancel
            </Button>
          </div>
        </form>
      </Modal>

      <div className="card" ref={tableRef}>
        <div style={{ display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', marginBottom: '1rem' }}>
          <h2 style={{ margin: 0, fontSize: '1.06rem' }}>Instructors Directory</h2>
          <div style={{ display: 'flex', gap: '0.55rem' }}>
            <input
              type="search"
              placeholder="Search name, email, emp #..."
              value={filters.search}
              onChange={(e) => setFilters((p) => ({ ...p, search: e.target.value }))}
              style={{ padding: '0.45rem 0.7rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }}
            />
            <select
              value={filters.isActive}
              onChange={(e) => setFilters((p) => ({ ...p, isActive: e.target.value }))}
              style={{ padding: '0.45rem 0.65rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }}
            >
              <option value="">All Statuses</option>
              <option value="true">Active</option>
              <option value="false">Inactive</option>
            </select>
          </div>
        </div>

        {loading ? (
          <LoadingSpinner label="Loading instructors..." />
        ) : (
          <DataTable
            keyField="instructorId"
            emptyMessage="No instructors registered in your department yet."
            highlightedIds={highlightedIds}
            columns={[
              { key: 'employeeNumber', header: 'Employee #' },
              {
                key: 'name',
                header: 'Name',
                render: (r) => `${r.firstName} ${r.middleName ? `${r.middleName} ` : ''}${r.lastName}`,
              },
              { key: 'email', header: 'Email' },
              { key: 'assignedOfferingCount', header: 'Offerings' },
              {
                key: 'isActive',
                header: 'Status',
                render: (r) => (
                  <span className="badge" style={r.isActive ? { backgroundColor: 'var(--success-bg)', color: 'var(--success)' } : { backgroundColor: 'var(--danger-bg)', color: 'var(--danger)' }}>
                    {r.isActive ? 'Active' : 'Inactive'}
                  </span>
                ),
              },
              {
                key: 'actions',
                header: 'Actions',
                render: (r) => (
                  <ActionMenu
                    items={[
                      {
                        key: 'edit',
                        label: 'Edit',
                        onClick: () => {
                          setError('');
                          setEditId(r.instructorId);
                          setForm({
                            firstName: r.firstName,
                            middleName: r.middleName ?? '',
                            lastName: r.lastName,
                            email: r.email,
                            phoneNumber: r.phoneNumber ?? '',
                            employeeNumber: r.employeeNumber,
                            hireDate: r.hireDate ?? '',
                            initialPassword: '',
                          });
                          setShowForm(true);
                        },
                      },
                      {
                        key: 'toggle',
                        label: r.isActive ? 'Deactivate' : 'Activate',
                        tone: r.isActive ? 'danger' : 'default',
                        onClick: async () => {
                          await toggleInstructorActive(r.instructorId, !r.isActive);
                          await loadData();
                        },
                      },
                    ]}
                  />
                ),
              },
            ]}
            rows={instructors}
          />
        )}
      </div>
    </section>
  );
}

