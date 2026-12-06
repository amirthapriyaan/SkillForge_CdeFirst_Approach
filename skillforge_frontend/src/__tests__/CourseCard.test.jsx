import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import userEvent from '@testing-library/user-event';
import CourseCard from '../components/CourseCard';

const course = { courseId: 12, createdByUserId: 7, courseCode: 'SF-JAVA-101', title: 'Enterprise Java Development', description: 'Build practical backend applications with Java and Spring Boot.', categoryName: 'Programming', durationHours: 60, credits: 4, difficultyLevel: 'Intermediate', courseStatus: 'Published' };
function renderCard(role, onDelete = jest.fn(), currentUserId = 7) { return render(<MemoryRouter><CourseCard course={course} role={role} currentUserId={currentUserId} onDelete={onDelete} /></MemoryRouter>); }

describe('CourseCard', () => {
  test('shows the course title as a details link', () => { renderCard('Student'); expect(screen.getByRole('link', { name: course.title })).toHaveAttribute('href', '/courses/12'); });
  test('shows course code, category, duration and credits', () => { renderCard('Student'); expect(screen.getByText('SF-JAVA-101')).toBeInTheDocument(); expect(screen.getByText('Programming')).toBeInTheDocument(); expect(screen.getByText('60 hours')).toBeInTheDocument(); expect(screen.getByText('4 credits')).toBeInTheDocument(); });
  test('shows no edit or delete actions for a Student', () => { renderCard('Student'); expect(screen.queryByRole('link', { name: /Edit Enterprise Java/i })).not.toBeInTheDocument(); expect(screen.queryByRole('button', { name: /Delete Enterprise Java/i })).not.toBeInTheDocument(); });
  test('shows edit and delete actions for a Teacher', () => { renderCard('Teacher'); expect(screen.getByRole('link', { name: /Edit Enterprise Java/i })).toHaveAttribute('href', '/courses/12/edit'); expect(screen.getByRole('button', { name: /Delete Enterprise Java/i })).toBeInTheDocument(); });
  test('invokes delete callback with the selected course', async () => { const user = userEvent.setup(); const onDelete = jest.fn(); renderCard('Teacher', onDelete); await user.click(screen.getByRole('button', { name: /Delete Enterprise Java/i })); expect(onDelete).toHaveBeenCalledWith(course); });
  test('does not show management actions for a course owned by another teacher', () => { renderCard('Teacher', jest.fn(), 99); expect(screen.queryByRole('link', { name: /Edit Enterprise Java/i })).not.toBeInTheDocument(); expect(screen.queryByRole('button', { name: /Delete Enterprise Java/i })).not.toBeInTheDocument(); });
  test('does not render delete action without a callback', () => { render(<MemoryRouter><CourseCard course={course} role="Teacher" currentUserId={7} /></MemoryRouter>); expect(screen.queryByRole('button', { name: /Delete Enterprise Java/i })).not.toBeInTheDocument(); });
});
