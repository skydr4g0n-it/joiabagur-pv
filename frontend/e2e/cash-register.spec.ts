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

test.describe('Cash register', () => {
  test('open register, cash in, close with discrepancy, blocked sale', async ({ page }) => {
    await setupAuthenticatedSession(page);

    let registerOpen = false;

    await page.route('**/api/point-of-sales**', async (route) => {
      if (route.request().method() !== 'GET') return route.continue();
      await route.fulfill({
        status: 200,
        json: [
          {
            id: 'pos-1',
            name: 'Tienda E2E',
            code: 'E2E',
            isActive: true,
            allowCashRegister: true,
            allowAdminSale: true,
            allowManualPriceEdit: false,
            allowComponentSelection: false,
          },
        ],
      });
    });

    await page.route('**/api/points-of-sale/pos-1/cash-register**', async (route) => {
      const url = route.request().url();
      if (url.includes('/movements')) {
        return route.fulfill({
          status: 200,
          json: { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 },
        });
      }
      if (route.request().method() === 'POST' && url.includes('/open')) {
        registerOpen = true;
        return route.fulfill({
          status: 200,
          json: {
            allowCashRegister: true,
            isOpen: true,
            currentCash: 50,
            expectedCash: 50,
            lastCloseAmount: null,
            hasLeftoverOpenSession: false,
          },
        });
      }
      if (route.request().method() === 'POST' && url.includes('/adjustments')) {
        return route.fulfill({
          status: 200,
          json: {
            allowCashRegister: true,
            isOpen: true,
            currentCash: 70,
            expectedCash: 70,
            lastCloseAmount: null,
            hasLeftoverOpenSession: false,
          },
        });
      }
      if (route.request().method() === 'POST' && url.includes('/close')) {
        registerOpen = false;
        return route.fulfill({
          status: 200,
          json: {
            allowCashRegister: true,
            isOpen: false,
            currentCash: 68,
            expectedCash: null,
            lastCloseAmount: 68,
            hasLeftoverOpenSession: false,
          },
        });
      }
      return route.fulfill({
        status: 200,
        json: {
          allowCashRegister: true,
          isOpen: registerOpen,
          currentCash: registerOpen ? 50 : 0,
          expectedCash: registerOpen ? 50 : null,
          lastCloseAmount: registerOpen ? null : 0,
          hasLeftoverOpenSession: false,
        },
      });
    });

    await page.route('**/api/sales', async (route) => {
      if (route.request().method() === 'POST') {
        return route.fulfill({
          status: 400,
          json: { success: false, errorMessage: 'Hay que abrir la caja antes de continuar.' },
        });
      }
      return route.continue();
    });

    await page.goto('/cash');
    await expect(page.getByRole('heading', { name: 'Caja' })).toBeVisible();
    await page.getByRole('button', { name: /abrir caja/i }).click();
    await page.getByLabel(/efectivo contado/i).fill('50');
    await page.getByRole('button', { name: /^confirmar$/i }).click();

    await page.getByLabel(/importe del ajuste/i).fill('20');
    await page.getByLabel(/^motivo$/i).fill('Cambio');
    await page.getByRole('button', { name: /registrar ajuste/i }).click();

    await page.getByRole('button', { name: /cerrar caja/i }).click();
    await page.getByLabel(/efectivo contado/i).fill('68');
    await page.getByRole('button', { name: /^confirmar$/i }).click();

    await page.goto('/sales/new');
    await expect(page.getByText(/hay que abrir la caja/i)).toBeVisible();
  });
});