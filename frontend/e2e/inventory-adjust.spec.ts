/**
 * E2E tests for inventory batch adjust (administrator).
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
];

test.describe('Inventory adjust', () => {
  test('administrator confirms a batch adjustment to stock view', async ({ page }) => {
    await setupAdminSession(page);

    await page.route('**/api/point-of-sales**', async (route) => {
      if (route.request().method() === 'GET') {
        await route.fulfill({ status: 200, json: mockPos });
      }
    });

    let stockRequested = false;
    await page.route('**/api/inventory?**', async (route) => {
      stockRequested = true;
      await route.fulfill({
        status: 200,
        json: {
          items: [
            {
              productId: 'p1',
              productSku: 'SKU-1',
              productName: 'Anillo',
              quantity: 5,
            },
            {
              productId: 'p0',
              productSku: 'SKU-0',
              productName: 'Sin stock',
              quantity: 0,
            },
          ],
          totalCount: 2,
          page: 1,
          pageSize: 50,
          totalPages: 1,
        },
      });
    });

    let batchPosted = false;
    await page.route('**/api/inventory/adjustments', async (route) => {
      batchPosted = true;
      await route.fulfill({
        status: 200,
        json: { success: true, lines: [] },
      });
    });

    await page.goto('/inventory/adjust');
    await expect(page.getByText('Ajustar Stock')).toBeVisible();
    expect(stockRequested).toBe(false);

    await page.getByRole('combobox').click();
    await page.getByRole('option', { name: /Tienda A/i }).click();

    await expect(page.getByText('SKU-0')).toBeVisible();
    await expect.poll(() => stockRequested).toBe(true);

    const deltaInputs = page.getByRole('spinbutton');
    await deltaInputs.first().fill('2');
    await page.getByPlaceholder(/Motivo compartido/i).fill('Conteo');
    await page.getByRole('button', { name: 'Aplicar ajuste' }).click();
    await page.getByRole('button', { name: 'Confirmar' }).click();

    await expect.poll(() => batchPosted).toBe(true);
    await expect(page).toHaveURL(/\/inventory\/stock/);
  });

  test('operator is denied when navigating directly', async ({ page }) => {
    await setupOperatorSession(page);
    await page.goto('/inventory/adjust');
    await expect(page.getByRole('heading', { name: 'Acceso Denegado' })).toBeVisible();
  });
});