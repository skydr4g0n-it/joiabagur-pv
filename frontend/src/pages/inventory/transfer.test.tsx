import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { BrowserRouter } from 'react-router-dom';
import { InventoryTransferPage } from './transfer';
import { inventoryService } from '@/services/inventory.service';
import { pointOfSaleService } from '@/services/point-of-sale.service';

vi.mock('@/services/inventory.service', () => ({
  inventoryService: {
    getAllTransferSource: vi.fn(),
    getAllStock: vi.fn(),
    transferStock: vi.fn(),
  },
}));

vi.mock('@/services/point-of-sale.service', () => ({
  pointOfSaleService: {
    getPointsOfSale: vi.fn(),
  },
}));

vi.mock('sonner', () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}));

const mockPos = [
  { id: 'pos-1', name: 'Origen', code: 'O1', isActive: true },
  { id: 'pos-2', name: 'Destino', code: 'D1', isActive: true },
];

const mockSource = [
  { productId: 'p1', productSku: 'SKU-1', productName: 'Anillo visible', quantity: 4 },
  { productId: 'p2', productSku: 'SKU-HIDDEN', productName: 'Collar oculto', quantity: 2 },
];

function renderPage() {
  return render(
    <BrowserRouter>
      <InventoryTransferPage />
    </BrowserRouter>
  );
}

describe('InventoryTransferPage', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(pointOfSaleService.getPointsOfSale).mockResolvedValue(mockPos as never);
    vi.mocked(inventoryService.getAllTransferSource).mockResolvedValue(mockSource);
    vi.mocked(inventoryService.getAllStock).mockResolvedValue({
      items: [{ productId: 'p1', quantity: 1 } as never],
      totalCount: 1,
      page: 1,
      pageSize: 1,
      totalPages: 1,
    });
    vi.mocked(inventoryService.transferStock).mockResolvedValue({ success: true, transferId: 'tid' });
  });

  it('should keep a hidden row quantity when filtering by SKU', async () => {
    const user = userEvent.setup();
    renderPage();

    await waitFor(() => expect(screen.getByText('SKU-1')).toBeInTheDocument());

    const hiddenInput = screen.getAllByRole('spinbutton')[1];
    await user.clear(hiddenInput);
    await user.type(hiddenInput, '2');

    await user.type(screen.getByPlaceholderText(/Filtrar por nombre o SKU/i), 'SKU-1');

    expect(screen.queryByText('SKU-HIDDEN')).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: /Aplicar traslado/i }));
    await user.click(screen.getByRole('button', { name: /^Confirmar$/i }));

    await waitFor(() => {
      expect(inventoryService.transferStock).toHaveBeenCalledWith(
        expect.objectContaining({
          lines: [expect.objectContaining({ productId: 'p2', quantity: 2 })],
        })
      );
    });
  });

  it('should set every product to origin stock when moving all', async () => {
    const user = userEvent.setup();
    renderPage();
    await waitFor(() => expect(screen.getByText('SKU-1')).toBeInTheDocument());

    await user.click(screen.getByRole('button', { name: /Mover todo el stock/i }));

    const inputs = screen.getAllByRole('spinbutton');
    expect((inputs[0] as HTMLInputElement).value).toBe('4');
    expect((inputs[1] as HTMLInputElement).value).toBe('2');
  });

  it('should leave stock unchanged when the confirmation is dismissed', async () => {
    const user = userEvent.setup();
    renderPage();
    await waitFor(() => expect(screen.getByText('SKU-1')).toBeInTheDocument());

    const input = screen.getAllByRole('spinbutton')[0];
    await user.clear(input);
    await user.type(input, '1');

    await user.click(screen.getByRole('button', { name: /Aplicar traslado/i }));
    await user.click(screen.getByRole('button', { name: /Cancelar/i }));

    expect(inventoryService.transferStock).not.toHaveBeenCalled();
  });
});
