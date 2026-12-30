import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { useState } from 'react';
import { NewReturnPage } from '../new';
import { ReturnSettlementStep, newExchangeLine } from '../return-settlement-step';
import { productService } from '@/services/product.service';
import {
  ClassicExchangeDifferenceCompensation,
  ReturnSettlementType,
} from '@/types/returns.types';
import { computeDefaultReturnGiftCardExpiry } from '@/lib/return-gift-card-expiry';

vi.mock('@/hooks/use-cash-register-status', () => ({
  useCashRegisterStatus: () => ({
    registerBlocksOperations: false,
    showRegisterClosedAlert: false,
  }),
}));

vi.mock('@/providers/auth-provider', () => ({
  useAuth: () => ({ user: { role: 'Operator' } }),
}));

vi.mock('@/services/returns.service', () => ({
  returnsService: {
    getEligibleSales: vi.fn().mockResolvedValue({
      eligibleSales: [
        {
          saleId: 'sale-1',
          saleDate: '2026-12-20T10:00:00Z',
          originalQuantity: 1,
          returnedQuantity: 0,
          availableForReturn: 1,
          unitPrice: 50,
          paymentMethodName: 'Bizum',
          paymentMethodId: 'pm-bizum',
          daysRemaining: 20,
        },
      ],
      totalAvailableForReturn: 1,
      defaultRefundPaymentMethodId: 'pm-bizum',
    }),
    createReturn: vi.fn().mockResolvedValue({
      returnData: { id: 'ret-1', settlementGiftCardId: 'card-new' },
      newStockQuantity: 2,
    }),
  },
}));

vi.mock('@/services/product.service', () => ({
  productService: {
    searchProducts: vi.fn().mockResolvedValue([
      { id: 'prod-1', sku: 'SKU1', name: 'Anillo', price: 50, isActive: true },
    ]),
  },
}));

vi.mock('@/services/point-of-sale.service', () => ({
  pointOfSaleService: {
    getPointsOfSale: vi.fn().mockResolvedValue([
      {
        id: 'pos-1',
        name: 'Tienda',
        code: 'T1',
        isActive: true,
        allowComponentSelection: false,
      },
    ]),
  },
}));

vi.mock('@/services/payment-method.service', () => ({
  paymentMethodService: {
    getPointOfSalePaymentMethods: vi.fn().mockResolvedValue([
      {
        id: 'a1',
        paymentMethodId: 'pm-bizum',
        isActive: true,
        paymentMethod: { id: 'pm-bizum', code: 'BIZUM', name: 'Bizum', isActive: true },
      },
      {
        id: 'a2',
        paymentMethodId: 'pm-cash',
        isActive: true,
        paymentMethod: { id: 'pm-cash', code: 'CASH', name: 'Efectivo', isActive: true },
      },
    ]),
  },
}));

vi.mock('sonner', () => ({
  toast: { error: vi.fn(), success: vi.fn() },
}));

const eligibleUncovered = {
  saleId: 'sale-1',
  saleDate: '2026-12-20T10:00:00Z',
  originalQuantity: 1,
  returnedQuantity: 0,
  availableForReturn: 1,
  unitPrice: 50,
  paymentMethodName: 'Bizum',
  paymentMethodId: 'pm-bizum',
  daysRemaining: 20,
};

const exchangeStepCompensationProps = {
  exchangeDifferenceCompensation: ClassicExchangeDifferenceCompensation.None,
  onExchangeDifferenceCompensationChange: () => undefined,
};

const openReturnWizardWithSale = async (user: ReturnType<typeof userEvent.setup>) => {
  render(
    <MemoryRouter>
      <NewReturnPage />
    </MemoryRouter>,
  );

  await waitFor(() => expect(screen.getByText('Tienda')).toBeInTheDocument());
  await user.click(screen.getByRole('combobox'));
  await user.click(screen.getByRole('option', { name: 'Tienda' }));

  const search = screen.getByPlaceholderText(/buscar por sku/i);
  await user.type(search, 'an');

  await waitFor(() => expect(screen.getByText(/anillo/i)).toBeInTheDocument());
  await user.click(screen.getByText(/anillo/i));

  await waitFor(() => expect(screen.getByText(/venta del/i)).toBeInTheDocument());
  await user.click(screen.getAllByRole('checkbox')[0]);
};

describe('Return settlement UI', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.spyOn(window, 'open').mockImplementation(() => null);
  });

  it('should default refund method to the first listed sale when money refund is selected', async () => {
    const user = userEvent.setup();
    await openReturnWizardWithSale(user);

    await waitFor(() => {
      expect(screen.getByTestId('refund-payment-method')).toBeInTheDocument();
    });
    expect(screen.getByTestId('refund-payment-method')).toHaveTextContent('Bizum');
  });

  it('should open the created gift card in a new tab when gift-card settlement succeeds', async () => {
    const user = userEvent.setup();
    await openReturnWizardWithSale(user);

    await user.click(screen.getByLabelText(/nueva tarjeta regalo/i));
    await user.click(screen.getByRole('button', { name: /registrar devolución/i }));

    await waitFor(() => {
      expect(window.open).toHaveBeenCalledWith(
        expect.stringContaining('/gift-cards/card-new'),
        '_blank',
        'noopener,noreferrer',
      );
    });
  });

  it('should show the gift card code when an eligible sale has coverage', async () => {
    const { returnsService } = await import('@/services/returns.service');
    vi.mocked(returnsService.getEligibleSales).mockResolvedValueOnce({
      eligibleSales: [
        {
          ...eligibleUncovered,
          giftCardCode: 'GC-ABC123',
          giftCardId: 'card-1',
        },
      ],
      totalAvailableForReturn: 1,
      defaultRefundPaymentMethodId: null,
    });

    const user = userEvent.setup();
    await openReturnWizardWithSale(user);

    expect(screen.getByTestId('gift-card-coverage-label')).toHaveTextContent('GC-ABC123');
  });

  it('should show product search again after Cambiar clears the selected line', async () => {
    const user = userEvent.setup();

    function ExchangeWithChange() {
      const line = newExchangeLine();
      const [exchangeLines, setExchangeLines] = useState([
        {
          ...line,
          product: {
            id: 'p2',
            sku: 'SKU2',
            name: 'Colgante',
            price: 60,
            isActive: true,
            availableQuantity: 2,
          },
        },
      ]);

      return (
        <ReturnSettlementStep
          settlementType={ReturnSettlementType.Exchange}
          onSettlementTypeChange={() => undefined}
          returnedProductId="prod-return"
          returnedTotal={80}
          pointOfSaleId="pos-1"
          allowComponentSelection={false}
          selectedUncoveredSales={[eligibleUncovered]}
          refundPaymentMethodId="pm-cash"
          onRefundPaymentMethodIdChange={() => undefined}
          paymentMethods={[{ id: 'pm-cash', name: 'Efectivo' }]}
          giftCardExpiry=""
          onGiftCardExpiryChange={() => undefined}
          giftCardHolder=""
          onGiftCardHolderChange={() => undefined}
          exchangePaymentMethodId=""
          onExchangePaymentMethodIdChange={() => undefined}
          exchangeLines={exchangeLines}
          onExchangeLinesChange={setExchangeLines}
          {...exchangeStepCompensationProps}
        />
      );
    }

    render(<ExchangeWithChange />);
    await user.click(screen.getByRole('button', { name: /cambiar/i }));
    expect(screen.getByPlaceholderText(/buscar producto de reemplazo/i)).toBeInTheDocument();
  });

  it('should scope exchange product search to the return point of sale', async () => {
    const user = userEvent.setup();
    const searchMock = vi.mocked(productService.searchProducts);

    function EmptyExchangeLine() {
      const [exchangeLines, setExchangeLines] = useState([newExchangeLine()]);
      return (
        <ReturnSettlementStep
          settlementType={ReturnSettlementType.Exchange}
          onSettlementTypeChange={() => undefined}
          returnedProductId="prod-return"
          returnedTotal={80}
          pointOfSaleId="pos-1"
          allowComponentSelection={false}
          selectedUncoveredSales={[eligibleUncovered]}
          refundPaymentMethodId="pm-cash"
          onRefundPaymentMethodIdChange={() => undefined}
          paymentMethods={[{ id: 'pm-cash', name: 'Efectivo' }]}
          giftCardExpiry=""
          onGiftCardExpiryChange={() => undefined}
          giftCardHolder=""
          onGiftCardHolderChange={() => undefined}
          exchangePaymentMethodId=""
          onExchangePaymentMethodIdChange={() => undefined}
          exchangeLines={exchangeLines}
          onExchangeLinesChange={setExchangeLines}
          {...exchangeStepCompensationProps}
        />
      );
    }

    render(<EmptyExchangeLine />);
    const input = screen.getByPlaceholderText(/buscar producto de reemplazo/i);
    await user.type(input, 'an');

    await waitFor(() => {
      expect(searchMock).toHaveBeenCalledWith('an', { pointOfSaleId: 'pos-1' });
    });
  });

  it('should default cheaper exchange compensation to none when replacement total is lower', () => {
    render(
      <ReturnSettlementStep
        settlementType={ReturnSettlementType.Exchange}
        onSettlementTypeChange={() => undefined}
        returnedProductId="prod-return"
        returnedTotal={80}
        pointOfSaleId="pos-1"
        allowComponentSelection={false}
        selectedUncoveredSales={[eligibleUncovered]}
        refundPaymentMethodId="pm-cash"
        onRefundPaymentMethodIdChange={() => undefined}
        paymentMethods={[{ id: 'pm-cash', name: 'Efectivo' }]}
        giftCardExpiry=""
        onGiftCardExpiryChange={() => undefined}
        giftCardHolder=""
        onGiftCardHolderChange={() => undefined}
        exchangePaymentMethodId=""
        onExchangePaymentMethodIdChange={() => undefined}
        exchangeLines={[
          {
            lineId: 'l1',
            product: {
              id: 'p2',
              sku: 'SKU2',
              name: 'Colgante',
              price: 60,
              isActive: true,
            } as never,
            quantity: 1,
            findingOptions: [],
            defaultFindingId: null,
            findingChoice: null,
          },
        ]}
        onExchangeLinesChange={() => undefined}
        exchangeDifferenceCompensation={ClassicExchangeDifferenceCompensation.None}
        onExchangeDifferenceCompensationChange={() => undefined}
      />,
    );

    expect(screen.getByTestId('cheaper-exchange-compensation')).toBeInTheDocument();
    expect(screen.getByLabelText(/sin compensación/i)).toBeChecked();
  });

  it('should hide difference compensation when replacement total is equal or higher', () => {
    render(
      <ReturnSettlementStep
        settlementType={ReturnSettlementType.Exchange}
        onSettlementTypeChange={() => undefined}
        returnedProductId="prod-return"
        returnedTotal={80}
        pointOfSaleId="pos-1"
        allowComponentSelection={false}
        selectedUncoveredSales={[eligibleUncovered]}
        refundPaymentMethodId="pm-cash"
        onRefundPaymentMethodIdChange={() => undefined}
        paymentMethods={[{ id: 'pm-cash', name: 'Efectivo' }]}
        giftCardExpiry=""
        onGiftCardExpiryChange={() => undefined}
        giftCardHolder=""
        onGiftCardHolderChange={() => undefined}
        exchangePaymentMethodId="pm-cash"
        onExchangePaymentMethodIdChange={() => undefined}
        exchangeLines={[
          {
            lineId: 'l1',
            product: {
              id: 'p2',
              sku: 'SKU2',
              name: 'Colgante',
              price: 90,
              isActive: true,
            } as never,
            quantity: 1,
            findingOptions: [],
            defaultFindingId: null,
            findingChoice: null,
          },
        ]}
        onExchangeLinesChange={() => undefined}
        exchangeDifferenceCompensation={ClassicExchangeDifferenceCompensation.None}
        onExchangeDifferenceCompensationChange={() => undefined}
      />,
    );

    expect(screen.queryByTestId('cheaper-exchange-compensation')).not.toBeInTheDocument();
    expect(screen.getByTestId('exchange-payment-method')).toBeInTheDocument();
  });

  it('should default cheaper money refund method to the first listed sale when money compensation is selected', async () => {
    const onRefund = vi.fn();
    render(
      <ReturnSettlementStep
        settlementType={ReturnSettlementType.Exchange}
        onSettlementTypeChange={() => undefined}
        returnedProductId="prod-return"
        returnedTotal={80}
        pointOfSaleId="pos-1"
        allowComponentSelection={false}
        selectedUncoveredSales={[eligibleUncovered]}
        defaultRefundPaymentMethodId="pm-bizum"
        refundPaymentMethodId=""
        onRefundPaymentMethodIdChange={onRefund}
        paymentMethods={[
          { id: 'pm-bizum', name: 'Bizum' },
          { id: 'pm-cash', name: 'Efectivo' },
        ]}
        giftCardExpiry=""
        onGiftCardExpiryChange={() => undefined}
        giftCardHolder=""
        onGiftCardHolderChange={() => undefined}
        exchangePaymentMethodId=""
        onExchangePaymentMethodIdChange={() => undefined}
        exchangeLines={[
          {
            lineId: 'l1',
            product: { id: 'p2', sku: 'SKU2', name: 'Colgante', price: 60, isActive: true } as never,
            quantity: 1,
            findingOptions: [],
            defaultFindingId: null,
            findingChoice: null,
          },
        ]}
        onExchangeLinesChange={() => undefined}
        exchangeDifferenceCompensation={ClassicExchangeDifferenceCompensation.MoneyRefund}
        onExchangeDifferenceCompensationChange={() => undefined}
      />,
    );

    await waitFor(() => {
      expect(onRefund).toHaveBeenCalledWith('pm-bizum');
    });
  });

  it('should default cheaper gift-card expiry to the smallest remaining window when gift-card compensation is selected', async () => {
    const onExpiry = vi.fn();
    render(
      <ReturnSettlementStep
        settlementType={ReturnSettlementType.Exchange}
        onSettlementTypeChange={() => undefined}
        returnedProductId="prod-return"
        returnedTotal={80}
        pointOfSaleId="pos-1"
        allowComponentSelection={false}
        selectedUncoveredSales={[
          { ...eligibleUncovered, daysRemaining: 12 },
          { ...eligibleUncovered, saleId: 'sale-2', daysRemaining: 5 },
        ]}
        refundPaymentMethodId="pm-cash"
        onRefundPaymentMethodIdChange={() => undefined}
        paymentMethods={[{ id: 'pm-cash', name: 'Efectivo' }]}
        giftCardExpiry=""
        onGiftCardExpiryChange={onExpiry}
        giftCardHolder=""
        onGiftCardHolderChange={() => undefined}
        exchangePaymentMethodId=""
        onExchangePaymentMethodIdChange={() => undefined}
        exchangeLines={[
          {
            lineId: 'l1',
            product: { id: 'p2', sku: 'SKU2', name: 'Colgante', price: 60, isActive: true } as never,
            quantity: 1,
            findingOptions: [],
            defaultFindingId: null,
            findingChoice: null,
          },
        ]}
        onExchangeLinesChange={() => undefined}
        exchangeDifferenceCompensation={ClassicExchangeDifferenceCompensation.GiftCard}
        onExchangeDifferenceCompensationChange={() => undefined}
      />,
    );

    await waitFor(() => {
      expect(onExpiry).toHaveBeenCalledWith(computeDefaultReturnGiftCardExpiry([12, 5]));
    });
  });

  it('computeDefaultReturnGiftCardExpiry uses smallest remaining window', () => {
    const expiry = computeDefaultReturnGiftCardExpiry([12, 5]);
    const expected = new Date();
    expected.setUTCDate(expected.getUTCDate() + 5);
    expect(expiry).toBe(expected.toISOString().slice(0, 10));
  });
});