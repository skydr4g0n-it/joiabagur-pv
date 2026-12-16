/**
 * E2E smoke tests for unified catalog search (mocked APIs).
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

test.describe('Unified catalog search', () => {
  test('search with classification filter and pagination uses catalog query API', async ({ page }) => {
    await setupAdminSession(page);

    let catalogCalls = 0;
    await page.route('**/api/products?**', async (route) => {
      if (route.request().method() !== 'GET') {
        await route.continue();
        return;
      }

      const url = new URL(route.request().url());
      if (!url.searchParams.get('query')) {
        await route.fulfill({
          status: 200,
          json: {
            items: [],
            totalCount: 0,
            totalPages: 0,
            currentPage: 1,
            pageSize: 50,
            hasPreviousPage: false,
            hasNextPage: false,
          },
        });
        return;
      }

      catalogCalls += 1;
      const currentPage = Number(url.searchParams.get('page') ?? '1');
      const classificationFilter = url.searchParams.get('classificationFilter');

      await route.fulfill({
        status: 200,
        json: {
          items: [
            {
              id: `prod-${currentPage}`,
              sku: `SKU-${currentPage}`,
              name: `Anillo filtrado ${currentPage}`,
              price: 10,
              isActive: true,
              availableQuantity: 1,
              createdAt: '2026-01-01T00:00:00Z',
              catalogClassificationReviewStatus: classificationFilter ? 'Pending' : null,
            },
          ],
          totalCount: 2,
          totalPages: 2,
          currentPage,
          pageSize: 50,
          hasPreviousPage: currentPage > 1,
          hasNextPage: currentPage < 2,
        },
      });
    });

    await page.goto('/products/catalog?q=Anillo&classificationFilter=pending');
    await expect(page.getByText('Anillo filtrado 1')).toBeVisible();
    await expect(page.getByText('Página 1 de 2')).toBeVisible();

    await page.getByRole('button', { name: 'Siguiente' }).click();
    await expect(page.getByText('Anillo filtrado 2')).toBeVisible();
    expect(catalogCalls).toBeGreaterThanOrEqual(2);
  });

  test('browser back after edit restores search results', async ({ page }) => {
    await setupAdminSession(page);

    await page.route('**/api/products?**', async (route) => {
      if (route.request().method() !== 'GET') {
        await route.continue();
        return;
      }

      const url = new URL(route.request().url());
      if (!url.searchParams.get('query')) {
        await route.fulfill({
          status: 200,
          json: {
            items: [],
            totalCount: 0,
            totalPages: 0,
            currentPage: 1,
            pageSize: 50,
            hasPreviousPage: false,
            hasNextPage: false,
          },
        });
        return;
      }

      await route.fulfill({
        status: 200,
        json: {
          items: [
            {
              id: 'prod-search',
              sku: 'SKU-S',
              name: 'Anillo búsqueda',
              price: 25,
              isActive: true,
              availableQuantity: 3,
              createdAt: '2026-01-01T00:00:00Z',
            },
          ],
          totalCount: 1,
          totalPages: 1,
          currentPage: 1,
          pageSize: 50,
          hasPreviousPage: false,
          hasNextPage: false,
        },
      });
    });

    await page.route('**/api/products/prod-search', async (route) => {
      if (route.request().method() !== 'GET') {
        await route.continue();
        return;
      }
      await route.fulfill({
        status: 200,
        json: {
          id: 'prod-search',
          sku: 'SKU-S',
          name: 'Anillo búsqueda',
          price: 25,
          isActive: true,
          createdAt: '2026-01-01T00:00:00Z',
          photos: [],
        },
      });
    });

    await page.goto('/products/catalog?q=Anillo');
    await expect(page.getByText('Anillo búsqueda')).toBeVisible();

    await page.getByRole('link', { name: 'Editar' }).click();
    await expect(page).toHaveURL(/\/products\/prod-search/);

    await page.goBack();
    await expect(page).toHaveURL(/q=Anillo/);
    await expect(page.getByText('Anillo búsqueda')).toBeVisible();
  });
});