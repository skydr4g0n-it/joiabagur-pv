import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import ProductCatalogPage from '../catalog';
import { productService } from '@/services/product.service';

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
};

vi.mock('@/providers/auth-provider', () => ({
  useAuth: () => ({
    user: { role: 'Administrator', id: 'admin-1' },
    isAuthenticated: true,
    isLoading: false,
  }),
}));

const emptyCatalogPage = {
  items: [] as typeof mockProduct[],
  totalCount: 0,
  totalPages: 0,
  currentPage: 1,
  pageSize: 50,
  hasPreviousPage: false,
  hasNextPage: false,
};

describe('ProductCatalogPage unified search', () => {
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
  });

  it('should load products when mounted with q in the URL', async () => {
    render(
      <MemoryRouter initialEntries={['/products/catalog?q=Anillo']}>
        <ProductCatalogPage />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(productService.getCatalog).toHaveBeenCalledWith(
        expect.objectContaining({ query: 'Anillo' }),
      );
    });

    expect(await screen.findByText('Anillo prueba')).toBeInTheDocument();
    expect(screen.queryByText('Cargando...', { selector: 'p' })).not.toBeInTheDocument();
  });

  it('should show pagination when search matches more than one page', async () => {
    vi.mocked(productService.getCatalog).mockResolvedValue({
      items: [mockProduct],
      totalCount: 60,
      totalPages: 2,
      currentPage: 1,
      pageSize: 50,
      hasPreviousPage: false,
      hasNextPage: true,
    });

    render(
      <MemoryRouter initialEntries={['/products/catalog?q=Anillo']}>
        <ProductCatalogPage />
      </MemoryRouter>,
    );

    expect(await screen.findByText('Página 1 de 2')).toBeInTheDocument();
  });

  it('should keep classification filter visible during search', async () => {
    render(
      <MemoryRouter initialEntries={['/products/catalog?q=Anillo']}>
        <ProductCatalogPage />
      </MemoryRouter>,
    );

    await screen.findByText('Anillo prueba');
    expect(screen.getByText('Todas las clasificaciones')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /incluir inactivos/i })).toBeInTheDocument();
  });

  it('should request catalog with query when typing a search term', async () => {
    const user = userEvent.setup({ delay: null });

    render(
      <MemoryRouter initialEntries={['/products/catalog']}>
        <ProductCatalogPage />
      </MemoryRouter>,
    );

    await screen.findByRole('heading', { name: /catálogo de productos/i });

    vi.mocked(productService.getCatalog).mockClear();
    vi.mocked(productService.getCatalog).mockResolvedValue({
      ...emptyCatalogPage,
      items: [mockProduct],
      totalCount: 1,
      totalPages: 1,
    });

    await user.type(screen.getByPlaceholderText(/buscar por sku o nombre/i), 'An');

    await waitFor(
      () => {
        expect(productService.getCatalog).toHaveBeenCalledWith(
          expect.objectContaining({ query: 'An' }),
        );
      },
      { timeout: 2000 },
    );
  });
});