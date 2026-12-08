import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ComponentFormDialog } from './component-form-dialog';

vi.mock('@/services/component.service', () => ({
  componentService: { createComponent: vi.fn(), updateComponent: vi.fn() },
}));
vi.mock('sonner', () => ({ toast: { success: vi.fn(), error: vi.fn() } }));

describe('ComponentFormDialog', () => {
  it('should offer aros as a component kind', async () => {
    const user = userEvent.setup();
    render(<ComponentFormDialog open onClose={vi.fn()} component={null} />);
    await user.click(screen.getByRole('combobox'));
    expect(await screen.findByRole('option', { name: 'Aros' })).toBeInTheDocument();
  });
});
