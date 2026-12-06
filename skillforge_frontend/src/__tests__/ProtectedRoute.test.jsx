import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { AuthProvider } from '../auth/AuthContext';
import ProtectedRoute from '../routes/ProtectedRoute';

jest.mock('../config', () => ({ appConfig: { sessionTokenKey: 'skillforge_access_token', sessionUserKey: 'skillforge_user' } }));
jest.mock('../api/authApi', () => ({ authApi: { me: jest.fn() } }));

describe('ProtectedRoute', () => {
  test('redirects anonymous users to login', async () => { render(<MemoryRouter initialEntries={['/private']}><AuthProvider><Routes><Route path="/login" element={<p>Sign in page</p>} /><Route element={<ProtectedRoute />}><Route path="/private" element={<p>Private</p>} /></Route></Routes></AuthProvider></MemoryRouter>); expect(await screen.findByText('Sign in page')).toBeInTheDocument(); });
});
