import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { BrowserRouter } from 'react-router-dom';
import { InventoryAdjustPage } from './adjust';
import { inventoryService } from '@/services/inventory.service';
import { pointOfSaleService } from '@/services/point-of-sale.service';

vi.mock('@/services/inventory.service', () => ({
  inventoryService: {
    getAllStock: vi.fn(),
    adjustStockBatch: vi.fn(),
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

const navigateMock = vi.fn();
vi.mock('react-router-dom', async () => {
  const actual = await vi.importActual<typeof import('react-router-dom')>('react-router-dom');
  return {
    ...actual,
    useNavigate: () => navigateMock,
  };
});

const mockPos = [
  { id: 'pos-1', name: 'Tienda A', code: 'A', isActive: true },
  { id: 'pos-2', name: 'Tienda B', code: 'B', isActive: true },
];

const mockStock = [
  {
    productId: 'p1',
    productSku: 'SKU-1',
    productName: 'Anillo visible',
    quantity: 12,
  },
  {
    productId: 'p2',
    productSku: 'SKU-HIDDEN',
    productName: 'Collar oculto',
    quantity: 0,
  },
] as const;

function renderPage() {
  return render(
    <BrowserRouter>
      <InventoryAdjustPage />
    </BrowserRouter>
  );
}

async function selectPos(user: ReturnType<typeof userEvent.setup>) {
  await user.click(screen.getByRole('combobox'));
  await user.click(screen.getByRole('option', { name: /Tienda A/i }));
}

describe('InventoryAdjustPage', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(pointOfSaleService.getPointsOfSale).mockResolvedValue(mockPos as never);
    vi.mocked(inventoryService.getAllStock).mockResolvedValue({
      items: [...mockStock],
      totalCount: 2,
      page: 1,
      pageSize: 2,
      totalPages: 1,
    } as never);
    vi.mocked(inventoryService.adjustStockBatch).mockResolvedValue({
      success: true,
      lines: [],
    });
  });

  it('should not request stock when the point of sale is empty', async () => {
    renderPage();
    await waitFor(() => expect(screen.getByText('Ajustar Stock')).toBeInTheDocument());
    expect(inventoryService.getAllStock).not.toHaveBeenCalled();
  });

  it('should show a product with quantity 0 when a point of sale is selected', async () => {
    const user = userEvent.setup();
    renderPage();
    await waitFor(() => expect(screen.getByRole('combobox')).toBeInTheDocument());

    await selectPos(user);

    await waitFor(() => expect(inventoryService.getAllStock).toHaveBeenCalledWith('pos-1', 50));
    expect(screen.getByText('SKU-HIDDEN')).toBeInTheDocument();
    const zeroQtyRow = screen.getByText('Collar oculto').closest('tr');
    expect(zeroQtyRow).toHaveTextContent('0');
  });

  it('should keep a hidden row delta when filtering by SKU', async () => {
    const user = userEvent.setup();
    renderPage();
    await waitFor(() => expect(screen.getByRole('combobox')).toBeInTheDocument());
    await selectPos(user);
    await waitFor(() => expect(screen.getByText('SKU-1')).toBeInTheDocument());

    const inputs = screen.getAllByRole('spinbutton');
    await user.clear(inputs[1]!);
    await user.type(inputs[1]!, '2');

    await user.type(screen.getByPlaceholderText(/Filtrar por nombre o SKU/i), 'SKU-1');
    expect(screen.queryByText('SKU-HIDDEN')).not.toBeInTheDocument();

    await user.type(screen.getByPlaceholderText(/Motivo compartido/i), 'Conteo');
    await user.click(screen.getByRole('button', { name: /Aplicar ajuste/i }));
    await user.click(screen.getByRole('button', { name: /^Confirmar$/i }));

    await waitFor(() => {
      expect(inventoryService.adjustStockBatch).toHaveBeenCalledWith(
        expect.objectContaining({
          lines: [expect.objectContaining({ productId: 'p2', quantityChange: 2 })],
        })
      );
    });
  });

  it('should set every delta to 0 when clearing', async () => {
    const user = userEvent.setup();
    renderPage();
    await waitFor(() => expect(screen.getByRole('combobox')).toBeInTheDocument());
    await selectPos(user);
    await waitFor(() => expect(screen.getByText('SKU-1')).toBeInTheDocument());

    const inputs = screen.getAllByRole('spinbutton');
    await user.clear(inputs[0]!);
    await user.type(inputs[0]!, '3');

    await user.click(screen.getByRole('button', { name: /Poner a cero/i }));

    const cleared = screen.getAllByRole('spinbutton');
    expect((cleared[0] as HTMLInputElement).value).toBe('0');
    expect((cleared[1] as HTMLInputElement).value).toBe('0');
  });

  it('should not open confirmation when a delta would make stock negative', async () => {
    const user = userEvent.setup();
    renderPage();
    await waitFor(() => expect(screen.getByRole('combobox')).toBeInTheDocument());
    await selectPos(user);
    await waitFor(() => expect(screen.getByText('SKU-1')).toBeInTheDocument());

    const firstInput = screen.getAllByRole('spinbutton')[0]!;
    fireEvent.change(firstInput, { target: { value: '-20' } });
    await user.type(screen.getByPlaceholderText(/Motivo compartido/i), 'Conteo');

    const applyButton = screen.getByRole('button', { name: /Aplicar ajuste/i });
    expect(applyButton).toBeDisabled();
    expect(screen.queryByRole('button', { name: /^Confirmar$/i })).not.toBeInTheDocument();
  });

  it('should leave stock unchanged when the confirmation is dismissed', async () => {
    const user = userEvent.setup();
    renderPage();
    await waitFor(() => expect(screen.getByRole('combobox')).toBeInTheDocument());
    await selectPos(user);
    await waitFor(() => expect(screen.getByText('SKU-1')).toBeInTheDocument());

    const input = screen.getAllByRole('spinbutton')[0]!;
    await user.clear(input);
    await user.type(input, '2');
    await user.type(screen.getByPlaceholderText(/Motivo compartido/i), 'Conteo');

    await user.click(screen.getByRole('button', { name: /Aplicar ajuste/i }));
    await user.click(screen.getByRole('button', { name: /Cancelar/i }));

    expect(inventoryService.adjustStockBatch).not.toHaveBeenCalled();
  });

  it('should go to the stock view when the batch succeeds', async () => {
    const user = userEvent.setup();
    renderPage();
    await waitFor(() => expect(screen.getByRole('combobox')).toBeInTheDocument());
    await selectPos(user);
    await waitFor(() => expect(screen.getByText('SKU-1')).toBeInTheDocument());

    const input = screen.getAllByRole('spinbutton')[0]!;
    await user.clear(input);
    await user.type(input, '1');
    await user.type(screen.getByPlaceholderText(/Motivo compartido/i), 'Conteo');

    await user.click(screen.getByRole('button', { name: /Aplicar ajuste/i }));
    await user.click(screen.getByRole('button', { name: /^Confirmar$/i }));

    await waitFor(() => {
      expect(navigateMock).toHaveBeenCalledWith('/inventory/stock');
    });
  });
});