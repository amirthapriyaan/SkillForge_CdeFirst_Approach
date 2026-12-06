import axios from 'axios';
import { appConfig } from '../config';

const api = axios.create({
  baseURL: appConfig.apiBaseUrl,
  timeout: appConfig.requestTimeoutMs,
  headers: { Accept: 'application/json', 'Content-Type': 'application/json' },
});

api.interceptors.request.use((config) => {
  const token = sessionStorage.getItem(appConfig.sessionTokenKey);
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (
      error.response?.status === 401 &&
      sessionStorage.getItem(appConfig.sessionTokenKey) &&
      !String(error.config?.url || '').includes('/auth/login')
    ) {
      sessionStorage.removeItem(appConfig.sessionTokenKey);
      sessionStorage.removeItem(appConfig.sessionUserKey);
      window.dispatchEvent(new Event('skillforge:session-expired'));
    }
    return Promise.reject(error);
  },
);

export default api;
