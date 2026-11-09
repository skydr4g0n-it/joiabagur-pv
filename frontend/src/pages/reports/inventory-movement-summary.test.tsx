import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { BrowserRouter } from 'react-router-dom';
import { InventoryMovementSummaryPage } from './inventory-movement-summary';
import { inventoryMovementReportService } from '@/services/inventory-movement-report.service';
import { pointOfSaleService } from '@/services/point-of-sale.service';

vi.mock('@/services/inventory-movement-report.service', () => ({
  inventoryMovementReportService: {
    getReport: vi.fn(),
    exportReport: vi.fn(),
  },
}));

vi.mock('@/services/point-of-sale.service', () => ({
  pointOfSaleService: { getPointsOfSale: vi.fn().mockResolvedValue([]) },
}));

vi.mock('sonner', () => ({ toast: { error: vi.fn(), success: vi.fn() } }));

describe('InventoryMovementSummaryPage transfer detail', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(inventoryMovementReportService.getReport).mockResolvedValue({
      items: [
        {
          id: 'row-1',
          inventoryId: 'inv',
          productId: 'p1',
          productName: 'Anillo',
          productSku: 'JOY-1',
          pointOfSaleId: 'pos',
          pointOfSaleName: 'Centro',
          movementType: 5,
          movementTypeName: 'Transfer',
          quantityChange: -3,
          quantityBefore: 5,
          quantityAfter: 2,
          userId: 'u',
          userName: 'Admin',
          reason: 'Traslado a Destino',
          movementDate: '2025-01-15T10:00:00Z',
          transferId: 'transfer-uuid',
        },
      ],
      totalCount: 1,
      page: 1,
      pageSize: 20,
      totalPages: 1,
    });
  });

  it('should show Traslado when the detail row is a transfer', async () => {
    const user = userEvent.setup();
    render(
      <BrowserRouter>
        <InventoryMovementSummaryPage />
      </BrowserRouter>
    );

    const dateInputs = document.querySelectorAll('input[type="date"]');
    await user.type(dateInputs[0]!, '2025-01-01');
    await user.type(dateInputs[1]!, '2025-01-31');
    await user.click(screen.getAllByRole('combobox')[0]!);
    await user.click(screen.getByText('Detalle'));
    await user.click(screen.getByRole('button', { name: /Buscar/i }));

    await waitFor(() => {
      expect(screen.getAllByText('Traslado').length).toBeGreaterThanOrEqual(1);
      expect(screen.getByText('transfer-uuid')).toBeInTheDocument();
    });
  });
});
