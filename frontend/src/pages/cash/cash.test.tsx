import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { CashRegisterPage } from './index';
import { cashRegisterService } from '@/services/cash-register.service';
import { pointOfSaleService } from '@/services/point-of-sale.service';

vi.mock('@/services/point-of-sale.service', () => ({
  pointOfSaleService: {
    getPointsOfSale: vi.fn(),
  },
}));

vi.mock('@/services/cash-register.service', async () => {
  const actual = await vi.importActual<typeof import('@/services/cash-register.service')>(
    '@/services/cash-register.service'
  );
  return {
    ...actual,
    cashRegisterService: {
      ...actual.cashRegisterService,
      getStatus: vi.fn(),
      getMovements: vi.fn(),
      open: vi.fn(),
      close: vi.fn(),
      adjust: vi.fn(),
    },
  };
});

const pos = {
  id: 'pos-1',
  name: 'Tienda',
  code: 'T1',
  isActive: true,
  allowCashRegister: true,
  allowManualPriceEdit: false,
  allowAdminSale: true,
  allowComponentSelection: false,
  createdAt: '',
  updatedAt: '',
};

describe('Cash register page', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(pointOfSaleService.getPointsOfSale).mockResolvedValue([pos]);
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: false,
      currentCash: 64.5,
      expectedCash: null,
      lastCloseAmount: 64.5,
      hasLeftoverOpenSession: false,
    });
    vi.mocked(cashRegisterService.getMovements).mockResolvedValue({
      items: [
        {
          id: 'm1',
          movementType: 3,
          amount: 64.5,
          movementDate: '2024-06-01T10:00:00Z',
          userName: 'op',
          hasDiscrepancy: true,
          discrepancyDifference: -2,
          discrepancyComment: 'Faltaban 2 €',
        },
      ],
      page: 1,
      pageSize: 20,
      totalCount: 1,
      totalPages: 1,
    });
  });

  it('should show expected cash when the register is open', async () => {
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: true,
      currentCash: 64.5,
      expectedCash: 64.5,
      lastCloseAmount: null,
      hasLeftoverOpenSession: false,
    });

    render(
      <MemoryRouter>
        <CashRegisterPage />
      </MemoryRouter>
    );

    await waitFor(() => {
      expect(screen.getByTestId('current-cash')).toHaveTextContent('64,50');
    });
    expect(screen.getByText(/abierta/i)).toBeInTheDocument();
  });

  it('should show last close amount when the register is closed', async () => {
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: false,
      currentCash: 64.5,
      expectedCash: null,
      lastCloseAmount: 64.5,
      hasLeftoverOpenSession: false,
    });

    render(
      <MemoryRouter>
        <CashRegisterPage />
      </MemoryRouter>
    );

    await waitFor(() => {
      expect(screen.getByTestId('current-cash')).toHaveTextContent('64,50');
    });
    expect(screen.getByText(/cerrada/i)).toBeInTheDocument();
  });

  it('should close with favorable recount without comment when amount matches expected', async () => {
    const user = userEvent.setup();
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: true,
      currentCash: 155,
      expectedCash: 155,
      lastCloseAmount: null,
      hasLeftoverOpenSession: false,
    });
    vi.mocked(cashRegisterService.close).mockResolvedValue({
      allowCashRegister: true,
      isOpen: false,
      currentCash: 155,
      expectedCash: null,
      lastCloseAmount: 155,
      hasLeftoverOpenSession: false,
    });

    render(
      <MemoryRouter>
        <CashRegisterPage />
      </MemoryRouter>
    );

    await waitFor(() => expect(screen.getByRole('button', { name: /cerrar caja/i })).toBeEnabled());
    await user.click(screen.getByRole('button', { name: /cerrar caja/i }));
    await user.click(screen.getByRole('button', { name: /^confirmar$/i }));

    await waitFor(() => {
      expect(cashRegisterService.close).toHaveBeenCalledWith('pos-1', {
        countedAmount: 155,
        confirmDiscrepancy: false,
        comment: undefined,
      });
    });
    expect(screen.queryByLabelText(/comentario del descuadre/i)).not.toBeInTheDocument();
  });

  it('should require a comment when confirming a closing discrepancy', async () => {
    const user = userEvent.setup();
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: true,
      currentCash: 155,
      expectedCash: 155,
      lastCloseAmount: null,
      hasLeftoverOpenSession: false,
    });

    render(
      <MemoryRouter>
        <CashRegisterPage />
      </MemoryRouter>
    );

    await waitFor(() => expect(screen.getByRole('button', { name: /cerrar caja/i })).toBeEnabled());
    await user.click(screen.getByRole('button', { name: /cerrar caja/i }));
    await user.click(screen.getByLabelText(/confirmar descuadre/i));
    await user.clear(screen.getByLabelText(/importe contado/i));
    await user.type(screen.getByLabelText(/importe contado/i), '100');
    await user.click(screen.getByRole('button', { name: /^confirmar$/i }));

    await waitFor(() => {
      expect(screen.getByTestId('count-form-error')).toHaveTextContent(/comentario/i);
    });
    expect(cashRegisterService.close).not.toHaveBeenCalled();
  });

  it('should submit closing discrepancy with comment', async () => {
    const user = userEvent.setup();
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: true,
      currentCash: 155,
      expectedCash: 155,
      lastCloseAmount: null,
      hasLeftoverOpenSession: false,
    });
    vi.mocked(cashRegisterService.close).mockResolvedValue({
      allowCashRegister: true,
      isOpen: false,
      currentCash: 100,
      expectedCash: null,
      lastCloseAmount: 100,
      hasLeftoverOpenSession: false,
    });

    render(
      <MemoryRouter>
        <CashRegisterPage />
      </MemoryRouter>
    );

    await waitFor(() => expect(screen.getByRole('button', { name: /cerrar caja/i })).toBeEnabled());
    await user.click(screen.getByRole('button', { name: /cerrar caja/i }));
    await user.click(screen.getByLabelText(/confirmar descuadre/i));
    await user.clear(screen.getByLabelText(/importe contado/i));
    await user.type(screen.getByLabelText(/importe contado/i), '100');
    await user.type(screen.getByLabelText(/comentario del descuadre/i), 'Faltaba efectivo');
    await user.click(screen.getByRole('button', { name: /^confirmar$/i }));

    await waitFor(() => {
      expect(cashRegisterService.close).toHaveBeenCalledWith('pos-1', {
        countedAmount: 100,
        confirmDiscrepancy: true,
        comment: 'Faltaba efectivo',
      });
    });
  });

  it('should warn in the form when confirming discrepancy but amount matches expected', async () => {
    const user = userEvent.setup();
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: true,
      currentCash: 155,
      expectedCash: 155,
      lastCloseAmount: null,
      hasLeftoverOpenSession: false,
    });

    render(
      <MemoryRouter>
        <CashRegisterPage />
      </MemoryRouter>
    );

    await waitFor(() => expect(screen.getByRole('button', { name: /cerrar caja/i })).toBeEnabled());
    await user.click(screen.getByRole('button', { name: /cerrar caja/i }));
    await user.click(screen.getByLabelText(/confirmar descuadre/i));
    await user.type(screen.getByLabelText(/comentario del descuadre/i), 'innecesario');
    await user.click(screen.getByRole('button', { name: /^confirmar$/i }));

    await waitFor(() => {
      expect(screen.getByTestId('count-form-error')).toHaveTextContent(/recuento favorable/i);
    });
  });

  it('should reject favorable recount on open when amount differs from last close', async () => {
    const user = userEvent.setup();
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: false,
      currentCash: 100,
      expectedCash: null,
      lastCloseAmount: 100,
      hasLeftoverOpenSession: false,
    });

    render(
      <MemoryRouter>
        <CashRegisterPage />
      </MemoryRouter>
    );

    await waitFor(() => expect(screen.getByRole('button', { name: /abrir caja/i })).toBeEnabled());
    await user.click(screen.getByRole('button', { name: /abrir caja/i }));
    await user.clear(screen.getByLabelText(/importe contado/i));
    await user.type(screen.getByLabelText(/importe contado/i), '95');
    await user.click(screen.getByRole('button', { name: /^confirmar$/i }));

    await waitFor(() => {
      expect(screen.getByTestId('count-form-error')).toHaveTextContent(/coincidir/i);
    });
    expect(cashRegisterService.open).not.toHaveBeenCalled();
  });

  it('should surface API discrepancy in the form when server returns 409', async () => {
    const user = userEvent.setup();
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: true,
      currentCash: 155,
      expectedCash: 155,
      lastCloseAmount: null,
      hasLeftoverOpenSession: false,
    });
    vi.mocked(cashRegisterService.close).mockRejectedValueOnce({
      message: 'Conflict',
      statusCode: 409,
      cashRegisterDiscrepancy: { expectedAmount: 155, countedAmount: 100 },
    });

    render(
      <MemoryRouter>
        <CashRegisterPage />
      </MemoryRouter>
    );

    await waitFor(() => expect(screen.getByRole('button', { name: /cerrar caja/i })).toBeEnabled());
    await user.click(screen.getByRole('button', { name: /cerrar caja/i }));
    await user.click(screen.getByLabelText(/confirmar descuadre/i));
    await user.clear(screen.getByLabelText(/importe contado/i));
    await user.type(screen.getByLabelText(/importe contado/i), '100');
    await user.type(screen.getByLabelText(/comentario del descuadre/i), 'Falta');
    await user.click(screen.getByRole('button', { name: /^confirmar$/i }));

    await waitFor(() => {
      expect(screen.getByTestId('count-form-error')).toHaveTextContent(/no coincide/i);
    });
  });

  it('should highlight a closing discrepancy when history loads', async () => {
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: false,
      currentCash: 64.5,
      expectedCash: null,
      lastCloseAmount: 64.5,
      hasLeftoverOpenSession: false,
    });

    render(
      <MemoryRouter>
        <CashRegisterPage />
      </MemoryRouter>
    );

    await waitFor(() => {
      const row = screen.getByText('Faltaban 2 €').closest('tr');
      expect(row).toHaveAttribute('data-discrepancy', 'true');
      expect(screen.getByTestId('discrepancy-difference')).toHaveTextContent(/−.*2/);
    });
  });
});