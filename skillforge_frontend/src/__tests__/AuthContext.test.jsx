import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { AuthProvider, useAuth } from '../auth/AuthContext';
import { authApi } from '../api/authApi';

jest.mock('../config', () => ({ appConfig: { sessionTokenKey: 'skillforge_access_token', sessionUserKey: 'skillforge_user', themeStorageKey: 'skillforge_theme' } }));
jest.mock('../api/authApi', () => ({ authApi: { login: jest.fn(), register: jest.fn(), me: jest.fn() } }));

function Probe() { const auth = useAuth(); return <div><span>{auth.user?.fullName || 'Anonymous'}</span><span>{auth.role || 'No role'}</span><span>{auth.isAuthenticated ? 'Authenticated' : 'Signed out'}</span><button onClick={() => auth.login({ email: 'a@b.com', password: 'secret' })}>Login</button><button onClick={auth.logout}>Logout</button></div>; }

describe('AuthProvider', () => {
  test('provides anonymous state without a stored token', () => { render(<AuthProvider><Probe /></AuthProvider>); expect(screen.getByText('Anonymous')).toBeInTheDocument(); expect(screen.getByText('Signed out')).toBeInTheDocument(); });
  test('stores the JWT and current user after login', async () => { const user = userEvent.setup(); authApi.login.mockResolvedValue({ accessToken: 'test-jwt', user: { fullName: 'Arun Kumar', role: 'Student' } }); render(<AuthProvider><Probe /></AuthProvider>); await user.click(screen.getByRole('button', { name: 'Login' })); await waitFor(() => expect(screen.getByText('Authenticated')).toBeInTheDocument()); expect(sessionStorage.getItem('skillforge_access_token')).toBe('test-jwt'); expect(JSON.parse(sessionStorage.getItem('skillforge_user'))).toMatchObject({ role: 'Student' }); });
  test('clears session data on logout', async () => { const user = userEvent.setup(); authApi.login.mockResolvedValue({ accessToken: 'test-jwt', user: { fullName: 'Admin User', role: 'Admin' } }); render(<AuthProvider><Probe /></AuthProvider>); await user.click(screen.getByRole('button', { name: 'Login' })); await waitFor(() => expect(screen.getByText('Authenticated')).toBeInTheDocument()); await user.click(screen.getByRole('button', { name: 'Logout' })); expect(screen.getByText('Signed out')).toBeInTheDocument(); expect(sessionStorage.getItem('skillforge_access_token')).toBeNull(); });
  test('throws a useful error when hook is outside provider', () => { function Outside() { useAuth(); return null; } expect(() => render(<Outside />)).toThrow(/inside AuthProvider/); });
});
