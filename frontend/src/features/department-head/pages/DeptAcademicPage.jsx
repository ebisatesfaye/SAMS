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
  const [modalOpen, setModalOpen] = useState(false);
  const { containerRef: tableRef, highlightedIds, highlightRows } = useRowHighlight(!loading);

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
      let createdBatchId = null;
      if (editBatchId) {
        await updateBatch(editBatchId, payload);
        showNotification('success', 'Batch updated.');
      } else {
        const created = await createBatch(payload);
        createdBatchId = created?.batchId ?? null;
        showNotification('success', 'Batch created.');
      }
      setEditBatchId(null);
      setBatchForm({ academicYearId: '', batchName: '' });
      setModalOpen(false);
      if (createdBatchId) highlightRows([createdBatchId]);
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
      let createdSectionId = null;
      if (editSectionId) {
        await updateSection(editSectionId, payload);
        showNotification('success', 'Section updated.');
      } else {
        const created = await createSection(payload);
        createdSectionId = created?.sectionId ?? null;
        showNotification('success', 'Section created.');
      }
      setEditSectionId(null);
      setSectionForm({ batchId: '', sectionName: '' });
      setModalOpen(false);
      if (createdSectionId) highlightRows([createdSectionId]);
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
      let createdSemesterId = null;
      if (editSemesterId) {
        await updateSemester(editSemesterId, payload);
        showNotification('success', 'Semester updated.');
      } else {
        const created = await createSemester(payload);
        createdSemesterId = created?.semesterId ?? null;
        showNotification('success', 'Semester created.');
      }
      setEditSemesterId(null);
      setSemesterForm({ academicYearId: '', semesterName: '', startDate: '', endDate: '' });
      setModalOpen(false);
      if (createdSemesterId) highlightRows([createdSemesterId]);
      await loadAll();
    } catch (err) {
      setError(err.errors?.join(' ') || err.message);
    }
  }

  function openCreateModal() {
    setError('');
    setEditBatchId(null);
    setBatchForm({ academicYearId: '', batchName: '' });
    setEditSectionId(null);
    setSectionForm({ batchId: '', sectionName: '' });
    setEditSemesterId(null);
    setSemesterForm({ academicYearId: '', semesterName: '', startDate: '', endDate: '' });
    setModalOpen(true);
  }

  function closeModal() {
    setError('');
    setEditBatchId(null);
    setBatchForm({ academicYearId: '', batchName: '' });
    setEditSectionId(null);
    setSectionForm({ batchId: '', sectionName: '' });
    setEditSemesterId(null);
    setSemesterForm({ academicYearId: '', semesterName: '', startDate: '', endDate: '' });
    setModalOpen(false);
  }

  function switchTab(nextTab) {
    closeModal();
    setTab(nextTab);
  }

  const createButtonLabel =
    tab === 'batches' ? 'Create Batch' : tab === 'sections' ? 'Create Section' : 'Create Semester';

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Batches, Sections & Semesters"
        subtitle="Organize intake batches, class sections, and academic semesters within your department."
        action={<Button onClick={openCreateModal}>{createButtonLabel}</Button>}
      />

      {!modalOpen && error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      {years.length === 0 && !loading && (
        <AlertBanner
          type="warning"
          message="No active Academic Years exist yet. Ask the System Administrator to create an Academic Year first."
        />
      )}

      <div style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap' }}>
        <Button variant={tab === 'batches' ? 'primary' : 'secondary'} onClick={() => switchTab('batches')}>
          Batches ({batches.length})
        </Button>
        <Button variant={tab === 'sections' ? 'primary' : 'secondary'} onClick={() => switchTab('sections')}>
          Sections ({sections.length})
        </Button>
        <Button variant={tab === 'semesters' ? 'primary' : 'secondary'} onClick={() => switchTab('semesters')}>
          Semesters ({semesters.length})
        </Button>
      </div>

      {loading ? (
        <LoadingSpinner label="Loading academic records..." />
      ) : (
        <>
          {tab === 'batches' && (
            <>
              <Modal
                isOpen={modalOpen}
                title={editBatchId ? `Edit Batch #${editBatchId}` : 'Create Batch'}
                onClose={closeModal}
              >
                {error && (
                  <div style={{ marginBottom: '1rem' }}>
                    <AlertBanner type="error" message={error} onClose={() => setError('')} />
                  </div>
                )}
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
                    <Button variant="secondary" onClick={closeModal}>
                      Cancel
                    </Button>
                  </div>
                </form>
              </Modal>

              <div className="card" ref={tableRef}>
                <DataTable
                  keyField="batchId"
                  emptyMessage="No batches registered yet."
                  highlightedIds={highlightedIds}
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
                        <ActionMenu
                          items={[
                            {
                              key: 'edit',
                              label: 'Edit',
                              onClick: () => {
                                setError('');
                                setEditBatchId(r.batchId);
                                setBatchForm({ academicYearId: String(r.academicYearId), batchName: r.batchName });
                                setModalOpen(true);
                              },
                            },
                            {
                              key: 'toggle',
                              label: r.isActive ? 'Deactivate' : 'Activate',
                              tone: r.isActive ? 'danger' : 'default',
                              onClick: async () => {
                                await toggleBatchActive(r.batchId, !r.isActive);
                                await loadAll();
                              },
                            },
                          ]}
                        />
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
              <Modal
                isOpen={modalOpen}
                title={editSectionId ? `Edit Section #${editSectionId}` : 'Create Section'}
                onClose={closeModal}
              >
                {error && (
                  <div style={{ marginBottom: '1rem' }}>
                    <AlertBanner type="error" message={error} onClose={() => setError('')} />
                  </div>
                )}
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
                    <Button variant="secondary" onClick={closeModal}>
                      Cancel
                    </Button>
                  </div>
                </form>
              </Modal>

              <div className="card" ref={tableRef}>
                <DataTable
                  keyField="sectionId"
                  emptyMessage="No sections registered yet."
                  highlightedIds={highlightedIds}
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
                        <ActionMenu
                          items={[
                            {
                              key: 'edit',
                              label: 'Edit',
                              onClick: () => {
                                setError('');
                                setEditSectionId(r.sectionId);
                                setSectionForm({ batchId: String(r.batchId), sectionName: r.sectionName });
                                setModalOpen(true);
                              },
                            },
                            {
                              key: 'toggle',
                              label: r.isActive ? 'Deactivate' : 'Activate',
                              tone: r.isActive ? 'danger' : 'default',
                              onClick: async () => {
                                await toggleSectionActive(r.sectionId, !r.isActive);
                                await loadAll();
                              },
                            },
                          ]}
                        />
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
              <Modal
                isOpen={modalOpen}
                title={editSemesterId ? `Edit Semester #${editSemesterId}` : 'Create Semester'}
                onClose={closeModal}
              >
                {error && (
                  <div style={{ marginBottom: '1rem' }}>
                    <AlertBanner type="error" message={error} onClose={() => setError('')} />
                  </div>
                )}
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
                    <Button variant="secondary" onClick={closeModal}>
                      Cancel
                    </Button>
                  </div>
                </form>
              </Modal>

              <div className="card" ref={tableRef}>
                <DataTable
                  keyField="semesterId"
                  emptyMessage="No semesters registered yet."
                  highlightedIds={highlightedIds}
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
                        <ActionMenu
                          items={[
                            {
                              key: 'edit',
                              label: 'Edit',
                              onClick: () => {
                                setError('');
                                setEditSemesterId(r.semesterId);
                                setSemesterForm({
                                  academicYearId: String(r.academicYearId),
                                  semesterName: r.semesterName,
                                  startDate: r.startDate,
                                  endDate: r.endDate,
                                });
                                setModalOpen(true);
                              },
                            },
                            {
                              key: 'toggle',
                              label: r.isActive ? 'Deactivate' : 'Activate',
                              tone: r.isActive ? 'danger' : 'default',
                              onClick: async () => {
                                await toggleSemesterActive(r.semesterId, !r.isActive);
                                await loadAll();
                              },
                            },
                          ]}
                        />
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

