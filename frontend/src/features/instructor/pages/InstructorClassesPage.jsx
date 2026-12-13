import { useCallback, useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import AlertBanner from '../../../components/common/AlertBanner';
import Button from '../../../components/common/Button';
import DataTable from '../../../components/common/DataTable';
import FormField from '../../../components/common/FormField';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import {
  activateSchedule,
  createSchedule,
  deactivateSchedule,
  getMyCourses,
  getSchedules,
  updateSchedule,
} from '../services/instructorService';

const DAYS = [
  { value: 1, label: 'Monday' },
  { value: 2, label: 'Tuesday' },
  { value: 3, label: 'Wednesday' },
  { value: 4, label: 'Thursday' },
  { value: 5, label: 'Friday' },
  { value: 6, label: 'Saturday' },
  { value: 7, label: 'Sunday' },
];

const INITIAL_FORM = {
  courseOfferingId: '',
  dayOfWeek: '1',
  startTime: '08:30',
  endTime: '10:30',
  room: '',
  effectiveFrom: new Date().toISOString().slice(0, 10),
  effectiveTo: '',
};

export default function InstructorClassesPage() {
  const [searchParams] = useSearchParams();
  const initialOffering = searchParams.get('offeringId') || '';

  const [courses, setCourses] = useState([]);
  const [schedules, setSchedules] = useState([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const [filterOffering, setFilterOffering] = useState(initialOffering);
  const [filterDay, setFilterDay] = useState('');
  const [editingId, setEditingId] = useState(null);
  const [form, setForm] = useState({ ...INITIAL_FORM, courseOfferingId: initialOffering });

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [c, sch] = await Promise.all([
        getMyCourses({ isActive: true }),
        getSchedules({
          courseOfferingId: filterOffering || undefined,
          dayOfWeek: filterDay || undefined,
        }),
      ]);
      setCourses(c);
      setSchedules(sch);
      if (!form.courseOfferingId && c.length > 0) {
        setForm((prev) => ({ ...prev, courseOfferingId: String(c[0].courseOfferingId) }));
      }
    } catch (err) {
      setError(err.message || 'Unable to load class schedules.');
    } finally {
      setLoading(false);
    }
  }, [filterOffering, filterDay]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  function startEdit(row) {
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
  }

  function resetForm() {
    setEditingId(null);
    setForm({
      ...INITIAL_FORM,
      courseOfferingId: filterOffering || (courses[0] ? String(courses[0].courseOfferingId) : ''),
    });
  }

  async function handleSubmit(e) {
    e.preventDefault();
    setError('');
    setSuccess('');

    if (form.endTime <= form.startTime) {
      setError('End time must be later than start time.');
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
      resetForm();
      await loadData();
    } catch (err) {
      setError(err.message || 'Unable to save class schedule.');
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

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="My Classes & Schedules"
        subtitle="Create and maintain weekly class schedules for your assigned course offerings."
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}
      {success && <AlertBanner type="success" message={success} onClose={() => setSuccess('')} />}

      <form className="card" onSubmit={handleSubmit}>
        <h2 style={{ margin: '0 0 1rem', fontSize: '1.05rem' }}>
          {editingId ? 'Update Class Schedule' : 'Create Class Schedule'}
        </h2>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(190px, 1fr))', gap: '0.85rem' }}>
          <FormField label="Course Offering" htmlFor="schedule-offering" required>
            <select
              id="schedule-offering"
              className="field-input"
              value={form.courseOfferingId}
              disabled={Boolean(editingId)}
              onChange={(e) => setForm((prev) => ({ ...prev, courseOfferingId: e.target.value }))}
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

          <FormField label="Day of Week" htmlFor="schedule-day" required>
            <select
              id="schedule-day"
              className="field-input"
              value={form.dayOfWeek}
              onChange={(e) => setForm((prev) => ({ ...prev, dayOfWeek: e.target.value }))}
              required
            >
              {DAYS.map((d) => (
                <option key={d.value} value={d.value}>{d.label}</option>
              ))}
            </select>
          </FormField>

          <FormField label="Start Time" htmlFor="schedule-start" required>
            <input
              id="schedule-start"
              type="time"
              className="field-input"
              value={form.startTime}
              onChange={(e) => setForm((prev) => ({ ...prev, startTime: e.target.value }))}
              required
            />
          </FormField>

          <FormField label="End Time" htmlFor="schedule-end" required>
            <input
              id="schedule-end"
              type="time"
              className="field-input"
              value={form.endTime}
              onChange={(e) => setForm((prev) => ({ ...prev, endTime: e.target.value }))}
              required
            />
          </FormField>

          <FormField label="Room" htmlFor="schedule-room">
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

          <FormField label="Effective From" htmlFor="schedule-from" required>
            <input
              id="schedule-from"
              type="date"
              className="field-input"
              value={form.effectiveFrom}
              onChange={(e) => setForm((prev) => ({ ...prev, effectiveFrom: e.target.value }))}
              required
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

        <div style={{ display: 'flex', gap: '0.65rem', marginTop: '1rem' }}>
          <Button type="submit" disabled={saving || courses.length === 0}>
            {saving ? 'Saving...' : editingId ? 'Save Changes' : 'Add Schedule'}
          </Button>
          {editingId && (
            <Button type="button" variant="secondary" onClick={resetForm}>
              Cancel Edit
            </Button>
          )}
        </div>
      </form>

      <div className="card">
        <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', marginBottom: '1rem' }}>
          <select
            className="field-input"
            style={{ maxWidth: '280px' }}
            value={filterOffering}
            onChange={(e) => setFilterOffering(e.target.value)}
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
            style={{ maxWidth: '180px' }}
            value={filterDay}
            onChange={(e) => setFilterDay(e.target.value)}
          >
            <option value="">All Days</option>
            {DAYS.map((d) => (
              <option key={d.value} value={d.value}>{d.label}</option>
            ))}
          </select>
        </div>

        {loading ? (
          <LoadingSpinner label="Loading schedules..." />
        ) : (
          <DataTable
            keyField="scheduleId"
            emptyMessage="No class schedules match your filters."
            columns={[
              {
                key: 'courseCode',
                header: 'Course',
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

