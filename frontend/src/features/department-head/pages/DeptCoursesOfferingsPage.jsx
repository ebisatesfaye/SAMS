import { useCallback, useEffect, useRef, useState } from 'react';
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
  assignOfferingInstructor,
  createCourse,
  createCourseOffering,
  enrollSectionStudents,
  enrollStudent,
  getCourseOfferings,
  getCourses,
  getInstructors,
  getOfferingEnrollments,
  getSections,
  getSemesters,
  getStudents,
  removeOfferingInstructor,
  toggleCourseActive,
  toggleCourseOfferingActive,
  updateCourse,
  updateCourseOffering,
  updateEnrollmentStatus,
} from '../services/departmentHeadService';

export default function DeptCoursesOfferingsPage() {
  const { showNotification } = useNotification();
  const [tab, setTab] = useState('offerings');
  const [courses, setCourses] = useState([]);
  const [offerings, setOfferings] = useState([]);
  const [semesters, setSemesters] = useState([]);
  const [sections, setSections] = useState([]);
  const [instructors, setInstructors] = useState([]);
  const [students, setStudents] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [modalOpen, setModalOpen] = useState(false);
  const { containerRef: tableRef, highlightedIds, highlightRows } = useRowHighlight(!loading);
  const offeringDetailRef = useRef(null);

  // Course form
  const [editCourseId, setEditCourseId] = useState(null);
  const [courseForm, setCourseForm] = useState({ courseCode: '', courseTitle: '', creditHours: '3' });

  // Offering form
  const [editOfferingId, setEditOfferingId] = useState(null);
  const [offeringForm, setOfferingForm] = useState({ courseId: '', semesterId: '', sectionId: '', offeringCode: '' });

  // Selected offering for instructor assignment + enrollments
  const [selectedOffering, setSelectedOffering] = useState(null);
  const [enrollments, setEnrollments] = useState([]);
  const [assignInstructorId, setAssignInstructorId] = useState('');
  const [assignIsPrimary, setAssignIsPrimary] = useState(true);
  const [enrollStudentId, setEnrollStudentId] = useState('');

  const loadAll = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [c, off, sem, sec, inst, stu] = await Promise.all([
        getCourses(),
        getCourseOfferings(),
        getSemesters(),
        getSections(),
        getInstructors({ isActive: true }),
        getStudents({ isActive: true }),
      ]);
      setCourses(c);
      setOfferings(off);
      setSemesters(sem);
      setSections(sec);
      setInstructors(inst);
      setStudents(stu);
      setSelectedOffering((prev) => (prev ? off.find((o) => o.courseOfferingId === prev.courseOfferingId) ?? null : null));
    } catch (err) {
      setError(err.message || 'Unable to load courses and offerings.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  useEffect(() => {
    if (!selectedOffering?.courseOfferingId) return undefined;
    const frame = window.requestAnimationFrame(() => {
      offeringDetailRef.current?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    });
    return () => window.cancelAnimationFrame(frame);
  }, [selectedOffering?.courseOfferingId]);

  async function openOfferingDetails(offering) {
    setSelectedOffering(offering);
    setError('');
    try {
      const list = await getOfferingEnrollments(offering.courseOfferingId);
      setEnrollments(list);
    } catch (err) {
      setError(err.message || 'Unable to load offering enrollments.');
    }
  }

  async function handleCourseSubmit(e) {
    e.preventDefault();
    setError('');
    try {
      const payload = {
        courseCode: courseForm.courseCode,
        courseTitle: courseForm.courseTitle,
        creditHours: Number(courseForm.creditHours),
      };
      let createdCourseId = null;
      if (editCourseId) {
        await updateCourse(editCourseId, payload);
        showNotification('success', 'Course updated.');
      } else {
        const created = await createCourse(payload);
        createdCourseId = created?.courseId ?? null;
        showNotification('success', 'Course created.');
      }
      setEditCourseId(null);
      setCourseForm({ courseCode: '', courseTitle: '', creditHours: '3' });
      setModalOpen(false);
      if (createdCourseId) highlightRows([createdCourseId]);
      await loadAll();
    } catch (err) {
      setError(err.errors?.join(' ') || err.message);
    }
  }

  async function handleOfferingSubmit(e) {
    e.preventDefault();
    setError('');
    try {
      const payload = {
        courseId: Number(offeringForm.courseId),
        semesterId: Number(offeringForm.semesterId),
        sectionId: Number(offeringForm.sectionId),
        offeringCode: offeringForm.offeringCode,
      };
      let createdOfferingId = null;
      if (editOfferingId) {
        await updateCourseOffering(editOfferingId, payload);
        showNotification('success', 'Course offering updated.');
      } else {
        const created = await createCourseOffering(payload);
        createdOfferingId = created?.courseOfferingId ?? null;
        showNotification('success', 'Course offering created.');
      }
      setEditOfferingId(null);
      setOfferingForm({ courseId: '', semesterId: '', sectionId: '', offeringCode: '' });
      setModalOpen(false);
      if (createdOfferingId) highlightRows([createdOfferingId]);
      await loadAll();
    } catch (err) {
      setError(err.errors?.join(' ') || err.message);
    }
  }

  async function handleAssignInstructor(e) {
    e.preventDefault();
    if (!selectedOffering || !assignInstructorId) return;
    setError('');
    try {
      await assignOfferingInstructor(selectedOffering.courseOfferingId, {
        instructorId: Number(assignInstructorId),
        isPrimary: assignIsPrimary,
      });
      setAssignInstructorId('');
      showNotification('success', 'Instructor assigned.');
      await loadAll();
    } catch (err) {
      setError(err.message);
    }
  }

  async function handleEnrollSingle(e) {
    e.preventDefault();
    if (!selectedOffering || !enrollStudentId) return;
    setError('');
    try {
      const list = await enrollStudent(selectedOffering.courseOfferingId, Number(enrollStudentId));
      setEnrollments(list);
      setEnrollStudentId('');
      showNotification('success', 'Student enrolled.');
      await loadAll();
    } catch (err) {
      setError(err.message);
    }
  }

  async function handleEnrollSection() {
    if (!selectedOffering) return;
    setError('');
    try {
      const list = await enrollSectionStudents(selectedOffering.courseOfferingId);
      setEnrollments(list);
      showNotification('success', 'Enrolled all eligible section students.');
      await loadAll();
    } catch (err) {
      setError(err.message);
    }
  }

  function openCreateModal() {
    setError('');
    setEditCourseId(null);
    setCourseForm({ courseCode: '', courseTitle: '', creditHours: '3' });
    setEditOfferingId(null);
    setOfferingForm({ courseId: '', semesterId: '', sectionId: '', offeringCode: '' });
    setModalOpen(true);
  }

  function closeModal() {
    setError('');
    setEditCourseId(null);
    setCourseForm({ courseCode: '', courseTitle: '', creditHours: '3' });
    setEditOfferingId(null);
    setOfferingForm({ courseId: '', semesterId: '', sectionId: '', offeringCode: '' });
    setModalOpen(false);
  }

  function switchTab(nextTab) {
    closeModal();
    setTab(nextTab);
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Courses, Offerings & Enrollments"
        subtitle="Manage department courses, create course offerings, assign instructors, and enroll students."
        action={(
          <Button onClick={openCreateModal}>
            {tab === 'courses' ? 'Register Course' : 'Create Course Offering'}
          </Button>
        )}
      />

      {!modalOpen && error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <div style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap' }}>
        <Button variant={tab === 'offerings' ? 'primary' : 'secondary'} onClick={() => switchTab('offerings')}>
          Course Offerings ({offerings.length})
        </Button>
        <Button variant={tab === 'courses' ? 'primary' : 'secondary'} onClick={() => switchTab('courses')}>
          Courses Catalog ({courses.length})
        </Button>
      </div>

      {loading ? (
        <LoadingSpinner label="Loading courses and offerings..." />
      ) : tab === 'courses' ? (
        <>
          <Modal
            isOpen={modalOpen}
            title={editCourseId ? `Edit Course #${editCourseId}` : 'Register Course'}
            onClose={closeModal}
          >
            {error && (
              <div style={{ marginBottom: '1rem' }}>
                <AlertBanner type="error" message={error} onClose={() => setError('')} />
              </div>
            )}
            <form onSubmit={handleCourseSubmit}>
              <div className="grid-cards">
                <FormField id="courseCode" label="Course Code" value={courseForm.courseCode} onChange={(e) => setCourseForm((p) => ({ ...p, courseCode: e.target.value }))} placeholder="e.g. SEng3012" required />
                <FormField id="courseTitle" label="Course Title" value={courseForm.courseTitle} onChange={(e) => setCourseForm((p) => ({ ...p, courseTitle: e.target.value }))} placeholder="e.g. Event-Driven Programming" required />
                <FormField id="creditHours" label="Credit Hours (> 0)" type="number" value={courseForm.creditHours} onChange={(e) => setCourseForm((p) => ({ ...p, creditHours: e.target.value }))} required />
              </div>
              <div style={{ display: 'flex', gap: '0.6rem' }}>
                <Button type="submit">{editCourseId ? 'Save Course' : 'Create Course'}</Button>
                <Button variant="secondary" onClick={closeModal}>
                  Cancel
                </Button>
              </div>
            </form>
          </Modal>

          <div className="card" ref={tableRef}>
            <DataTable
              keyField="courseId"
              emptyMessage="No courses registered yet."
              highlightedIds={highlightedIds}
              columns={[
                { key: 'courseCode', header: 'Code' },
                { key: 'courseTitle', header: 'Title' },
                { key: 'creditHours', header: 'Credits' },
                { key: 'offeringCount', header: 'Offerings' },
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
                            setEditCourseId(r.courseId);
                            setCourseForm({ courseCode: r.courseCode, courseTitle: r.courseTitle, creditHours: String(r.creditHours) });
                            setModalOpen(true);
                          },
                        },
                        {
                          key: 'toggle',
                          label: r.isActive ? 'Deactivate' : 'Activate',
                          tone: r.isActive ? 'danger' : 'default',
                          onClick: async () => {
                            await toggleCourseActive(r.courseId, !r.isActive);
                            await loadAll();
                          },
                        },
                      ]}
                    />
                  ),
                },
              ]}
              rows={courses}
            />
          </div>
        </>
      ) : (
        <>
          <Modal
            isOpen={modalOpen}
            title={editOfferingId ? `Edit Course Offering #${editOfferingId}` : 'Create Course Offering'}
            onClose={closeModal}
          >
            {error && (
              <div style={{ marginBottom: '1rem' }}>
                <AlertBanner type="error" message={error} onClose={() => setError('')} />
              </div>
            )}
            <form onSubmit={handleOfferingSubmit}>
              <div className="grid-cards">
                <div className="form-field">
                  <label htmlFor="offCourse">Course *</label>
                  <select id="offCourse" value={offeringForm.courseId} onChange={(e) => setOfferingForm((p) => ({ ...p, courseId: e.target.value }))} required>
                    <option value="">Select Course...</option>
                    {courses.filter((c) => c.isActive || String(c.courseId) === offeringForm.courseId).map((c) => (
                      <option key={c.courseId} value={c.courseId}>{c.courseCode} — {c.courseTitle}</option>
                    ))}
                  </select>
                </div>
                <div className="form-field">
                  <label htmlFor="offSemester">Semester *</label>
                  <select id="offSemester" value={offeringForm.semesterId} onChange={(e) => setOfferingForm((p) => ({ ...p, semesterId: e.target.value }))} required>
                    <option value="">Select Semester...</option>
                    {semesters.filter((s) => s.isActive || String(s.semesterId) === offeringForm.semesterId).map((s) => (
                      <option key={s.semesterId} value={s.semesterId}>{s.academicYearName} — {s.semesterName}</option>
                    ))}
                  </select>
                </div>
                <div className="form-field">
                  <label htmlFor="offSection">Section *</label>
                  <select id="offSection" value={offeringForm.sectionId} onChange={(e) => setOfferingForm((p) => ({ ...p, sectionId: e.target.value }))} required>
                    <option value="">Select Section...</option>
                    {sections.filter((s) => s.isActive || String(s.sectionId) === offeringForm.sectionId).map((s) => (
                      <option key={s.sectionId} value={s.sectionId}>{s.batchName} — {s.sectionName}</option>
                    ))}
                  </select>
                </div>
                <FormField id="offeringCode" label="Offering Code" value={offeringForm.offeringCode} onChange={(e) => setOfferingForm((p) => ({ ...p, offeringCode: e.target.value }))} placeholder="e.g. SENG3012-A" required />
              </div>
              <div style={{ display: 'flex', gap: '0.6rem' }}>
                <Button type="submit">{editOfferingId ? 'Save Offering' : 'Create Offering'}</Button>
                <Button variant="secondary" onClick={closeModal}>
                  Cancel
                </Button>
              </div>
            </form>
          </Modal>

          <div className="card" ref={tableRef}>
            <DataTable
              keyField="courseOfferingId"
              emptyMessage="No course offerings created yet."
              highlightedIds={highlightedIds}
              columns={[
                { key: 'offeringCode', header: 'Offering Code' },
                { key: 'course', header: 'Course', render: (r) => `${r.courseCode} — ${r.courseTitle}` },
                { key: 'semesterName', header: 'Semester' },
                { key: 'section', header: 'Batch / Section', render: (r) => `${r.batchName} (${r.sectionName})` },
                {
                  key: 'instructors',
                  header: 'Instructors',
                  render: (r) =>
                    r.instructors?.length
                      ? r.instructors.map((i) => `${i.fullName}${i.isPrimary ? ' (Primary)' : ''}`).join(', ')
                      : 'Unassigned',
                },
                { key: 'enrollmentCount', header: 'Enrolled' },
                {
                  key: 'actions',
                  header: 'Actions',
                  render: (r) => (
                    <ActionMenu
                      items={[
                        {
                          key: 'assign',
                          label: 'Assign & Enroll',
                          tone: 'primary',
                          onClick: () => openOfferingDetails(r),
                        },
                        {
                          key: 'edit',
                          label: 'Edit',
                          onClick: () => {
                            setError('');
                            setEditOfferingId(r.courseOfferingId);
                            setOfferingForm({
                              courseId: String(r.courseId),
                              semesterId: String(r.semesterId),
                              sectionId: String(r.sectionId),
                              offeringCode: r.offeringCode,
                            });
                            setModalOpen(true);
                          },
                        },
                        {
                          key: 'toggle',
                          label: r.isActive ? 'Deactivate' : 'Activate',
                          tone: r.isActive ? 'danger' : 'default',
                          onClick: async () => {
                            await toggleCourseOfferingActive(r.courseOfferingId, !r.isActive);
                            await loadAll();
                          },
                        },
                      ]}
                    />
                  ),
                },
              ]}
              rows={offerings}
            />
          </div>

          {selectedOffering && (
            <div className="card" ref={offeringDetailRef}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1rem' }}>
                <h2 style={{ margin: 0, fontSize: '1.08rem' }}>
                  Manage {selectedOffering.offeringCode} ({selectedOffering.courseCode} — {selectedOffering.sectionName})
                </h2>
                <Button variant="secondary" onClick={() => setSelectedOffering(null)}>Close</Button>
              </div>

              <div className="grid-cards" style={{ marginBottom: '1.25rem' }}>
                <div style={{ border: '1px solid var(--border-color)', borderRadius: 'var(--radius-sm)', padding: '1rem' }}>
                  <h3 style={{ marginTop: 0, fontSize: '0.96rem' }}>Assigned Instructors</h3>
                  <ul style={{ paddingLeft: '1.1rem', marginTop: 0 }}>
                    {(selectedOffering.instructors ?? []).length === 0 ? (
                      <li style={{ color: 'var(--text-secondary)' }}>None assigned yet.</li>
                    ) : (
                      selectedOffering.instructors.map((i) => (
                        <li key={i.instructorId} style={{ marginBottom: '0.35rem' }}>
                          {i.fullName} ({i.employeeNumber}) {i.isPrimary && <span className="badge">Primary</span>}{' '}
                          <button
                            type="button"
                            onClick={async () => { await removeOfferingInstructor(selectedOffering.courseOfferingId, i.instructorId); await loadAll(); }}
                            style={{ marginLeft: '0.4rem', border: 'none', background: 'transparent', color: 'var(--danger)', cursor: 'pointer', fontWeight: 600 }}
                          >
                            Remove
                          </button>
                        </li>
                      ))
                    )}
                  </ul>
                  <form onSubmit={handleAssignInstructor} style={{ display: 'flex', flexDirection: 'column', gap: '0.6rem' }}>
                    <select value={assignInstructorId} onChange={(e) => setAssignInstructorId(e.target.value)} required style={{ padding: '0.45rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }}>
                      <option value="">Select Instructor...</option>
                      {instructors.map((i) => (
                        <option key={i.instructorId} value={i.instructorId}>{i.firstName} {i.lastName} ({i.employeeNumber})</option>
                      ))}
                    </select>
                    <label style={{ display: 'inline-flex', alignItems: 'center', gap: '0.4rem', fontSize: '0.86rem' }}>
                      <input type="checkbox" checked={assignIsPrimary} onChange={(e) => setAssignIsPrimary(e.target.checked)} />
                      Primary Instructor
                    </label>
                    <Button type="submit">Assign Instructor</Button>
                  </form>
                </div>

                <div style={{ border: '1px solid var(--border-color)', borderRadius: 'var(--radius-sm)', padding: '1rem' }}>
                  <h3 style={{ marginTop: 0, fontSize: '0.96rem' }}>Enroll Students</h3>
                  <div style={{ marginBottom: '0.75rem' }}>
                    <Button variant="secondary" onClick={handleEnrollSection}>
                      Enroll All Active Students in {selectedOffering.sectionName}
                    </Button>
                  </div>
                  <form onSubmit={handleEnrollSingle} style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                    <select value={enrollStudentId} onChange={(e) => setEnrollStudentId(e.target.value)} required style={{ padding: '0.45rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)', flex: 1 }}>
                      <option value="">Select Student...</option>
                      {students.map((s) => (
                        <option key={s.studentId} value={s.studentId}>{s.studentNumber} — {s.firstName} {s.lastName} ({s.sectionName})</option>
                      ))}
                    </select>
                    <Button type="submit">Enroll</Button>
                  </form>
                </div>
              </div>

              <h3 style={{ marginTop: 0, fontSize: '0.98rem' }}>Enrolled Students ({enrollments.length})</h3>
              <DataTable
                keyField="enrollmentId"
                emptyMessage="No students enrolled in this course offering yet."
                columns={[
                  { key: 'studentNumber', header: 'Student ID' },
                  { key: 'studentFullName', header: 'Name' },
                  { key: 'sectionName', header: 'Section' },
                  {
                    key: 'enrollmentStatus',
                    header: 'Status',
                    render: (r) => (
                      <select
                        value={r.enrollmentStatus}
                        onChange={async (e) => {
                          await updateEnrollmentStatus(selectedOffering.courseOfferingId, r.enrollmentId, e.target.value);
                          await openOfferingDetails(selectedOffering);
                        }}
                        style={{ padding: '0.3rem 0.45rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }}
                      >
                        <option value="Enrolled">Enrolled</option>
                        <option value="Dropped">Dropped</option>
                        <option value="Completed">Completed</option>
                      </select>
                    ),
                  },
                ]}
                rows={enrollments}
              />
            </div>
          )}
        </>
      )}
    </section>
  );
}

