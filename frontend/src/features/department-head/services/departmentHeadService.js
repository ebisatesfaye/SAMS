import apiClient from '../../../services/apiClient';

function cleanParams(obj) {
  const params = {};
  Object.entries(obj).forEach(([k, v]) => {
    if (v !== undefined && v !== null && v !== '') {
      params[k] = typeof v === 'string' ? v.trim() : v;
    }
  });
  return params;
}

export async function getAcademicYears(activeOnly = true) {
  const res = await apiClient.get('/academic-years', { params: { activeOnly } });
  return res.data?.data ?? [];
}

export async function getDepartmentHeadDashboard() {
  const res = await apiClient.get('/department-head/dashboard');
  return res.data?.data;
}

// Batches
export async function getBatches(filters = {}) {
  const res = await apiClient.get('/department-head/batches', { params: cleanParams(filters) });
  return res.data?.data ?? [];
}
export async function createBatch(payload) {
  const res = await apiClient.post('/department-head/batches', payload);
  return res.data?.data;
}
export async function updateBatch(id, payload) {
  const res = await apiClient.put(`/department-head/batches/${id}`, payload);
  return res.data?.data;
}
export async function toggleBatchActive(id, activate) {
  const res = await apiClient.patch(`/department-head/batches/${id}/${activate ? 'activate' : 'deactivate'}`);
  return res.data?.data;
}

// Sections
export async function getSections(filters = {}) {
  const res = await apiClient.get('/department-head/sections', { params: cleanParams(filters) });
  return res.data?.data ?? [];
}
export async function createSection(payload) {
  const res = await apiClient.post('/department-head/sections', payload);
  return res.data?.data;
}
export async function updateSection(id, payload) {
  const res = await apiClient.put(`/department-head/sections/${id}`, payload);
  return res.data?.data;
}
export async function toggleSectionActive(id, activate) {
  const res = await apiClient.patch(`/department-head/sections/${id}/${activate ? 'activate' : 'deactivate'}`);
  return res.data?.data;
}

// Semesters
export async function getSemesters(filters = {}) {
  const res = await apiClient.get('/department-head/semesters', { params: cleanParams(filters) });
  return res.data?.data ?? [];
}
export async function createSemester(payload) {
  const res = await apiClient.post('/department-head/semesters', payload);
  return res.data?.data;
}
export async function updateSemester(id, payload) {
  const res = await apiClient.put(`/department-head/semesters/${id}`, payload);
  return res.data?.data;
}
export async function toggleSemesterActive(id, activate) {
  const res = await apiClient.patch(`/department-head/semesters/${id}/${activate ? 'activate' : 'deactivate'}`);
  return res.data?.data;
}

// Students
export async function getStudents(filters = {}) {
  const res = await apiClient.get('/department-head/students', { params: cleanParams(filters) });
  return res.data?.data ?? [];
}
export async function createStudent(payload) {
  const res = await apiClient.post('/department-head/students', payload);
  return res.data?.data;
}
export async function bulkImportStudents(payload) {
  const res = await apiClient.post('/department-head/students/bulk-import', payload);
  return res.data?.data;
}
export async function updateStudent(id, payload) {
  const res = await apiClient.put(`/department-head/students/${id}`, payload);
  return res.data?.data;
}
export async function toggleStudentActive(id, activate) {
  const res = await apiClient.patch(`/department-head/students/${id}/${activate ? 'activate' : 'deactivate'}`);
  return res.data?.data;
}

// Instructors
export async function getInstructors(filters = {}) {
  const res = await apiClient.get('/department-head/instructors', { params: cleanParams(filters) });
  return res.data?.data ?? [];
}
export async function createInstructor(payload) {
  const res = await apiClient.post('/department-head/instructors', payload);
  return res.data?.data;
}
export async function updateInstructor(id, payload) {
  const res = await apiClient.put(`/department-head/instructors/${id}`, payload);
  return res.data?.data;
}
export async function toggleInstructorActive(id, activate) {
  const res = await apiClient.patch(`/department-head/instructors/${id}/${activate ? 'activate' : 'deactivate'}`);
  return res.data?.data;
}

// Courses & Offerings
export async function getCourses(filters = {}) {
  const res = await apiClient.get('/department-head/courses', { params: cleanParams(filters) });
  return res.data?.data ?? [];
}
export async function createCourse(payload) {
  const res = await apiClient.post('/department-head/courses', payload);
  return res.data?.data;
}
export async function updateCourse(id, payload) {
  const res = await apiClient.put(`/department-head/courses/${id}`, payload);
  return res.data?.data;
}
export async function toggleCourseActive(id, activate) {
  const res = await apiClient.patch(`/department-head/courses/${id}/${activate ? 'activate' : 'deactivate'}`);
  return res.data?.data;
}

export async function getCourseOfferings(filters = {}) {
  const res = await apiClient.get('/department-head/course-offerings', { params: cleanParams(filters) });
  return res.data?.data ?? [];
}
export async function createCourseOffering(payload) {
  const res = await apiClient.post('/department-head/course-offerings', payload);
  return res.data?.data;
}
export async function updateCourseOffering(id, payload) {
  const res = await apiClient.put(`/department-head/course-offerings/${id}`, payload);
  return res.data?.data;
}
export async function toggleCourseOfferingActive(id, activate) {
  const res = await apiClient.patch(`/department-head/course-offerings/${id}/${activate ? 'activate' : 'deactivate'}`);
  return res.data?.data;
}

export async function assignOfferingInstructor(offeringId, payload) {
  const res = await apiClient.post(`/department-head/course-offerings/${offeringId}/instructors`, payload);
  return res.data?.data;
}
export async function removeOfferingInstructor(offeringId, instructorId) {
  const res = await apiClient.delete(`/department-head/course-offerings/${offeringId}/instructors/${instructorId}`);
  return res.data?.data;
}

export async function getOfferingEnrollments(offeringId) {
  const res = await apiClient.get(`/department-head/course-offerings/${offeringId}/enrollments`);
  return res.data?.data ?? [];
}
export async function enrollStudent(offeringId, studentId) {
  const res = await apiClient.post(`/department-head/course-offerings/${offeringId}/enrollments`, { studentId });
  return res.data?.data ?? [];
}
export async function enrollSectionStudents(offeringId) {
  const res = await apiClient.post(`/department-head/course-offerings/${offeringId}/enrollments/enroll-section`);
  return res.data?.data ?? [];
}
export async function updateEnrollmentStatus(offeringId, enrollmentId, enrollmentStatus) {
  const res = await apiClient.patch(
    `/department-head/course-offerings/${offeringId}/enrollments/${enrollmentId}/status`,
    { enrollmentStatus },
  );
  return res.data?.data;
}

// Attendance Monitoring
export async function getAttendanceSummary(filters = {}) {
  const res = await apiClient.get('/department-head/attendance/summary', { params: cleanParams(filters) });
  return res.data?.data;
}
export async function getAttendanceSessions(filters = {}) {
  const res = await apiClient.get('/department-head/attendance/sessions', { params: cleanParams(filters) });
  return res.data?.data ?? [];
}
export async function getAttendanceSessionDetail(sessionId) {
  const res = await apiClient.get(`/department-head/attendance/sessions/${sessionId}`);
  return res.data?.data;
}

