import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import ActionMenu from '../../../components/common/ActionMenu';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import { NavIcon } from '../../../components/common/NavIcons';
import PageHeader from '../../../components/common/PageHeader';
import { getMyCourses, getMyStudents, getStudentAttendanceHistory } from '../services/instructorService';
import { getRateColor, getStandingBadge, statusBadgeStyle } from '../utils/instructorUi';

export default function InstructorStudentsPage() {
  const [searchParams] = useSearchParams();
  const initialOffering = searchParams.get('offeringId') || '';

  const [courses, setCourses] = useState([]);
  const [students, setStudents] = useState([]);
  const [courseOfferingId, setCourseOfferingId] = useState(initialOffering);
  const [enrollmentFilter, setEnrollmentFilter] = useState('');
  const [standingFilter, setStandingFilter] = useState('');
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [historyData, setHistoryData] = useState(null);
  const [historyLoading, setHistoryLoading] = useState(false);

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [c, st] = await Promise.all([
        getMyCourses({}),
        getMyStudents({
          courseOfferingId: courseOfferingId || undefined,
          search: search.trim() || undefined,
        }),
      ]);
      setCourses(c);
      setStudents(st);
    } catch (err) {
      setError(err.message || 'Unable to load enrolled students.');
    } finally {
      setLoading(false);
    }
  }, [courseOfferingId, search]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  async function openStudentHistory(enrollmentId) {
    setHistoryLoading(true);
    setError('');
    try {
      const detail = await getStudentAttendanceHistory(enrollmentId);
      setHistoryData(detail);
    } catch (err) {
      setError(err.message || 'Unable to load student attendance history.');
    } finally {
      setHistoryLoading(false);
    }
  }

  const filteredStudents = useMemo(() => {
    return students.filter((s) => {
      if (enrollmentFilter && s.enrollmentStatus !== enrollmentFilter) return false;
      if (standingFilter === 'at-risk') {
        return s.totalMarkedSessions > 0 && s.attendanceRatePercent < 75;
      }
      if (standingFilter === 'good') {
        return s.totalMarkedSessions > 0 && s.attendanceRatePercent >= 75;
      }
      return true;
    });
  }, [students, enrollmentFilter, standingFilter]);

  const summary = useMemo(() => {
    const marked = students.filter((s) => s.totalMarkedSessions > 0);
    const avgRate = marked.length > 0
      ? Math.round((marked.reduce((sum, s) => sum + Number(s.attendanceRatePercent || 0), 0) / marked.length) * 10) / 10
      : 0;
    const atRisk = marked.filter((s) => s.attendanceRatePercent < 75).length;
    return {
      total: students.length,
      avgRate,
      atRisk,
    };
  }, [students]);

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="My Students"
        subtitle="View students enrolled in your assigned course offerings and track individual attendance performance."
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <div className="kpi-grid" style={{ gridTemplateColumns: 'repeat(auto-fit, minmax(210px, 1fr))' }}>
        <div className="kpi-card kpi-blue">
          <div className="kpi-icon"><NavIcon name="users" size={22} /></div>
          <div>
            <div className="kpi-value">{summary.total}</div>
            <div className="kpi-label">Course Enrollments</div>
          </div>
        </div>
        <div className="kpi-card kpi-green">
          <div className="kpi-icon"><NavIcon name="attendance" size={22} /></div>
          <div>
            <div className="kpi-value">{summary.avgRate}%</div>
            <div className="kpi-label">Average Attendance</div>
          </div>
        </div>
        <div className="kpi-card kpi-amber">
          <div className="kpi-icon"><NavIcon name="bell" size={22} /></div>
          <div>
            <div className="kpi-value">{summary.atRisk}</div>
            <div className="kpi-label">Below 75% Threshold</div>
          </div>
        </div>
      </div>

      <div className="card">
        <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', marginBottom: '1rem' }}>
          <select
            className="field-input"
            style={{ maxWidth: '280px' }}
            value={courseOfferingId}
            onChange={(e) => setCourseOfferingId(e.target.value)}
            aria-label="Filter by course offering"
          >
            <option value="">All My Course Offerings</option>
            {courses.map((c) => (
              <option key={c.courseOfferingId} value={c.courseOfferingId}>
                {c.courseCode} — {c.sectionName} ({c.offeringCode})
              </option>
            ))}
          </select>

          <input
            type="search"
            className="field-input"
            style={{ maxWidth: '260px' }}
            placeholder="Search by student ID, name, or course..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />

          <select
            className="field-input"
            style={{ maxWidth: '170px' }}
            value={enrollmentFilter}
            onChange={(e) => setEnrollmentFilter(e.target.value)}
            aria-label="Filter by enrollment status"
          >
            <option value="">All Enrollments</option>
            <option value="Enrolled">Enrolled</option>
            <option value="Completed">Completed</option>
            <option value="Dropped">Dropped</option>
          </select>

          <select
            className="field-input"
            style={{ maxWidth: '185px' }}
            value={standingFilter}
            onChange={(e) => setStandingFilter(e.target.value)}
            aria-label="Filter by attendance standing"
          >
            <option value="">All Standing</option>
            <option value="at-risk">At Risk (&lt; 75%)</option>
            <option value="good">Good (&ge; 75%)</option>
          </select>
        </div>

        {loading ? (
          <LoadingSpinner label="Loading enrolled students..." />
        ) : (
          <DataTable
            keyField="enrollmentId"
            emptyMessage="No enrolled students found for the selected course filters."
            columns={[
              { key: 'studentNumber', header: 'Student ID' },
              { key: 'studentFullName', header: 'Full Name' },
              {
                key: 'courseCode',
                header: 'Course Offering',
                render: (row) => `${row.courseCode} • ${row.sectionName} (${row.offeringCode})`,
              },
              { key: 'enrollmentStatus', header: 'Enrollment' },
              {
                key: 'breakdown',
                header: 'P / A / L',
                render: (row) => `${row.presentCount} / ${row.absentCount} / ${row.lateCount}`,
              },
              {
                key: 'attendanceRatePercent',
                header: 'Attendance Rate',
                render: (row) => {
                  const standing = getStandingBadge(row.attendanceRatePercent, row.totalMarkedSessions);
                  return (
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
                      <span style={{ fontWeight: 700, fontSize: '0.82rem', whiteSpace: 'nowrap' }}>
                        {row.attendanceRatePercent}%
                      </span>
                      <span className="badge" style={{ background: standing.background, color: standing.color }}>
                        {standing.label}
                      </span>
                    </div>
                  );
                },
              },
              {
                key: 'actions',
                header: 'Actions',
                render: (row) => (
                  <ActionMenu
                    items={[
                      {
                        key: 'history',
                        label: 'History',
                        onClick: () => openStudentHistory(row.enrollmentId),
                      },
                    ]}
                  />
                ),
              },
            ]}
            rows={filteredStudents}
          />
        )}
      </div>

      {(historyLoading || historyData) && (
        <div className="modal-backdrop" role="dialog" aria-modal="true" aria-label="Student Attendance History">
          <div className="modal-card">
            {historyLoading ? (
              <LoadingSpinner label="Loading student attendance history..." />
            ) : (
              <>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '0.75rem' }}>
                  <div>
                    <h2 style={{ margin: 0, fontSize: '1.12rem' }}>
                      {historyData.studentFullName} ({historyData.studentNumber})
                    </h2>
                    <p style={{ margin: '0.2rem 0 0', fontSize: '0.86rem', color: 'var(--text-secondary)' }}>
                      {historyData.courseCode} — {historyData.courseTitle} ({historyData.sectionName} • {historyData.offeringCode})
                    </p>
                  </div>
                  <Button variant="secondary" onClick={() => setHistoryData(null)}>
                    Close
                  </Button>
                </div>

                <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                  <span className="badge" style={statusBadgeStyle('Present')}>Present: {historyData.presentCount}</span>
                  <span className="badge" style={statusBadgeStyle('Absent')}>Absent: {historyData.absentCount}</span>
                  <span className="badge" style={statusBadgeStyle('Late')}>Late: {historyData.lateCount}</span>
                  <span className="badge">Rate: {historyData.attendanceRatePercent}%</span>
                </div>

                <DataTable
                  keyField="attendanceRecordId"
                  emptyMessage="No attendance sessions recorded for this student yet."
                  columns={[
                    { key: 'sessionDate', header: 'Date' },
                    {
                      key: 'time',
                      header: 'Time',
                      render: (r) => `${r.startTime.slice(0, 5)}${r.endTime ? `–${r.endTime.slice(0, 5)}` : ''}`,
                    },
                    { key: 'room', header: 'Room', render: (r) => r.room || '—' },
                    {
                      key: 'attendanceStatus',
                      header: 'Status',
                      render: (r) => (
                        <span className="badge" style={statusBadgeStyle(r.attendanceStatus)}>
                          {r.attendanceStatus}
                        </span>
                      ),
                    },
                    { key: 'remarks', header: 'Remarks', render: (r) => r.remarks || '—' },
                    {
                      key: 'actions',
                      header: 'Session',
                      render: (r) => (
                        <Link to={`/instructor/attendance?sessionId=${r.attendanceSessionId}`}>
                          <Button variant="secondary" style={{ fontSize: '0.76rem', padding: '0.25rem 0.55rem' }}>
                            Open
                          </Button>
                        </Link>
                      ),
                    },
                  ]}
                  rows={historyData.sessions}
                />
              </>
            )}
          </div>
        </div>
      )}
    </section>
  );
}
