/**
 * E2E tests for inventory transfer (administrator).
 */

import { test, expect } from '@playwright/test';

async function setupAdminSession(page: import('@playwright/test').Page) {
  await page.route('**/api/auth/me', async (route) => {
    await route.fulfill({
      status: 200,
      json: {
        userId: 'admin-1',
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

async function setupOperatorSession(page: import('@playwright/test').Page) {
  await page.route('**/api/auth/me', async (route) => {
    await route.fulfill({
      status: 200,
      json: {
        userId: 'op-1',
        username: 'operator',
        firstName: 'Op',
        lastName: 'User',
        role: 'Operator',
      },
    });
  });
}

const mockPos = [
  { id: 'pos-1', name: 'Tienda A', code: 'A', isActive: true },
  { id: 'pos-2', name: 'Tienda B', code: 'B', isActive: true },
];

test.describe('Inventory transfer', () => {
  test('administrator completes a transfer', async ({ page }) => {
    await setupAdminSession(page);

    await page.route('**/api/point-of-sales**', async (route) => {
      if (route.request().method() === 'GET') {
        await route.fulfill({ status: 200, json: mockPos });
      }
    });

    await page.route('**/api/inventory/transfer-source**', async (route) => {
      await route.fulfill({
        status: 200,
        json: {
          success: true,
          items: [{ productId: 'p1', productSku: 'SKU-1', productName: 'Anillo', quantity: 5 }],
          totalCount: 1,
          page: 1,
          pageSize: 50,
          totalPages: 1,
        },
      });
    });

    await page.route('**/api/inventory?**', async (route) => {
      await route.fulfill({
        status: 200,
        json: { items: [], totalCount: 0, page: 1, pageSize: 50, totalPages: 0 },
      });
    });

    let transferPosted = false;
    await page.route('**/api/inventory/transfers', async (route) => {
      transferPosted = true;
      await route.fulfill({ status: 200, json: { success: true, transferId: 'tid-1' } });
    });

    await page.goto('/inventory/transfer');
    await page.getByRole('spinbutton').first().fill('2');
    await page.getByRole('button', { name: 'Aplicar traslado' }).click();
    await page.getByRole('button', { name: 'Confirmar' }).click();

    await expect.poll(() => transferPosted).toBe(true);
    await expect(page.getByText('Trasladar inventario')).toBeVisible();
  });

  test('operator is denied when navigating directly', async ({ page }) => {
    await setupOperatorSession(page);
    await page.goto('/inventory/transfer');
    await expect(page.getByRole('heading', { name: 'Acceso Denegado' })).toBeVisible();
  });
});
