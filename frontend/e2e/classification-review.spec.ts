/**
 * E2E smoke tests for catalog classification review (mocked APIs).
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

test.describe('Catalog classification review', () => {
  test('catalog shows classification labels and select all filtered', async ({ page }) => {
    await setupAdminSession(page);

    let catalogPages = 0;
    await page.route('**/api/products?**', async (route) => {
      if (route.request().method() !== 'GET') {
        await route.continue();
        return;
      }
      catalogPages += 1;
      await route.fulfill({
        status: 200,
        json: {
          items: [
            {
              id: `prod-${catalogPages}`,
              sku: `SKU-${catalogPages}`,
              name: `Producto ${catalogPages}`,
              price: 10,
              isActive: true,
              availableQuantity: 1,
              createdAt: '2026-01-01T00:00:00Z',
              catalogClassificationReviewStatus: 'Pending',
            },
          ],
          totalCount: 2,
          totalPages: 2,
          currentPage: catalogPages,
          pageSize: 50,
          hasPreviousPage: catalogPages > 1,
          hasNextPage: catalogPages < 2,
        },
      });
    });

    await page.goto('/products/catalog');
    await expect(page.getByRole('button', { name: 'Clasificación automática' })).toBeVisible();
    await page.getByRole('button', { name: 'Clasificación automática' }).click();
    await expect(page.getByRole('button', { name: 'Seleccionar todos los filtrados' })).toBeVisible();
    await page.getByRole('button', { name: 'Seleccionar todos los filtrados' }).click();
    await expect(page.getByRole('button', { name: /Empezar clasificación \(2\)/ })).toBeVisible();
    expect(catalogPages).toBeGreaterThanOrEqual(2);
  });

  test('review page hides description and shows tag badges', async ({ page }) => {
    await setupAdminSession(page);

    await page.route('**/api/products/catalog-classification/vocabulary', async (route) => {
      await route.fulfill({
        status: 200,
        json: {
          pieceTypes: [{ id: 'pt-1', code: 'anillo', displayName: 'Anillo' }],
          materials: [],
          stones: [],
        },
      });
    });

    await page.route('**/api/products/catalog-classification/review-queue**', async (route) => {
      await route.fulfill({
        status: 200,
        json: {
          items: [
            {
              draftId: 'draft-1',
              productId: 'prod-1',
              sku: 'SKU-1',
              name: 'Anillo plata',
              reviewStatus: 'Pending',
              jewelryPieceTypeId: 'pt-1',
              materialTags: [
                { id: 'm1', description: 'Plata', origin: 'assigned' },
                { id: 'm2', description: 'Oro', origin: 'suggested' },
              ],
              stoneTags: [],
              chainTags: [],
              threadTags: [],
            },
          ],
          totalCount: 1,
          page: 1,
          pageSize: 50,
        },
      });
    });

    await page.goto('/products/classification-review');
    await expect(page.getByText('Materiales')).toBeVisible();
    await expect(page.getByText('Plata')).toBeVisible();
    await expect(page.getByText('Oro')).toBeVisible();
    await expect(page.locator('textarea')).toHaveCount(0);
  });

  test('edit product keeps analyze classification label', async ({ page }) => {
    await setupAdminSession(page);

    await page.route('**/api/products/prod-edit', async (route) => {
      if (route.request().method() === 'GET') {
        await route.fulfill({
          status: 200,
          json: {
            id: 'prod-edit',
            sku: 'SKU-EDIT',
            name: 'Anillo',
            description: 'Texto largo del producto',
            price: 50,
            isActive: true,
            jewelryPieceTypeId: null,
            collectionId: null,
            availableQuantity: 0,
          },
        });
        return;
      }
      await route.continue();
    });

    await page.route('**/api/products/prod-edit/**', async (route) => {
      if (route.request().method() === 'GET') {
        await route.fulfill({ status: 200, json: { assignments: [] } });
        return;
      }
      await route.continue();
    });

    await page.goto('/products/prod-edit/edit');
    await expect(page.getByRole('button', { name: /Analizar clasificación/i })).toBeVisible();
  });
});