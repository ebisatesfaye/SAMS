import apiClient from '../../../services/apiClient';

function buildParams(filters = {}) {
  const params = {};
  Object.entries(filters).forEach(([k, v]) => {
    if (v !== '' && v !== null && v !== undefined) {
      params[k] = v;
    }
  });
  return params;
}

export async function getInstructorDashboard() {
  const { data } = await apiClient.get('/instructor/dashboard');
  return data.data;
}

export async function getMyCourses(filters) {
  const { data } = await apiClient.get('/instructor/courses', { params: buildParams(filters) });
  return data.data;
}

export async function getCourseDetail(courseOfferingId) {
  const { data } = await apiClient.get(`/instructor/courses/${courseOfferingId}`);
  return data.data;
}

export async function getMyStudents(filters) {
  const { data } = await apiClient.get('/instructor/students', { params: buildParams(filters) });
  return data.data;
}

export async function getStudentAttendanceHistory(enrollmentId) {
  const { data } = await apiClient.get(`/instructor/students/${enrollmentId}/history`);
  return data.data;
}

export async function getSchedules(filters) {
  const { data } = await apiClient.get('/instructor/schedules', { params: buildParams(filters) });
  return data.data;
}

export async function createSchedule(payload) {
  const { data } = await apiClient.post('/instructor/schedules', payload);
  return data.data;
}

export async function updateSchedule(scheduleId, payload) {
  const { data } = await apiClient.put(`/instructor/schedules/${scheduleId}`, payload);
  return data.data;
}

export async function activateSchedule(scheduleId) {
  const { data } = await apiClient.patch(`/instructor/schedules/${scheduleId}/activate`);
  return data.data;
}

export async function deactivateSchedule(scheduleId) {
  const { data } = await apiClient.patch(`/instructor/schedules/${scheduleId}/deactivate`);
  return data.data;
}

export async function createAttendanceSession(payload) {
  const { data } = await apiClient.post('/instructor/attendance/sessions', payload);
  return data.data;
}

export async function getAttendanceSessions(filters) {
  const { data } = await apiClient.get('/instructor/attendance/sessions', { params: buildParams(filters) });
  return data.data;
}

export async function getAttendanceSessionDetail(sessionId) {
  const { data } = await apiClient.get(`/instructor/attendance/sessions/${sessionId}`);
  return data.data;
}

export async function saveAttendanceRecords(sessionId, payload) {
  const { data } = await apiClient.put(`/instructor/attendance/sessions/${sessionId}/records`, payload);
  return data.data;
}

export async function completeAttendanceSession(sessionId, endTime) {
  const { data } = await apiClient.post(`/instructor/attendance/sessions/${sessionId}/complete`, null, {
    params: endTime ? { endTime } : undefined,
  });
  return data.data;
}

export async function correctAttendanceRecord(recordId, payload) {
  const { data } = await apiClient.patch(`/instructor/attendance/records/${recordId}/correct`, payload);
  return data.data;
}

export async function getAttendanceReport(filters) {
  const { data } = await apiClient.get('/instructor/attendance/summary', { params: buildParams(filters) });
  return data.data;
}

