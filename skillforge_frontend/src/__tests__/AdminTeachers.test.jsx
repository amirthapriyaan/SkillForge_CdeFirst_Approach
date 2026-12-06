import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import AdminTeachers from '../pages/AdminTeachers';
import { adminApi } from '../api/adminApi';

jest.mock('../api/adminApi', () => ({ adminApi: { pendingTeachers: jest.fn(), approveTeacher: jest.fn(), rejectTeacher: jest.fn() } }));
const applicant = { userId: 17, fullName: 'Dr. Nandhini Balasubramanian', academicTitle: 'Assistant Professor', department: 'Computer Science', highestQualification: 'Ph.D. Computer Science', specialization: 'SQL and Cloud Computing', yearsOfExperience: 15, currentInstitution: 'PSG College of Technology', email: 'nandhini.balasubramanian.teacher@skillforge.edu.com', phoneNumber: '+919840012303', professionalSummary: 'Experienced educator.', submittedAt: '2026-12-05T10:00:00Z' };
function mount() { return render(<MemoryRouter><AdminTeachers /></MemoryRouter>); }

describe('Admin teacher review workflow', () => {
  beforeEach(() => { jest.clearAllMocks(); adminApi.pendingTeachers.mockResolvedValue([applicant]); adminApi.approveTeacher.mockResolvedValue(); adminApi.rejectTeacher.mockResolvedValue(); });
  test('shows pending application details', async () => { mount(); expect(await screen.findByText(applicant.fullName)).toBeInTheDocument(); expect(screen.getByText('Ph.D. Computer Science')).toBeInTheDocument(); expect(screen.getByText(/PSG College of Technology/)).toBeInTheDocument(); });
  test('opens approval dialog and approves teacher', async () => { const user = userEvent.setup(); mount(); await screen.findByText(applicant.fullName); await user.click(screen.getByRole('button', { name: /approve teacher/i })); await user.type(screen.getByLabelText(/review notes/i), 'Profile verified'); await user.click(screen.getByRole('button', { name: /confirm approval/i })); await waitFor(() => expect(adminApi.approveTeacher).toHaveBeenCalledWith(17, 'Profile verified')); expect(await screen.findByRole('status')).toHaveTextContent(/approved/i); });
  test('rejects a teacher after confirmation', async () => { const user = userEvent.setup(); mount(); await screen.findByText(applicant.fullName); await user.click(screen.getByRole('button', { name: /reject/i })); await user.click(screen.getByRole('button', { name: /confirm rejection/i })); await waitFor(() => expect(adminApi.rejectTeacher).toHaveBeenCalledWith(17, '')); });
  test('shows an empty queue message', async () => { adminApi.pendingTeachers.mockResolvedValue([]); mount(); expect(await screen.findByText('All applications reviewed')).toBeInTheDocument(); });
  test('shows friendly errors when queue cannot load', async () => { adminApi.pendingTeachers.mockRejectedValue({ response: { status: 500 } }); mount(); expect(await screen.findByRole('alert')).toHaveTextContent(/temporary problem/i); });
});
