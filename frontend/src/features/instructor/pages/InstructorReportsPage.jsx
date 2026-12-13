import { useCallback, useEffect, useState } from 'react';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { getAttendanceReport, getMyCourses } from '../services/instructorService';

export default function InstructorReportsPage() {
  const [courses, setCourses] = useState([]);
  const [report, setReport] = useState(null);
  const [courseOfferingId, setCourseOfferingId] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadReport = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [c, rep] = await Promise.all([
        getMyCourses({}),
        getAttendanceReport({ courseOfferingId: courseOfferingId || undefined }),
      ]);
      setCourses(c);
      setReport(rep);
    } catch (err) {
      setError(err.message || 'Unable to generate attendance report.');
    } finally {
      setLoading(false);
    }
  }, [courseOfferingId]);

  useEffect(() => {
    loadReport();
  }, [loadReport]);

  function exportCourseSummaryCsv() {
    if (!report?.offerings?.length) return;
    const header = 'OfferingCode,CourseCode,CourseTitle,Semester,Section,TotalSessions,CompletedSessions,Present,Absent,Late,AttendanceRate%\n';
    const body = report.offerings
      .map((o) =>
        [
          o.offeringCode,
          o.courseCode,
          `"${o.courseTitle.replaceAll('"', '""')}"`,
          `"${o.semesterName}"`,
          `"${o.sectionName}"`,
          o.totalSessions,
          o.completedSessions,
          o.presentCount,
          o.absentCount,
          o.lateCount,
          o.attendanceRatePercent,
        ].join(','),
      )
      .join('\n');

    const blob = new Blob([header + body], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `instructor-attendance-summary-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  }

  function exportStudentBreakdownCsv() {
    if (!report?.studentBreakdown?.length) return;
    const header = 'StudentNumber,StudentName,CourseCode,Section,EnrollmentStatus,Present,Absent,Late,AttendanceRate%\n';
    const body = report.studentBreakdown
      .map((s) =>
        [
          s.studentNumber,
          `"${s.studentFullName.replaceAll('"', '""')}"`,
          s.courseCode,
          `"${s.sectionName}"`,
          s.enrollmentStatus,
          s.presentCount,
          s.absentCount,
          s.lateCount,
          s.attendanceRatePercent,
        ].join(','),
      )
      .join('\n');

    const blob = new Blob([header + body], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `instructor-student-attendance-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Attendance Summaries & Reports"
        subtitle="Generate attendance reports and student breakdowns strictly for your assigned course offerings."
        action={
          <Button variant="secondary" onClick={exportCourseSummaryCsv} disabled={!report?.offerings?.length}>
            Export Course CSV
          </Button>
        }
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <div className="card">
        <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', alignItems: 'center', marginBottom: '1rem' }}>
          <select
            className="field-input"
            style={{ maxWidth: '320px' }}
            value={courseOfferingId}
            onChange={(e) => setCourseOfferingId(e.target.value)}
          >
            <option value="">All Assigned Course Offerings</option>
            {courses.map((c) => (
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
                  <div className="kpi-label">Total Sessions ({report?.completedSessions ?? 0} completed)</div>
                </div>
              </div>
              <div className="kpi-card kpi-green">
                <div>
                  <div className="kpi-value">{report?.presentCount ?? 0}</div>
                  <div className="kpi-label">Present Marks ({report?.lateCount ?? 0} late)</div>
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
                  render: (row) => `${row.attendanceRatePercent}%`,
                },
              ]}
              rows={report?.offerings ?? []}
            />
          </div>
        )}
      </div>

      {courseOfferingId && report?.studentBreakdown && (
        <div className="card">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem', marginBottom: '0.85rem' }}>
            <h2 style={{ margin: 0, fontSize: '1.05rem' }}>Per-Student Attendance Breakdown</h2>
            <Button variant="secondary" onClick={exportStudentBreakdownCsv} disabled={report.studentBreakdown.length === 0}>
              Export Student CSV
            </Button>
          </div>
          <DataTable
            keyField="enrollmentId"
            emptyMessage="No enrolled students found for this offering."
            columns={[
              { key: 'studentNumber', header: 'Student ID' },
              { key: 'studentFullName', header: 'Student Name' },
              { key: 'enrollmentStatus', header: 'Enrollment' },
              { key: 'presentCount', header: 'Present' },
              { key: 'absentCount', header: 'Absent' },
              { key: 'lateCount', header: 'Late' },
              {
                key: 'attendanceRatePercent',
                header: 'Rate',
                render: (row) => `${row.attendanceRatePercent}%`,
              },
            ]}
            rows={report.studentBreakdown}
          />
        </div>
      )}
    </section>
  );
}

