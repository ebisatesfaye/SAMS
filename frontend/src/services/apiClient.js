import axios from 'axios';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5050/api';
const TOKEN_STORAGE_KEY = 'sams_access_token';

/**
 * Single centralized Axios client for all communication with ASP.NET Core Web API.
 * Never configure another client pointing directly to MySQL.
 */
const apiClient = axios.create({
  baseURL: API_BASE_URL,
  timeout: 15000,
  headers: {
    'Content-Type': 'application/json',
  },
});

apiClient.interceptors.request.use((config) => {
  const token = localStorage.getItem(TOKEN_STORAGE_KEY);
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    const message =
      error.response?.data?.message ||
      error.message ||
      'Unable to communicate with the SAMS API server.';
    return Promise.reject({
      status: error.response?.status ?? 0,
      message,
      errors: error.response?.data?.errors ?? [],
    });
  },
);

export { TOKEN_STORAGE_KEY };
export default apiClient;

