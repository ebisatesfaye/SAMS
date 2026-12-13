import apiClient from '../../../services/apiClient';

export async function getAdminDashboard() {
  const response = await apiClient.get('/admin/dashboard');
  return response.data?.data;
}

export async function getSystemSettings() {
  const response = await apiClient.get('/admin/settings');
  return response.data?.data;
}

export async function getColleges(filters = {}) {
  const params = {};
  if (filters.search?.trim()) params.search = filters.search.trim();
  if (filters.isActive !== undefined && filters.isActive !== '') params.isActive = filters.isActive;
  const response = await apiClient.get('/colleges', { params });
  return response.data?.data ?? [];
}

export async function createCollege(payload) {
  const response = await apiClient.post('/colleges', payload);
  return response.data?.data;
}

export async function updateCollege(collegeId, payload) {
  const response = await apiClient.put(`/colleges/${collegeId}`, payload);
  return response.data?.data;
}

export async function activateCollege(collegeId) {
  const response = await apiClient.patch(`/colleges/${collegeId}/activate`);
  return response.data?.data;
}

export async function deactivateCollege(collegeId) {
  const response = await apiClient.patch(`/colleges/${collegeId}/deactivate`);
  return response.data?.data;
}

export async function getDepartments(filters = {}) {
  const params = {};
  if (filters.collegeId) params.collegeId = filters.collegeId;
  if (filters.search?.trim()) params.search = filters.search.trim();
  if (filters.isActive !== undefined && filters.isActive !== '') params.isActive = filters.isActive;
  const response = await apiClient.get('/departments', { params });
  return response.data?.data ?? [];
}

export async function createDepartment(payload) {
  const response = await apiClient.post('/departments', payload);
  return response.data?.data;
}

export async function updateDepartment(departmentId, payload) {
  const response = await apiClient.put(`/departments/${departmentId}`, payload);
  return response.data?.data;
}

export async function activateDepartment(departmentId) {
  const response = await apiClient.patch(`/departments/${departmentId}/activate`);
  return response.data?.data;
}

export async function deactivateDepartment(departmentId) {
  const response = await apiClient.patch(`/departments/${departmentId}/deactivate`);
  return response.data?.data;
}

export async function getDepartmentHeads() {
  const response = await apiClient.get('/department-heads');
  return response.data?.data ?? [];
}

export async function assignDepartmentHead(payload) {
  const response = await apiClient.post('/department-heads/assign', payload);
  return response.data?.data;
}

export async function unassignDepartmentHead(userId) {
  const response = await apiClient.delete(`/department-heads/${userId}`);
  return response.data?.data;
}

