/**
 * Point of sale create/edit page tests
 */

import { describe, it, expect, beforeEach, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { PointOfSaleCreatePage } from './new';
import { PointOfSaleEditPage } from './edit';
import { pointOfSaleService } from '@/services/point-of-sale.service';
import { ROUTES } from '@/routing/routes';

vi.mock('@/services/point-of-sale.service', () => ({
  pointOfSaleService: {
    getPointOfSale: vi.fn(),
    createPointOfSale: vi.fn(),
    updatePointOfSale: vi.fn(),
  },
}));

vi.mock('sonner', () => ({
  toast: {
    success: vi.fn(),
    error: vi.fn(),
  },
}));

const mockPointOfSale = {
  id: '1',
  name: 'Tienda Centro',
  code: 'CENTRO-001',
  address: 'Calle Principal 123, Madrid',
  phone: '+34 600 123 456',
  email: 'centro@test.com',
  isActive: true,
  allowManualPriceEdit: false,
  allowAdminSale: true,
  allowComponentSelection: true,
  allowCashRegister: true,
  createdAt: '2024-01-01T00:00:00Z',
  updatedAt: '2024-01-01T00:00:00Z',
};

function renderEditPage(posId = '1') {
  return render(
    <MemoryRouter initialEntries={[`/points-of-sale/${posId}/edit`]}>
      <Routes>
        <Route path="/points-of-sale/:id/edit" element={<PointOfSaleEditPage />} />
        <Route path={ROUTES.POINTS_OF_SALE.ROOT} element={<div>Lista POS</div>} />
      </Routes>
    </MemoryRouter>
  );
}

describe('Point of sale form pages', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(pointOfSaleService.getPointOfSale).mockResolvedValue(mockPointOfSale);
  });

  it('should show the administrator sale, component selection, and manual price copy when the edit page opens', async () => {
    renderEditPage();

    await waitFor(() => {
      expect(screen.getByText('Disponible para el administrador')).toBeInTheDocument();
    });

    expect(
      screen.getByText(
        /Un administrador puede vender y emitir tarjetas regalo aquí cuando el punto de venta está activo/i
      )
    ).toBeInTheDocument();
    expect(screen.getByText('Elegir el componente al vender')).toBeInTheDocument();
    expect(
      screen.getByText(/En un colgante, una pulsera o unos pendientes se elige el componente/i)
    ).toBeInTheDocument();
    expect(screen.getByText('Precio editable en la venta')).toBeInTheDocument();
    expect(
      screen.getByText(/Quien vende aquí puede escribir un precio distinto del oficial/i)
    ).toBeInTheDocument();
  });

  it('should omit code from update when saving edit', async () => {
    const user = userEvent.setup();
    vi.mocked(pointOfSaleService.updatePointOfSale).mockResolvedValue(mockPointOfSale);

    renderEditPage();

    await waitFor(() => {
      expect(screen.getByLabelText(/^código/i)).toHaveValue('CENTRO-001');
    });
    expect(screen.getByLabelText(/^código/i)).toBeDisabled();

    await user.click(screen.getByRole('button', { name: /actualizar/i }));

    await waitFor(() => {
      expect(pointOfSaleService.updatePointOfSale).toHaveBeenCalledWith(
        '1',
        expect.not.objectContaining({ code: expect.anything() })
      );
    });
  });

  it('should show error and back link for unknown id without save', async () => {
    vi.mocked(pointOfSaleService.getPointOfSale).mockRejectedValueOnce(new Error('Not found'));

    renderEditPage('missing');

    await waitFor(() => {
      expect(screen.getByText(/no se pudo cargar el punto de venta/i)).toBeInTheDocument();
    });
    expect(screen.getByRole('link', { name: /volver a puntos de venta/i })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /actualizar/i })).not.toBeInTheDocument();
  });

  it('should show the cash register copy when the edit page opens', async () => {
    renderEditPage();

    await waitFor(() => {
      expect(screen.getByText('Gestión de caja')).toBeInTheDocument();
    });
    expect(
      screen.getByText(
        /Hay que abrir la caja para vender, emitir o canjear tarjetas y registrar devoluciones/i
      )
    ).toBeInTheDocument();
  });

  it('should default cash register management to off when creating a point of sale', async () => {
    render(
      <MemoryRouter initialEntries={[ROUTES.POINTS_OF_SALE.NEW]}>
        <Routes>
          <Route path={ROUTES.POINTS_OF_SALE.NEW} element={<PointOfSaleCreatePage />} />
        </Routes>
      </MemoryRouter>
    );

    const toggle = await screen.findByRole('switch', { name: /gestión de caja/i });
    expect(toggle).not.toBeChecked();
  });

  it('should omit active switch on create page', async () => {
    render(
      <MemoryRouter initialEntries={[ROUTES.POINTS_OF_SALE.NEW]}>
        <Routes>
          <Route path={ROUTES.POINTS_OF_SALE.NEW} element={<PointOfSaleCreatePage />} />
        </Routes>
      </MemoryRouter>
    );

    expect(screen.queryByText('Punto de Venta Activo')).not.toBeInTheDocument();
    expect(screen.getByLabelText(/^código/i)).not.toBeDisabled();
  });
});