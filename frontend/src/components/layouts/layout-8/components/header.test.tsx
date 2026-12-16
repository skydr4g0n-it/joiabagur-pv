import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { Header } from './header';
import { ROUTES } from '@/routing/routes';

const mockUseAuth = vi.fn();

vi.mock('@/hooks/use-mobile', () => ({
  useIsMobile: () => true,
}));

vi.mock('@/providers', () => ({
  useAuth: () => mockUseAuth(),
}));

vi.mock('./user-menu', () => ({
  UserMenu: () => <div data-testid="user-menu" />,
}));

function LocationDisplay() {
  const { pathname } = useLocation();
  return <div data-testid="location">{pathname}</div>;
}

function renderHeader(initialRoute = ROUTES.DASHBOARD) {
  return render(
    <MemoryRouter initialEntries={[initialRoute]}>
      <Header />
      <Routes>
        <Route path="*" element={<LocationDisplay />} />
      </Routes>
    </MemoryRouter>,
  );
}

describe('Header mobile navigation', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockUseAuth.mockReturnValue({
      user: { userId: '1', username: 'admin', role: 'Administrator' },
    });
  });

  it('opens the sheet menu and navigates to Catálogo via Productos submenu', async () => {
    const user = userEvent.setup();
    renderHeader();

    await user.click(document.querySelector('[data-slot="sheet-trigger"]') as HTMLElement);

    await user.click(await screen.findByRole('button', { name: /productos/i }));
    await user.click(await screen.findByRole('link', { name: /catálogo/i }));

    await waitFor(() => {
      expect(screen.getByTestId('location')).toHaveTextContent(ROUTES.PRODUCTS.CATALOG);
    });
  });
});