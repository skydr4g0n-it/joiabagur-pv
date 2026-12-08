import { describe, expect, it, vi, beforeEach } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { ComponentInventoryPage } from './components';
import { pointOfSaleService } from '@/services/point-of-sale.service';
import { componentService } from '@/services/component.service';
import { componentInventoryService } from '@/services/component-inventory.service';

vi.mock('@/services/point-of-sale.service', () => ({
  pointOfSaleService: { getPointsOfSale: vi.fn() },
}));
vi.mock('@/services/component.service', () => ({
  componentService: { searchComponents: vi.fn() },
}));
vi.mock('@/services/component-inventory.service', () => ({
  componentInventoryService: {
    list: vi.fn(),
    assign: vi.fn(),
    unassign: vi.fn(),
    adjust: vi.fn(),
  },
}));
vi.mock('sonner', () => ({ toast: { success: vi.fn(), error: vi.fn() } }));

const pos = {
  id: 'pos-1',
  name: 'Tienda',
  code: 'T1',
  isActive: true,
  allowManualPriceEdit: false,
  allowAdminSale: true,
  allowComponentSelection: false,
  createdAt: '',
  updatedAt: '',
};

describe('ComponentInventoryPage', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(pointOfSaleService.getPointsOfSale).mockResolvedValue([pos]);
    vi.mocked(componentInventoryService.list).mockResolvedValue({
      items: [
        {
          id: 'row-1',
          componentId: 'c1',
          pointOfSaleId: 'pos-1',
          description: 'Cadena oro',
          kind: 3,
          quantity: 2,
          isActive: true,
          masterSalePrice: 10,
        },
      ],
      totalCount: 1,
    });
  });

  it('should block unassign when quantity is above zero', async () => {
    const user = userEvent.setup();
    render(
      <MemoryRouter>
        <ComponentInventoryPage />
      </MemoryRouter>,
    );
    await user.click(await screen.findByRole('button', { name: 'Desasignar' }));
    expect(screen.getByRole('alert')).toHaveTextContent('cantidad mayor que 0');
    expect(componentInventoryService.unassign).not.toHaveBeenCalled();
  });

  it('should assign a chain when component selection is off', async () => {
    const user = userEvent.setup();
    vi.mocked(componentService.searchComponents).mockResolvedValue([
      {
        id: 'chain-1',
        description: 'Cadena fina',
        kind: 3,
        costPrice: 1,
        salePrice: 10,
        isActive: true,
        createdAt: '',
        updatedAt: '',
      },
    ]);
    vi.mocked(componentInventoryService.assign).mockResolvedValue({
      id: 'row-2',
      componentId: 'chain-1',
      pointOfSaleId: 'pos-1',
      description: 'Cadena fina',
      kind: 3,
      quantity: 0,
      isActive: true,
      masterSalePrice: 10,
    });

    render(
      <MemoryRouter>
        <ComponentInventoryPage />
      </MemoryRouter>,
    );
    await user.click(await screen.findByRole('button', { name: 'Asignar' }));
    await user.type(screen.getByLabelText('Buscar componente'), 'Ca');
    await user.click(await screen.findByRole('button', { name: 'Cadena fina' }));
    expect(componentInventoryService.assign).toHaveBeenCalledWith('chain-1', 'pos-1');
  });
});
