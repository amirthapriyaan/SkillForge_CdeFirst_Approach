import api from '../api/http';

jest.mock('../config', () => ({
  appConfig: {
    apiBaseUrl: '/api',
    requestTimeoutMs: 20000,
    sessionTokenKey: 'skillforge_access_token',
    sessionUserKey: 'skillforge_user',
  },
}));

const requestHandler = () => api.interceptors.request.handlers[0].fulfilled;
const errorHandler = () => api.interceptors.response.handlers[0].rejected;

describe('Axios HTTP client', () => {
  beforeEach(() => sessionStorage.clear());

  test('uses the configured base URL and JSON headers', () => {
    expect(api.defaults.baseURL).toBe('/api');
    expect(api.defaults.headers['Content-Type']).toBe('application/json');
  });

  test('adds the JWT Bearer header when a session token exists', () => {
    sessionStorage.setItem('skillforge_access_token', 'jwt-token');
    const config = requestHandler()({ headers: {} });
    expect(config.headers.Authorization).toBe('Bearer jwt-token');
  });

  test('sends no Authorization header for anonymous requests', () => {
    const config = requestHandler()({ headers: {} });
    expect(config.headers.Authorization).toBeUndefined();
  });

  test('clears the session and signals expiry on a 401 for an authenticated request', async () => {
    sessionStorage.setItem('skillforge_access_token', 'jwt-token');
    sessionStorage.setItem('skillforge_user', '{}');
    const listener = jest.fn();
    window.addEventListener('skillforge:session-expired', listener);
    const error = { response: { status: 401 }, config: { url: '/courses' } };

    await expect(errorHandler()(error)).rejects.toBe(error);

    expect(sessionStorage.getItem('skillforge_access_token')).toBeNull();
    expect(sessionStorage.getItem('skillforge_user')).toBeNull();
    expect(listener).toHaveBeenCalledTimes(1);
    window.removeEventListener('skillforge:session-expired', listener);
  });

  test('does not expire the session when a login attempt returns 401', async () => {
    sessionStorage.setItem('skillforge_access_token', 'jwt-token');
    const error = { response: { status: 401 }, config: { url: '/auth/login' } };
    await expect(errorHandler()(error)).rejects.toBe(error);
    expect(sessionStorage.getItem('skillforge_access_token')).toBe('jwt-token');
  });

  test('rejects non-401 errors without touching the session', async () => {
    sessionStorage.setItem('skillforge_access_token', 'jwt-token');
    const error = { response: { status: 500 }, config: { url: '/courses' } };
    await expect(errorHandler()(error)).rejects.toBe(error);
    expect(sessionStorage.getItem('skillforge_access_token')).toBe('jwt-token');
  });
});
