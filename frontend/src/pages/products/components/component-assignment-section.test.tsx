/**
 * Tests for ComponentAssignmentSection - EP10 HU-EP10-002/003/004/005
 */

import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ComponentAssignmentSection } from './component-assignment-section';
import { componentService } from '@/services/component.service';

vi.mock('@/services/component.service', () => ({
  componentService: {
    getProductComponents: vi.fn(),
    saveProductComponents: vi.fn(),
    searchComponents: vi.fn(),
    getSyncPreview: vi.fn(),
    syncFromMaster: vi.fn(),
    getTemplates: vi.fn(),
    getComponentById: vi.fn(),
    applyTemplate: vi.fn(),
  },
}));

vi.mock('sonner', () => ({
  toast: { success: vi.fn(), error: vi.fn(), info: vi.fn() },
}));

describe('ComponentAssignmentSection', () => {
  const defaultProps = {
    productId: 'prod-1',
    productPrice: 500,
    onTotalsChange: vi.fn(),
    onAssignmentsChange: vi.fn(),
    onAdjustPrice: vi.fn(),
  };

  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(componentService.getProductComponents).mockResolvedValue([]);
    vi.mocked(componentService.getTemplates).mockResolvedValue([]);
  });

  it('should render section title', async () => {
    render(<ComponentAssignmentSection {...defaultProps} />);
    expect(screen.getByText('Componentes')).toBeInTheDocument();
  });

  it('should show empty state when no assignments', async () => {
    render(<ComponentAssignmentSection {...defaultProps} />);
    await waitFor(() => {
      expect(screen.getByText(/No hay componentes asignados/)).toBeInTheDocument();
    });
  });

  it('should render search input', () => {
    render(<ComponentAssignmentSection {...defaultProps} />);
    expect(screen.getByPlaceholderText('Buscar componente para añadir...')).toBeInTheDocument();
  });

  it('should load assignments for existing product', async () => {
    vi.mocked(componentService.getProductComponents).mockResolvedValue([
      { id: '1', componentId: 'c1', componentDescription: 'Oro', quantity: 3, costPrice: 150, salePrice: 200, displayOrder: 0, masterCostPrice: 150, masterSalePrice: 200 },
    ]);

    render(<ComponentAssignmentSection {...defaultProps} />);

    await waitFor(() => {
      expect(screen.getByText('Oro')).toBeInTheDocument();
    });
  });

  it('should calculate totals in real-time', async () => {
    vi.mocked(componentService.getProductComponents).mockResolvedValue([
      { id: '1', componentId: 'c1', componentDescription: 'Oro', quantity: 3, costPrice: 150, salePrice: 200, displayOrder: 0, masterCostPrice: 150, masterSalePrice: 200 },
    ]);

    render(<ComponentAssignmentSection {...defaultProps} />);

    await waitFor(() => {
      expect(defaultProps.onTotalsChange).toHaveBeenCalledWith(450, 600);
    });
  });

  it('should show deviation warning when price differs > 10%', async () => {
    vi.mocked(componentService.getProductComponents).mockResolvedValue([
      { id: '1', componentId: 'c1', componentDescription: 'Oro', quantity: 1, costPrice: 80, salePrice: 100, displayOrder: 0, masterCostPrice: 80, masterSalePrice: 100 },
    ]);

    render(<ComponentAssignmentSection {...{ ...defaultProps, productPrice: 120 }} />);

    await waitFor(() => {
      expect(screen.getByText(/difiere más del 10%/)).toBeInTheDocument();
      expect(screen.getByText('Ajustar a precio sugerido')).toBeInTheDocument();
    });
  });

  it('should NOT show deviation warning when within 10%', async () => {
    vi.mocked(componentService.getProductComponents).mockResolvedValue([
      { id: '1', componentId: 'c1', componentDescription: 'Oro', quantity: 1, costPrice: 80, salePrice: 100, displayOrder: 0, masterCostPrice: 80, masterSalePrice: 100 },
    ]);

    render(<ComponentAssignmentSection {...{ ...defaultProps, productPrice: 108 }} />);

    await waitFor(() => {
      expect(screen.queryByText(/difiere más del 10%/)).not.toBeInTheDocument();
    });
  });

  it('should exclude a chain from the suggested total', async () => {
    vi.mocked(componentService.getProductComponents).mockResolvedValue([
      { id: '1', componentId: 'c1', componentDescription: 'Oro', quantity: 1, costPrice: 40, salePrice: 100, displayOrder: 0, kind: 1, masterCostPrice: 40, masterSalePrice: 100 },
      { id: '2', componentId: 'c2', componentDescription: 'Cadena', quantity: 1, costPrice: 8, salePrice: 80, displayOrder: 1, kind: 3, masterCostPrice: 8, masterSalePrice: 80 },
    ]);

    render(<ComponentAssignmentSection {...defaultProps} />);

    await waitFor(() => {
      expect(defaultProps.onTotalsChange).toHaveBeenCalledWith(40, 100);
    });
  });

  it('should keep a single default aros when earrings have two', async () => {
    const user = userEvent.setup();
    vi.mocked(componentService.getProductComponents).mockResolvedValue([
      { id: '1', componentId: 'a1', componentDescription: 'Aros cortos', quantity: 1, costPrice: 1, salePrice: 10, displayOrder: 0, kind: 6, isDefault: true, masterCostPrice: 1, masterSalePrice: 10 },
      { id: '2', componentId: 'a2', componentDescription: 'Aros largos', quantity: 1, costPrice: 1, salePrice: 12, displayOrder: 1, kind: 6, isDefault: false, masterCostPrice: 1, masterSalePrice: 12 },
    ]);

    render(<ComponentAssignmentSection {...defaultProps} pieceTypeCode="pendientes" />);

    await user.click(await screen.findByRole('checkbox', { name: 'Predeterminado Aros largos' }));

    expect(screen.getByRole('checkbox', { name: 'Predeterminado Aros cortos' })).not.toBeChecked();
    expect(screen.getByRole('checkbox', { name: 'Predeterminado Aros largos' })).toBeChecked();
  });

  it('should search components with debounce', async () => {
    const user = userEvent.setup();
    vi.mocked(componentService.searchComponents).mockResolvedValue([
      { id: 'c2', description: 'Plata', costPrice: 12, salePrice: 22, isActive: true, createdAt: '', updatedAt: '' },
    ]);

    render(<ComponentAssignmentSection {...defaultProps} />);
    const searchInput = screen.getByPlaceholderText('Buscar componente para añadir...');
    await user.type(searchInput, 'Pl');

    await waitFor(() => {
      expect(componentService.searchComponents).toHaveBeenCalledWith('Pl');
    });
  });

  it('should persist isDefault when saving assignments', async () => {
    const user = userEvent.setup();
    vi.mocked(componentService.getProductComponents).mockResolvedValue([
      {
        id: '1',
        componentId: 'a1',
        componentDescription: 'Aros cortos',
        quantity: 1,
        costPrice: 1,
        salePrice: 10,
        displayOrder: 0,
        kind: 6,
        isDefault: false,
        masterCostPrice: 1,
        masterSalePrice: 10,
      },
      {
        id: '2',
        componentId: 'a2',
        componentDescription: 'Aros largos',
        quantity: 1,
        costPrice: 1,
        salePrice: 12,
        displayOrder: 1,
        kind: 6,
        isDefault: false,
        masterCostPrice: 1,
        masterSalePrice: 12,
      },
    ]);
    vi.mocked(componentService.saveProductComponents).mockResolvedValue([]);

    render(<ComponentAssignmentSection {...defaultProps} pieceTypeCode="pendientes" />);

    await user.click(await screen.findByRole('checkbox', { name: 'Predeterminado Aros largos' }));
    await user.click(screen.getByRole('button', { name: 'Guardar componentes' }));

    await waitFor(() => {
      expect(componentService.saveProductComponents).toHaveBeenCalledWith('prod-1', {
        assignments: expect.arrayContaining([
          expect.objectContaining({ componentId: 'a2', isDefault: true }),
          expect.objectContaining({ componentId: 'a1', isDefault: false }),
        ]),
      });
    });
  });

  it('should show sync button when product has components', async () => {
    vi.mocked(componentService.getProductComponents).mockResolvedValue([
      { id: '1', componentId: 'c1', componentDescription: 'Oro', quantity: 1, costPrice: 150, salePrice: 200, displayOrder: 0, masterCostPrice: 150, masterSalePrice: 200 },
    ]);

    render(<ComponentAssignmentSection {...defaultProps} />);

    await waitFor(() => {
      expect(screen.getByText('Aplicar precios del maestro')).toBeInTheDocument();
    });
  });
});
