import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { SidebarMenu } from './sidebar-menu';
import { ROUTES } from '@/routing/routes';

const mockUseIsMobile = vi.fn();
const mockUseAuth = vi.fn();

vi.mock('@/hooks/use-mobile', () => ({
  useIsMobile: () => mockUseIsMobile(),
}));

vi.mock('@/providers', () => ({
  useAuth: () => mockUseAuth(),
}));

function LocationDisplay() {
  const { pathname } = useLocation();
  return <div data-testid="location">{pathname}</div>;
}

function renderMenu(initialRoute = ROUTES.DASHBOARD) {
  return render(
    <MemoryRouter initialEntries={[initialRoute]}>
      <SidebarMenu />
      <Routes>
        <Route path="*" element={<LocationDisplay />} />
      </Routes>
    </MemoryRouter>,
  );
}

function adminAuth() {
  mockUseAuth.mockReturnValue({
    user: {
      userId: '1',
      username: 'admin',
      role: 'Administrator',
    },
  });
}

describe('SidebarMenu', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    adminAuth();
  });

  describe('mobile (accordion)', () => {
    beforeEach(() => {
      mockUseIsMobile.mockReturnValue(true);
    });

    it('expands Productos and shows Catálogo as a navigable link', async () => {
      const user = userEvent.setup();
      renderMenu();

      const productosTrigger = screen.getByRole('button', { name: /productos/i });
      await user.click(productosTrigger);

      const catalogLink = await screen.findByRole('link', { name: /catálogo/i });
      expect(catalogLink).toHaveAttribute('href', ROUTES.PRODUCTS.CATALOG);
    });

    it('navigates to Catálogo when the submenu link is clicked', async () => {
      const user = userEvent.setup();
      renderMenu();

      await user.click(screen.getByRole('button', { name: /productos/i }));
      await user.click(await screen.findByRole('link', { name: /catálogo/i }));

      await waitFor(() => {
        expect(screen.getByTestId('location')).toHaveTextContent(ROUTES.PRODUCTS.CATALOG);
      });
    });

    it('expands Configuración and shows nested admin links', async () => {
      const user = userEvent.setup();
      renderMenu();

      await user.click(screen.getByRole('button', { name: /configuración/i }));

      expect(await screen.findByRole('link', { name: /puntos de venta/i })).toHaveAttribute(
        'href',
        ROUTES.POINTS_OF_SALE.ROOT,
      );
    });

    it('renders top-level links without a submenu for leaf items', () => {
      renderMenu();

      expect(screen.getByRole('link', { name: /dashboard/i })).toHaveAttribute(
        'href',
        ROUTES.DASHBOARD,
      );
      expect(screen.getByRole('link', { name: /inventario/i })).toHaveAttribute(
        'href',
        ROUTES.INVENTORY.ROOT,
      );
    });
  });

  describe('desktop (icon flyout)', () => {
    beforeEach(() => {
      mockUseIsMobile.mockReturnValue(false);
    });

    it('opens the Productos flyout and exposes Catálogo', async () => {
      const user = userEvent.setup();
      renderMenu();

      await user.click(screen.getByRole('button', { name: /productos/i }));

      const catalogItem = await screen.findByRole('menuitem', { name: /catálogo/i });
      expect(catalogItem).toHaveAttribute('href', ROUTES.PRODUCTS.CATALOG);
    });

    it('navigates when selecting Catálogo from the flyout', async () => {
      const user = userEvent.setup();
      renderMenu();

      await user.click(screen.getByRole('button', { name: /productos/i }));
      await user.click(await screen.findByRole('menuitem', { name: /catálogo/i }));

      await waitFor(() => {
        expect(screen.getByTestId('location')).toHaveTextContent(ROUTES.PRODUCTS.CATALOG);
      });
    });
  });

  describe('operator role', () => {
    beforeEach(() => {
      mockUseAuth.mockReturnValue({
        user: {
          userId: '2',
          username: 'operator',
          role: 'Operator',
        },
      });
    });

    it('on mobile shows Productos as a direct link to the catalog', () => {
      mockUseIsMobile.mockReturnValue(true);
      renderMenu();

      const link = screen.getByRole('link', { name: /productos/i });
      expect(link).toHaveAttribute('href', ROUTES.PRODUCTS.CATALOG);
      expect(screen.queryByRole('button', { name: /productos/i })).not.toBeInTheDocument();
    });

    it('on desktop shows Productos as a direct icon link to the catalog', () => {
      mockUseIsMobile.mockReturnValue(false);
      renderMenu();

      const link = screen.getByRole('link', { name: /productos/i });
      expect(link).toHaveAttribute('href', ROUTES.PRODUCTS.CATALOG);
    });
  });
});