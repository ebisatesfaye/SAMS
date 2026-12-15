import { useCallback, useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { getAttendanceReport, getMyCourses } from '../services/instructorService';
import {
  downloadCsvFile,
  getLocalTodayDate,
  getRateColor,
  getStandingBadge,
} from '../utils/instructorUi';

export default function InstructorReportsPage() {
  const [searchParams] = useSearchParams();
  const initialOffering = searchParams.get('offeringId') || '';

  const [courses, setCourses] = useState([]);
  const [report, setReport] = useState(null);
  const [courseOfferingId, setCourseOfferingId] = useState(initialOffering);
  const [semesterId, setSemesterId] = useState('');
  const [studentSearch, setStudentSearch] = useState('');
  const [onlyAtRisk, setOnlyAtRisk] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadReport = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [c, rep] = await Promise.all([
        getMyCourses({}),
        getAttendanceReport({
          courseOfferingId: courseOfferingId || undefined,
          semesterId: semesterId || undefined,
        }),
      ]);
      setCourses(c);
      setReport(rep);
    } catch (err) {
      setError(err.message || 'Unable to generate attendance report.');
    } finally {
      setLoading(false);
    }
  }, [courseOfferingId, semesterId]);

  useEffect(() => {
    loadReport();
  }, [loadReport]);

  const semesters = useMemo(() => {
    const map = new Map();
    courses.forEach((c) => {
      if (c.semesterId && c.semesterName) {
        map.set(c.semesterId, { semesterId: c.semesterId, semesterName: c.semesterName });
      }
    });
    return Array.from(map.values());
  }, [courses]);

  const filteredCourseOptions = useMemo(() => {
    if (!semesterId) return courses;
    return courses.filter((c) => String(c.semesterId) === String(semesterId));
  }, [courses, semesterId]);

  const filteredStudents = useMemo(() => {
    const rows = report?.studentBreakdown ?? [];
    const term = studentSearch.trim().toLowerCase();
    return rows.filter((s) => {
      if (onlyAtRisk && (s.totalMarkedSessions === 0 || s.attendanceRatePercent >= 75)) {
        return false;
      }
      if (!term) return true;
      return (
        s.studentNumber.toLowerCase().includes(term) ||
        s.studentFullName.toLowerCase().includes(term) ||
        s.courseCode.toLowerCase().includes(term)
      );
    });
  }, [report, studentSearch, onlyAtRisk]);

  function exportCourseSummaryCsv() {
    if (!report?.offerings?.length) return;
    downloadCsvFile(
      `instructor-attendance-summary-${getLocalTodayDate()}.csv`,
      ['OfferingCode', 'CourseCode', 'CourseTitle', 'Semester', 'Section', 'TotalSessions', 'CompletedSessions', 'Present', 'Absent', 'Late', 'AttendanceRate%'],
      report.offerings.map((o) => [
        o.offeringCode,
        o.courseCode,
        o.courseTitle,
        o.semesterName,
        o.sectionName,
        o.totalSessions,
        o.completedSessions,
        o.presentCount,
        o.absentCount,
        o.lateCount,
        o.attendanceRatePercent,
      ]),
    );
  }

  function exportStudentBreakdownCsv() {
    if (!filteredStudents.length) return;
    downloadCsvFile(
      `instructor-student-attendance-${getLocalTodayDate()}.csv`,
      ['StudentNumber', 'StudentName', 'CourseCode', 'Section', 'EnrollmentStatus', 'Present', 'Absent', 'Late', 'AttendanceRate%'],
      filteredStudents.map((s) => [
        s.studentNumber,
        s.studentFullName,
        s.courseCode,
        s.sectionName,
        s.enrollmentStatus,
        s.presentCount,
        s.absentCount,
        s.lateCount,
        s.attendanceRatePercent,
      ]),
    );
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Attendance Summaries & Reports"
        subtitle="Generate attendance reports and student breakdowns strictly for your assigned course offerings."
        action={
          <div className="quick-actions-bar no-print">
            <Button variant="secondary" onClick={exportCourseSummaryCsv} disabled={!report?.offerings?.length}>
              Export Course CSV
            </Button>
            <Button variant="secondary" onClick={exportStudentBreakdownCsv} disabled={filteredStudents.length === 0}>
              Export Student CSV
            </Button>
            <Button onClick={() => window.print()}>
              Print / Save PDF
            </Button>
          </div>
        }
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <div className="card">
        <div className="no-print" style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', alignItems: 'center', marginBottom: '1rem' }}>
          <select
            className="field-input"
            style={{ maxWidth: '220px' }}
            value={semesterId}
            onChange={(e) => {
              setSemesterId(e.target.value);
              setCourseOfferingId('');
            }}
            aria-label="Filter report by semester"
          >
            <option value="">All Semesters</option>
            {semesters.map((s) => (
              <option key={s.semesterId} value={s.semesterId}>
                {s.semesterName}
              </option>
            ))}
          </select>

          <select
            className="field-input"
            style={{ maxWidth: '320px' }}
            value={courseOfferingId}
            onChange={(e) => setCourseOfferingId(e.target.value)}
            aria-label="Filter report by course offering"
          >
            <option value="">All Assigned Course Offerings</option>
            {filteredCourseOptions.map((c) => (
              <option key={c.courseOfferingId} value={c.courseOfferingId}>
                {c.courseCode} — {c.sectionName} ({c.offeringCode})
              </option>
            ))}
          </select>
        </div>

        {loading ? (
          <LoadingSpinner label="Generating attendance report..." />
        ) : (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '1.15rem' }}>
            <div className="kpi-grid">
              <div className="kpi-card kpi-blue">
                <div>
                  <div className="kpi-value">{report?.totalCourses ?? 0}</div>
                  <div className="kpi-label">Assigned Courses</div>
                </div>
              </div>
              <div className="kpi-card kpi-amber">
                <div>
                  <div className="kpi-value">{report?.totalSessions ?? 0}</div>
                  <div className="kpi-label">Total Sessions</div>
                  <div className="kpi-sub">{report?.completedSessions ?? 0} completed</div>
                </div>
              </div>
              <div className="kpi-card kpi-green">
                <div>
                  <div className="kpi-value">{report?.presentCount ?? 0}</div>
                  <div className="kpi-label">Present Marks</div>
                  <div className="kpi-sub">
                    {report ? `${report.lateCount} late • ${report.absentCount} absent` : ''}
                  </div>
                </div>
              </div>
              <div className="kpi-card kpi-purple">
                <div>
                  <div className="kpi-value">{report?.overallAttendanceRatePercent ?? 0}%</div>
                  <div className="kpi-label">Overall Attendance Rate</div>
                </div>
              </div>
            </div>

            <DataTable
              keyField="courseOfferingId"
              emptyMessage="No course offering attendance records found."
              columns={[
                { key: 'offeringCode', header: 'Offering' },
                {
                  key: 'courseCode',
                  header: 'Course',
                  render: (row) => `${row.courseCode} — ${row.courseTitle}`,
                },
                { key: 'sectionName', header: 'Section' },
                { key: 'semesterName', header: 'Semester' },
                {
                  key: 'sessions',
                  header: 'Sessions',
                  render: (row) => `${row.completedSessions} / ${row.totalSessions}`,
                },
                { key: 'presentCount', header: 'Present' },
                { key: 'absentCount', header: 'Absent' },
                { key: 'lateCount', header: 'Late' },
                {
                  key: 'attendanceRatePercent',
                  header: 'Rate',
                  render: (row) => (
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
                      <strong style={{ fontSize: '0.82rem' }}>{row.attendanceRatePercent}%</strong>
                    </div>
                  ),
                },
              ]}
              rows={report?.offerings ?? []}
            />
          </div>
        )}
      </div>

      {!loading && report?.studentBreakdown && (
        <div className="card">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.65rem', marginBottom: '0.85rem' }}>
            <h2 style={{ margin: 0, fontSize: '1.05rem' }}>
              Per-Student Attendance Breakdown ({filteredStudents.length})
            </h2>
            <div className="no-print" style={{ display: 'flex', gap: '0.65rem', flexWrap: 'wrap', alignItems: 'center' }}>
              <input
                type="search"
                className="field-input"
                style={{ maxWidth: '240px' }}
                placeholder="Search student or course..."
                value={studentSearch}
                onChange={(e) => setStudentSearch(e.target.value)}
              />
              <label style={{ display: 'inline-flex', alignItems: 'center', gap: '0.4rem', fontSize: '0.86rem', fontWeight: 600, cursor: 'pointer' }}>
                <input
                  type="checkbox"
                  checked={onlyAtRisk}
                  onChange={(e) => setOnlyAtRisk(e.target.checked)}
                />
                At Risk (&lt; 75%)
              </label>
            </div>
          </div>

          <DataTable
            keyField="enrollmentId"
            emptyMessage="No student attendance records match the current report filters."
            columns={[
              { key: 'studentNumber', header: 'Student ID' },
              { key: 'studentFullName', header: 'Student Name' },
              {
                key: 'courseCode',
                header: 'Course',
                render: (row) => `${row.courseCode} • ${row.sectionName}`,
              },
              { key: 'enrollmentStatus', header: 'Enrollment' },
              { key: 'presentCount', header: 'Present' },
              { key: 'absentCount', header: 'Absent' },
              { key: 'lateCount', header: 'Late' },
              {
                key: 'attendanceRatePercent',
                header: 'Rate',
                render: (row) => {
                  const standing = getStandingBadge(row.attendanceRatePercent, row.totalMarkedSessions);
                  return (
                    <div style={{ display: 'flex', alignItems: 'center', gap: '0.45rem' }}>
                      <strong>{row.attendanceRatePercent}%</strong>
                      <span className="badge" style={{ background: standing.background, color: standing.color }}>
                        {standing.label}
                      </span>
                    </div>
                  );
                },
              },
            ]}
            rows={filteredStudents}
          />
        </div>
      )}
    </section>
  );
}
