import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import Dashboard from '../pages/Dashboard';
import { courseApi } from '../api/courseApi';
import { categoryApi } from '../api/categoryApi';
import { adminApi } from '../api/adminApi';

jest.mock('../auth/AuthContext', () => ({ useAuth: jest.fn() }));
import { useAuth } from '../auth/AuthContext';

jest.mock('../api/courseApi', () => ({ courseApi: { list: jest.fn() } }));
jest.mock('../api/categoryApi', () => ({ categoryApi: { list: jest.fn() } }));
jest.mock('../api/adminApi', () => ({ adminApi: { pendingTeachers: jest.fn() } }));

const student = { userId: 4, fullName: 'Arun Kumar', role: 'Student' };
const teacher = { userId: 6, fullName: 'Kavitha Subramanian', role: 'Teacher' };
const course = { courseId: 3, createdByUserId: 6, courseCode: 'SF-JAVA-101', title: 'Java Foundations', categoryName: 'Programming', description: 'Java essentials', durationHours: 30, credits: 3, difficultyLevel: 'Beginner', courseStatus: 'Published' };
function mount() { return render(<MemoryRouter><Dashboard /></MemoryRouter>); }

describe('Dashboard role workspaces', () => {
  beforeEach(() => { jest.clearAllMocks(); categoryApi.list.mockResolvedValue([{ categoryId: 1, categoryName: 'Programming' }]); });
  test('shows student learning overview and published course cards', async () => { useAuth.mockReturnValue({ user: student, role: 'Student' }); courseApi.list.mockResolvedValue({ items: [course] }); mount(); expect(await screen.findByText(/Good .*Arun/i)).toBeInTheDocument(); expect(screen.getByText('Java Foundations')).toBeInTheDocument(); expect(screen.getByRole('link', { name: /Explore the catalogue/i })).toBeInTheDocument(); });
  test('shows teacher course creation action', async () => { useAuth.mockReturnValue({ user: teacher, role: 'Teacher' }); courseApi.list.mockResolvedValue({ items: [] }); mount(); expect(await screen.findByText(/Kavitha/i)).toBeInTheDocument(); expect(screen.getByRole('link', { name: /Create a course/i })).toBeInTheDocument(); });
  test('shows administrator review queue', async () => { useAuth.mockReturnValue({ user: { userId: 1, fullName: 'Admin User' }, role: 'Admin' }); adminApi.pendingTeachers.mockResolvedValue([{ userId: 8, fullName: 'Dr. Nandhini', specialization: 'Cloud Computing', department: 'CSE', yearsOfExperience: 12 }]); mount(); expect(await screen.findByText('Dr. Nandhini')).toBeInTheDocument(); expect(screen.getByRole('link', { name: /Review applications/i })).toBeInTheDocument(); });
  test('shows an empty state when the student has no published courses', async () => { useAuth.mockReturnValue({ user: student, role: 'Student' }); courseApi.list.mockResolvedValue({ items: [] }); mount(); expect(await screen.findByText('Your course space is ready')).toBeInTheDocument(); });
  test('shows friendly load errors with retry', async () => { useAuth.mockReturnValue({ user: student, role: 'Student' }); courseApi.list.mockRejectedValue({ code: 'ERR_NETWORK' }); mount(); expect(await screen.findByRole('alert')).toHaveTextContent(/cannot connect/i); });
});
