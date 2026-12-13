import apiClient from '../../../services/apiClient';

export async function getUsers(filters = {}) {
  const params = {};
  if (filters.search?.trim()) {
    params.search = filters.search.trim();
  }
  if (filters.roleId) {
    params.roleId = filters.roleId;
  }
  if (filters.isActive !== undefined && filters.isActive !== '') {
    params.isActive = filters.isActive;
  }

  const response = await apiClient.get('/users', { params });
  return response.data?.data ?? [];
}

export async function createUser(payload) {
  const response = await apiClient.post('/users', payload);
  return response.data?.data;
}

export async function updateUser(userId, payload) {
  const response = await apiClient.put(`/users/${userId}`, payload);
  return response.data?.data;
}

export async function activateUser(userId) {
  const response = await apiClient.patch(`/users/${userId}/activate`);
  return response.data?.data;
}

export async function deactivateUser(userId) {
  const response = await apiClient.patch(`/users/${userId}/deactivate`);
  return response.data?.data;
}

export async function getRoles() {
  const response = await apiClient.get('/roles');
  return response.data?.data ?? [];
}

export async function getRoleSummaries() {
  const response = await apiClient.get('/roles/summary');
  return response.data?.data ?? [];
}

export async function assignRoleToUser(userId, roleId) {
  const response = await apiClient.post(`/users/${userId}/roles`, { roleId });
  return response.data?.data ?? [];
}

export async function removeRoleFromUser(userId, roleId) {
  const response = await apiClient.delete(`/users/${userId}/roles/${roleId}`);
  return response.data?.data ?? [];
}
