import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { GiftCardIssuePage } from '../issue';

let mockAuthRole: 'Operator' | 'Administrator' = 'Administrator';

vi.mock('@/services/gift-card.service', () => ({
  giftCardService: {
    issue: vi.fn(),
    getQrCodeSvg: vi.fn().mockResolvedValue('<svg></svg>'),
  },
}));

vi.mock('@/services/point-of-sale.service', () => ({
  pointOfSaleService: {
    getPointsOfSale: vi.fn().mockResolvedValue([
      { id: 'pos-1', name: 'Activo Admin', code: 'A1', isActive: true, allowAdminSale: true },
      { id: 'pos-2', name: 'Sin venta admin', code: 'A2', isActive: true, allowAdminSale: false },
      { id: 'pos-3', name: 'Inactivo', code: 'A3', isActive: false, allowAdminSale: true },
    ]),
  },
}));

vi.mock('@/services/payment-method.service', () => ({
  paymentMethodService: {
    getPointOfSalePaymentMethods: vi.fn().mockResolvedValue([
      {
        id: 'a1',
        isActive: true,
        paymentMethod: { id: 'pm-cash', code: 'CASH', name: 'Efectivo', isActive: true },
      },
    ]),
  },
}));

vi.mock('@/providers/auth-provider', () => ({
  useAuth: () => ({ user: { role: mockAuthRole } }),
}));

vi.mock('sonner', () => ({
  toast: { success: vi.fn(), error: vi.fn() },
}));

describe('GiftCardIssuePage admin POS filter', () => {
  beforeEach(() => {
    mockAuthRole = 'Administrator';
  });

  it('should hide admin-disabled points of sale when the user is an administrator', async () => {
    const user = userEvent.setup();
    render(
      <MemoryRouter>
        <GiftCardIssuePage />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getAllByRole('combobox').length).toBeGreaterThan(0);
    });
    const comboboxes = screen.getAllByRole('combobox');
    await user.click(comboboxes[0]);
    expect(screen.getByRole('option', { name: 'Activo Admin' })).toBeInTheDocument();
    expect(screen.queryByText('Sin venta admin')).not.toBeInTheDocument();
    expect(screen.queryByText('Inactivo')).not.toBeInTheDocument();
  });

  it('should keep an active point of sale when AllowAdminSale is false and the user is an operator', async () => {
    mockAuthRole = 'Operator';
    const user = userEvent.setup();

    render(
      <MemoryRouter>
        <GiftCardIssuePage />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getAllByRole('combobox').length).toBeGreaterThan(0);
    });
    const comboboxes = screen.getAllByRole('combobox');
    await user.click(comboboxes[0]);
    await waitFor(() => {
      expect(screen.getByRole('option', { name: 'Sin venta admin' })).toBeInTheDocument();
    });
    expect(screen.queryByText('Inactivo')).not.toBeInTheDocument();
  });
});
