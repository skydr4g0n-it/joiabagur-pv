import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { CashRegisterBanner } from '@/components/cash-register/cash-register-banner';
import { pointOfSaleService } from '@/services/point-of-sale.service';
import { cashRegisterService } from '@/services/cash-register.service';

const authRole = vi.hoisted(() => ({ current: 'Operator' as string }));

vi.mock('@/providers/cart-provider', () => ({
  useCart: () => ({ pointOfSaleId: 'pos-1', pointOfSaleName: 'POS', lines: [] }),
}));

vi.mock('@/providers/auth-provider', () => ({
  useAuth: () => ({
    user: {
      id: 'user-1',
      username: 'user',
      role: authRole.current,
    },
    isAuthenticated: true,
    isLoading: false,
  }),
}));

vi.mock('@/services/point-of-sale.service', () => ({
  pointOfSaleService: { getPointsOfSale: vi.fn() },
}));

vi.mock('@/services/cash-register.service', () => ({
  cashRegisterService: { getStatus: vi.fn() },
}));

describe('Cash register banner', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    authRole.current = 'Operator';
  });

  it('should show the closed register banner when cash management is on and the register is closed', async () => {
    vi.mocked(pointOfSaleService.getPointsOfSale).mockResolvedValue([
      {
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
      },
    ]);
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: false,
      currentCash: 0,
      expectedCash: null,
      lastCloseAmount: 0,
      hasLeftoverOpenSession: false,
    });

    render(
      <MemoryRouter>
        <CashRegisterBanner />
      </MemoryRouter>
    );

    await waitFor(() => {
      expect(screen.getByText(/caja cerrada/i)).toBeInTheDocument();
    });
    expect(screen.getByRole('link', { name: /ir a caja/i })).toBeInTheDocument();
  });

  it('should hide the cash banner for administrators', async () => {
    vi.mocked(pointOfSaleService.getPointsOfSale).mockResolvedValue([
      {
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
      },
    ]);
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: false,
      currentCash: 0,
      expectedCash: null,
      lastCloseAmount: 0,
      hasLeftoverOpenSession: false,
    });

    authRole.current = 'Administrator';

    const { container } = render(
      <MemoryRouter>
        <CashRegisterBanner />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(pointOfSaleService.getPointsOfSale).toHaveBeenCalled();
    });
    expect(container).toBeEmptyDOMElement();
  });

  it('should hide the banner when the register is open', async () => {
    vi.mocked(pointOfSaleService.getPointsOfSale).mockResolvedValue([
      {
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
      },
    ]);
    vi.mocked(cashRegisterService.getStatus).mockResolvedValue({
      allowCashRegister: true,
      isOpen: true,
      currentCash: 100,
      expectedCash: 100,
      lastCloseAmount: null,
      hasLeftoverOpenSession: false,
    });

    const { container } = render(
      <MemoryRouter>
        <CashRegisterBanner />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(cashRegisterService.getStatus).toHaveBeenCalled();
    });
    expect(container).toBeEmptyDOMElement();
  });

  it('should hide the cash banner when cash management is off', async () => {
    vi.mocked(pointOfSaleService.getPointsOfSale).mockResolvedValue([
      {
        id: 'pos-1',
        name: 'Tienda',
        code: 'T1',
        isActive: true,
        allowCashRegister: false,
        allowManualPriceEdit: false,
        allowAdminSale: true,
        allowComponentSelection: false,
        createdAt: '',
        updatedAt: '',
      },
    ]);

    const { container } = render(
      <MemoryRouter>
        <CashRegisterBanner />
      </MemoryRouter>
    );

    await waitFor(() => {
      expect(pointOfSaleService.getPointsOfSale).toHaveBeenCalled();
    });
    expect(container).toBeEmptyDOMElement();
  });
});