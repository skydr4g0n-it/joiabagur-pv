import { useState } from 'react';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ClassificationComponentTagField } from '../classification-component-tag-field';
import { componentService } from '@/services/component.service';
import { PRODUCT_COMPONENT_KIND } from '@/types/catalog-classification.types';

vi.mock('@/services/component.service', () => ({
  componentService: { searchComponents: vi.fn() },
}));

describe('ClassificationComponentTagField', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('shows search results and marks picked item as manual', async () => {
    const user = userEvent.setup();
    vi.mocked(componentService.searchComponents).mockResolvedValue([
      {
        id: 'c-brass',
        description: 'Latón',
        kind: 1,
        costPrice: 1,
        salePrice: 2,
        isActive: true,
        createdAt: '',
        updatedAt: '',
      },
    ]);

    function Harness() {
      const [selectedIds, setSelectedIds] = useState<string[]>([]);
      return (
        <ClassificationComponentTagField
          label="Materiales"
          kind={PRODUCT_COMPONENT_KIND.Material}
          resetKey="prod-1"
          tags={[]}
          selectedIds={selectedIds}
          onChange={setSelectedIds}
        />
      );
    }

    render(<Harness />);

    await user.type(screen.getByRole('combobox').querySelector('input')!, 'Lat');

    await waitFor(() => {
      expect(componentService.searchComponents).toHaveBeenCalledWith('Lat', PRODUCT_COMPONENT_KIND.Material);
    });

    await waitFor(() => {
      expect(screen.getByRole('option', { name: 'Latón' })).toBeInTheDocument();
    });

    await user.click(screen.getByRole('option', { name: 'Latón' }));

    const chip = await screen.findByText('Latón');
    expect(chip.closest('[data-tag-origin]')?.getAttribute('data-tag-origin')).toBe('manual');
  });
});