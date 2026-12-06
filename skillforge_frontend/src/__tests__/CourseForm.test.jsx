import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import CourseForm from '../pages/CourseForm';
import { categoryApi } from '../api/categoryApi';
import { courseApi } from '../api/courseApi';

jest.mock('../api/categoryApi', () => ({ categoryApi: { list: jest.fn() } }));
jest.mock('../api/courseApi', () => ({ courseApi: { create: jest.fn(), get: jest.fn(), update: jest.fn() } }));
const categories = [{ categoryId: 1, categoryName: 'Programming' }];
function mount(path = '/courses/new', element = <CourseForm />) { return render(<MemoryRouter initialEntries={[path]}><Routes><Route path="/courses/new" element={element} /><Route path="/courses/:id/edit" element={<CourseForm mode="edit" />} /><Route path="/courses/:id" element={<p>Course saved</p>} /></Routes></MemoryRouter>); }

describe('Course authoring form', () => {
  beforeEach(() => { jest.clearAllMocks(); categoryApi.list.mockResolvedValue(categories); });
  test('renders the create form and category choices', async () => { mount(); expect(await screen.findByRole('heading', { name: 'Create a new course' })).toBeInTheDocument(); expect(screen.getByRole('option', { name: 'Programming' })).toBeInTheDocument(); });
  test('creates a course with numeric values', async () => { const user = userEvent.setup(); courseApi.create.mockResolvedValue({ courseId: 33 }); mount(); await screen.findByRole('heading', { name: 'Create a new course' }); await user.type(screen.getByLabelText(/course code/i), 'SF-REACT-101'); await user.type(screen.getByLabelText(/course title/i), 'React Application Development'); await user.selectOptions(screen.getByLabelText(/subject area/i), '1'); await user.click(screen.getByRole('button', { name: /create course/i })); await waitFor(() => expect(courseApi.create).toHaveBeenCalledWith(expect.objectContaining({ courseCode: 'SF-REACT-101', categoryId: 1, credits: 3, durationHours: 30 }))); expect(await screen.findByText('Course saved')).toBeInTheDocument(); });
  test('loads existing course values in edit mode', async () => { courseApi.get.mockResolvedValue({ courseId: 7, courseCode: 'SF-JAVA-101', title: 'Java Development', description: 'Java course', categoryId: 1, credits: 4, durationHours: 60, difficultyLevel: 'Intermediate', courseStatus: 'Published' }); mount('/courses/7/edit'); expect(await screen.findByDisplayValue('Java Development')).toBeInTheDocument(); expect(screen.getByDisplayValue('Published')).toBeInTheDocument(); });
  test('shows a friendly message when course details cannot load', async () => { courseApi.get.mockRejectedValue({ response: { status: 404 } }); mount('/courses/7/edit'); expect(await screen.findByRole('alert')).toHaveTextContent(/could not find/i); });
});
