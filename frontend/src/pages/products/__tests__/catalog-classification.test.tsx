import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import ProductCatalogPage from '../catalog';
import { productService } from '@/services/product.service';
import { catalogClassificationService } from '@/services/catalog-classification.service';

vi.mock('@/services/product.service');
vi.mock('@/services/catalog-classification.service');

const mockProduct = {
  id: 'prod-1',
  sku: 'SKU-1',
  name: 'Anillo prueba',
  price: 120,
  isActive: true,
  availableQuantity: 2,
  createdAt: '2026-01-01T00:00:00Z',
  catalogClassificationReviewStatus: 'Pending',
};

vi.mock('@/providers/auth-provider', () => ({
  useAuth: () => ({
    user: { role: 'Administrator', id: 'admin-1' },
    isAuthenticated: true,
    isLoading: false,
  }),
}));

describe('ProductCatalogPage classification flow', () => {
  beforeEach(() => {
    vi.mocked(productService.getCatalog).mockResolvedValue({
      items: [mockProduct],
      totalCount: 1,
      totalPages: 1,
      currentPage: 1,
      pageSize: 50,
      hasPreviousPage: false,
      hasNextPage: false,
    });
    vi.mocked(catalogClassificationService.analyzeBatch).mockResolvedValue({
      requested: 1,
      analyzed: 1,
      skippedUnchanged: 0,
      skippedConcurrent: 0,
      failed: 0,
      products: [],
    });
  });

  it('shows classification badge and calls analyze-batch when confirming selection', async () => {
    const user = userEvent.setup();

    render(
      <MemoryRouter>
        <ProductCatalogPage />
      </MemoryRouter>,
    );

    expect(await screen.findByText('Clasificación pendiente')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: /clasificación automática/i }));
    await user.click(screen.getByRole('checkbox', { name: /seleccionar anillo prueba/i }));
    await user.click(screen.getByRole('button', { name: /empezar clasificación \(1\)/i }));

    await waitFor(() => {
      expect(catalogClassificationService.analyzeBatch).toHaveBeenCalledWith({
        productIds: ['prod-1'],
      });
    });
  });

  it('should select every filtered product when the admin chooses select all', async () => {
    const user = userEvent.setup();

    const twoItemPage = {
      items: [mockProduct, { ...mockProduct, id: 'prod-2', sku: 'SKU-2', name: 'Otro' }],
      totalCount: 2,
      totalPages: 1,
      currentPage: 1,
      pageSize: 50,
      hasPreviousPage: false,
      hasNextPage: false,
    };
    vi.mocked(productService.getCatalog).mockResolvedValue(twoItemPage);

    render(
      <MemoryRouter>
        <ProductCatalogPage />
      </MemoryRouter>,
    );

    await user.click(await screen.findByRole('button', { name: /clasificación automática/i }));
    await user.click(screen.getByRole('button', { name: /seleccionar todos los filtrados/i }));

    await waitFor(() => {
      expect(screen.getByRole('button', { name: /empezar clasificación \(2\)/i })).toBeInTheDocument();
    });
  });
});