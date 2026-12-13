import apiClient from '../../../services/apiClient';

export async function loginUser(credentials) {
  const response = await apiClient.post('/auth/login', credentials);
  return response.data;
}

export async function fetchCurrentUser() {
  const response = await apiClient.get('/auth/me');
  return response.data?.data;
}

export async function updateCurrentProfile(payload) {
  const response = await apiClient.put('/auth/me', payload);
  return response.data?.data;
}

export async function changePassword(payload) {
  const response = await apiClient.post('/auth/change-password', payload);
  return response.data;
}
