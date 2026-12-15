import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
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
  getNextDateForWeekday,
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

export default function InstructorClassesPage() {
  const [searchParams] = useSearchParams();
  const initialOffering = searchParams.get('offeringId') || '';

  const [courses, setCourses] = useState([]);
  const [allSchedules, setAllSchedules] = useState([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [modalError, setModalError] = useState('');
  const [success, setSuccess] = useState('');

  const [viewMode, setViewMode] = useState('table');
  const [filterOffering, setFilterOffering] = useState(initialOffering);
  const [filterDay, setFilterDay] = useState('');
  const [filterStatus, setFilterStatus] = useState('');

  const [modalOpen, setModalOpen] = useState(false);
  const [editingId, setEditingId] = useState(null);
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
    setActivePopover(null);
    setEditingId(null);
    const defaultOfferingId =
      filterOffering || (courses.length === 1 ? String(courses[0].courseOfferingId) : '');
    const initial = createInitialForm(defaultOfferingId);
    if (presetDay) {
      initial.dayOfWeek = String(presetDay);
      initial.effectiveFrom = getNextDateForWeekday(getLocalTodayDate(), Number(presetDay));
    }
    setForm(initial);
    setModalOpen(true);
  }

  function startEdit(row) {
    setModalError('');
    setActivePopover(null);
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
  }

  function handleDayOfWeekChange(nextDayStr) {
    const nextDayNum = Number(nextDayStr);
    setForm((prev) => {
      if (editingId) {
        return { ...prev, dayOfWeek: nextDayStr };
      }
      const currentEffectiveWeekday = getIsoWeekdayFromDate(prev.effectiveFrom);
      const nextEffectiveFrom =
        currentEffectiveWeekday === nextDayNum
          ? prev.effectiveFrom
          : getNextDateForWeekday(getLocalTodayDate(), nextDayNum);
      return {
        ...prev,
        dayOfWeek: nextDayStr,
        effectiveFrom: nextEffectiveFrom,
      };
    });
  }

  function handleEffectiveFromChange(nextDateStr) {
    const weekday = getIsoWeekdayFromDate(nextDateStr);
    setForm((prev) => ({
      ...prev,
      effectiveFrom: nextDateStr,
      dayOfWeek: weekday ? String(weekday) : prev.dayOfWeek,
    }));
  }

  async function handleSubmit(e) {
    e.preventDefault();
    setActivePopover(null);
    setModalError('');
    setSuccess('');

    if (!form.courseOfferingId) {
      setModalError('Please select a course offering.');
      return;
    }

    if (form.endTime <= form.startTime) {
      setModalError('End time must be later than start time.');
      return;
    }

    if (form.effectiveTo && form.effectiveTo < form.effectiveFrom) {
      setModalError('Effective To date cannot be earlier than Effective From date.');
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
      await loadData();
    } catch (err) {
      setModalError(err.message || 'Unable to save class schedule.');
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

  const courseGroups = useMemo(() => {
    const map = new Map();
    courses.forEach((c) => {
      const key = `${c.courseId}-${c.semesterId}`;
      if (!map.has(key)) {
        map.set(key, {
          key,
          courseId: c.courseId,
          semesterId: c.semesterId,
          courseCode: c.courseCode,
          courseTitle: c.courseTitle,
          semesterName: c.semesterName,
          firstOfferingId: String(c.courseOfferingId),
          sectionCount: 1,
        });
      } else {
        map.get(key).sectionCount += 1;
      }
    });
    return Array.from(map.values());
  }, [courses]);

  const selectedCourse = useMemo(
    () => courses.find((c) => String(c.courseOfferingId) === String(form.courseOfferingId)) || null,
    [courses, form.courseOfferingId],
  );

  const selectedGroupKey = selectedCourse ? `${selectedCourse.courseId}-${selectedCourse.semesterId}` : '';

  const sectionOptions = useMemo(() => {
    if (!selectedCourse) return courses;
    return courses.filter(
      (c) => c.courseId === selectedCourse.courseId && c.semesterId === selectedCourse.semesterId,
    );
  }, [courses, selectedCourse]);

  const courseDropdownOptions = useMemo(
    () =>
      courseGroups.map((g) => ({
        value: g.key,
        label: `${g.courseCode} — ${g.courseTitle}`,
        subLabel: `${g.semesterName} • ${g.sectionCount} ${g.sectionCount === 1 ? 'section' : 'sections'}`,
      })),
    [courseGroups],
  );

  const sectionDropdownOptions = useMemo(
    () =>
      sectionOptions.map((c) => ({
        value: String(c.courseOfferingId),
        label: `${c.batchName} / ${c.sectionName}`,
        subLabel: `${c.courseCode} • ${c.offeringCode} • ${c.enrolledStudentCount} students`,
      })),
    [sectionOptions],
  );

  const conflictingSchedules = useMemo(() => {
    const newStart = parseTimeToMinutes(form.startTime);
    const newEnd = parseTimeToMinutes(form.endTime);
    if (newStart === null || newEnd === null || newEnd <= newStart) return [];
    const targetDay = Number(form.dayOfWeek);
    return allSchedules.filter((sch) => {
      if (!sch.isActive || sch.scheduleId === editingId || sch.dayOfWeek !== targetDay) {
        return false;
      }
      const schStart = parseTimeToMinutes(sch.startTime.slice(0, 5));
      const schEnd = parseTimeToMinutes(sch.endTime.slice(0, 5));
      if (schStart === null || schEnd === null) return false;
      return newStart < schEnd && newEnd > schStart;
    });
  }, [allSchedules, editingId, form.dayOfWeek, form.startTime, form.endTime]);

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

        <form ref={formRef} onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: '0.85rem' }}>
            <DropdownSelectField
              id="schedule-offering"
              label="Course Offering"
              placeholder="Select Course Offering"
              value={selectedGroupKey}
              options={courseDropdownOptions}
              disabled={Boolean(editingId)}
              isOpen={activePopover === 'offering'}
              onToggle={() => setActivePopover((prev) => (prev === 'offering' ? null : 'offering'))}
              onClose={() => setActivePopover(null)}
              onSelect={(groupKey) => {
                const group = courseGroups.find((g) => g.key === groupKey);
                setForm((prev) => ({
                  ...prev,
                  courseOfferingId: group ? group.firstOfferingId : '',
                }));
              }}
            />

            <DropdownSelectField
              id="schedule-section"
              label="Section"
              placeholder="Select Section"
              value={form.courseOfferingId}
              options={sectionDropdownOptions}
              disabled={Boolean(editingId) || sectionOptions.length === 0}
              alignRight
              isOpen={activePopover === 'section'}
              onToggle={() => setActivePopover((prev) => (prev === 'section' ? null : 'section'))}
              onClose={() => setActivePopover(null)}
              onSelect={(offeringId) => setForm((prev) => ({ ...prev, courseOfferingId: offeringId }))}
            />

            <DayCalendarField
              id="schedule-day"
              dayOfWeek={form.dayOfWeek}
              effectiveFrom={form.effectiveFrom}
              activeDaysSet={activeDaysSet}
              isOpen={activePopover === 'day'}
              onToggle={() => setActivePopover((prev) => (prev === 'day' ? null : 'day'))}
              onClose={() => setActivePopover(null)}
              onSelectWeekday={handleDayOfWeekChange}
              onSelectDate={(dateStr, isoWeekday) => {
                setForm((prev) => ({
                  ...prev,
                  effectiveFrom: dateStr,
                  dayOfWeek: String(isoWeekday),
                }));
              }}
            />

            <FormField label="Effective From" htmlFor="schedule-from" required>
              <input
                id="schedule-from"
                type="date"
                className="field-input"
                value={form.effectiveFrom}
                onChange={(e) => handleEffectiveFromChange(e.target.value)}
                required
              />
            </FormField>

            <ClockTimeField
              id="schedule-start"
              label="Start Time"
              value={form.startTime}
              isOpen={activePopover === 'startTime'}
              onToggle={() => setActivePopover((prev) => (prev === 'startTime' ? null : 'startTime'))}
              onClose={() => setActivePopover(null)}
              onChange={(nextTime) => setForm((prev) => ({ ...prev, startTime: nextTime }))}
            />

            <ClockTimeField
              id="schedule-end"
              label="End Time"
              value={form.endTime}
              alignRight
              isOpen={activePopover === 'endTime'}
              onToggle={() => setActivePopover((prev) => (prev === 'endTime' ? null : 'endTime'))}
              onClose={() => setActivePopover(null)}
              referenceStartTime={form.startTime}
              onChange={(nextTime) => setForm((prev) => ({ ...prev, endTime: nextTime }))}
            />

            <FormField label="Room (Optional)" htmlFor="schedule-room">
              <input
                id="schedule-room"
                type="text"
                className="field-input"
                placeholder="e.g. Room 204"
                maxLength={50}
                value={form.room}
                onChange={(e) => setForm((prev) => ({ ...prev, room: e.target.value }))}
              />
            </FormField>

            <FormField label="Effective To (Optional)" htmlFor="schedule-to">
              <input
                id="schedule-to"
                type="date"
                className="field-input"
                value={form.effectiveTo}
                onChange={(e) => setForm((prev) => ({ ...prev, effectiveTo: e.target.value }))}
              />
            </FormField>
          </div>

          {selectedCourse && (
            <p style={{ margin: 0, fontSize: '0.82rem', color: 'var(--text-secondary)' }}>
              {selectedCourse.courseCode}: {selectedCourse.courseTitle} • {selectedCourse.batchName} / {selectedCourse.sectionName} • {selectedCourse.enrolledStudentCount} enrolled student(s)
            </p>
          )}

          {effectiveWeekdayMismatch && (
            <p style={{ margin: 0, fontSize: '0.82rem', color: 'var(--warning)', fontWeight: 600 }}>
              Note: {form.effectiveFrom} is not a {selectedDayLabel}. Verify the Effective From date or Day of Week.
            </p>
          )}

          {conflictingSchedules.length > 0 && (
            <p style={{ margin: 0, fontSize: '0.82rem', color: 'var(--warning)', fontWeight: 600 }}>
              Time overlap on {selectedDayLabel} with:{' '}
              {conflictingSchedules
                .map((s) => `${s.courseCode} (${s.startTime.slice(0, 5)}–${s.endTime.slice(0, 5)})`)
                .join(', ')}
            </p>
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
              { key: 'dayName', header: 'Day' },
              {
                key: 'time',
                header: 'Time',
                render: (row) => `${row.startTime.slice(0, 5)} – ${row.endTime.slice(0, 5)}`,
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
                  <div style={{ display: 'flex', gap: '0.45rem', flexWrap: 'wrap' }}>
                    <Button variant="secondary" onClick={() => startEdit(row)}>Edit</Button>
                    <Button variant="secondary" onClick={() => toggleStatus(row)}>
                      {row.isActive ? 'Deactivate' : 'Activate'}
                    </Button>
                    {row.isActive && (
                      <Link to={`/instructor/attendance?scheduleId=${row.scheduleId}`}>
                        <Button>Take Attendance</Button>
                      </Link>
                    )}
                  </div>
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
