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
  bulkImportStudents,
  createStudent,
  getBatches,
  getSections,
  getStudents,
  toggleStudentActive,
  updateStudent,
} from '../services/departmentHeadService';

const TODAY = new Date().toISOString().slice(0, 10);
const EMPTY_FORM = {
  studentNumber: '',
  firstName: '',
  middleName: '',
  lastName: '',
  sectionId: '',
  enrollmentDate: TODAY,
};

export default function DeptStudentsPage() {
  const { showNotification } = useNotification();
  const [batches, setBatches] = useState([]);
  const [sections, setSections] = useState([]);
  const [students, setStudents] = useState([]);
  const [loading, setLoading] = useState(true);
  const { containerRef: tableRef, highlightedIds, highlightRows } = useRowHighlight(!loading);
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const [activeForm, setActiveForm] = useState(null);
  const [editId, setEditId] = useState(null);
  const [form, setForm] = useState(EMPTY_FORM);
  const [filters, setFilters] = useState({ batchId: '', sectionId: '', search: '', isActive: '' });

  // Bulk import state
  const [bulkSectionId, setBulkSectionId] = useState('');
  const [bulkCsvText, setBulkCsvText] = useState('');
  const [importing, setImporting] = useState(false);

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [b, sec, stu] = await Promise.all([
        getBatches(),
        getSections(),
        getStudents(filters),
      ]);
      setBatches(b);
      setSections(sec);
      setStudents(stu);
    } catch (err) {
      setError(err.message || 'Unable to load students.');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  function openRegisterForm() {
    setError('');
    if (activeForm === 'register' && !editId) {
      setActiveForm(null);
      return;
    }
    setEditId(null);
    setForm(EMPTY_FORM);
    setActiveForm('register');
  }

  function closeRegisterForm() {
    setError('');
    setEditId(null);
    setForm(EMPTY_FORM);
    setActiveForm(null);
  }

  function openImportForm() {
    setError('');
    if (activeForm === 'import') {
      setActiveForm(null);
      return;
    }
    setEditId(null);
    setForm(EMPTY_FORM);
    setActiveForm('import');
  }

  async function handleSubmit(e) {
    e.preventDefault();
    setError('');
    setSubmitting(true);
    try {
      const payload = {
        studentNumber: form.studentNumber,
        firstName: form.firstName,
        middleName: form.middleName || null,
        lastName: form.lastName,
        sectionId: Number(form.sectionId),
        enrollmentDate: form.enrollmentDate,
      };

      let createdStudentId = null;
      if (editId) {
        await updateStudent(editId, payload);
        showNotification('success', 'Student updated successfully.');
      } else {
        const created = await createStudent(payload);
        createdStudentId = created?.studentId ?? null;
        showNotification('success', 'Student registered successfully.');
      }
      setEditId(null);
      setForm(EMPTY_FORM);
      setActiveForm(null);
      if (createdStudentId) {
        highlightRows([createdStudentId]);
        const targetBatchId = sections.find((s) => s.sectionId === payload.sectionId)?.batchId;
        const hasConflictingFilter =
          Boolean(filters.search.trim()) ||
          filters.isActive === 'false' ||
          (filters.sectionId && Number(filters.sectionId) !== payload.sectionId) ||
          (filters.batchId && String(targetBatchId ?? '') !== String(filters.batchId));
        if (hasConflictingFilter) {
          setFilters({ batchId: '', sectionId: '', search: '', isActive: '' });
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

  function handleCsvFile(event) {
    const file = event.target.files?.[0];
    if (!file) return;
    const reader = new FileReader();
    reader.onload = () => setBulkCsvText(String(reader.result ?? ''));
    reader.readAsText(file);
  }

  async function handleBulkImport(e) {
    e.preventDefault();
    setError('');
    if (!bulkSectionId || !bulkCsvText.trim()) {
      setError('Select a target section and provide CSV rows.');
      return;
    }

    const lines = bulkCsvText
      .split(/\r?\n/)
      .map((l) => l.trim())
      .filter(Boolean);

    const parsedRows = [];
    lines.forEach((line, idx) => {
      const cols = line.split(',').map((c) => c.trim());
      if (idx === 0 && cols[0]?.toLowerCase().includes('studentnumber')) {
        return; // skip header row
      }
      parsedRows.push({
        studentNumber: cols[0] ?? '',
        firstName: cols[1] ?? '',
        middleName: cols[2] || null,
        lastName: cols[3] ?? '',
        enrollmentDate: cols[4] || TODAY,
      });
    });

    if (parsedRows.length === 0) {
      setError('No student rows detected in CSV input.');
      return;
    }

    setImporting(true);
    try {
      const targetSectionId = Number(bulkSectionId);
      const result = await bulkImportStudents({
        sectionId: targetSectionId,
        students: parsedRows,
      });
      const importedIds = (result.importedStudents ?? []).map((s) => s.studentId);
      showNotification('success', `Imported ${result.importedCount} student(s) successfully.`);
      setBulkCsvText('');
      setActiveForm(null);
      if (importedIds.length > 0) {
        highlightRows(importedIds);
      }
      const targetBatchId = sections.find((s) => s.sectionId === targetSectionId)?.batchId;
      const hasConflictingFilter =
        Boolean(filters.search.trim()) ||
        filters.isActive === 'false' ||
        (filters.sectionId && Number(filters.sectionId) !== targetSectionId) ||
        (filters.batchId && String(targetBatchId ?? '') !== String(filters.batchId));
      if (hasConflictingFilter) {
        setFilters({ batchId: '', sectionId: '', search: '', isActive: '' });
      } else {
        await loadData();
      }
    } catch (err) {
      setError(err.errors?.join(' ') || err.message);
    } finally {
      setImporting(false);
    }
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Student Management"
        subtitle="Register students individually or via CSV upload, manage section assignments, and update status."
        action={(
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.6rem' }}>
            <Button onClick={openRegisterForm}>
              Register Student
            </Button>
            <Button variant="secondary" onClick={openImportForm}>
              Import Students
            </Button>
          </div>
        )}
      />

      {!activeForm && error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <Modal
        isOpen={activeForm === 'register'}
        title={editId ? `Edit Student #${editId}` : 'Register Student'}
        onClose={closeRegisterForm}
      >
        {error && (
          <div style={{ marginBottom: '1rem' }}>
            <AlertBanner type="error" message={error} onClose={() => setError('')} />
          </div>
        )}
        <form onSubmit={handleSubmit}>
          <div className="grid-cards">
            <FormField
              id="studentNumber"
              label="Student ID / Number"
              value={form.studentNumber}
              onChange={(e) => setForm((p) => ({ ...p, studentNumber: e.target.value }))}
              placeholder="e.g. UGR/0012/18"
              required
            />
            <FormField
              id="stuFirst"
              label="First Name"
              value={form.firstName}
              onChange={(e) => setForm((p) => ({ ...p, firstName: e.target.value }))}
              required
            />
            <FormField
              id="stuMiddle"
              label="Middle Name"
              value={form.middleName}
              onChange={(e) => setForm((p) => ({ ...p, middleName: e.target.value }))}
            />
            <FormField
              id="stuLast"
              label="Last Name"
              value={form.lastName}
              onChange={(e) => setForm((p) => ({ ...p, lastName: e.target.value }))}
              required
            />
            <div className="form-field">
              <label htmlFor="stuSection">Section *</label>
              <select
                id="stuSection"
                value={form.sectionId}
                onChange={(e) => setForm((p) => ({ ...p, sectionId: e.target.value }))}
                required
              >
                <option value="">Select Section...</option>
                {sections.filter((s) => s.isActive || String(s.sectionId) === form.sectionId).map((s) => (
                  <option key={s.sectionId} value={s.sectionId}>
                    {s.batchName} — {s.sectionName}
                  </option>
                ))}
              </select>
            </div>
            <FormField
              id="stuDate"
              label="Enrollment Date"
              type="date"
              value={form.enrollmentDate}
              onChange={(e) => setForm((p) => ({ ...p, enrollmentDate: e.target.value }))}
              required
            />
          </div>
          <div style={{ display: 'flex', gap: '0.6rem' }}>
            <Button type="submit" disabled={submitting}>
              {submitting ? 'Saving...' : editId ? 'Save Student' : 'Register Student'}
            </Button>
            <Button variant="secondary" onClick={closeRegisterForm}>
              Cancel
            </Button>
          </div>
        </form>
      </Modal>

      <Modal
        isOpen={activeForm === 'import'}
        title="Bulk CSV Import"
        onClose={() => { setError(''); setActiveForm(null); }}
      >
        {error && (
          <div style={{ marginBottom: '1rem' }}>
            <AlertBanner type="error" message={error} onClose={() => setError('')} />
          </div>
        )}
        <p style={{ marginTop: 0, fontSize: '0.86rem', color: 'var(--text-secondary)' }}>
          Format per line: <code>StudentNumber,FirstName,MiddleName,LastName,YYYY-MM-DD</code>
        </p>
        <form onSubmit={handleBulkImport}>
          <div className="grid-cards">
            <div className="form-field">
              <label htmlFor="bulkSection">Target Section *</label>
              <select
                id="bulkSection"
                value={bulkSectionId}
                onChange={(e) => setBulkSectionId(e.target.value)}
                required
              >
                <option value="">Select Section...</option>
                {sections.filter((s) => s.isActive).map((s) => (
                  <option key={s.sectionId} value={s.sectionId}>
                    {s.batchName} — {s.sectionName}
                  </option>
                ))}
              </select>
            </div>
            <div className="form-field">
              <label htmlFor="csvFile">Upload CSV File (optional)</label>
              <input id="csvFile" type="file" accept=".csv,.txt" onChange={handleCsvFile} />
            </div>
          </div>
          <div className="form-field">
            <label htmlFor="csvRows">Student Rows</label>
            <textarea
              id="csvRows"
              rows={4}
              value={bulkCsvText}
              onChange={(e) => setBulkCsvText(e.target.value)}
              placeholder={'UGR/0101/18,Hanna,T,Tesfaye,2025-09-15\nUGR/0102/18,Beka,,Chala,2025-09-15'}
            />
          </div>
          <div style={{ display: 'flex', gap: '0.6rem' }}>
            <Button type="submit" disabled={importing}>
              {importing ? 'Importing...' : 'Import Students'}
            </Button>
            <Button variant="secondary" onClick={() => { setError(''); setActiveForm(null); }}>
              Cancel
            </Button>
          </div>
        </form>
      </Modal>

      <div className="card" ref={tableRef}>
        <div style={{ display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', marginBottom: '1rem' }}>
          <h2 style={{ margin: 0, fontSize: '1.06rem' }}>Department Students</h2>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.55rem' }}>
            <input
              type="search"
              placeholder="Search ID or name..."
              value={filters.search}
              onChange={(e) => setFilters((p) => ({ ...p, search: e.target.value }))}
              style={{ padding: '0.45rem 0.7rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }}
            />
            <select
              value={filters.batchId}
              onChange={(e) => setFilters((p) => ({ ...p, batchId: e.target.value }))}
              style={{ padding: '0.45rem 0.65rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }}
            >
              <option value="">All Batches</option>
              {batches.map((b) => (
                <option key={b.batchId} value={b.batchId}>{b.batchName}</option>
              ))}
            </select>
            <select
              value={filters.sectionId}
              onChange={(e) => setFilters((p) => ({ ...p, sectionId: e.target.value }))}
              style={{ padding: '0.45rem 0.65rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }}
            >
              <option value="">All Sections</option>
              {sections.map((s) => (
                <option key={s.sectionId} value={s.sectionId}>{s.batchName} — {s.sectionName}</option>
              ))}
            </select>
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
          <LoadingSpinner label="Loading students..." />
        ) : (
          <DataTable
            keyField="studentId"
            emptyMessage="No students registered in your department yet."
            highlightedIds={highlightedIds}
            columns={[
              { key: 'studentNumber', header: 'Student ID' },
              {
                key: 'name',
                header: 'Full Name',
                render: (r) => `${r.firstName} ${r.middleName ? `${r.middleName} ` : ''}${r.lastName}`,
              },
              { key: 'batchName', header: 'Batch' },
              { key: 'sectionName', header: 'Section' },
              { key: 'enrollmentDate', header: 'Enrolled' },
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
                          setEditId(r.studentId);
                          setForm({
                            studentNumber: r.studentNumber,
                            firstName: r.firstName,
                            middleName: r.middleName ?? '',
                            lastName: r.lastName,
                            sectionId: String(r.sectionId),
                            enrollmentDate: r.enrollmentDate,
                          });
                          setActiveForm('register');
                        },
                      },
                      {
                        key: 'toggle',
                        label: r.isActive ? 'Deactivate' : 'Activate',
                        tone: r.isActive ? 'danger' : 'default',
                        onClick: async () => {
                          await toggleStudentActive(r.studentId, !r.isActive);
                          await loadData();
                        },
                      },
                    ]}
                  />
                ),
              },
            ]}
            rows={students}
          />
        )}
      </div>
    </section>
  );
}

