import axios from 'axios';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api';

export const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

apiClient.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('xyz_auth_token');
    if (token && config.headers) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

apiClient.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error.config;
    if (error.response?.status === 401 && !originalRequest._retry) {
      originalRequest._retry = true;
      const refreshToken = localStorage.getItem('xyz_refresh_token');
      const token = localStorage.getItem('xyz_auth_token');

      if (refreshToken && token) {
        try {
          const res = await axios.post(`${API_BASE_URL}/auth/refresh`, {
            token,
            refreshToken,
          });

          const { token: newToken, refreshToken: newRefreshToken } = res.data;
          localStorage.setItem('xyz_auth_token', newToken);
          localStorage.setItem('xyz_refresh_token', newRefreshToken);

          originalRequest.headers.Authorization = `Bearer ${newToken}`;
          return apiClient(originalRequest);
        } catch (refreshErr) {
          localStorage.removeItem('xyz_auth_token');
          localStorage.removeItem('xyz_refresh_token');
          localStorage.removeItem('xyz_user');
          window.location.href = '/login';
          return Promise.reject(refreshErr);
        }
      } else {
        localStorage.removeItem('xyz_auth_token');
        localStorage.removeItem('xyz_refresh_token');
        localStorage.removeItem('xyz_user');
      }
    }
    return Promise.reject(error);
  }
);
