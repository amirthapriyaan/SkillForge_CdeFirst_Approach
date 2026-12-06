import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import Profile from '../pages/Profile';
import AppLayout from '../layouts/AppLayout';

jest.mock('../auth/AuthContext', () => ({ useAuth: jest.fn() }));
import { useAuth } from '../auth/AuthContext';

describe('Profile and application layout', () => {
  test('shows account details without offering unsupported profile editing', () => { useAuth.mockReturnValue({ user: { fullName: 'Arun Kumar', email: 'arun.student@skillforge.edu.com', role: 'Student', accountStatus: 'Active', dateOfBirth: '2004-02-15' }, role: 'Student' }); render(<MemoryRouter><Profile /></MemoryRouter>); expect(screen.getByRole('heading', { name: 'Your profile' })).toBeInTheDocument(); expect(screen.getAllByText('arun.student@skillforge.edu.com')).toHaveLength(2); expect(screen.getByText(/profile editing is not currently available/i)).toBeInTheDocument(); });
  test('renders role-specific navigation and toggles theme', async () => { const user = userEvent.setup(); useAuth.mockReturnValue({ user: { fullName: 'Kavitha Subramanian', role: 'Teacher' }, role: 'Teacher', logout: jest.fn() }); const onToggleTheme = jest.fn(); render(<MemoryRouter><Routes><Route element={<AppLayout theme="light" onToggleTheme={onToggleTheme} />}><Route path="/" element={<p>Page content</p>} /></Route></Routes></MemoryRouter>); expect(screen.getByRole('link', { name: /course library/i })).toBeInTheDocument(); expect(screen.getByRole('link', { name: /create a course/i })).toBeInTheDocument(); await user.click(screen.getByRole('button', { name: /switch to dark theme/i })); expect(onToggleTheme).toHaveBeenCalled(); });
  test('sign out clears auth and navigates to login', async () => { const user = userEvent.setup(); const logout = jest.fn(); useAuth.mockReturnValue({ user: { fullName: 'Admin User', role: 'Admin' }, role: 'Admin', logout }); render(<MemoryRouter initialEntries={['/']}><Routes><Route element={<AppLayout theme="dark" onToggleTheme={jest.fn()} />}><Route path="/" element={<p>Overview content</p>} /></Route><Route path="/login" element={<p>Login page</p>} /></Routes></MemoryRouter>); await user.click(screen.getByRole('button', { name: /sign out/i })); expect(logout).toHaveBeenCalled(); expect(await screen.findByText('Login page')).toBeInTheDocument(); });
});
