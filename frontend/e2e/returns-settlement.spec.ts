import { test, expect } from '@playwright/test';

async function setupAuthenticatedSession(page: import('@playwright/test').Page) {
  await page.route('**/api/auth/me', async (route) => {
    await route.fulfill({
      status: 200,
      json: {
        userId: '1',
        username: 'admin',
        firstName: 'Admin',
        lastName: 'User',
        role: 'Administrator',
      },
    });
  });
  await page.route('**/api/auth/refresh', async (route) => {
    await route.fulfill({ status: 200, json: { message: 'ok' } });
  });
}

test.describe('Return settlement flows', () => {
  test('money refund settlement posts settlement type MoneyRefund', async ({ page }) => {
    await setupAuthenticatedSession(page);

    let postedBody: Record<string, unknown> | null = null;
    await page.route('**/api/returns', async (route) => {
      if (route.request().method() === 'POST') {
        postedBody = route.request().postDataJSON() as Record<string, unknown>;
        await route.fulfill({
          status: 201,
          json: {
            returnData: { id: 'ret-1' },
            newStockQuantity: 3,
          },
        });
        return;
      }
      await route.continue();
    });

    await page.route('**/api/point-of-sales**', async (route) => {
      await route.fulfill({
        status: 200,
        json: [{ id: 'pos-1', name: 'POS', code: 'P1', isActive: true }],
      });
    });

    await page.route('**/api/point-of-sales/pos-1/payment-methods**', async (route) => {
      await route.fulfill({
        status: 200,
        json: [
          {
            id: 'link-1',
            paymentMethodId: 'pm-cash',
            isActive: true,
            paymentMethod: { id: 'pm-cash', code: 'CASH', name: 'Efectivo', isActive: true },
          },
        ],
      });
    });

    await page.route('**/api/returns/eligible-sales**', async (route) => {
      await route.fulfill({
        status: 200,
        json: {
          eligibleSales: [
            {
              saleId: 'sale-1',
              saleDate: '2026-12-20T00:00:00Z',
              originalQuantity: 1,
              returnedQuantity: 0,
              availableForReturn: 1,
              unitPrice: 25,
              paymentMethodName: 'Efectivo',
              paymentMethodId: 'pm-cash',
              daysRemaining: 10,
            },
          ],
          totalAvailableForReturn: 1,
          defaultRefundPaymentMethodId: 'pm-cash',
        },
      });
    });

    await page.route('**/api/products/search**', async (route) => {
      await route.fulfill({
        status: 200,
        json: [{ id: 'prod-1', sku: 'SKU1', name: 'Producto', price: 25, isActive: true }],
      });
    });

    await page.goto('/returns/new');
    await page.getByRole('combobox').click();
    await page.getByRole('option', { name: 'POS' }).click();
    await page.getByPlaceholder(/buscar por sku/i).fill('sku');
    await page.locator('button').filter({ hasText: 'SKU1' }).click();
    await page.getByRole('checkbox').click();
    await page.getByRole('button', { name: /registrar devolución/i }).click();

    await expect.poll(() => postedBody?.settlementType).toBe(1);
    expect(postedBody?.refundPaymentMethodId).toBe('pm-cash');
  });

  test('gift card settlement posts settlement type GiftCard', async ({ page }) => {
    await setupAuthenticatedSession(page);
    let postedBody: Record<string, unknown> | null = null;

    await page.route('**/api/returns', async (route) => {
      if (route.request().method() === 'POST') {
        postedBody = route.request().postDataJSON() as Record<string, unknown>;
        await route.fulfill({
          status: 201,
          json: {
            returnData: { id: 'ret-2', settlementGiftCardId: 'card-2' },
            newStockQuantity: 2,
          },
        });
        return;
      }
      await route.continue();
    });
    await page.route('**/api/point-of-sales**', async (route) => {
      await route.fulfill({
        status: 200,
        json: [{ id: 'pos-1', name: 'POS', code: 'P1', isActive: true }],
      });
    });
    await page.route('**/api/point-of-sales/pos-1/payment-methods**', async (route) => {
      await route.fulfill({ status: 200, json: [] });
    });
    await page.route('**/api/returns/eligible-sales**', async (route) => {
      await route.fulfill({
        status: 200,
        json: {
          eligibleSales: [
            {
              saleId: 'sale-1',
              saleDate: '2026-12-20T00:00:00Z',
              originalQuantity: 1,
              returnedQuantity: 0,
              availableForReturn: 1,
              unitPrice: 50,
              paymentMethodName: 'Bizum',
              paymentMethodId: 'pm-bizum',
              daysRemaining: 5,
            },
          ],
          totalAvailableForReturn: 1,
          defaultRefundPaymentMethodId: 'pm-bizum',
        },
      });
    });
    await page.route('**/api/products/search**', async (route) => {
      await route.fulfill({
        status: 200,
        json: [{ id: 'prod-1', sku: 'SKU1', name: 'Producto', price: 50, isActive: true }],
      });
    });

    await page.goto('/returns/new');
    await page.getByRole('combobox').click();
    await page.getByRole('option', { name: 'POS' }).click();
    await page.getByPlaceholder(/buscar por sku/i).fill('sku');
    await page.locator('button').filter({ hasText: 'SKU1' }).click();
    await page.getByRole('checkbox').click();
    await page.getByLabel(/nueva tarjeta regalo/i).click();
    await page.getByRole('button', { name: /registrar devolución/i }).click();

    await expect.poll(() => postedBody?.settlementType).toBe(2);
    expect(postedBody?.giftCardSettlement).toBeTruthy();
  });

  test('classic exchange settlement posts settlement type Exchange', async ({ page }) => {
    await setupAuthenticatedSession(page);
    let postedBody: Record<string, unknown> | null = null;

    await page.route('**/api/returns', async (route) => {
      if (route.request().method() === 'POST') {
        postedBody = route.request().postDataJSON() as Record<string, unknown>;
        await route.fulfill({
          status: 201,
          json: { returnData: { id: 'ret-3' }, newStockQuantity: 1 },
        });
        return;
      }
      await route.continue();
    });
    await page.route('**/api/point-of-sales**', async (route) => {
      await route.fulfill({
        status: 200,
        json: [
          {
            id: 'pos-1',
            name: 'POS',
            code: 'P1',
            isActive: true,
            allowComponentSelection: false,
          },
        ],
      });
    });
    await page.route('**/api/point-of-sales/pos-1/payment-methods**', async (route) => {
      await route.fulfill({
        status: 200,
        json: [
          {
            id: 'link-1',
            paymentMethodId: 'pm-cash',
            isActive: true,
            paymentMethod: { id: 'pm-cash', code: 'CASH', name: 'Efectivo', isActive: true },
          },
        ],
      });
    });
    await page.route('**/api/returns/eligible-sales**', async (route) => {
      await route.fulfill({
        status: 200,
        json: {
          eligibleSales: [
            {
              saleId: 'sale-1',
              saleDate: '2026-12-20T00:00:00Z',
              originalQuantity: 1,
              returnedQuantity: 0,
              availableForReturn: 1,
              unitPrice: 80,
              paymentMethodName: 'Efectivo',
              paymentMethodId: 'pm-cash',
              daysRemaining: 10,
            },
          ],
          totalAvailableForReturn: 1,
          defaultRefundPaymentMethodId: 'pm-cash',
        },
      });
    });
    await page.route('**/api/products/search**', async (route) => {
      await route.fulfill({
        status: 200,
        json: [
          { id: 'prod-return', sku: 'RET', name: 'Anillo devuelto', price: 80, isActive: true },
          { id: 'prod-new', sku: 'NEW', name: 'Colgante nuevo', price: 80, isActive: true },
        ],
      });
    });

    await page.goto('/returns/new');
    await page.getByRole('combobox').click();
    await page.getByRole('option', { name: 'POS' }).click();
    await page.getByPlaceholder(/buscar por sku/i).fill('ret');
    await page.locator('button').filter({ hasText: 'RET' }).click();
    await page.getByRole('checkbox').click();
    await page.getByLabel(/cambio por otro producto/i).click();
    const replacementSearch = page.getByPlaceholder(/buscar producto de reemplazo/i);
    await replacementSearch.fill('colg');
    const replacementOption = page
      .locator('button')
      .filter({ hasText: 'Colgante nuevo' })
      .last();
    await expect(replacementOption).toBeVisible({ timeout: 10000 });
    await replacementOption.click();
    await expect(page.getByText('SKU: NEW')).toBeVisible();
    await expect(page.getByTestId('exchange-cash-due')).toContainText('0,00');
    await expect(page.getByRole('button', { name: /registrar devolución/i })).toBeEnabled();
    await page.getByRole('button', { name: /registrar devolución/i }).click();

    await expect.poll(() => postedBody?.settlementType).toBe(3);
    const exchange = postedBody?.exchange as { newProducts?: unknown[] } | undefined;
    expect(exchange?.newProducts?.length).toBeGreaterThan(0);
  });

  test('cheaper classic exchange posts none compensation by default', async ({ page }) => {
    await setupAuthenticatedSession(page);

    let postedBody: Record<string, unknown> | null = null;
    await page.route('**/api/returns', async (route) => {
      if (route.request().method() === 'POST') {
        postedBody = route.request().postDataJSON() as Record<string, unknown>;
        await route.fulfill({
          status: 201,
          json: { returnData: { id: 'ret-cheaper' }, newStockQuantity: 1 },
        });
        return;
      }
      await route.continue();
    });
    await page.route('**/api/point-of-sales**', async (route) => {
      await route.fulfill({
        status: 200,
        json: [{ id: 'pos-1', name: 'POS', code: 'P1', isActive: true, allowComponentSelection: false }],
      });
    });
    await page.route('**/api/point-of-sales/pos-1/payment-methods**', async (route) => {
      await route.fulfill({
        status: 200,
        json: [
          {
            id: 'link-1',
            paymentMethodId: 'pm-cash',
            isActive: true,
            paymentMethod: { id: 'pm-cash', code: 'CASH', name: 'Efectivo', isActive: true },
          },
        ],
      });
    });
    await page.route('**/api/returns/eligible-sales**', async (route) => {
      await route.fulfill({
        status: 200,
        json: {
          eligibleSales: [
            {
              saleId: 'sale-1',
              saleDate: '2026-12-20T00:00:00Z',
              originalQuantity: 1,
              returnedQuantity: 0,
              availableForReturn: 1,
              unitPrice: 80,
              paymentMethodName: 'Efectivo',
              paymentMethodId: 'pm-cash',
              daysRemaining: 10,
            },
          ],
          totalAvailableForReturn: 1,
          defaultRefundPaymentMethodId: 'pm-cash',
        },
      });
    });
    await page.route('**/api/products/search**', async (route) => {
      await route.fulfill({
        status: 200,
        json: [
          { id: 'prod-return', sku: 'RET', name: 'Anillo devuelto', price: 80, isActive: true, availableQuantity: 1 },
          { id: 'prod-cheap', sku: 'CHEAP', name: 'Colgante barato', price: 60, isActive: true, availableQuantity: 1 },
        ],
      });
    });

    await page.goto('/returns/new');
    await page.getByRole('combobox').click();
    await page.getByRole('option', { name: 'POS' }).click();
    await page.getByPlaceholder(/buscar por sku/i).fill('ret');
    await page.locator('button').filter({ hasText: 'RET' }).click();
    await page.getByRole('checkbox').click();
    await page.getByLabel(/cambio por otro producto/i).click();
    await page.getByPlaceholder(/buscar producto de reemplazo/i).fill('bar');
    await page.locator('button').filter({ hasText: 'Colgante barato' }).last().click();
    await expect(page.getByTestId('cheaper-exchange-compensation')).toBeVisible();
    await page.getByRole('button', { name: /registrar devolución/i }).click();

    await expect.poll(() => postedBody).not.toBeNull();
    const exchange = postedBody?.exchange as { differenceCompensation?: number } | undefined;
    expect(exchange?.differenceCompensation ?? 0).toBe(0);
  });

  test('gift card exchange hides payment method when preview cash due is zero', async ({ page }) => {
    await setupAuthenticatedSession(page);

    await page.route('**/api/gift-cards/card-1', async (route) => {
      await route.fulfill({
        status: 200,
        json: {
          id: 'card-1',
          code: 'GC-E2E',
          pointOfSaleId: 'pos-1',
          pointOfSaleName: 'POS',
          issuanceSalePointOfSaleId: 'pos-1',
          issuanceSalePointOfSaleName: 'POS',
          nominalAmount: 100,
          spendableBalance: 0,
          accountedRemainder: 50,
          expiryDate: '2027-01-01',
          issuanceSaleId: 'sale-i',
          issuanceSaleDate: '2026-01-01T00:00:00Z',
          linkedProducts: [
            {
              saleId: 'sale-link',
              productSku: 'OLD',
              productName: 'Anillo',
              coverageAmount: 50,
              saleDate: '2026-12-01T00:00:00Z',
            },
          ],
          operations: [],
        },
      });
    });
    await page.route('**/api/point-of-sales/pos-1**', async (route) => {
      if (route.request().url().includes('payment-methods')) {
        await route.fulfill({ status: 200, json: [] });
        return;
      }
      await route.fulfill({
        status: 200,
        json: { id: 'pos-1', allowComponentSelection: false, allowCashRegister: false },
      });
    });

    await page.goto('/gift-cards/card-1/exchange?saleId=sale-link');
    await expect(page.getByTestId('exchange-payment-method-field')).toHaveCount(0);
  });
});