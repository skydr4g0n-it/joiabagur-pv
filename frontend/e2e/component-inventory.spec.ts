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

test('assigns a chain and adjusts its quantity', async ({ page }) => {
  await setupAdminSession(page);
  let assigned = false;
  let quantity = 0;

  await page.route('**/api/point-of-sales**', async (route) => {
    await route.fulfill({
      status: 200,
      json: [
        {
          id: 'pos-1',
          name: 'Tienda',
          code: 'T1',
          isActive: true,
          allowManualPriceEdit: false,
          allowAdminSale: true,
          allowComponentSelection: false,
        },
      ],
    });
  });

  await page.route('**/api/component-inventory**', async (route) => {
    const url = route.request().url();
    const method = route.request().method();
    if (method === 'POST' && url.includes('/assign')) {
      assigned = true;
      quantity = 0;
      await route.fulfill({
        status: 200,
        json: {
          id: 'row-1',
          componentId: 'chain-1',
          pointOfSaleId: 'pos-1',
          description: 'Cadena fina',
          kind: 3,
          quantity: 0,
          isActive: true,
          masterSalePrice: 10,
        },
      });
      return;
    }
    if (method === 'POST' && url.includes('/adjustments')) {
      quantity = 3;
      await route.fulfill({ status: 204 });
      return;
    }
    await route.fulfill({
      status: 200,
      json: {
        items: !assigned
          ? []
          : [
              {
                id: 'row-1',
                componentId: 'chain-1',
                pointOfSaleId: 'pos-1',
                description: 'Cadena fina',
                kind: 3,
                quantity,
                isActive: true,
                masterSalePrice: 10,
              },
            ],
        totalCount: assigned ? 1 : 0,
      },
    });
  });

  await page.route('**/api/product-components/search**', async (route) => {
    await route.fulfill({
      status: 200,
      json: [
        {
          id: 'chain-1',
          description: 'Cadena fina',
          kind: 3,
          costPrice: 1,
          salePrice: 10,
          isActive: true,
        },
      ],
    });
  });

  await page.goto('/inventory/components');
  await expect(page.getByRole('combobox', { name: 'Punto de venta' })).toContainText('Tienda');
  await page.getByRole('button', { name: 'Asignar' }).click();
  await page.getByLabel('Buscar componente').fill('Cadena');
  await page.getByRole('button', { name: 'Cadena fina' }).click();
  await expect(page.getByText('Cadena fina')).toBeVisible();
  await page.getByLabel('Delta Cadena fina').fill('3');
  await page.getByLabel('Motivo').fill('alta');
  await page.getByRole('button', { name: 'Confirmar ajuste' }).click();
  await expect(page.getByRole('cell', { name: '3' })).toBeVisible();
});
