import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { GiftCardExchangePage } from '../exchange';

vi.mock('@/hooks/use-cash-register-status', () => ({
  useCashRegisterStatus: () => ({
    registerBlocksOperations: false,
    showRegisterClosedAlert: false,
  }),
}));

vi.mock('@/services/gift-card.service', () => ({
  giftCardService: {
    getById: vi.fn().mockResolvedValue({
      id: 'card-1',
      code: 'GC-TEST',
      pointOfSaleId: 'pos-1',
      pointOfSaleName: 'Tienda',
      issuanceSalePointOfSaleId: 'pos-1',
      issuanceSalePointOfSaleName: 'Tienda',
      nominalAmount: 100,
      spendableBalance: 0,
      accountedRemainder: 50,
      expiryDate: '2027-01-01',
      issuanceSaleId: 'sale-issue',
      issuanceSaleDate: '2026-01-01T00:00:00Z',
      linkedProducts: [
        {
          saleId: 'sale-link',
          productSku: 'SKU-OLD',
          productName: 'Anillo viejo',
          coverageAmount: 50,
          saleDate: '2026-12-01T00:00:00Z',
        },
      ],
      operations: [],
    }),
    exchange: vi.fn(),
  },
}));

vi.mock('@/services/payment-method.service', () => ({
  paymentMethodService: {
    getPointOfSalePaymentMethods: vi.fn().mockResolvedValue([]),
  },
}));

vi.mock('@/services/point-of-sale.service', () => ({
  pointOfSaleService: {
    getPointOfSale: vi.fn().mockResolvedValue({
      id: 'pos-1',
      allowComponentSelection: false,
      allowCashRegister: false,
    }),
  },
}));

vi.mock('@/services/product.service', () => ({
  productService: {
    searchProducts: vi.fn().mockResolvedValue([
      { id: 'prod-new', sku: 'NEW', name: 'Colgante nuevo', price: 40, isActive: true },
    ]),
  },
}));

vi.mock('sonner', () => ({ toast: { error: vi.fn(), success: vi.fn() } }));

describe('GiftCardExchangePage payment method visibility', () => {
  beforeEach(() => vi.clearAllMocks());

  it('should hide payment method when accounted remainder covers the exchange', async () => {
    const user = userEvent.setup();
    render(
      <MemoryRouter initialEntries={['/gift-cards/card-1/exchange?saleId=sale-link']}>
        <Routes>
          <Route path="/gift-cards/:id/exchange" element={<GiftCardExchangePage />} />
        </Routes>
      </MemoryRouter>,
    );

    await waitFor(() => expect(screen.getByText(/cambio de producto/i)).toBeInTheDocument());

    expect(screen.queryByTestId('exchange-payment-method-field')).not.toBeInTheDocument();

    const search = screen.getByPlaceholderText(/buscar por sku/i);
    await user.type(search, 'col');

    await waitFor(() => expect(screen.getByText(/colgante nuevo/i)).toBeInTheDocument());
    await user.click(screen.getByText(/colgante nuevo/i));

    await waitFor(() => {
      expect(screen.getByTestId('exchange-cash-due-preview')).toHaveTextContent('0,00');
    });
    expect(screen.queryByTestId('exchange-payment-method-field')).not.toBeInTheDocument();
  });
});