import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import ActionMenu from '../../../components/common/ActionMenu';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import FormField from '../../../components/common/FormField';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import Modal from '../../../components/common/Modal';
import PageHeader from '../../../components/common/PageHeader';
import {
  correctAttendanceRecord,
  createAttendanceSession,
  getAttendanceSessionDetail,
  getAttendanceSessions,
  getMyCourses,
  getSchedules,
  saveAttendanceRecords,
} from '../services/instructorService';
import { getLocalTodayDate, statusBadgeStyle } from '../utils/instructorUi';

const STATUS_OPTIONS = ['Present', 'Absent', 'Late'];

function getIsoWeekdayFromDate(dateStr) {
  if (!dateStr) return null;
  const parts = dateStr.split('-').map(Number);
  if (parts.length !== 3 || parts.some(Number.isNaN)) return null;
  const d = new Date(parts[0], parts[1] - 1, parts[2]);
  const jsDay = d.getDay(); // 0 = Sun, 1 = Mon ... 6 = Sat
  return jsDay === 0 ? 7 : jsDay;
}

export default function InstructorAttendancePage() {
  const [searchParams] = useSearchParams();
  const queryOfferingId = searchParams.get('offeringId') || '';
  const queryScheduleId = searchParams.get('scheduleId') || '';
  const querySessionId = searchParams.get('sessionId') || '';
  const queryDate = searchParams.get('date') || '';
  const queryStatus = searchParams.get('status') || '';
  const lastAutoOpenedSessionIdRef = useRef('');

  const [courses, setCourses] = useState([]);
  const [schedules, setSchedules] = useState([]);
  const [sessions, setSessions] = useState([]);
  const [activeSession, setActiveSession] = useState(null);
  const [draftRecords, setDraftRecords] = useState({});

  const [startForm, setStartForm] = useState({
    courseOfferingId: queryOfferingId,
    scheduleId: queryScheduleId,
    sessionDate: queryDate || getLocalTodayDate(),
    startTime: '',
  });

  const [filters, setFilters] = useState({
    courseOfferingId: queryOfferingId,
    sectionName: '',
    fromDate: '',
    toDate: '',
    status: queryStatus,
  });

  const [rosterSearch, setRosterSearch] = useState('');
  const [rosterStatusFilter, setRosterStatusFilter] = useState('All');
  const [completionEndTime, setCompletionEndTime] = useState('');
  const [existingConflictSessionId, setExistingConflictSessionId] = useState(null);
  const [completeConfirmOpen, setCompleteConfirmOpen] = useState(false);
  const [allowScheduleSwitch, setAllowScheduleSwitch] = useState(!queryScheduleId);

  const [correctionTarget, setCorrectionTarget] = useState(null);
  const [correctionError, setCorrectionError] = useState('');
  const [correctionReasonError, setCorrectionReasonError] = useState('');
  const [correctionForm, setCorrectionForm] = useState({
    newStatus: 'Late',
    changeReason: '',
    remarks: '',
  });

  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');
  const [modalError, setModalError] = useState('');
  const [success, setSuccess] = useState('');
  const [startModalOpen, setStartModalOpen] = useState(
    Boolean((queryOfferingId || queryScheduleId) && !querySessionId && !queryStatus),
  );

  const hydrateSession = useCallback((detail) => {
    setActiveSession(detail);
    setCorrectionTarget(null);
    setRosterSearch('');
    setRosterStatusFilter('All');
    setCompletionEndTime(detail.session.endTime ? detail.session.endTime.slice(0, 5) : '');
    setExistingConflictSessionId(null);
    const map = {};
    detail.records.forEach((rec) => {
      map[rec.attendanceRecordId] = {
        attendanceStatus: rec.attendanceStatus,
        remarks: rec.remarks || '',
      };
    });
    setDraftRecords(map);
  }, []);

  const [allUnfilteredSessions, setAllUnfilteredSessions] = useState([]);

  const loadBase = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [c, sch, sess, allSess] = await Promise.all([
        getMyCourses({ isActive: true }),
        getSchedules({ isActive: true }),
        getAttendanceSessions({
          courseOfferingId: filters.courseOfferingId || undefined,
          fromDate: filters.fromDate || undefined,
          toDate: filters.toDate || undefined,
          status: filters.status || undefined,
        }),
        getAttendanceSessions({}),
      ]);
      setCourses(c);
      setSchedules(sch);
      setSessions(sess);
      setAllUnfilteredSessions(allSess);

      setStartForm((prev) => {
        if (prev.scheduleId) {
          const matchedSch = sch.find((s) => String(s.scheduleId) === String(prev.scheduleId));
          if (matchedSch && String(prev.courseOfferingId) !== String(matchedSch.courseOfferingId)) {
            return { ...prev, courseOfferingId: String(matchedSch.courseOfferingId) };
          }
          return prev;
        }
        const defaultOffering = prev.courseOfferingId || (c[0] ? String(c[0].courseOfferingId) : '');
        const matchingSchedule = sch.find((s) => String(s.courseOfferingId) === String(defaultOffering));
        return {
          ...prev,
          courseOfferingId: defaultOffering,
          scheduleId: matchingSchedule ? String(matchingSchedule.scheduleId) : '',
        };
      });
    } catch (err) {
      setError(err.message || 'Unable to load attendance workspace.');
    } finally {
      setLoading(false);
    }
  }, [filters.courseOfferingId, filters.fromDate, filters.toDate, filters.status]);

  useEffect(() => {
    loadBase();
  }, [loadBase]);

  useEffect(() => {
    if (querySessionId && lastAutoOpenedSessionIdRef.current !== querySessionId) {
      lastAutoOpenedSessionIdRef.current = querySessionId;
      getAttendanceSessionDetail(Number(querySessionId))
        .then((detail) => hydrateSession(detail))
        .catch((err) => setError(err.message || 'Unable to open requested attendance session.'));
    }
  }, [querySessionId, hydrateSession]);

  const schedulesForSelectedCourse = useMemo(() => {
    if (!startForm.courseOfferingId) return schedules;
    return schedules.filter((s) => String(s.courseOfferingId) === String(startForm.courseOfferingId));
  }, [schedules, startForm.courseOfferingId]);

  const selectedSchedule = useMemo(
    () => schedules.find((s) => String(s.scheduleId) === String(startForm.scheduleId)) || null,
    [schedules, startForm.scheduleId],
  );

  const selectedCourseInfo = useMemo(
    () => courses.find((c) => String(c.courseOfferingId) === String(startForm.courseOfferingId)) || null,
    [courses, startForm.courseOfferingId],
  );

  const preExistingSession = useMemo(() => {
    if (!startForm.scheduleId || !startForm.sessionDate) return null;
    return (
      allUnfilteredSessions.find(
        (s) =>
          String(s.scheduleId) === String(startForm.scheduleId) &&
          s.sessionDate === startForm.sessionDate,
      ) || null
    );
  }, [allUnfilteredSessions, startForm.scheduleId, startForm.sessionDate]);

  const availableSections = useMemo(() => {
    const names = Array.from(new Set(courses.map((c) => c.sectionName).filter(Boolean)));
    return names.sort();
  }, [courses]);

  const filteredHistorySessions = useMemo(() => {
    if (!filters.sectionName) return sessions;
    return sessions.filter((s) => s.sectionName === filters.sectionName);
  }, [sessions, filters.sectionName]);

  const weekdayMismatchWarning = useMemo(() => {
    if (!selectedSchedule || !startForm.sessionDate) return '';
    const pickedDay = getIsoWeekdayFromDate(startForm.sessionDate);
    if (pickedDay && pickedDay !== selectedSchedule.dayOfWeek) {
      return `Note: ${startForm.sessionDate} is not a ${selectedSchedule.dayName}. Verify the selected schedule or date.`;
    }
    return '';
  }, [selectedSchedule, startForm.sessionDate]);

  const hasUnsavedChanges = useMemo(() => {
    if (!activeSession || activeSession.session.sessionStatus !== 'Open') return false;
    return activeSession.records.some((r) => {
      const draft = draftRecords[r.attendanceRecordId];
      if (!draft) return false;
      return draft.attendanceStatus !== r.attendanceStatus || (draft.remarks || '') !== (r.remarks || '');
    });
  }, [activeSession, draftRecords]);

  const filteredSessionRecords = useMemo(() => {
    if (!activeSession) return [];
    const term = rosterSearch.trim().toLowerCase();
    const isOpen = activeSession.session.sessionStatus === 'Open';
    return activeSession.records.filter((rec) => {
      const currentStatus = isOpen
        ? (draftRecords[rec.attendanceRecordId]?.attendanceStatus || rec.attendanceStatus)
        : rec.attendanceStatus;
      if (rosterStatusFilter !== 'All' && currentStatus !== rosterStatusFilter) return false;
      if (!term) return true;
      return (
        rec.studentNumber.toLowerCase().includes(term) ||
        rec.studentName.toLowerCase().includes(term)
      );
    });
  }, [activeSession, draftRecords, rosterSearch, rosterStatusFilter]);

  async function openExistingSession(sessionId) {
    setError('');
    setModalError('');
    setSuccess('');
    setStartModalOpen(false);
    setSubmitting(true);
    try {
      const detail = await getAttendanceSessionDetail(sessionId);
      hydrateSession(detail);
    } catch (err) {
      setError(err.message || 'Unable to load session details.');
    } finally {
      setSubmitting(false);
    }
  }

  function openStartModal() {
    setModalError('');
    setExistingConflictSessionId(null);
    setAllowScheduleSwitch(true);
    const defaultOffering = startForm.courseOfferingId || (courses[0] ? String(courses[0].courseOfferingId) : '');
    const defaultSchedule =
      startForm.scheduleId ||
      (schedules.find((s) => String(s.courseOfferingId) === String(defaultOffering))
        ? String(schedules.find((s) => String(s.courseOfferingId) === String(defaultOffering)).scheduleId)
        : '');
    setStartForm((prev) => ({
      ...prev,
      courseOfferingId: prev.courseOfferingId || defaultOffering,
      scheduleId: prev.scheduleId || defaultSchedule,
      sessionDate: prev.sessionDate || getLocalTodayDate(),
    }));
    setStartModalOpen(true);
  }

  function closeStartModal() {
    if (submitting) return;
    setStartModalOpen(false);
    setModalError('');
    setExistingConflictSessionId(null);
  }

  async function handleStartSession(e) {
    e.preventDefault();
    setError('');
    setModalError('');
    setSuccess('');
    setExistingConflictSessionId(null);

    if (!startForm.scheduleId) {
      setModalError('Select an active class schedule first. Create a schedule under My Classes if none exists.');
      return;
    }

    if (preExistingSession) {
      setExistingConflictSessionId(preExistingSession.attendanceSessionId);
      setModalError(
        `An attendance session (${preExistingSession.sessionStatus}) already exists for this schedule on ${startForm.sessionDate}. Duplicate sessions are not allowed.`,
      );
      return;
    }

    setSubmitting(true);
    try {
      const created = await createAttendanceSession({
        scheduleId: Number(startForm.scheduleId),
        sessionDate: startForm.sessionDate,
        startTime: startForm.startTime ? `${startForm.startTime}:00` : null,
      });
      setStartModalOpen(false);
      hydrateSession(created);
      setSuccess('Attendance session started with all enrolled students marked Present.');
      await loadBase();
    } catch (err) {
      const msg = err.message || 'Unable to create attendance session.';
      setModalError(msg);
      if (selectedSchedule) {
        const match = allUnfilteredSessions.find(
          (s) =>
            String(s.scheduleId) === String(selectedSchedule.scheduleId) &&
            s.sessionDate === startForm.sessionDate,
        );
        if (match) {
          setExistingConflictSessionId(match.attendanceSessionId);
        }
      }
    } finally {
      setSubmitting(false);
    }
  }

  function setRecordStatus(recordId, status) {
    setDraftRecords((prev) => ({
      ...prev,
      [recordId]: {
        ...(prev[recordId] || { remarks: '' }),
        attendanceStatus: status,
      },
    }));
  }

  function setRecordRemarks(recordId, remarks) {
    setDraftRecords((prev) => ({
      ...prev,
      [recordId]: {
        ...(prev[recordId] || { attendanceStatus: 'Present' }),
        remarks,
      },
    }));
  }

  function markAllPresent() {
    if (!activeSession) return;
    setDraftRecords((prev) => {
      const next = { ...prev };
      activeSession.records.forEach((r) => {
        next[r.attendanceRecordId] = {
          ...(next[r.attendanceRecordId] || {}),
          attendanceStatus: 'Present',
        };
      });
      return next;
    });
  }

  async function handleSaveSession(completeSession) {
    if (!activeSession) return;
    setError('');
    setSuccess('');
    setSubmitting(true);
    try {
      const recordsPayload = activeSession.records.map((r) => ({
        attendanceRecordId: r.attendanceRecordId,
        attendanceStatus: draftRecords[r.attendanceRecordId]?.attendanceStatus || r.attendanceStatus,
        remarks: draftRecords[r.attendanceRecordId]?.remarks?.trim() || null,
      }));
      const sessionId = activeSession.session.attendanceSessionId;
      const updated = await saveAttendanceRecords(sessionId, {
        completeSession,
        endTime: completeSession && completionEndTime ? `${completionEndTime}:00` : null,
        records: recordsPayload,
      });
      setCompleteConfirmOpen(false);
      hydrateSession(updated);
      setSuccess(completeSession ? 'Attendance saved and session completed.' : 'Attendance progress saved.');
      await loadBase();
    } catch (err) {
      setError(err.message || 'Unable to save attendance records.');
    } finally {
      setSubmitting(false);
    }
  }

  function beginCorrection(record) {
    const nextDefault = record.attendanceStatus === 'Present' ? 'Absent' : 'Present';
    setCorrectionError('');
    setCorrectionReasonError('');
    setCorrectionTarget(record);
    setCorrectionForm({
      newStatus: nextDefault,
      changeReason: '',
      remarks: record.remarks || '',
    });
  }

  function closeCorrectionModal() {
    if (submitting) return;
    setCorrectionTarget(null);
    setCorrectionError('');
    setCorrectionReasonError('');
  }

  async function submitCorrection(e) {
    e.preventDefault();
    if (!correctionTarget || !activeSession || submitting) return;
    setError('');
    setCorrectionError('');
    setCorrectionReasonError('');
    setSuccess('');

    const reason = correctionForm.changeReason.trim();
    if (reason.length < 3) {
      setCorrectionReasonError('Please enter a clear reason (at least 3 characters) for this correction.');
      setCorrectionError('Correction reason is required.');
      return;
    }

    setSubmitting(true);
    try {
      await correctAttendanceRecord(correctionTarget.attendanceRecordId, {
        newStatus: correctionForm.newStatus,
        changeReason: reason,
        remarks: correctionForm.remarks.trim(),
      });
      const sessionId = activeSession.session.attendanceSessionId;
      const refreshed = await getAttendanceSessionDetail(sessionId);
      hydrateSession(refreshed);
      setSuccess(`Updated ${correctionTarget.studentName}'s attendance to ${correctionForm.newStatus} with audit log.`);
      await loadBase();
    } catch (err) {
      setCorrectionError(err.message || 'Unable to correct attendance record.');
    } finally {
      setSubmitting(false);
    }
  }

  const liveCounts = useMemo(() => {
    if (!activeSession) return { present: 0, absent: 0, late: 0 };
    if (activeSession.session.sessionStatus === 'Open') {
      let present = 0;
      let absent = 0;
      let late = 0;
      activeSession.records.forEach((r) => {
        const st = draftRecords[r.attendanceRecordId]?.attendanceStatus || r.attendanceStatus;
        if (st === 'Present') present += 1;
        else if (st === 'Absent') absent += 1;
        else if (st === 'Late') late += 1;
      });
      return { present, absent, late };
    }
    return {
      present: activeSession.session.presentCount,
      absent: activeSession.session.absentCount,
      late: activeSession.session.lateCount,
    };
  }, [activeSession, draftRecords]);

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="Attendance Management & History"
        subtitle="Start scheduled class attendance sessions (default Present), save/complete sessions, and record audited corrections."
        action={
          <Button onClick={openStartModal} disabled={courses.length === 0}>
            Start Attendance Session
          </Button>
        }
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}
      {success && <AlertBanner type="success" message={success} onClose={() => setSuccess('')} />}

      <Modal
        open={startModalOpen}
        title={queryScheduleId && !allowScheduleSwitch ? 'Quick Start Attendance Session' : 'Start New Attendance Session'}
        onClose={closeStartModal}
      >
        {(modalError || preExistingSession) && (
          <div
            className={`alert-banner ${modalError ? 'alert-error' : 'alert-warning'}`}
            role="alert"
            style={{ marginBottom: '1rem' }}
          >
            <span>
              {modalError ||
                `An attendance session (${preExistingSession.sessionStatus}) already exists for ${selectedSchedule?.courseCode || preExistingSession.courseCode} (${selectedSchedule?.sectionName || preExistingSession.sectionName}) on ${startForm.sessionDate}. Duplicate sessions are prevented.`}
            </span>
            <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center' }}>
              {(existingConflictSessionId || preExistingSession) && (
                <Button
                  type="button"
                  variant="secondary"
                  style={{ fontSize: '0.8rem', padding: '0.3rem 0.65rem' }}
                  onClick={() =>
                    openExistingSession(existingConflictSessionId || preExistingSession.attendanceSessionId)
                  }
                >
                  Open Existing Session
                </Button>
              )}
              {modalError && (
                <button
                  type="button"
                  onClick={() => {
                    setModalError('');
                    setExistingConflictSessionId(null);
                  }}
                  aria-label="Dismiss notification"
                  style={{ background: 'transparent', border: 'none', color: 'inherit', fontWeight: 700, cursor: 'pointer' }}
                >
                  ×
                </button>
              )}
            </div>
          </div>
        )}

        <form onSubmit={handleStartSession} style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
          {selectedSchedule && !allowScheduleSwitch ? (
            <div
              style={{
                padding: '0.85rem 1rem',
                borderRadius: 'var(--radius-sm)',
                background: '#f8fafc',
                border: '1px solid var(--border-color)',
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'flex-start',
                gap: '0.75rem',
                flexWrap: 'wrap',
              }}
            >
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.2rem', fontSize: '0.88rem' }}>
                <strong style={{ color: 'var(--text-primary)' }}>
                  {selectedSchedule.courseCode} — {selectedSchedule.courseTitle}
                </strong>
                <span style={{ color: 'var(--text-secondary)' }}>
                  <strong>Section:</strong> {selectedCourseInfo?.batchName ? `${selectedCourseInfo.batchName} / ` : ''}{selectedSchedule.sectionName} ({selectedSchedule.offeringCode})
                </span>
                <span style={{ color: 'var(--text-secondary)' }}>
                  <strong>Schedule:</strong> {selectedSchedule.dayName}, {selectedSchedule.startTime.slice(0, 5)}–{selectedSchedule.endTime.slice(0, 5)}
                  {selectedSchedule.room ? ` • Room: ${selectedSchedule.room}` : ''}
                </span>
              </div>
              <Button
                type="button"
                variant="secondary"
                style={{ fontSize: '0.78rem', padding: '0.3rem 0.6rem' }}
                onClick={() => setAllowScheduleSwitch(true)}
              >
                Change Schedule
              </Button>
            </div>
          ) : (
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: '0.85rem' }}>
              <FormField label="Assigned Course Offering" htmlFor="att-offering" required>
                <select
                  id="att-offering"
                  className="field-input"
                  value={startForm.courseOfferingId}
                  onChange={(e) => {
                    const nextOfferingId = e.target.value;
                    const firstSchedule = schedules.find((s) => String(s.courseOfferingId) === nextOfferingId);
                    setStartForm((prev) => ({
                      ...prev,
                      courseOfferingId: nextOfferingId,
                      scheduleId: firstSchedule ? String(firstSchedule.scheduleId) : '',
                    }));
                  }}
                  required
                >
                  <option value="">Select Course Offering</option>
                  {courses.map((c) => (
                    <option key={c.courseOfferingId} value={c.courseOfferingId}>
                      {c.courseCode} — {c.sectionName} ({c.offeringCode})
                    </option>
                  ))}
                </select>
              </FormField>

              <FormField label="Section (Auto-populated)" htmlFor="att-section">
                <input
                  id="att-section"
                  type="text"
                  className="field-input"
                  readOnly
                  disabled
                  value={
                    selectedCourseInfo
                      ? `${selectedCourseInfo.batchName} / ${selectedCourseInfo.sectionName}`
                      : 'Select Course Offering'
                  }
                  style={{ backgroundColor: '#f8fafc', fontWeight: 600 }}
                />
              </FormField>

              <FormField label="Class Schedule" htmlFor="att-schedule" required>
                <select
                  id="att-schedule"
                  className="field-input"
                  value={startForm.scheduleId}
                  onChange={(e) => setStartForm((prev) => ({ ...prev, scheduleId: e.target.value }))}
                  required
                >
                  <option value="">Select Schedule</option>
                  {schedulesForSelectedCourse.map((s) => (
                    <option key={s.scheduleId} value={s.scheduleId}>
                      {s.dayName} ({s.startTime.slice(0, 5)}–{s.endTime.slice(0, 5)}) {s.room ? `• ${s.room}` : ''}
                    </option>
                  ))}
                </select>
              </FormField>
            </div>
          )}

          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: '0.85rem' }}>
            <FormField label="Session Date" htmlFor="att-date" required>
              <input
                id="att-date"
                type="date"
                className="field-input"
                value={startForm.sessionDate}
                onChange={(e) => setStartForm((prev) => ({ ...prev, sessionDate: e.target.value }))}
                required
              />
            </FormField>

            <FormField label="Start Time (Optional)" htmlFor="att-start-time">
              <input
                id="att-start-time"
                type="time"
                className="field-input"
                value={startForm.startTime}
                onChange={(e) => setStartForm((prev) => ({ ...prev, startTime: e.target.value }))}
              />
            </FormField>
          </div>

          {selectedSchedule && (
            <p style={{ margin: 0, fontSize: '0.82rem', color: 'var(--text-secondary)' }}>
              Schedule effective window: {selectedSchedule.effectiveFrom} → {selectedSchedule.effectiveTo || 'Open'}
            </p>
          )}
          {weekdayMismatchWarning && (
            <p style={{ margin: 0, fontSize: '0.82rem', color: 'var(--warning)', fontWeight: 600 }}>
              {weekdayMismatchWarning}
            </p>
          )}

          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.65rem', paddingTop: '0.5rem', borderTop: '1px solid var(--border-color)' }}>
            <Button type="button" variant="secondary" onClick={closeStartModal} disabled={submitting}>
              Cancel
            </Button>
            <Button type="submit" disabled={submitting || !startForm.scheduleId || Boolean(preExistingSession)}>
              {submitting ? 'Opening...' : 'Start Attendance Session'}
            </Button>
          </div>
        </form>
      </Modal>

      {activeSession && (
        <div className="card" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', flexWrap: 'wrap', gap: '0.75rem' }}>
            <div>
              <div style={{ display: 'flex', alignItems: 'center', gap: '0.6rem', flexWrap: 'wrap' }}>
                <h2 style={{ margin: 0, fontSize: '1.12rem' }}>
                  {activeSession.session.courseCode} — {activeSession.session.courseTitle} ({activeSession.session.sectionName})
                </h2>
                <span
                  className="badge"
                  style={{
                    background: activeSession.session.sessionStatus === 'Open' ? '#e8f1ff' : 'var(--success-bg)',
                    color: activeSession.session.sessionStatus === 'Open' ? '#1d4ed8' : 'var(--success)',
                  }}
                >
                  {activeSession.session.sessionStatus}
                </span>
                {hasUnsavedChanges && (
                  <span className="badge" style={{ background: 'var(--warning-bg)', color: 'var(--warning)' }}>
                    Unsaved changes
                  </span>
                )}
              </div>
              <p style={{ margin: '0.25rem 0 0', fontSize: '0.88rem', color: 'var(--text-secondary)' }}>
                Date: {activeSession.session.sessionDate} • Time: {activeSession.session.startTime.slice(0, 5)}
                {activeSession.session.endTime ? `–${activeSession.session.endTime.slice(0, 5)}` : ''}
                {activeSession.room ? ` • Room: ${activeSession.room}` : ''}
              </p>
            </div>

            <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap', alignItems: 'center' }}>
              <span className="badge" style={statusBadgeStyle('Present')}>Present: {liveCounts.present}</span>
              <span className="badge" style={statusBadgeStyle('Absent')}>Absent: {liveCounts.absent}</span>
              <span className="badge" style={statusBadgeStyle('Late')}>Late: {liveCounts.late}</span>
              <Button variant="secondary" onClick={() => setActiveSession(null)}>Close Panel</Button>
            </div>
          </div>

          {activeSession.session.sessionStatus === 'Open' && (
            <div style={{ display: 'flex', gap: '0.65rem', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', padding: '0.65rem 0.85rem', background: '#f8fafc', borderRadius: 'var(--radius-sm)', border: '1px solid var(--border-color)' }}>
              <span style={{ fontSize: '0.86rem', color: 'var(--text-secondary)' }}>
                All enrolled students start marked as Present. Adjust Absent or Late students before saving.
              </span>
              <div style={{ display: 'flex', gap: '0.55rem', flexWrap: 'wrap', alignItems: 'center' }}>
                <input
                  type="time"
                  className="field-input"
                  style={{ width: 'auto', padding: '0.38rem 0.55rem', fontSize: '0.84rem' }}
                  value={completionEndTime}
                  onChange={(e) => setCompletionEndTime(e.target.value)}
                  aria-label="Session end time"
                  title="Optional end time when completing"
                />
                <Button type="button" variant="secondary" onClick={markAllPresent} disabled={submitting}>
                  Mark All Present
                </Button>
                <Button type="button" variant="secondary" onClick={() => handleSaveSession(false)} disabled={submitting}>
                  Save Progress
                </Button>
                <Button type="button" onClick={() => setCompleteConfirmOpen(true)} disabled={submitting}>
                  Complete Attendance
                </Button>
              </div>
            </div>
          )}

          <Modal
            open={completeConfirmOpen}
            title="Confirm Complete Attendance"
            onClose={() => {
              if (!submitting) setCompleteConfirmOpen(false);
            }}
            maxWidth="480px"
          >
            {activeSession && (
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.9rem' }}>
                <p style={{ margin: 0, fontSize: '0.92rem', color: 'var(--text-primary)' }}>
                  Complete attendance for <strong>{activeSession.session.courseCode}</strong> ({activeSession.session.sectionName}) on{' '}
                  <strong>{activeSession.session.sessionDate}</strong>?
                </p>
                <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                  <span className="badge" style={statusBadgeStyle('Present')}>Present: {liveCounts.present}</span>
                  <span className="badge" style={statusBadgeStyle('Absent')}>Absent: {liveCounts.absent}</span>
                  <span className="badge" style={statusBadgeStyle('Late')}>Late: {liveCounts.late}</span>
                </div>
                <p style={{ margin: 0, fontSize: '0.84rem', color: 'var(--text-secondary)' }}>
                  Completed sessions are locked against bulk editing. Any later changes must go through the audited <strong>View &amp; Correct</strong> workflow with a required reason.
                </p>
                <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.6rem', paddingTop: '0.65rem', borderTop: '1px solid var(--border-color)' }}>
                  <Button type="button" variant="secondary" disabled={submitting} onClick={() => setCompleteConfirmOpen(false)}>
                    Cancel
                  </Button>
                  <Button type="button" disabled={submitting} onClick={() => handleSaveSession(true)}>
                    {submitting ? 'Completing...' : 'Confirm & Complete'}
                  </Button>
                </div>
              </div>
            )}
          </Modal>

          <div style={{ display: 'flex', gap: '0.65rem', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center' }}>
            <input
              type="search"
              className="field-input"
              style={{ maxWidth: '280px' }}
              placeholder="Search student ID or name..."
              value={rosterSearch}
              onChange={(e) => setRosterSearch(e.target.value)}
            />
            <div style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap' }}>
              {['All', ...STATUS_OPTIONS].map((st) => (
                <Button
                  key={st}
                  type="button"
                  variant={rosterStatusFilter === st ? 'primary' : 'secondary'}
                  style={{ fontSize: '0.8rem', padding: '0.35rem 0.7rem' }}
                  onClick={() => setRosterStatusFilter(st)}
                >
                  {st}
                </Button>
              ))}
            </div>
          </div>

          <div className="table-wrapper">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Student ID</th>
                  <th>Student Name</th>
                  <th>Attendance Status</th>
                  <th>Remarks</th>
                  <th>Correction / Audit</th>
                </tr>
              </thead>
              <tbody>
                {filteredSessionRecords.length === 0 ? (
                  <tr>
                    <td colSpan={5} style={{ textAlign: 'center', color: 'var(--text-secondary)', padding: '1.25rem' }}>
                      No students match the current roll-call filter.
                    </td>
                  </tr>
                ) : (
                  filteredSessionRecords.map((rec) => {
                    const isOpen = activeSession.session.sessionStatus === 'Open';
                    const currentStatus = isOpen
                      ? (draftRecords[rec.attendanceRecordId]?.attendanceStatus || rec.attendanceStatus)
                      : rec.attendanceStatus;
                    const currentRemarks = isOpen
                      ? (draftRecords[rec.attendanceRecordId]?.remarks ?? '')
                      : (rec.remarks || '—');

                    return (
                      <tr key={rec.attendanceRecordId}>
                        <td><strong>{rec.studentNumber}</strong></td>
                        <td>{rec.studentName}</td>
                        <td>
                          {isOpen ? (
                            <div style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap' }}>
                              {STATUS_OPTIONS.map((opt) => {
                                const selected = currentStatus === opt;
                                return (
                                  <button
                                    key={opt}
                                    type="button"
                                    onClick={() => setRecordStatus(rec.attendanceRecordId, opt)}
                                    style={{
                                      padding: '0.3rem 0.65rem',
                                      borderRadius: '6px',
                                      border: selected ? '1px solid transparent' : '1px solid var(--border-color)',
                                      cursor: 'pointer',
                                      fontWeight: selected ? 700 : 500,
                                      fontSize: '0.82rem',
                                      background: selected ? statusBadgeStyle(opt).background : '#ffffff',
                                      color: selected ? statusBadgeStyle(opt).color : 'var(--text-secondary)',
                                    }}
                                  >
                                    {opt}
                                  </button>
                                );
                              })}
                            </div>
                          ) : (
                            <span className="badge" style={statusBadgeStyle(currentStatus)}>
                              {currentStatus}
                            </span>
                          )}
                        </td>
                        <td>
                          {isOpen ? (
                            <input
                              type="text"
                              className="field-input"
                              style={{ minWidth: '170px', padding: '0.35rem 0.55rem' }}
                              maxLength={250}
                              placeholder="Optional note..."
                              value={currentRemarks}
                              onChange={(e) => setRecordRemarks(rec.attendanceRecordId, e.target.value)}
                            />
                          ) : (
                            <span>{currentRemarks}</span>
                          )}
                        </td>
                        <td>
                          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.35rem' }}>
                            {!isOpen && (
                              <Button variant="secondary" onClick={() => beginCorrection(rec)}>
                                Correct Record
                              </Button>
                            )}
                            {rec.changes?.length > 0 && (
                              <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>
                                {rec.changes.map((chg) => (
                                  <div key={chg.attendanceChangeId}>
                                    <strong>{chg.previousStatus} → {chg.newStatus}</strong>: “{chg.changeReason}”
                                    {' '}({chg.changedByName}
                                    {chg.changedAt ? ` • ${new Date(chg.changedAt).toLocaleString()}` : ''})
                                  </div>
                                ))}
                              </div>
                            )}
                          </div>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>

          <Modal
            open={Boolean(correctionTarget)}
            title={
              correctionTarget
                ? `Correct Attendance — ${correctionTarget.studentName}`
                : 'Correct Attendance'
            }
            onClose={closeCorrectionModal}
            maxWidth="560px"
          >
            {correctionTarget && (
              <form onSubmit={submitCorrection} noValidate style={{ display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
                {correctionError && (
                  <AlertBanner type="error" message={correctionError} onClose={() => setCorrectionError('')} />
                )}

                <div
                  style={{
                    padding: '0.75rem 0.9rem',
                    borderRadius: 'var(--radius-sm)',
                    background: '#f8fafc',
                    border: '1px solid var(--border-color)',
                    fontSize: '0.86rem',
                    display: 'flex',
                    justifyContent: 'space-between',
                    alignItems: 'center',
                    flexWrap: 'wrap',
                    gap: '0.5rem',
                  }}
                >
                  <div>
                    <strong>{correctionTarget.studentName}</strong> ({correctionTarget.studentNumber})
                    <div style={{ color: 'var(--text-secondary)', fontSize: '0.8rem', marginTop: '0.15rem' }}>
                      Corrections update the existing record and append an audit entry in AttendanceChanges.
                    </div>
                  </div>
                  <span className="badge" style={statusBadgeStyle(correctionTarget.attendanceStatus)}>
                    Current: {correctionTarget.attendanceStatus}
                  </span>
                </div>

                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: '0.75rem' }}>
                  <FormField label="New Status" htmlFor="corr-status" required>
                    <select
                      id="corr-status"
                      className="field-input"
                      disabled={submitting}
                      value={correctionForm.newStatus}
                      onChange={(e) => setCorrectionForm((prev) => ({ ...prev, newStatus: e.target.value }))}
                      required
                    >
                      {STATUS_OPTIONS.filter((st) => st !== correctionTarget.attendanceStatus).map((st) => (
                        <option key={st} value={st}>{st}</option>
                      ))}
                    </select>
                  </FormField>

                  <FormField label="Remarks (Optional)" htmlFor="corr-remarks">
                    <input
                      id="corr-remarks"
                      type="text"
                      className="field-input"
                      disabled={submitting}
                      maxLength={250}
                      placeholder="Optional note..."
                      value={correctionForm.remarks}
                      onChange={(e) => setCorrectionForm((prev) => ({ ...prev, remarks: e.target.value }))}
                    />
                  </FormField>
                </div>

                <FormField
                  id="corr-reason"
                  label="Correction Reason"
                  value={correctionForm.changeReason}
                  disabled={submitting}
                  error={correctionReasonError}
                  placeholder="Required reason for attendance correction..."
                  onChange={(e) => {
                    setCorrectionForm((prev) => ({ ...prev, changeReason: e.target.value }));
                    if (correctionReasonError) setCorrectionReasonError('');
                  }}
                  required
                />

                <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.6rem', paddingTop: '0.65rem', borderTop: '1px solid var(--border-color)' }}>
                  <Button type="button" variant="secondary" disabled={submitting} onClick={closeCorrectionModal}>
                    Cancel
                  </Button>
                  <Button type="submit" disabled={submitting}>
                    {submitting ? 'Updating...' : 'Save Correction'}
                  </Button>
                </div>
              </form>
            )}
          </Modal>
        </div>
      )}

      <div className="card">
        <h2 style={{ margin: '0 0 0.9rem', fontSize: '1.05rem' }}>Attendance History</h2>
        <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', marginBottom: '1rem', alignItems: 'center' }}>
          <select
            className="field-input"
            style={{ maxWidth: '250px' }}
            value={filters.courseOfferingId}
            onChange={(e) => setFilters((prev) => ({ ...prev, courseOfferingId: e.target.value }))}
            aria-label="Filter history by course offering"
          >
            <option value="">All Assigned Offerings</option>
            {courses.map((c) => (
              <option key={c.courseOfferingId} value={c.courseOfferingId}>
                {c.courseCode} — {c.sectionName} ({c.offeringCode})
              </option>
            ))}
          </select>

          <select
            className="field-input"
            style={{ maxWidth: '170px' }}
            value={filters.sectionName}
            onChange={(e) => setFilters((prev) => ({ ...prev, sectionName: e.target.value }))}
            aria-label="Filter history by section"
          >
            <option value="">All Sections</option>
            {availableSections.map((sec) => (
              <option key={sec} value={sec}>{sec}</option>
            ))}
          </select>

          <input
            type="date"
            className="field-input"
            style={{ maxWidth: '165px' }}
            value={filters.fromDate}
            onChange={(e) => setFilters((prev) => ({ ...prev, fromDate: e.target.value }))}
            aria-label="From date"
          />

          <input
            type="date"
            className="field-input"
            style={{ maxWidth: '165px' }}
            value={filters.toDate}
            onChange={(e) => setFilters((prev) => ({ ...prev, toDate: e.target.value }))}
            aria-label="To date"
          />

          <select
            className="field-input"
            style={{ maxWidth: '155px' }}
            value={filters.status}
            onChange={(e) => setFilters((prev) => ({ ...prev, status: e.target.value }))}
            aria-label="Filter history by session status"
          >
            <option value="">All Statuses</option>
            <option value="Open">Open</option>
            <option value="Completed">Completed</option>
          </select>

          {(filters.courseOfferingId || filters.sectionName || filters.fromDate || filters.toDate || filters.status) && (
            <Button
              type="button"
              variant="secondary"
              onClick={() =>
                setFilters({ courseOfferingId: '', sectionName: '', fromDate: '', toDate: '', status: '' })
              }
            >
              Reset Filters
            </Button>
          )}
        </div>

        {loading ? (
          <LoadingSpinner label="Loading attendance history..." />
        ) : (
          <DataTable
            keyField="attendanceSessionId"
            emptyMessage="No attendance sessions recorded yet for your filters."
            columns={[
              { key: 'sessionDate', header: 'Date' },
              {
                key: 'courseCode',
                header: 'Course & Section',
                render: (row) => `${row.courseCode} — ${row.sectionName} (${row.offeringCode})`,
              },
              {
                key: 'time',
                header: 'Time',
                render: (row) => `${row.startTime.slice(0, 5)}${row.endTime ? `–${row.endTime.slice(0, 5)}` : ''}`,
              },
              {
                key: 'sessionStatus',
                header: 'Status',
                render: (row) => (
                  <span
                    className="badge"
                    style={{
                      background: row.sessionStatus === 'Open' ? '#e8f1ff' : 'var(--success-bg)',
                      color: row.sessionStatus === 'Open' ? '#1d4ed8' : 'var(--success)',
                    }}
                  >
                    {row.sessionStatus}
                  </span>
                ),
              },
              {
                key: 'counts',
                header: 'P / A / L',
                render: (row) => `${row.presentCount} / ${row.absentCount} / ${row.lateCount}`,
              },
              {
                key: 'actions',
                header: 'Actions',
                render: (row) => (
                  <ActionMenu
                    items={[
                      {
                        key: 'open',
                        label: row.sessionStatus === 'Open' ? 'Resume Marking' : 'View & Correct',
                        onClick: () => openExistingSession(row.attendanceSessionId),
                      },
                    ]}
                  />
                ),
              },
            ]}
            rows={filteredHistorySessions}
          />
        )}
      </div>
    </section>
  );
}
