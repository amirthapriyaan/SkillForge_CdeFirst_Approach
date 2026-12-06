import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import Courses from '../pages/Courses';
import { courseApi } from '../api/courseApi';
import { categoryApi } from '../api/categoryApi';

jest.mock('../auth/AuthContext', () => ({ useAuth: jest.fn() }));
import { useAuth } from '../auth/AuthContext';
jest.mock('../api/courseApi', () => ({ courseApi: { list: jest.fn(), remove: jest.fn() } }));
jest.mock('../api/categoryApi', () => ({ categoryApi: { list: jest.fn() } }));
const rows = [{ courseId: 2, createdByUserId: 9, courseCode: 'SF-DB-201', title: 'SQL Server Essentials', description: 'Query and model data', categoryName: 'Database Systems', durationHours: 24, credits: 3, difficultyLevel: 'Beginner', courseStatus: 'Published' }];
function mount() { return render(<MemoryRouter><Courses /></MemoryRouter>); }

describe('Courses catalogue', () => {
  beforeEach(() => { jest.clearAllMocks(); useAuth.mockReturnValue({ role: 'Student', user: { userId: 4 } }); categoryApi.list.mockResolvedValue([{ categoryId: 2, categoryName: 'Database Systems' }]); courseApi.list.mockResolvedValue({ items: rows, totalPages: 1 }); });
  test('loads and renders course cards', async () => { mount(); expect(await screen.findByText('SQL Server Essentials')).toBeInTheDocument(); expect(screen.getByText(/courses on this page/i)).toBeInTheDocument(); });
  test('submits a search query', async () => { const user = userEvent.setup(); mount(); await screen.findByText('SQL Server Essentials'); await user.type(screen.getByRole('textbox', { name: /search courses/i }), 'SQL'); await user.click(screen.getByRole('button', { name: 'Search' })); await waitFor(() => expect(courseApi.list).toHaveBeenLastCalledWith({ pageNumber: 1, pageSize: 9, search: 'SQL', categoryId: '' })); });
  test('filters by category', async () => { const user = userEvent.setup(); mount(); await screen.findByText('SQL Server Essentials'); await user.selectOptions(screen.getByRole('combobox', { name: /filter by category/i }), '2'); await waitFor(() => expect(courseApi.list).toHaveBeenLastCalledWith({ pageNumber: 1, pageSize: 9, search: '', categoryId: '2' })); });
  test('shows teacher create button for Teacher role', async () => { useAuth.mockReturnValue({ role: 'Teacher', user: { userId: 9 } }); mount(); expect(await screen.findByText('SQL Server Essentials')).toBeInTheDocument(); expect(screen.getByRole('link', { name: /create course/i })).toBeInTheDocument(); });
  test('shows empty state when search has no matches', async () => { courseApi.list.mockResolvedValue({ items: [], totalPages: 1 }); mount(); expect(await screen.findByText('No courses available yet')).toBeInTheDocument(); });
  test('teacher can open delete confirmation for own course', async () => { const user = userEvent.setup(); useAuth.mockReturnValue({ role: 'Teacher', user: { userId: 9 } }); mount(); await screen.findByText('SQL Server Essentials'); await user.click(screen.getByRole('button', { name: /delete SQL Server Essentials/i })); expect(screen.getByRole('dialog', { name: /delete this course/i })).toBeInTheDocument(); });
});
