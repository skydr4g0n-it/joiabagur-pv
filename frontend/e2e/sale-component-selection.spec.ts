import { test, expect, type Page } from '@playwright/test';

async function setupAdminSession(page: Page) {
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

test('sells a colgante with a chain, then restores both stocks on return', async ({ page }) => {
  await setupAdminSession(page);
  let productQty = 2;
  let chainQty = 4;

  const pos = {
    id: 'pos-1',
    name: 'Tienda',
    code: 'T1',
    isActive: true,
    allowManualPriceEdit: false,
    allowAdminSale: true,
    allowComponentSelection: true,
  };

  await page.route('**/api/point-of-sales**', async (route) => {
    if (route.request().url().includes('payment-methods')) {
      await route.fulfill({
        status: 200,
        json: [
          {
            id: 'assign-1',
            paymentMethodId: 'pay-1',
            isActive: true,
            paymentMethod: { id: 'pay-1', name: 'Efectivo', code: 'CASH', isActive: true },
          },
        ],
      });
      return;
    }
    await route.fulfill({ status: 200, json: [pos] });
  });

  await page.route('**/api/products/search**', async (route) => {
    await route.fulfill({
      status: 200,
      json: [
        {
          id: 'prod-1',
          sku: 'COL-1',
          name: 'Colgante X',
          price: 100,
          isActive: true,
          jewelryPieceTypeDisplayName: 'Colgante',
          photos: [],
        },
      ],
    });
  });

  await page.route('**/api/products/prod-1/components**', async (route) => {
    await route.fulfill({
      status: 200,
      json: [
        {
          id: 'as-1',
          componentId: 'chain-a',
          componentDescription: 'Cadena A',
          quantity: 1,
          costPrice: 1,
          salePrice: 10,
          displayOrder: 0,
          isDefault: true,
          kind: 3,
          masterCostPrice: 1,
          masterSalePrice: 10,
        },
        {
          id: 'as-2',
          componentId: 'chain-b',
          componentDescription: 'Cadena B',
          quantity: 1,
          costPrice: 1,
          salePrice: 20,
          displayOrder: 1,
          isDefault: false,
          kind: 3,
          masterCostPrice: 1,
          masterSalePrice: 20,
        },
      ],
    });
  });

  await page.route('**/api/component-inventory?**', async (route) => {
    await route.fulfill({
      status: 200,
      json: {
        items: [
          {
            id: 'row-b',
            componentId: 'chain-b',
            pointOfSaleId: 'pos-1',
            description: 'Cadena B',
            kind: 3,
            quantity: chainQty,
            isActive: true,
            masterSalePrice: 20,
          },
          {
            id: 'row-a',
            componentId: 'chain-a',
            pointOfSaleId: 'pos-1',
            description: 'Cadena A',
            kind: 3,
            quantity: 4,
            isActive: true,
            masterSalePrice: 10,
          },
        ],
        totalCount: 2,
      },
    });
  });

  await page.route('**/api/inventory/product/**', async (route) => {
    await route.fulfill({
      status: 200,
      json: {
        productId: 'prod-1',
        productSku: 'COL-1',
        productName: 'Colgante X',
        totalQuantity: productQty,
        breakdown: [{ pointOfSaleId: 'pos-1', pointOfSaleName: 'Tienda', quantity: productQty }],
      },
    });
  });

  await page.route('**/api/inventory?**', async (route) => {
    await route.fulfill({
      status: 200,
      json: {
        items: [
          {
            id: 'inv-1',
            productId: 'prod-1',
            productSku: 'COL-1',
            productName: 'Colgante X',
            quantity: productQty,
            pointOfSaleId: 'pos-1',
          },
        ],
        totalCount: 1,
        totalPages: 1,
        currentPage: 1,
        pageSize: 50,
      },
    });
  });

  await page.route('**/api/sales', async (route) => {
    if (route.request().method() === 'POST') {
      productQty = 1;
      chainQty = 3;
      await route.fulfill({
        status: 200,
        json: {
          sale: { id: 'sale-1', price: 110 },
          isLowStock: false,
        },
      });
      return;
    }
    await route.fallback();
  });

  await page.route('**/api/returns/eligible-sales**', async (route) => {
    await route.fulfill({
      status: 200,
      json: {
        eligibleSales: [
          {
            saleId: 'sale-1',
            saleDate: new Date().toISOString(),
            originalQuantity: 1,
            returnedQuantity: 0,
            availableForReturn: 1,
            unitPrice: 110,
            paymentMethodName: 'Efectivo',
            daysRemaining: 20,
          },
        ],
        totalAvailableForReturn: 1,
      },
    });
  });

  await page.route('**/api/returns', async (route) => {
    if (route.request().method() === 'POST') {
      productQty = 2;
      chainQty = 4;
      await route.fulfill({
        status: 200,
        json: { id: 'ret-1' },
      });
      return;
    }
    await route.fallback();
  });

  await page.goto('/sales/new');
  await page.getByPlaceholder('Buscar producto (mín. 2 caracteres)...').fill('Colgante');
  await page.getByRole('button', { name: /Colgante X/ }).click();
  await expect(page.getByLabel('Sin fornitura de colgante')).toBeVisible();
  await page.getByLabel('Sin fornitura de colgante').selectOption({ label: 'Cadena B' });
  await expect(page.getByText('€110.00')).toBeVisible();
  await page.getByRole('button', { name: 'Registrar Venta' }).click();
  await page.getByRole('button', { name: 'Confirmar Venta' }).click();
  await expect(page.getByText('Venta registrada exitosamente')).toBeVisible();

  await page.goto('/returns/new');
  await page.getByRole('combobox').first().click();
  await page.getByRole('option', { name: 'Tienda' }).click();
  await page.getByPlaceholder('Buscar por SKU o nombre...').fill('Colgante');
  await page.getByRole('button', { name: /Colgante X/ }).click();
  await page.getByRole('checkbox').click();
  await page.getByRole('button', { name: 'Registrar Devolución' }).click();

  await page.goto('/inventory/components');
  await expect(page.getByRole('row', { name: /Cadena B/ }).getByRole('cell', { name: '4' })).toBeVisible();

  await page.goto('/inventory/stock');
  await page.getByRole('combobox').first().click();
  await page.getByRole('option', { name: 'Tienda' }).click();
  await expect(page.getByText('Colgante X')).toBeVisible();
  await expect(page.getByRole('cell', { name: '2' })).toBeVisible();
});
