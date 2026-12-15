import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import ActionMenu from '../../../components/common/ActionMenu';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { getCourseDetail, getMyCourses } from '../services/instructorService';
import { getRateColor, getStandingBadge } from '../utils/instructorUi';

function formatCount(count, singular, plural = `${singular}s`) {
  return `${count} ${count === 1 ? singular : plural}`;
}

function enrollmentBadgeStyle(status) {
  if (status === 'Enrolled') {
    return { background: 'var(--success-bg)', color: 'var(--success)' };
  }
  if (status === 'Dropped') {
    return { background: 'var(--danger-bg)', color: 'var(--danger)' };
  }
  return { background: '#e8f1ff', color: '#1d4ed8' };
}

export default function InstructorCoursesPage() {
  const navigate = useNavigate();
  const [courses, setCourses] = useState([]);
  const [allSemesters, setAllSemesters] = useState([]);
  const [selectedDetail, setSelectedDetail] = useState(null);
  const [initialLoading, setInitialLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [detailLoading, setDetailLoading] = useState(false);
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [semesterId, setSemesterId] = useState('');
  const [statusFilter, setStatusFilter] = useState('true');
  const [rosterSearch, setRosterSearch] = useState('');

  const requestSeqRef = useRef(0);
  const detailSeqRef = useRef(0);
  const hasLoadedRef = useRef(false);

  useEffect(() => {
    const trimmed = search.trim();
    if (!trimmed) {
      setDebouncedSearch('');
      return undefined;
    }
    const timer = window.setTimeout(() => setDebouncedSearch(trimmed), 250);
    return () => window.clearTimeout(timer);
  }, [search]);

  const loadCourses = useCallback(async () => {
    const reqId = ++requestSeqRef.current;
    if (!hasLoadedRef.current) {
      setInitialLoading(true);
    } else {
      setRefreshing(true);
    }
    setError('');

    try {
      const data = await getMyCourses({
        semesterId: semesterId || undefined,
        search: debouncedSearch || undefined,
        isActive: statusFilter === '' ? undefined : statusFilter === 'true',
      });
      if (reqId !== requestSeqRef.current) return;

      hasLoadedRef.current = true;
      setCourses(data);
      setAllSemesters((prev) => {
        const map = new Map(prev.map((s) => [s.semesterId, s]));
        data.forEach((c) => {
          if (c.semesterId && c.semesterName) {
            map.set(c.semesterId, { semesterId: c.semesterId, semesterName: c.semesterName });
          }
        });
        return Array.from(map.values());
      });
    } catch (err) {
      if (reqId !== requestSeqRef.current) return;
      setError(err.message || 'Unable to load your assigned courses.');
    } finally {
      if (reqId === requestSeqRef.current) {
        setInitialLoading(false);
        setRefreshing(false);
      }
    }
  }, [semesterId, debouncedSearch, statusFilter]);

  useEffect(() => {
    loadCourses();
  }, [loadCourses]);

  const closeDetail = useCallback(() => {
    detailSeqRef.current += 1;
    setDetailLoading(false);
    setSelectedDetail(null);
    setRosterSearch('');
  }, []);

  useEffect(() => {
    if (!selectedDetail && !detailLoading) return undefined;
    function handleKeyDown(event) {
      if (event.key === 'Escape') {
        closeDetail();
      }
    }
    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [selectedDetail, detailLoading, closeDetail]);

  async function openDetail(courseOfferingId) {
    const reqId = ++detailSeqRef.current;
    setDetailLoading(true);
    setSelectedDetail(null);
    setError('');
    setRosterSearch('');
    try {
      const detail = await getCourseDetail(courseOfferingId);
      if (reqId !== detailSeqRef.current) return;
      setSelectedDetail(detail);
    } catch (err) {
      if (reqId !== detailSeqRef.current) return;
      setError(err.message || 'Unable to load course details.');
    } finally {
      if (reqId === detailSeqRef.current) {
        setDetailLoading(false);
      }
    }
  }

  function resetFilters() {
    setSearch('');
    setDebouncedSearch('');
    setSemesterId('');
    setStatusFilter('true');
    closeDetail();
  }

  const hasCustomFilters = Boolean(search.trim() || semesterId || statusFilter !== 'true');

  const filteredRoster = useMemo(() => {
    if (!selectedDetail?.enrolledStudents) return [];
    const term = rosterSearch.trim().toLowerCase();
    if (!term) return selectedDetail.enrolledStudents;
    return selectedDetail.enrolledStudents.filter(
      (s) =>
        s.studentNumber.toLowerCase().includes(term) ||
        s.studentFullName.toLowerCase().includes(term),
    );
  }, [selectedDetail, rosterSearch]);

  const modalOpen = detailLoading || Boolean(selectedDetail);

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="My Courses"
        subtitle="View course offerings assigned to you, schedules, and enrolled student rosters."
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <div className="card">
        <div className="filter-bar" style={{ marginBottom: '1rem' }}>
          <input
            type="search"
            className="field-input"
            style={{ flex: '1 1 240px', maxWidth: '320px' }}
            placeholder="Search by course code, title, or section..."
            aria-label="Search courses by code, title, or section"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
          <select
            className="field-input"
            style={{ flex: '0 1 210px', minWidth: '170px' }}
            value={semesterId}
            onChange={(e) => {
              setSemesterId(e.target.value);
              closeDetail();
            }}
            aria-label="Filter by semester"
          >
            <option value="">All Semesters</option>
            {allSemesters.map((s) => (
              <option key={s.semesterId} value={s.semesterId}>
                {s.semesterName}
              </option>
            ))}
          </select>
          <select
            className="field-input"
            style={{ flex: '0 1 180px', minWidth: '160px' }}
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value);
              closeDetail();
            }}
            aria-label="Filter by status"
          >
            <option value="true">Active Offerings</option>
            <option value="">All Offerings</option>
            <option value="false">Inactive</option>
          </select>

          {hasCustomFilters && (
            <Button variant="secondary" onClick={resetFilters}>
              Reset Filters
            </Button>
          )}

          <span style={{ marginLeft: 'auto', fontSize: '0.84rem', color: 'var(--text-secondary)', whiteSpace: 'nowrap' }}>
            {refreshing ? 'Updating...' : formatCount(courses.length, 'offering')}
          </span>
        </div>

        {initialLoading ? (
          <LoadingSpinner label="Loading assigned courses..." />
        ) : courses.length === 0 ? (
          <div style={{ textAlign: 'center', padding: '1.75rem 1rem', color: 'var(--text-secondary)' }}>
            <p style={{ margin: '0 0 0.75rem' }}>
              {hasCustomFilters
                ? 'No course offerings match your current filters.'
                : 'No course offerings are currently assigned to your instructor account.'}
            </p>
            {hasCustomFilters && (
              <Button variant="secondary" onClick={resetFilters}>
                Reset Filters
              </Button>
            )}
          </div>
        ) : (
          <DataTable
            keyField="courseOfferingId"
            columns={[
              {
                key: 'courseCode',
                header: 'Course',
                render: (row) => (
                  <div>
                    <strong>{row.courseCode}</strong> — {row.courseTitle}
                    <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>
                      {row.offeringCode} • {row.creditHours} Cr. Hrs
                    </div>
                  </div>
                ),
              },
              {
                key: 'sectionName',
                header: 'Batch & Section',
                render: (row) => `${row.batchName} / ${row.sectionName}`,
              },
              { key: 'semesterName', header: 'Semester' },
              {
                key: 'isPrimary',
                header: 'Role',
                render: (row) => (
                  <span
                    className="badge"
                    style={{
                      background: row.isPrimary ? '#e8f1ff' : '#f1f5f9',
                      color: row.isPrimary ? '#1d4ed8' : '#475569',
                    }}
                  >
                    {row.isPrimary ? 'Primary' : 'Co-Instructor'}
                  </span>
                ),
              },
              {
                key: 'isActive',
                header: 'Status',
                render: (row) => (
                  <span
                    className="badge"
                    style={{
                      background: row.isActive ? 'var(--success-bg)' : '#f1f5f9',
                      color: row.isActive ? 'var(--success)' : '#475569',
                    }}
                  >
                    {row.isActive ? 'Active' : 'Inactive'}
                  </span>
                ),
              },
              {
                key: 'enrolledStudentCount',
                header: 'Roster & Schedules',
                render: (row) => (
                  <span>
                    {formatCount(row.enrolledStudentCount, 'student')} •{' '}
                    {formatCount(row.scheduleCount, 'schedule')}
                  </span>
                ),
              },
              {
                key: 'attendanceRatePercent',
                header: 'Attendance',
                render: (row) =>
                  row.totalSessions === 0 ? (
                    <span className="badge" style={{ background: '#f1f5f9', color: '#475569' }}>
                      No sessions
                    </span>
                  ) : (
                    <div className="rate-cell">
                      <div className="rate-bar">
                        <div
                          className="rate-bar-fill"
                          style={{
                            width: `${Math.min(100, Math.max(0, row.attendanceRatePercent))}%`,
                            background: getRateColor(row.attendanceRatePercent),
                          }}
                        />
                      </div>
                      <span style={{ fontSize: '0.82rem', fontWeight: 600, whiteSpace: 'nowrap' }}>
                        {row.attendanceRatePercent}% ({row.completedSessions}/{row.totalSessions})
                      </span>
                    </div>
                  ),
              },
              {
                key: 'actions',
                header: 'Actions',
                render: (row) => (
                  <ActionMenu
                    items={[
                      {
                        key: 'roster',
                        label: 'View Roster',
                        onClick: () => openDetail(row.courseOfferingId),
                      },
                      {
                        key: 'schedules',
                        label: 'Manage Schedules',
                        onClick: () => navigate(`/instructor/classes?offeringId=${row.courseOfferingId}`),
                      },
                      row.isActive
                        ? {
                            key: 'attendance',
                            label: 'Take Attendance',
                            tone: 'primary',
                            onClick: () => navigate(`/instructor/attendance?offeringId=${row.courseOfferingId}`),
                          }
                        : null,
                    ]}
                  />
                ),
              },
            ]}
            rows={courses}
          />
        )}
      </div>

      {modalOpen && (
        <div
          className="modal-backdrop"
          role="dialog"
          aria-modal="true"
          aria-label="Course Offering Details and Roster"
          onClick={(event) => {
            if (event.target === event.currentTarget) closeDetail();
          }}
        >
          <div className="modal-card modal-wide">
            {detailLoading ? (
              <LoadingSpinner label="Loading course offering roster..." />
            ) : (
              selectedDetail && (
                <>
                  <div
                    style={{
                      display: 'flex',
                      justifyContent: 'space-between',
                      alignItems: 'flex-start',
                      flexWrap: 'wrap',
                      gap: '0.75rem',
                    }}
                  >
                    <div>
                      <div style={{ display: 'flex', alignItems: 'center', gap: '0.55rem', flexWrap: 'wrap' }}>
                        <h2 style={{ margin: 0, fontSize: '1.15rem' }}>
                          {selectedDetail.course.courseCode}: {selectedDetail.course.courseTitle} ({selectedDetail.course.offeringCode})
                        </h2>
                        <span
                          className="badge"
                          style={{
                            background: selectedDetail.course.isActive ? 'var(--success-bg)' : '#f1f5f9',
                            color: selectedDetail.course.isActive ? 'var(--success)' : '#475569',
                          }}
                        >
                          {selectedDetail.course.isActive ? 'Active' : 'Inactive'}
                        </span>
                      </div>
                      <p style={{ margin: '0.25rem 0 0', fontSize: '0.88rem', color: 'var(--text-secondary)' }}>
                        {selectedDetail.course.departmentName} • {selectedDetail.course.semesterName} •{' '}
                        {selectedDetail.course.batchName} / {selectedDetail.course.sectionName}
                      </p>
                    </div>
                    <Button variant="secondary" onClick={closeDetail}>
                      Close
                    </Button>
                  </div>

                  <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                    {selectedDetail.course.isActive && (
                      <>
                        <Link to={`/instructor/classes?offeringId=${selectedDetail.course.courseOfferingId}`}>
                          <Button variant="secondary">Manage Schedules</Button>
                        </Link>
                        <Link to={`/instructor/attendance?offeringId=${selectedDetail.course.courseOfferingId}`}>
                          <Button>Take Attendance</Button>
                        </Link>
                      </>
                    )}
                    <Link to={`/instructor/students?offeringId=${selectedDetail.course.courseOfferingId}`}>
                      <Button variant="secondary">View in My Students</Button>
                    </Link>
                    <Link to={`/instructor/reports?offeringId=${selectedDetail.course.courseOfferingId}`}>
                      <Button variant="secondary">Course Report</Button>
                    </Link>
                  </div>

                  <div
                    style={{
                      display: 'grid',
                      gridTemplateColumns: 'repeat(auto-fit, minmax(260px, 1fr))',
                      gap: '1rem',
                    }}
                  >
                    <div
                      style={{
                        background: '#f8fafc',
                        padding: '0.85rem',
                        borderRadius: 'var(--radius-sm)',
                        border: '1px solid var(--border-color)',
                      }}
                    >
                      <strong style={{ fontSize: '0.9rem' }}>Assigned Instructors</strong>
                      <ul style={{ margin: '0.45rem 0 0', paddingLeft: '1.1rem', fontSize: '0.86rem' }}>
                        {selectedDetail.instructors.map((inst) => (
                          <li key={inst.instructorId}>
                            {inst.fullName} ({inst.employeeNumber}) — {inst.isPrimary ? 'Primary' : 'Co-Instructor'}
                          </li>
                        ))}
                      </ul>
                    </div>

                    <div
                      style={{
                        background: '#f8fafc',
                        padding: '0.85rem',
                        borderRadius: 'var(--radius-sm)',
                        border: '1px solid var(--border-color)',
                      }}
                    >
                      <strong style={{ fontSize: '0.9rem' }}>Weekly Class Schedules</strong>
                      {selectedDetail.schedules.length === 0 ? (
                        <p style={{ margin: '0.45rem 0 0', fontSize: '0.84rem', color: 'var(--text-secondary)' }}>
                          No schedules added yet.{' '}
                          {selectedDetail.course.isActive && (
                            <Link
                              to={`/instructor/classes?offeringId=${selectedDetail.course.courseOfferingId}`}
                              style={{ color: 'var(--nav-active)', fontWeight: 600 }}
                            >
                              Add a schedule →
                            </Link>
                          )}
                        </p>
                      ) : (
                        <ul style={{ margin: '0.45rem 0 0', paddingLeft: '1.1rem', fontSize: '0.86rem' }}>
                          {selectedDetail.schedules.map((sch) => (
                            <li key={sch.scheduleId}>
                              {sch.dayName}: {sch.startTime.slice(0, 5)}–{sch.endTime.slice(0, 5)}
                              {sch.room ? ` (${sch.room})` : ''}
                              {!sch.isActive ? ' [Inactive]' : ''}
                            </li>
                          ))}
                        </ul>
                      )}
                    </div>
                  </div>

                  <div>
                    <div
                      style={{
                        display: 'flex',
                        justifyContent: 'space-between',
                        alignItems: 'center',
                        flexWrap: 'wrap',
                        gap: '0.5rem',
                        marginBottom: '0.65rem',
                      }}
                    >
                      <h3 style={{ margin: 0, fontSize: '1rem' }}>
                        Enrolled Students ({filteredRoster.length} of {selectedDetail.enrolledStudents.length})
                      </h3>
                      <input
                        type="search"
                        className="field-input"
                        style={{ maxWidth: '260px' }}
                        placeholder="Filter roster by ID or name..."
                        aria-label="Filter enrolled students by ID or name"
                        value={rosterSearch}
                        onChange={(e) => setRosterSearch(e.target.value)}
                      />
                    </div>
                    <DataTable
                      keyField="enrollmentId"
                      emptyMessage={
                        selectedDetail.enrolledStudents.length === 0
                          ? 'No students are enrolled in this course offering yet.'
                          : 'No students match your roster filter.'
                      }
                      columns={[
                        { key: 'studentNumber', header: 'Student ID' },
                        { key: 'studentFullName', header: 'Student Name' },
                        {
                          key: 'enrollmentStatus',
                          header: 'Status',
                          render: (r) => (
                            <span className="badge" style={enrollmentBadgeStyle(r.enrollmentStatus)}>
                              {r.enrollmentStatus}
                            </span>
                          ),
                        },
                        {
                          key: 'stats',
                          header: 'P / A / L',
                          render: (r) => `${r.presentCount} / ${r.absentCount} / ${r.lateCount}`,
                        },
                        {
                          key: 'attendanceRatePercent',
                          header: 'Attendance Rate',
                          render: (r) => {
                            const standing = getStandingBadge(r.attendanceRatePercent, r.totalMarkedSessions);
                            return (
                              <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
                                <strong>{r.attendanceRatePercent}%</strong>
                                <span className="badge" style={{ background: standing.background, color: standing.color }}>
                                  {standing.label}
                                </span>
                              </div>
                            );
                          },
                        },
                      ]}
                      rows={filteredRoster}
                    />
                  </div>
                </>
              )
            )}
          </div>
        </div>
      )}
    </section>
  );
}
