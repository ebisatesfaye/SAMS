import { useCallback, useEffect, useState } from 'react';
import AlertBanner from '../../../components/common/AlertBanner';
import DataTable from '../../../components/common/DataTable';
import LoadingSpinner from '../../../components/common/LoadingSpinner';
import PageHeader from '../../../components/common/PageHeader';
import { getMyCourses, getMyStudents } from '../services/instructorService';

export default function InstructorStudentsPage() {
  const [courses, setCourses] = useState([]);
  const [students, setStudents] = useState([]);
  const [courseOfferingId, setCourseOfferingId] = useState('');
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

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

  return (
    <section style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
      <PageHeader
        title="My Students"
        subtitle="View students enrolled in your assigned course offerings and track individual attendance performance."
      />

      {error && <AlertBanner type="error" message={error} onClose={() => setError('')} />}

      <div className="card">
        <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', marginBottom: '1rem' }}>
          <select
            className="field-input"
            style={{ maxWidth: '300px' }}
            value={courseOfferingId}
            onChange={(e) => setCourseOfferingId(e.target.value)}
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
            style={{ maxWidth: '300px' }}
            placeholder="Search by student ID, name, or course..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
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
                render: (row) => `${row.attendanceRatePercent}%`,
              },
            ]}
            rows={students}
          />
        )}
      </div>
    </section>
  );
}

