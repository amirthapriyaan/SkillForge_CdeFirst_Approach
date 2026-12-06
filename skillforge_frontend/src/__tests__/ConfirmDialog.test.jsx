import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import ConfirmDialog from '../components/ConfirmDialog';

describe('ConfirmDialog', () => {
  test('does not render while closed', () => { render(<ConfirmDialog open={false} />); expect(screen.queryByRole('dialog')).not.toBeInTheDocument(); });
  test('renders an accessible confirmation dialog', () => { render(<ConfirmDialog open title="Delete course?" message="This cannot be undone." />); expect(screen.getByRole('dialog', { name: 'Delete course?' })).toBeInTheDocument(); });
  test('calls confirmation callback', async () => { const user = userEvent.setup(); const onConfirm = jest.fn(); render(<ConfirmDialog open title="Delete?" message="Sure?" onConfirm={onConfirm} />); await user.click(screen.getByRole('button', { name: 'Confirm' })); expect(onConfirm).toHaveBeenCalled(); });
  test('disables actions while busy', () => { render(<ConfirmDialog open title="Delete?" message="Sure?" busy />); expect(screen.getByRole('button', { name: /please wait/i })).toBeDisabled(); });
});
