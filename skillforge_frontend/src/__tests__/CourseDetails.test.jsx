import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import CourseDetails from '../pages/CourseDetails';
import { courseApi } from '../api/courseApi';

jest.mock('../auth/AuthContext', () => ({ useAuth: jest.fn() }));
import { useAuth } from '../auth/AuthContext';
jest.mock('../api/courseApi', () => ({ courseApi: { get: jest.fn() } }));
const course = { courseId: 12, createdByUserId: 6, courseCode: 'SF-JAVA-101', title: 'Java Development', description: 'Build services with Java.', categoryId: 1, categoryName: 'Programming', credits: 4, durationHours: 60, difficultyLevel: 'Intermediate', courseStatus: 'Published', createdAt: '2026-01-01T00:00:00Z' };
function mount() { return render(<MemoryRouter initialEntries={['/courses/12']}><Routes><Route path="/courses/:id" element={<CourseDetails />} /></Routes></MemoryRouter>); }

describe('Course details', () => {
  beforeEach(() => { jest.clearAllMocks(); courseApi.get.mockResolvedValue(course); });
  test('renders course overview and summary', async () => { useAuth.mockReturnValue({ role: 'Student', user: { userId: 4 } }); mount(); expect(await screen.findByRole('heading', { name: 'Java Development' })).toBeInTheDocument(); expect(screen.getByText('Build services with Java.')).toBeInTheDocument(); expect(screen.getByText('60 hours')).toBeInTheDocument(); });
  test('shows edit link only to the owning Teacher', async () => { useAuth.mockReturnValue({ role: 'Teacher', user: { userId: 6 } }); mount(); expect(await screen.findByRole('link', { name: /edit course/i })).toHaveAttribute('href', '/courses/12/edit'); });
  test('hides edit link from a different Teacher', async () => { useAuth.mockReturnValue({ role: 'Teacher', user: { userId: 99 } }); mount(); await screen.findByRole('heading', { name: 'Java Development' }); expect(screen.queryByRole('link', { name: /edit course/i })).not.toBeInTheDocument(); });
});
