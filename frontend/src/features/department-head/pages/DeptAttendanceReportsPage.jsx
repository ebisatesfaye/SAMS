import { useCallback, useEffect, useRef, useState } from 'react';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import {
  getAttendanceSessionDetail,
  getAttendanceSessions,
  getAttendanceSummary,
  getCourseOfferings,
  getSemesters,
} from '../services/departmentHeadService';

export default function DeptAttendanceReportsPage() {
  const [semesters, setSemesters] = useState([]);
  const [offerings, setOfferings] = useState([]);
  const [summary, setSummary] = useState(null);
  const [sessions, setSessions] = useState([]);
  const [sessionDetail, setSessionDetail] = useState(null);
  const sessionDetailRef = useRef(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [filters, setFilters] = useState({ semesterId: '', courseOfferingId: '', fromDate: '', toDate: '' });

  const loadMonitoring = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [sem, off, sum, sess] = await Promise.all([
        getSemesters(),
        getCourseOfferings(),
        getAttendanceSummary({ semesterId: filters.semesterId, courseOfferingId: filters.courseOfferingId }),
        getAttendanceSessions({
          courseOfferingId: filters.courseOfferingId,
          fromDate: filters.fromDate,
          toDate: filters.toDate,
        }),
      ]);
      setSemesters(sem);
      setOfferings(off);
      setSummary(sum);
      setSessions(sess);
    } catch (err) {
      setError(err.message || 'Unable to load department attendance monitoring.');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => {
    loadMonitoring();
  }, [loadMonitoring]);

  useEffect(() => {
    if (!sessionDetail?.session?.attendanceSessionId) return undefined;
    const frame = window.requestAnimationFrame(() => {
      sessionDetailRef.current?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    });
    return () => window.cancelAnimationFrame(frame);
  }, [sessionDetail?.session?.attendanceSessionId]);

  function exportSummaryCsv() {
    if (!summary?.offerings?.length) return;
    const header = 'OfferingCode,CourseCode,CourseTitle,Semester,Section,TotalSessions,Present,Absent,Late,AttendanceRate%\n';
    const body = summary.offerings
      .map((o) =>
        [
          o.offeringCode,
          o.courseCode,
          `"${o.courseTitle.replaceAll('"', '""')}"`,
          `"${o.semesterName}"`,
          `"${o.sectionName}"`,
          o.totalSessions,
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
    a.download = `department-attendance-summary-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  }

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Department Attendance Monitoring & Reports"
        subtitle="Monitor class attendance rates, review sessions, inspect audit history, and export summaries."
        action={
          <Button variant="secondary" onClick={exportSummaryCsv} disabled={!summary?.offerings?.length}>
            Export CSV Report
          </Button>
        }
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <div className="kpi-grid">
        <div className="kpi-card kpi-blue">
          <div>
            <div className="kpi-value">{summary?.totalSessions ?? 0}</div>
            <div className="kpi-label">Total Sessions</div>
          </div>
        </div>
        <div className="kpi-card kpi-green">
          <div>
            <div className="kpi-value">{summary?.presentCount ?? 0}</div>
            <div className="kpi-label">Total Present</div>
          </div>
        </div>
        <div className="kpi-card kpi-amber">
          <div>
            <div className="kpi-value">{(summary?.absentCount ?? 0) + (summary?.lateCount ?? 0)}</div>
            <div className="kpi-label">Absent / Late</div>
            <div className="kpi-sub">
              {summary ? `${summary.absentCount} absent · ${summary.lateCount} late` : ''}
            </div>
          </div>
        </div>
        <div className="kpi-card kpi-purple">
          <div>
            <div className="kpi-value">{summary ? `${summary.overallAttendanceRatePercent}%` : '0%'}</div>
            <div className="kpi-label">Overall Attendance Rate</div>
          </div>
        </div>
      </div>

      <div className="card">
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.6rem', marginBottom: '1rem' }}>
          <select value={filters.semesterId} onChange={(e) => setFilters((p) => ({ ...p, semesterId: e.target.value }))} style={{ padding: '0.45rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }}>
            <option value="">All Semesters</option>
            {semesters.map((s) => (
              <option key={s.semesterId} value={s.semesterId}>{s.academicYearName} — {s.semesterName}</option>
            ))}
          </select>
          <select value={filters.courseOfferingId} onChange={(e) => setFilters((p) => ({ ...p, courseOfferingId: e.target.value }))} style={{ padding: '0.45rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }}>
            <option value="">All Offerings</option>
            {offerings.map((o) => (
              <option key={o.courseOfferingId} value={o.courseOfferingId}>{o.offeringCode} — {o.courseCode}</option>
            ))}
          </select>
          <input type="date" aria-label="From date" value={filters.fromDate} onChange={(e) => setFilters((p) => ({ ...p, fromDate: e.target.value }))} style={{ padding: '0.45rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }} />
          <input type="date" aria-label="To date" value={filters.toDate} onChange={(e) => setFilters((p) => ({ ...p, toDate: e.target.value }))} style={{ padding: '0.45rem', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }} />
        </div>

        <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>Course Offering Attendance Summary</h2>
        {loading ? (
          <LoadingSpinner label="Loading attendance summaries..." />
        ) : (
          <DataTable
            keyField="courseOfferingId"
            emptyMessage="No course offerings available for attendance summary."
            columns={[
              { key: 'offeringCode', header: 'Offering' },
              { key: 'course', header: 'Course', render: (r) => `${r.courseCode} — ${r.courseTitle}` },
              { key: 'sectionName', header: 'Section' },
              { key: 'totalSessions', header: 'Sessions' },
              { key: 'presentCount', header: 'Present' },
              { key: 'absentCount', header: 'Absent' },
              { key: 'lateCount', header: 'Late' },
              { key: 'attendanceRatePercent', header: 'Rate', render: (r) => <strong>{r.attendanceRatePercent}%</strong> },
            ]}
            rows={summary?.offerings ?? []}
          />
        )}
      </div>

      <div className="card">
        <h2 style={{ marginTop: 0, fontSize: '1.06rem' }}>Recorded Attendance Sessions</h2>
        <DataTable
          keyField="attendanceSessionId"
          emptyMessage="No attendance sessions recorded yet."
          columns={[
            { key: 'sessionDate', header: 'Date' },
            { key: 'offeringCode', header: 'Offering' },
            { key: 'courseCode', header: 'Course' },
            { key: 'instructorName', header: 'Instructor' },
            { key: 'sessionStatus', header: 'Status' },
            {
              key: 'totals',
              header: 'P / A / L',
              render: (r) => `${r.presentCount} / ${r.absentCount} / ${r.lateCount}`,
            },
            {
              key: 'inspect',
              header: 'Details',
              render: (r) => (
                <Button
                  variant="secondary"
                  onClick={async () => {
                    const detail = await getAttendanceSessionDetail(r.attendanceSessionId);
                    setSessionDetail(detail);
                  }}
                >
                  View Records
                </Button>
              ),
            },
          ]}
          rows={sessions}
        />
      </div>

      {sessionDetail && (
        <div className="card" ref={sessionDetailRef}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.75rem' }}>
            <h2 style={{ margin: 0, fontSize: '1.06rem' }}>
              Session Detail: {sessionDetail.session.offeringCode} ({sessionDetail.session.sessionDate})
            </h2>
            <Button variant="secondary" onClick={() => setSessionDetail(null)}>Close</Button>
          </div>
          <DataTable
            keyField="attendanceRecordId"
            emptyMessage="No attendance records in this session."
            columns={[
              { key: 'studentNumber', header: 'Student ID' },
              { key: 'studentName', header: 'Student' },
              { key: 'attendanceStatus', header: 'Status' },
              { key: 'remarks', header: 'Remarks', render: (r) => r.remarks || '—' },
              {
                key: 'changes',
                header: 'Correction Audit',
                render: (r) =>
                  r.changes?.length
                    ? r.changes.map((c) => `${c.previousStatus} → ${c.newStatus} (${c.changedByName}: ${c.changeReason})`).join('; ')
                    : 'No corrections',
              },
            ]}
            rows={sessionDetail.records}
          />
        </div>
      )}
    </section>
  );
}

