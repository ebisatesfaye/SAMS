import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { getCourseDetail, getMyCourses } from '../services/instructorService';

export default function InstructorCoursesPage() {
  const [courses, setCourses] = useState([]);
  const [selectedDetail, setSelectedDetail] = useState(null);
  const [loading, setLoading] = useState(true);
  const [detailLoading, setDetailLoading] = useState(false);
  const [error, setError] = useState('');
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('true');

  const loadCourses = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await getMyCourses({
        search: search.trim() || undefined,
        isActive: statusFilter === '' ? undefined : statusFilter === 'true',
      });
      setCourses(data);
    } catch (err) {
      setError(err.message || 'Unable to load your assigned courses.');
    } finally {
      setLoading(false);
    }
  }, [search, statusFilter]);

  useEffect(() => {
    loadCourses();
  }, [loadCourses]);

  async function openDetail(courseOfferingId) {
    setDetailLoading(true);
    setError('');
    try {
      const detail = await getCourseDetail(courseOfferingId);
      setSelectedDetail(detail);
    } catch (err) {
      setError(err.message || 'Unable to load course details.');
    } finally {
      setDetailLoading(false);
    }
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="My Courses"
        subtitle="View course offerings assigned to you, schedules, and enrolled student rosters."
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <div className="card">
        <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', marginBottom: '1rem' }}>
          <input
            type="search"
            className="field-input"
            style={{ maxWidth: '300px' }}
            placeholder="Search by course code, title, or section..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
          <select
            className="field-input"
            style={{ maxWidth: '180px' }}
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
          >
            <option value="true">Active Offerings</option>
            <option value="">All Offerings</option>
            <option value="false">Inactive</option>
          </select>
        </div>

        {loading ? (
          <LoadingSpinner label="Loading assigned courses..." />
        ) : (
          <DataTable
            keyField="courseOfferingId"
            emptyMessage="No course offerings are currently assigned to your instructor account."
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
                  <span className="badge" style={{ background: row.isPrimary ? '#e8f1ff' : '#f1f5f9', color: row.isPrimary ? '#1d4ed8' : '#475569' }}>
                    {row.isPrimary ? 'Primary' : 'Co-Instructor'}
                  </span>
                ),
              },
              {
                key: 'enrolledStudentCount',
                header: 'Students / Classes',
                render: (row) => `${row.enrolledStudentCount} students • ${row.scheduleCount} schedules`,
              },
              {
                key: 'attendanceRatePercent',
                header: 'Attendance',
                render: (row) => `${row.attendanceRatePercent}% (${row.totalSessions} sessions)`,
              },
              {
                key: 'actions',
                header: 'Actions',
                render: (row) => (
                  <div style={{ display: 'flex', gap: '0.45rem', flexWrap: 'wrap' }}>
                    <Button variant="secondary" onClick={() => openDetail(row.courseOfferingId)}>
                      View Roster
                    </Button>
                    <Link to={`/instructor/attendance?offeringId=${row.courseOfferingId}`}>
                      <Button>Attendance</Button>
                    </Link>
                  </div>
                ),
              },
            ]}
            rows={courses}
          />
        )}
      </div>

      {detailLoading && <LoadingSpinner label="Loading course offering roster..." />}

      {selectedDetail && !detailLoading && (
        <div className="card" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem' }}>
            <div>
              <h2 style={{ margin: 0, fontSize: '1.15rem' }}>
                {selectedDetail.course.courseCode}: {selectedDetail.course.courseTitle} ({selectedDetail.course.offeringCode})
              </h2>
              <p style={{ margin: '0.2rem 0 0', fontSize: '0.88rem', color: 'var(--text-secondary)' }}>
                {selectedDetail.course.departmentName} • {selectedDetail.course.semesterName} • {selectedDetail.course.batchName} / {selectedDetail.course.sectionName}
              </p>
            </div>
            <div style={{ display: 'flex', gap: '0.5rem' }}>
              <Link to={`/instructor/classes?offeringId=${selectedDetail.course.courseOfferingId}`}>
                <Button variant="secondary">Manage Schedules</Button>
              </Link>
              <Button variant="secondary" onClick={() => setSelectedDetail(null)}>Close Details</Button>
            </div>
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(260px, 1fr))', gap: '1rem' }}>
            <div style={{ background: '#f8fafc', padding: '0.85rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }}>
              <strong style={{ fontSize: '0.9rem' }}>Assigned Instructors</strong>
              <ul style={{ margin: '0.45rem 0 0', paddingLeft: '1.1rem', fontSize: '0.86rem' }}>
                {selectedDetail.instructors.map((inst) => (
                  <li key={inst.instructorId}>
                    {inst.fullName} ({inst.employeeNumber}) — {inst.isPrimary ? 'Primary' : 'Co-Instructor'}
                  </li>
                ))}
              </ul>
            </div>

            <div style={{ background: '#f8fafc', padding: '0.85rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }}>
              <strong style={{ fontSize: '0.9rem' }}>Weekly Class Schedules</strong>
              {selectedDetail.schedules.length === 0 ? (
                <p style={{ margin: '0.45rem 0 0', fontSize: '0.84rem', color: 'var(--text-secondary)' }}>
                  No schedules added yet. Add one under My Classes.
                </p>
              ) : (
                <ul style={{ margin: '0.45rem 0 0', paddingLeft: '1.1rem', fontSize: '0.86rem' }}>
                  {selectedDetail.schedules.map((sch) => (
                    <li key={sch.scheduleId}>
                      {sch.dayName}: {sch.startTime.slice(0, 5)}–{sch.endTime.slice(0, 5)}{sch.room ? ` (${sch.room})` : ''}
                      {!sch.IsActive && !sch.isActive ? ' [Inactive]' : ''}
                    </li>
                  ))}
                </ul>
              )}
            </div>
          </div>

          <div>
            <h3 style={{ margin: '0 0 0.65rem', fontSize: '1rem' }}>
              Enrolled Students ({selectedDetail.enrolledStudents.length})
            </h3>
            <DataTable
              keyField="enrollmentId"
              emptyMessage="No students are currently enrolled in this course offering."
              columns={[
                { key: 'studentNumber', header: 'Student ID' },
                { key: 'studentFullName', header: 'Student Name' },
                { key: 'enrollmentStatus', header: 'Status' },
                {
                  key: 'stats',
                  header: 'P / A / L',
                  render: (r) => `${r.presentCount} / ${r.absentCount} / ${r.lateCount}`,
                },
                {
                  key: 'attendanceRatePercent',
                  header: 'Attendance Rate',
                  render: (r) => `${r.attendanceRatePercent}%`,
                },
              ]}
              rows={selectedDetail.enrolledStudents}
            />
          </div>
        </div>
      )}
    </section>
  );
}

