import { useCallback, useEffect, useState } from 'react';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import FormField from '../../../components/common/FormField';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { useNotification } from '../../../hooks/useNotification';
import {
  createBatch,
  createSection,
  createSemester,
  getAcademicYears,
  getBatches,
  getSections,
  getSemesters,
  toggleBatchActive,
  toggleSectionActive,
  toggleSemesterActive,
  updateBatch,
  updateSection,
  updateSemester,
} from '../services/departmentHeadService';

export default function DeptAcademicPage() {
  const { showNotification } = useNotification();
  const [tab, setTab] = useState('batches');
  const [years, setYears] = useState([]);
  const [batches, setBatches] = useState([]);
  const [sections, setSections] = useState([]);
  const [semesters, setSemesters] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  // Batch form
  const [editBatchId, setEditBatchId] = useState(null);
  const [batchForm, setBatchForm] = useState({ academicYearId: '', batchName: '' });

  // Section form
  const [editSectionId, setEditSectionId] = useState(null);
  const [sectionForm, setSectionForm] = useState({ batchId: '', sectionName: '' });

  // Semester form
  const [editSemesterId, setEditSemesterId] = useState(null);
  const [semesterForm, setSemesterForm] = useState({
    academicYearId: '',
    semesterName: '',
    startDate: '',
    endDate: '',
  });

  const loadAll = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [y, b, sec, sem] = await Promise.all([
        getAcademicYears(true),
        getBatches(),
        getSections(),
        getSemesters(),
      ]);
      setYears(y);
      setBatches(b);
      setSections(sec);
      setSemesters(sem);
    } catch (err) {
      setError(err.message || 'Unable to load department academic structure.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  async function handleBatchSubmit(e) {
    e.preventDefault();
    setError('');
    try {
      const payload = { academicYearId: Number(batchForm.academicYearId), batchName: batchForm.batchName };
      if (editBatchId) {
        await updateBatch(editBatchId, payload);
        showNotification('success', 'Batch updated.');
      } else {
        await createBatch(payload);
        showNotification('success', 'Batch created.');
      }
      setEditBatchId(null);
      setBatchForm({ academicYearId: '', batchName: '' });
      await loadAll();
    } catch (err) {
      setError(err.errors?.join(' ') || err.message);
    }
  }

  async function handleSectionSubmit(e) {
    e.preventDefault();
    setError('');
    try {
      const payload = { batchId: Number(sectionForm.batchId), sectionName: sectionForm.sectionName };
      if (editSectionId) {
        await updateSection(editSectionId, payload);
        showNotification('success', 'Section updated.');
      } else {
        await createSection(payload);
        showNotification('success', 'Section created.');
      }
      setEditSectionId(null);
      setSectionForm({ batchId: '', sectionName: '' });
      await loadAll();
    } catch (err) {
      setError(err.errors?.join(' ') || err.message);
    }
  }

  async function handleSemesterSubmit(e) {
    e.preventDefault();
    setError('');
    try {
      const payload = {
        academicYearId: Number(semesterForm.academicYearId),
        semesterName: semesterForm.semesterName,
        startDate: semesterForm.startDate,
        endDate: semesterForm.endDate,
      };
      if (editSemesterId) {
        await updateSemester(editSemesterId, payload);
        showNotification('success', 'Semester updated.');
      } else {
        await createSemester(payload);
        showNotification('success', 'Semester created.');
      }
      setEditSemesterId(null);
      setSemesterForm({ academicYearId: '', semesterName: '', startDate: '', endDate: '' });
      await loadAll();
    } catch (err) {
      setError(err.errors?.join(' ') || err.message);
    }
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Batches, Sections & Semesters"
        subtitle="Organize intake batches, class sections, and academic semesters within your department."
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      {years.length === 0 && !loading && (
        <AlertBanner
          type="warning"
          message="No active Academic Years exist yet. Ask the System Administrator to create an Academic Year first."
        />
      )}

      <div style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap' }}>
        <Button variant={tab === 'batches' ? 'primary' : 'secondary'} onClick={() => setTab('batches')}>
          Batches ({batches.length})
        </Button>
        <Button variant={tab === 'sections' ? 'primary' : 'secondary'} onClick={() => setTab('sections')}>
          Sections ({sections.length})
        </Button>
        <Button variant={tab === 'semesters' ? 'primary' : 'secondary'} onClick={() => setTab('semesters')}>
          Semesters ({semesters.length})
        </Button>
      </div>

      {loading ? (
        <LoadingSpinner label="Loading academic records..." />
      ) : (
        <>
          {tab === 'batches' && (
            <>
              <div className="card">
                <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>
                  {editBatchId ? `Edit Batch #${editBatchId}` : 'Create Batch'}
                </h2>
                <form onSubmit={handleBatchSubmit}>
                  <div className="grid-cards">
                    <div className="form-field">
                      <label htmlFor="batchYear">Academic Year *</label>
                      <select
                        id="batchYear"
                        value={batchForm.academicYearId}
                        onChange={(e) => setBatchForm((p) => ({ ...p, academicYearId: e.target.value }))}
                        required
                      >
                        <option value="">Select Academic Year...</option>
                        {years.map((y) => (
                          <option key={y.academicYearId} value={y.academicYearId}>
                            {y.yearName} {y.isCurrent ? '(Current)' : ''}
                          </option>
                        ))}
                      </select>
                    </div>
                    <FormField
                      id="batchName"
                      label="Batch Name"
                      value={batchForm.batchName}
                      onChange={(e) => setBatchForm((p) => ({ ...p, batchName: e.target.value }))}
                      placeholder="e.g. 2025 Intake (Year 1)"
                      required
                    />
                  </div>
                  <div style={{ display: 'flex', gap: '0.6rem' }}>
                    <Button type="submit">{editBatchId ? 'Save Batch' : 'Create Batch'}</Button>
                    {editBatchId && (
                      <Button variant="secondary" onClick={() => { setEditBatchId(null); setBatchForm({ academicYearId: '', batchName: '' }); }}>
                        Cancel
                      </Button>
                    )}
                  </div>
                </form>
              </div>

              <div className="card">
                <DataTable
                  keyField="batchId"
                  emptyMessage="No batches registered yet."
                  columns={[
                    { key: 'batchName', header: 'Batch Name' },
                    { key: 'academicYearName', header: 'Academic Year' },
                    { key: 'sectionCount', header: 'Sections' },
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
                        <div style={{ display: 'flex', gap: '0.45rem' }}>
                          <Button variant="secondary" onClick={() => { setEditBatchId(r.batchId); setBatchForm({ academicYearId: String(r.academicYearId), batchName: r.batchName }); }}>
                            Edit
                          </Button>
                          <Button variant="secondary" onClick={async () => { await toggleBatchActive(r.batchId, !r.isActive); await loadAll(); }}>
                            {r.isActive ? 'Deactivate' : 'Activate'}
                          </Button>
                        </div>
                      ),
                    },
                  ]}
                  rows={batches}
                />
              </div>
            </>
          )}

          {tab === 'sections' && (
            <>
              <div className="card">
                <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>
                  {editSectionId ? `Edit Section #${editSectionId}` : 'Create Section'}
                </h2>
                <form onSubmit={handleSectionSubmit}>
                  <div className="grid-cards">
                    <div className="form-field">
                      <label htmlFor="sectionBatch">Batch *</label>
                      <select
                        id="sectionBatch"
                        value={sectionForm.batchId}
                        onChange={(e) => setSectionForm((p) => ({ ...p, batchId: e.target.value }))}
                        required
                      >
                        <option value="">Select Batch...</option>
                        {batches.filter((b) => b.isActive || String(b.batchId) === sectionForm.batchId).map((b) => (
                          <option key={b.batchId} value={b.batchId}>
                            {b.batchName} ({b.academicYearName})
                          </option>
                        ))}
                      </select>
                    </div>
                    <FormField
                      id="sectionName"
                      label="Section Name"
                      value={sectionForm.sectionName}
                      onChange={(e) => setSectionForm((p) => ({ ...p, sectionName: e.target.value }))}
                      placeholder="e.g. Section A"
                      required
                    />
                  </div>
                  <div style={{ display: 'flex', gap: '0.6rem' }}>
                    <Button type="submit">{editSectionId ? 'Save Section' : 'Create Section'}</Button>
                    {editSectionId && (
                      <Button variant="secondary" onClick={() => { setEditSectionId(null); setSectionForm({ batchId: '', sectionName: '' }); }}>
                        Cancel
                      </Button>
                    )}
                  </div>
                </form>
              </div>

              <div className="card">
                <DataTable
                  keyField="sectionId"
                  emptyMessage="No sections registered yet."
                  columns={[
                    { key: 'sectionName', header: 'Section' },
                    { key: 'batchName', header: 'Batch' },
                    { key: 'academicYearName', header: 'Academic Year' },
                    { key: 'studentCount', header: 'Students' },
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
                        <div style={{ display: 'flex', gap: '0.45rem' }}>
                          <Button variant="secondary" onClick={() => { setEditSectionId(r.sectionId); setSectionForm({ batchId: String(r.batchId), sectionName: r.sectionName }); }}>
                            Edit
                          </Button>
                          <Button variant="secondary" onClick={async () => { await toggleSectionActive(r.sectionId, !r.isActive); await loadAll(); }}>
                            {r.isActive ? 'Deactivate' : 'Activate'}
                          </Button>
                        </div>
                      ),
                    },
                  ]}
                  rows={sections}
                />
              </div>
            </>
          )}

          {tab === 'semesters' && (
            <>
              <div className="card">
                <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>
                  {editSemesterId ? `Edit Semester #${editSemesterId}` : 'Create Semester'}
                </h2>
                <form onSubmit={handleSemesterSubmit}>
                  <div className="grid-cards">
                    <div className="form-field">
                      <label htmlFor="semYear">Academic Year *</label>
                      <select
                        id="semYear"
                        value={semesterForm.academicYearId}
                        onChange={(e) => setSemesterForm((p) => ({ ...p, academicYearId: e.target.value }))}
                        required
                      >
                        <option value="">Select Academic Year...</option>
                        {years.map((y) => (
                          <option key={y.academicYearId} value={y.academicYearId}>
                            {y.yearName} {y.isCurrent ? '(Current)' : ''}
                          </option>
                        ))}
                      </select>
                    </div>
                    <FormField
                      id="semesterName"
                      label="Semester Name"
                      value={semesterForm.semesterName}
                      onChange={(e) => setSemesterForm((p) => ({ ...p, semesterName: e.target.value }))}
                      placeholder="e.g. Semester I"
                      required
                    />
                    <FormField
                      id="semStartDate"
                      label="Start Date"
                      type="date"
                      value={semesterForm.startDate}
                      onChange={(e) => setSemesterForm((p) => ({ ...p, startDate: e.target.value }))}
                      required
                    />
                    <FormField
                      id="semEndDate"
                      label="End Date"
                      type="date"
                      value={semesterForm.endDate}
                      onChange={(e) => setSemesterForm((p) => ({ ...p, endDate: e.target.value }))}
                      required
                    />
                  </div>
                  <div style={{ display: 'flex', gap: '0.6rem' }}>
                    <Button type="submit">{editSemesterId ? 'Save Semester' : 'Create Semester'}</Button>
                    {editSemesterId && (
                      <Button variant="secondary" onClick={() => { setEditSemesterId(null); setSemesterForm({ academicYearId: '', semesterName: '', startDate: '', endDate: '' }); }}>
                        Cancel
                      </Button>
                    )}
                  </div>
                </form>
              </div>

              <div className="card">
                <DataTable
                  keyField="semesterId"
                  emptyMessage="No semesters registered yet."
                  columns={[
                    { key: 'semesterName', header: 'Semester' },
                    { key: 'academicYearName', header: 'Academic Year' },
                    { key: 'startDate', header: 'Start Date' },
                    { key: 'endDate', header: 'End Date' },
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
                        <div style={{ display: 'flex', gap: '0.45rem' }}>
                          <Button variant="secondary" onClick={() => { setEditSemesterId(r.semesterId); setSemesterForm({ academicYearId: String(r.academicYearId), semesterName: r.semesterName, startDate: r.startDate, endDate: r.endDate }); }}>
                            Edit
                          </Button>
                          <Button variant="secondary" onClick={async () => { await toggleSemesterActive(r.semesterId, !r.isActive); await loadAll(); }}>
                            {r.isActive ? 'Deactivate' : 'Activate'}
                          </Button>
                        </div>
                      ),
                    },
                  ]}
                  rows={semesters}
                />
              </div>
            </>
          )}
        </>
      )}
    </section>
  );
}

