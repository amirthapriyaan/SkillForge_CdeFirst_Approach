import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { EmptyState, ErrorState, InlineNotice, PageLoader } from '../components/Feedback';

describe('feedback components', () => {
  test('loader announces progress accessibly', () => { render(<PageLoader label="Loading courses" />); expect(screen.getByRole('status')).toHaveTextContent('Loading courses'); });
  test('error state announces an error and retry action', async () => { const user = userEvent.setup(); const retry = jest.fn(); render(<ErrorState message="Could not load" onRetry={retry} />); expect(screen.getByRole('alert')).toHaveTextContent('Could not load'); await user.click(screen.getByRole('button', { name: /try again/i })); expect(retry).toHaveBeenCalled(); });
  test('empty state displays helpful next-step copy', () => { render(<EmptyState title="No courses" message="Try later" />); expect(screen.getByText('No courses')).toBeInTheDocument(); expect(screen.getByText('Try later')).toBeInTheDocument(); });
  test('inline error notice uses alert semantics', () => { render(<InlineNotice tone="error">Please check this</InlineNotice>); expect(screen.getByRole('alert')).toHaveTextContent('Please check this'); });
  test('inline success notice uses status semantics', () => { render(<InlineNotice tone="success">Saved</InlineNotice>); expect(screen.getByRole('status')).toHaveTextContent('Saved'); });
});
