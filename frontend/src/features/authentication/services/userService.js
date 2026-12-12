import apiClient from '../../../services/apiClient';

export async function getUsers() {
  const response = await apiClient.get('/users');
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

export async function assignRoleToUser(userId, roleId) {
  const response = await apiClient.post(`/users/${userId}/roles`, { roleId });
  return response.data?.data ?? [];
}

export async function removeRoleFromUser(userId, roleId) {
  const response = await apiClient.delete(`/users/${userId}/roles/${roleId}`);
  return response.data?.data ?? [];
}

