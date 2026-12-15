import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import ActionMenu from '../../../components/common/ActionMenu';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import FormField from '../../../components/common/FormField';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import Modal from '../../../components/common/Modal';
import PageHeader from '../../../components/common/PageHeader';
import {
  ClockTimeField,
  DayCalendarField,
  DAYS,
  DropdownSelectField,
  getIsoWeekdayFromDate,
  parseTimeToMinutes,
} from '../components/SchedulePickers';
import {
  activateSchedule,
  createSchedule,
  deactivateSchedule,
  getMyCourses,
  getSchedules,
  updateSchedule,
} from '../services/instructorService';
import { getLocalTodayDate } from '../utils/instructorUi';

function createInitialForm(offeringId = '') {
  const today = getLocalTodayDate();
  const todayWeekday = getIsoWeekdayFromDate(today) || 1;
  return {
    courseOfferingId: offeringId,
    dayOfWeek: String(todayWeekday),
    startTime: '08:30',
    endTime: '10:30',
    room: '',
    effectiveFrom: today,
    effectiveTo: '',
  };
}

function formatTime12hLabel(timeStr) {
  const total = parseTimeToMinutes(timeStr);
  if (total === null) return timeStr || '—';
  const hh24 = Math.floor(total / 60);
  const mm = String(total % 60).padStart(2, '0');
  const period = hh24 >= 12 ? 'PM' : 'AM';
  const hh12 = hh24 % 12 === 0 ? 12 : hh24 % 12;
  return `${String(hh12).padStart(2, '0')}:${mm} ${period}`;
}

function validateScheduleForm(form, submitAttempted = false) {
  const errors = {};
  if (submitAttempted && !form.courseOfferingId) {
    errors.courseOfferingId = 'Please select an assigned course offering.';
  }

  const dayNum = Number(form.dayOfWeek);
  if (!dayNum || dayNum < 1 || dayNum > 7) {
    errors.dayOfWeek = 'Select a valid day of the week.';
  }

  if (!form.effectiveFrom) {
    errors.effectiveFrom = 'Effective From date is required.';
  }

  const startMins = parseTimeToMinutes(form.startTime);
  const endMins = parseTimeToMinutes(form.endTime);
  if (startMins === null) {
    errors.startTime = 'Start time is required.';
  }
  if (endMins === null) {
    errors.endTime = 'End time is required.';
  } else if (startMins !== null && endMins <= startMins) {
    errors.endTime = 'End time must be later than start time.';
  }

  if (form.effectiveFrom && form.effectiveTo && form.effectiveTo < form.effectiveFrom) {
    errors.effectiveTo = 'Effective To date cannot be earlier than Effective From date.';
  }

  if (form.room && form.room.trim().length > 50) {
    errors.room = 'Room name must not exceed 50 characters.';
  }

  return errors;
}

function mapBackendScheduleError(message, details = []) {
  const combined = [message, ...details].filter(Boolean).join(' ').toLowerCase();
  const mapped = {};
  if (combined.includes('offering')) mapped.courseOfferingId = message;
  if (combined.includes('day')) mapped.dayOfWeek = message;
  if (combined.includes('end time') || combined.includes('endtime')) mapped.endTime = message;
  if (combined.includes('effective') && combined.includes('to')) mapped.effectiveTo = message;
  if (combined.includes('room conflict') || combined.includes('room must')) mapped.room = message;
  return mapped;
}

export default function InstructorClassesPage() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const initialOffering = searchParams.get('offeringId') || '';

  const [courses, setCourses] = useState([]);
  const [allSchedules, setAllSchedules] = useState([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [modalError, setModalError] = useState('');
  const [fieldErrors, setFieldErrors] = useState({});
  const [success, setSuccess] = useState('');

  const [viewMode, setViewMode] = useState('table');
  const [filterOffering, setFilterOffering] = useState(initialOffering);
  const [filterDay, setFilterDay] = useState('');
  const [filterStatus, setFilterStatus] = useState('');

  const [modalOpen, setModalOpen] = useState(false);
  const [editingId, setEditingId] = useState(null);
  const [detailSchedule, setDetailSchedule] = useState(null);
  const [activePopover, setActivePopover] = useState(null);
  const [form, setForm] = useState(() => createInitialForm(initialOffering));
  const formRef = useRef(null);

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [c, sch] = await Promise.all([
        getMyCourses({ isActive: true }),
        getSchedules({}),
      ]);
      setCourses(c);
      setAllSchedules(sch);
    } catch (err) {
      setError(err.message || 'Unable to load class schedules.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  useEffect(() => {
    if (!activePopover) return undefined;
    function handleOutsideMouseDown(event) {
      if (!event.target.closest?.('.picker-field')) {
        setActivePopover(null);
      }
    }
    document.addEventListener('mousedown', handleOutsideMouseDown);
    return () => document.removeEventListener('mousedown', handleOutsideMouseDown);
  }, [activePopover]);

  const schedules = useMemo(() => {
    return allSchedules.filter((sch) => {
      if (filterOffering && String(sch.courseOfferingId) !== String(filterOffering)) return false;
      if (filterDay && String(sch.dayOfWeek) !== String(filterDay)) return false;
      if (filterStatus === 'true' && !sch.isActive) return false;
      if (filterStatus === 'false' && sch.isActive) return false;
      return true;
    });
  }, [allSchedules, filterOffering, filterDay, filterStatus]);

  function openCreateModal(presetDay = null) {
    setModalError('');
    setFieldErrors({});
    setActivePopover(null);
    setEditingId(null);
    const defaultOfferingId =
      filterOffering || (courses.length === 1 ? String(courses[0].courseOfferingId) : '');
    const initial = createInitialForm(defaultOfferingId);
    if (presetDay) {
      initial.dayOfWeek = String(presetDay);
    }
    setForm(initial);
    setModalOpen(true);
  }

  function startEdit(row) {
    setModalError('');
    setFieldErrors({});
    setActivePopover(null);
    setDetailSchedule(null);
    setEditingId(row.scheduleId);
    setForm({
      courseOfferingId: String(row.courseOfferingId),
      dayOfWeek: String(row.dayOfWeek),
      startTime: row.startTime.slice(0, 5),
      endTime: row.endTime.slice(0, 5),
      room: row.room || '',
      effectiveFrom: row.effectiveFrom,
      effectiveTo: row.effectiveTo || '',
    });
    setModalOpen(true);
  }

  function closeModal() {
    if (saving) return;
    setActivePopover(null);
    setModalOpen(false);
    setEditingId(null);
    setModalError('');
    setFieldErrors({});
  }

  function updateFormField(patch) {
    setForm((prev) => {
      const next = { ...prev, ...patch };
      const immediate = validateScheduleForm(next, false);
      setFieldErrors(immediate);
      return next;
    });
    setModalError('');
  }

  const offeringDropdownOptions = useMemo(
    () =>
      courses.map((c) => ({
        value: String(c.courseOfferingId),
        label: `${c.courseCode} — ${c.courseTitle} (${c.sectionName})`,
        subLabel: `${c.batchName} • ${c.offeringCode} • ${c.semesterName} • ${c.enrolledStudentCount} students`,
      })),
    [courses],
  );

  const selectedCourse = useMemo(
    () => courses.find((c) => String(c.courseOfferingId) === String(form.courseOfferingId)) || null,
    [courses, form.courseOfferingId],
  );

  // Live intelligent conflict detection across instructor offerings, same offering, and room
  const conflictingSchedules = useMemo(() => {
    const newStart = parseTimeToMinutes(form.startTime);
    const newEnd = parseTimeToMinutes(form.endTime);
    if (newStart === null || newEnd === null || newEnd <= newStart || !form.effectiveFrom) return [];

    const targetDay = Number(form.dayOfWeek);
    const newEffFrom = form.effectiveFrom;
    const newEffTo = form.effectiveTo || '9999-12-31';
    const normalizedRoom = form.room.trim().toLowerCase();

    return allSchedules
      .filter((sch) => {
        if (!sch.isActive || sch.scheduleId === editingId || sch.dayOfWeek !== targetDay) {
          return false;
        }
        const schStart = parseTimeToMinutes(sch.startTime.slice(0, 5));
        const schEnd = parseTimeToMinutes(sch.endTime.slice(0, 5));
        if (schStart === null || schEnd === null) return false;
        // Strict inequality allows exact back-to-back consecutive classes (e.g., 10:30 end & 10:30 start)
        const timeOverlaps = newStart < schEnd && newEnd > schStart;
        if (!timeOverlaps) return false;

        const schEffFrom = sch.effectiveFrom;
        const schEffTo = sch.effectiveTo || '9999-12-31';
        return newEffFrom <= schEffTo && schEffFrom <= newEffTo;
      })
      .map((sch) => {
        const sameOffering = String(sch.courseOfferingId) === String(form.courseOfferingId);
        const sameRoom = Boolean(
          normalizedRoom && sch.room && sch.room.trim().toLowerCase() === normalizedRoom,
        );
        const reason = sameOffering
          ? 'Same course offering'
          : sameRoom
            ? `Room conflict (${sch.room})`
            : 'Instructor schedule overlap';
        return { ...sch, conflictReason: reason };
      });
  }, [allSchedules, editingId, form.courseOfferingId, form.dayOfWeek, form.startTime, form.endTime, form.effectiveFrom, form.effectiveTo, form.room]);

  async function handleSubmit(e) {
    e.preventDefault();
    if (saving) return;

    setActivePopover(null);
    setModalError('');
    setSuccess('');

    const validationErrors = validateScheduleForm(form, true);
    if (Object.keys(validationErrors).length > 0) {
      setFieldErrors(validationErrors);
      setModalError('Please correct the highlighted fields below.');
      return;
    }

    if (conflictingSchedules.length > 0) {
      const first = conflictingSchedules[0];
      setModalError(
        `${first.conflictReason}: ${first.courseCode} (${first.sectionName}) already meets on ${first.dayName} from ${formatTime12hLabel(first.startTime.slice(0, 5))} to ${formatTime12hLabel(first.endTime.slice(0, 5))}.`,
      );
      return;
    }

    setSaving(true);
    try {
      if (editingId) {
        await updateSchedule(editingId, {
          dayOfWeek: Number(form.dayOfWeek),
          startTime: `${form.startTime}:00`,
          endTime: `${form.endTime}:00`,
          room: form.room.trim() || null,
          effectiveFrom: form.effectiveFrom,
          effectiveTo: form.effectiveTo || null,
        });
        setSuccess('Class schedule updated successfully.');
      } else {
        await createSchedule({
          courseOfferingId: Number(form.courseOfferingId),
          dayOfWeek: Number(form.dayOfWeek),
          startTime: `${form.startTime}:00`,
          endTime: `${form.endTime}:00`,
          room: form.room.trim() || null,
          effectiveFrom: form.effectiveFrom,
          effectiveTo: form.effectiveTo || null,
        });
        setSuccess('Class schedule created successfully.');
      }
      setModalOpen(false);
      setEditingId(null);
      setFieldErrors({});
      await loadData();
    } catch (err) {
      const msg = err.message || 'Unable to save class schedule.';
      setModalError(msg);
      const serverFieldMap = mapBackendScheduleError(msg, err.errors);
      if (Object.keys(serverFieldMap).length > 0) {
        setFieldErrors((prev) => ({ ...prev, ...serverFieldMap }));
      }
    } finally {
      setSaving(false);
    }
  }

  async function toggleStatus(row) {
    setError('');
    setSuccess('');
    try {
      if (row.isActive) {
        await deactivateSchedule(row.scheduleId);
        setSuccess('Schedule deactivated.');
      } else {
        await activateSchedule(row.scheduleId);
        setSuccess('Schedule activated.');
      }
      await loadData();
    } catch (err) {
      setError(err.message || 'Unable to update schedule status.');
    }
  }

  const timetableByDay = useMemo(() => {
    const map = new Map(DAYS.map((d) => [d.value, []]));
    schedules.forEach((sch) => {
      const list = map.get(sch.dayOfWeek) || [];
      list.push(sch);
      map.set(sch.dayOfWeek, list);
    });
    return map;
  }, [schedules]);

  const activeDaysSet = useMemo(() => {
    const set = new Set();
    allSchedules.forEach((sch) => {
      if (sch.isActive) set.add(sch.dayOfWeek);
    });
    return set;
  }, [allSchedules]);

  const selectedDayLabel = DAYS.find((d) => String(d.value) === String(form.dayOfWeek))?.label || '';
  const effectiveWeekdayMismatch = useMemo(() => {
    const effWeekday = getIsoWeekdayFromDate(form.effectiveFrom);
    return effWeekday && String(effWeekday) !== String(form.dayOfWeek);
  }, [form.effectiveFrom, form.dayOfWeek]);

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="My Classes & Schedules"
        subtitle="Create and maintain weekly class schedules for your assigned course offerings."
        action={
          <div className="quick-actions-bar">
            <div className="view-toggle" role="group" aria-label="Schedule display mode">
              <button
                type="button"
                className={`view-toggle-btn ${viewMode === 'table' ? 'active' : ''}`}
                onClick={() => setViewMode('table')}
              >
                Table View
              </button>
              <button
                type="button"
                className={`view-toggle-btn ${viewMode === 'timetable' ? 'active' : ''}`}
                onClick={() => setViewMode('timetable')}
              >
                Weekly Timetable
              </button>
            </div>
            <Button onClick={() => openCreateModal()} disabled={courses.length === 0}>
              Add Schedule
            </Button>
          </div>
        }
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}
      {success && <AlertBanner type="success" message={success} onClose={() => setSuccess('')} />}

      {!loading && courses.length === 0 && (
        <div className="alert-banner alert-warning">
          <span>No active course offerings are assigned to your account yet.</span>
          <Link to="/instructor/courses">
            <Button variant="secondary" style={{ fontSize: '0.82rem', padding: '0.35rem 0.75rem' }}>
              View My Courses
            </Button>
          </Link>
        </div>
      )}

      <Modal
        open={modalOpen}
        allowOverflow
        title={editingId ? 'Update Class Schedule' : 'Add New Class Schedule'}
        onClose={closeModal}
      >
        {modalError && (
          <div style={{ marginBottom: '1rem' }}>
            <AlertBanner type="error" message={modalError} onClose={() => setModalError('')} />
          </div>
        )}

        <form ref={formRef} onSubmit={handleSubmit} noValidate style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: '0.85rem' }}>
            <DropdownSelectField
              id="schedule-offering"
              label="Course Offering"
              placeholder="Select Assigned Course Offering"
              value={form.courseOfferingId}
              options={offeringDropdownOptions}
              disabled={Boolean(editingId) || saving}
              error={fieldErrors.courseOfferingId}
              isOpen={activePopover === 'offering'}
              onToggle={() => setActivePopover((prev) => (prev === 'offering' ? null : 'offering'))}
              onClose={() => setActivePopover(null)}
              onSelect={(offeringId) => updateFormField({ courseOfferingId: offeringId })}
            />

            <FormField label="Section (Auto-populated)" htmlFor="schedule-section">
              <input
                id="schedule-section"
                type="text"
                className="field-input"
                readOnly
                disabled
                value={
                  selectedCourse
                    ? `${selectedCourse.batchName} / ${selectedCourse.sectionName}`
                    : 'Auto-populated from Course Offering'
                }
                style={{ backgroundColor: '#f8fafc', color: 'var(--text-primary)', fontWeight: 600 }}
              />
            </FormField>

            <DayCalendarField
              id="schedule-day"
              dayOfWeek={form.dayOfWeek}
              effectiveFrom={form.effectiveFrom}
              activeDaysSet={activeDaysSet}
              error={fieldErrors.dayOfWeek}
              isOpen={activePopover === 'day'}
              onToggle={() => setActivePopover((prev) => (prev === 'day' ? null : 'day'))}
              onClose={() => setActivePopover(null)}
              onSelectWeekday={(nextDayStr) => updateFormField({ dayOfWeek: nextDayStr })}
              onSelectDate={(dateStr, isoWeekday) =>
                updateFormField({ effectiveFrom: dateStr, dayOfWeek: String(isoWeekday) })
              }
            />

            <FormField
              id="schedule-from"
              label="Effective From"
              type="date"
              value={form.effectiveFrom}
              onChange={(e) => updateFormField({ effectiveFrom: e.target.value })}
              error={fieldErrors.effectiveFrom}
              disabled={saving}
              required
            />

            <ClockTimeField
              id="schedule-start"
              label="Start Time"
              value={form.startTime}
              error={fieldErrors.startTime}
              isOpen={activePopover === 'startTime'}
              onToggle={() => setActivePopover((prev) => (prev === 'startTime' ? null : 'startTime'))}
              onClose={() => setActivePopover(null)}
              onChange={(nextTime) => updateFormField({ startTime: nextTime })}
            />

            <ClockTimeField
              id="schedule-end"
              label="End Time"
              value={form.endTime}
              error={fieldErrors.endTime}
              alignRight
              isOpen={activePopover === 'endTime'}
              onToggle={() => setActivePopover((prev) => (prev === 'endTime' ? null : 'endTime'))}
              onClose={() => setActivePopover(null)}
              referenceStartTime={form.startTime}
              onChange={(nextTime) => updateFormField({ endTime: nextTime })}
            />

            <FormField
              id="schedule-room"
              label="Room (Optional)"
              placeholder="e.g. Room 204"
              value={form.room}
              onChange={(e) => updateFormField({ room: e.target.value })}
              error={fieldErrors.room}
              disabled={saving}
            />

            <FormField
              id="schedule-to"
              label="Effective To (Optional)"
              type="date"
              value={form.effectiveTo}
              onChange={(e) => updateFormField({ effectiveTo: e.target.value })}
              error={fieldErrors.effectiveTo}
              disabled={saving}
            />
          </div>

          {selectedCourse && (
            <div
              style={{
                padding: '0.75rem 0.9rem',
                borderRadius: 'var(--radius-sm)',
                background: '#f8fafc',
                border: '1px solid var(--border-color)',
                fontSize: '0.84rem',
              }}
            >
              <div style={{ fontWeight: 700, color: 'var(--text-primary)', marginBottom: '0.25rem' }}>
                Schedule Summary
              </div>
              <div style={{ color: 'var(--text-secondary)', display: 'flex', flexWrap: 'wrap', gap: '0.35rem 1.15rem' }}>
                <span>
                  <strong>Course:</strong> {selectedCourse.courseCode} — {selectedCourse.courseTitle}
                </span>
                <span>
                  <strong>Section:</strong> {selectedCourse.batchName} / {selectedCourse.sectionName} ({selectedCourse.offeringCode})
                </span>
                <span>
                  <strong>When:</strong> {selectedDayLabel}, {formatTime12hLabel(form.startTime)} – {formatTime12hLabel(form.endTime)}
                </span>
                <span>
                  <strong>Room:</strong> {form.room.trim() || 'Not specified'}
                </span>
                <span>
                  <strong>Effective:</strong> {form.effectiveFrom || '—'} → {form.effectiveTo || 'Open'}
                </span>
              </div>
            </div>
          )}

          {effectiveWeekdayMismatch && (
            <p style={{ margin: 0, fontSize: '0.82rem', color: 'var(--text-secondary)' }}>
              Note: {form.effectiveFrom} does not fall on a {selectedDayLabel}. Upcoming occurrences will begin on the first {selectedDayLabel} on or after {form.effectiveFrom}.
            </p>
          )}

          {conflictingSchedules.length > 0 && (
            <div className="alert-banner alert-warning" role="status" style={{ fontSize: '0.84rem' }}>
              <div>
                <strong>Schedule Conflict Detected:</strong>{' '}
                {conflictingSchedules
                  .map(
                    (s) =>
                      `${s.conflictReason} — ${s.courseCode} (${s.sectionName}, ${formatTime12hLabel(s.startTime.slice(0, 5))}–${formatTime12hLabel(s.endTime.slice(0, 5))}${s.room ? `, ${s.room}` : ''})`,
                  )
                  .join(' | ')}
              </div>
            </div>
          )}

          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.65rem', paddingTop: '0.5rem', borderTop: '1px solid var(--border-color)' }}>
            <Button type="button" variant="secondary" onClick={closeModal} disabled={saving}>
              Cancel
            </Button>
            <Button type="submit" disabled={saving || courses.length === 0}>
              {saving ? 'Saving...' : editingId ? 'Save Changes' : 'Add Schedule'}
            </Button>
          </div>
        </form>
      </Modal>

      <Modal
        open={Boolean(detailSchedule)}
        title="Class Schedule Details"
        onClose={() => setDetailSchedule(null)}
        maxWidth="560px"
      >
        {detailSchedule && (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(210px, 1fr))', gap: '0.75rem', fontSize: '0.9rem' }}>
              <div>
                <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>Course</div>
                <strong>{detailSchedule.courseCode} — {detailSchedule.courseTitle}</strong>
              </div>
              <div>
                <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>Offering &amp; Section</div>
                <strong>{detailSchedule.batchName ? `${detailSchedule.batchName} / ` : ''}{detailSchedule.sectionName} ({detailSchedule.offeringCode})</strong>
              </div>
              <div>
                <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>Day &amp; Time</div>
                <strong>{detailSchedule.dayName}, {formatTime12hLabel(detailSchedule.startTime.slice(0, 5))} – {formatTime12hLabel(detailSchedule.endTime.slice(0, 5))}</strong>
              </div>
              <div>
                <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>Room</div>
                <strong>{detailSchedule.room || 'Not assigned'}</strong>
              </div>
              <div>
                <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>Effective Dates</div>
                <strong>{detailSchedule.effectiveFrom} → {detailSchedule.effectiveTo || 'Open'}</strong>
              </div>
              <div>
                <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>Recorded Sessions / Status</div>
                <strong>{detailSchedule.sessionCount} session(s) • {detailSchedule.isActive ? 'Active' : 'Inactive'}</strong>
              </div>
            </div>

            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.6rem', paddingTop: '0.75rem', borderTop: '1px solid var(--border-color)' }}>
              <Button variant="secondary" onClick={() => setDetailSchedule(null)}>Close</Button>
              <Button variant="secondary" onClick={() => startEdit(detailSchedule)}>Edit Schedule</Button>
              {detailSchedule.isActive && (
                <Link to={`/instructor/attendance?scheduleId=${detailSchedule.scheduleId}`}>
                  <Button>Take Attendance</Button>
                </Link>
              )}
            </div>
          </div>
        )}
      </Modal>

      <div className="card">
        <div className="filter-bar" style={{ marginBottom: '1rem' }}>
          <select
            className="field-input"
            style={{ flex: '1 1 230px', maxWidth: '300px' }}
            value={filterOffering}
            onChange={(e) => setFilterOffering(e.target.value)}
            aria-label="Filter schedules by course offering"
          >
            <option value="">All Assigned Courses</option>
            {courses.map((c) => (
              <option key={c.courseOfferingId} value={c.courseOfferingId}>
                {c.courseCode} — {c.sectionName} ({c.offeringCode})
              </option>
            ))}
          </select>

          <select
            className="field-input"
            style={{ flex: '0 1 170px', minWidth: '150px' }}
            value={filterDay}
            onChange={(e) => setFilterDay(e.target.value)}
            aria-label="Filter schedules by day of week"
          >
            <option value="">All Days</option>
            {DAYS.map((d) => (
              <option key={d.value} value={d.value}>{d.label}</option>
            ))}
          </select>

          <select
            className="field-input"
            style={{ flex: '0 1 165px', minWidth: '150px' }}
            value={filterStatus}
            onChange={(e) => setFilterStatus(e.target.value)}
            aria-label="Filter schedules by status"
          >
            <option value="">All Statuses</option>
            <option value="true">Active Only</option>
            <option value="false">Inactive Only</option>
          </select>

          {(filterOffering || filterDay || filterStatus) && (
            <Button
              variant="secondary"
              onClick={() => {
                setFilterOffering('');
                setFilterDay('');
                setFilterStatus('');
              }}
            >
              Reset Filters
            </Button>
          )}
        </div>

        {loading ? (
          <LoadingSpinner label="Loading schedules..." />
        ) : viewMode === 'timetable' ? (
          <div className="timetable-grid">
            {DAYS.map((day) => {
              const daySlots = timetableByDay.get(day.value) || [];
              return (
                <div key={day.value} className="timetable-day">
                  <div className="timetable-day-header">
                    <span>{day.label}</span>
                    <span>{daySlots.length}</span>
                  </div>
                  {daySlots.length === 0 ? (
                    <div style={{ display: 'flex', flexDirection: 'column', gap: '0.4rem' }}>
                      <span style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>No classes</span>
                      {courses.length > 0 && (
                        <button
                          type="button"
                          className="chip-btn"
                          style={{ alignSelf: 'flex-start', fontSize: '0.72rem' }}
                          onClick={() => openCreateModal(day.value)}
                        >
                          + Add {day.short}
                        </button>
                      )}
                    </div>
                  ) : (
                    daySlots.map((slot) => (
                      <div key={slot.scheduleId} className={`timetable-slot ${slot.isActive ? '' : 'inactive'}`}>
                        <div style={{ fontWeight: 700, color: 'var(--text-primary)' }}>
                          {slot.courseCode} • {slot.sectionName}
                        </div>
                        <div style={{ color: 'var(--text-secondary)' }}>
                          {slot.startTime.slice(0, 5)} – {slot.endTime.slice(0, 5)}
                        </div>
                        <div style={{ color: 'var(--text-secondary)', fontSize: '0.75rem' }}>
                          {slot.room || 'No room'} • {slot.sessionCount} session(s)
                        </div>
                        <div style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap', marginTop: '0.25rem' }}>
                          <Button
                            variant="secondary"
                            style={{ fontSize: '0.72rem', padding: '0.22rem 0.5rem' }}
                            onClick={() => setDetailSchedule(slot)}
                          >
                            Details
                          </Button>
                          <Button
                            variant="secondary"
                            style={{ fontSize: '0.72rem', padding: '0.22rem 0.5rem' }}
                            onClick={() => startEdit(slot)}
                          >
                            Edit
                          </Button>
                          {slot.isActive && (
                            <Link to={`/instructor/attendance?scheduleId=${slot.scheduleId}`}>
                              <Button style={{ fontSize: '0.72rem', padding: '0.22rem 0.5rem' }}>
                                Attend
                              </Button>
                            </Link>
                          )}
                        </div>
                      </div>
                    ))
                  )}
                </div>
              );
            })}
          </div>
        ) : (
          <DataTable
            keyField="scheduleId"
            emptyMessage="No class schedules match your filters."
            columns={[
              {
                key: 'courseCode',
                header: 'Course & Section',
                render: (row) => (
                  <div>
                    <strong>{row.courseCode}</strong> • {row.sectionName}
                    <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)' }}>{row.courseTitle}</div>
                  </div>
                ),
              },
              {
                key: 'dayTime',
                header: 'Day & Time',
                render: (row) => `${row.dayName}, ${row.startTime.slice(0, 5)} – ${row.endTime.slice(0, 5)}`,
              },
              {
                key: 'room',
                header: 'Room',
                render: (row) => row.room || '—',
              },
              {
                key: 'effective',
                header: 'Effective Dates',
                render: (row) => `${row.effectiveFrom} → ${row.effectiveTo || 'Open'}`,
              },
              {
                key: 'sessionCount',
                header: 'Sessions',
                render: (row) => `${row.sessionCount}`,
              },
              {
                key: 'isActive',
                header: 'Status',
                render: (row) => (
                  <span
                    className="badge"
                    style={{
                      background: row.isActive ? 'var(--success-bg)' : 'var(--danger-bg)',
                      color: row.isActive ? 'var(--success)' : 'var(--danger)',
                    }}
                  >
                    {row.isActive ? 'Active' : 'Inactive'}
                  </span>
                ),
              },
              {
                key: 'actions',
                header: 'Actions',
                render: (row) => (
                  <ActionMenu
                    items={[
                      row.isActive
                        ? {
                            key: 'attend',
                            label: 'Take Attendance',
                            tone: 'primary',
                            onClick: () => navigate(`/instructor/attendance?scheduleId=${row.scheduleId}`),
                          }
                        : null,
                      {
                        key: 'details',
                        label: 'View Details',
                        onClick: () => setDetailSchedule(row),
                      },
                      {
                        key: 'edit',
                        label: 'Edit',
                        onClick: () => startEdit(row),
                      },
                      {
                        key: 'toggle',
                        label: row.isActive ? 'Deactivate' : 'Activate',
                        tone: row.isActive ? 'danger' : 'default',
                        onClick: () => toggleStatus(row),
                      },
                    ]}
                  />
                ),
              },
            ]}
            rows={schedules}
          />
        )}
      </div>
    </section>
  );
}
