import { describe, expect, it, vi, beforeEach } from 'vitest';
import apiClient from './api.service';
import { inventoryService } from './inventory.service';

vi.mock('./api.service', () => ({
  default: {
    get: vi.fn(),
    post: vi.fn(),
  },
}));

const mockedGet = vi.mocked(apiClient.get);
const mockedPost = vi.mocked(apiClient.post);

describe('inventoryService transfer helpers', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('should request every origin page when loading transferable stock', async () => {
    mockedGet
      .mockResolvedValueOnce({
        data: {
          success: true,
          items: [{ productId: 'a', productSku: 'S1', productName: 'P1', quantity: 3 }],
          totalCount: 2,
          page: 1,
          pageSize: 50,
          totalPages: 1,
        },
      })
      .mockResolvedValueOnce({
        data: {
          success: true,
          items: [{ productId: 'b', productSku: 'S2', productName: 'P2', quantity: 1 }],
          totalCount: 2,
          page: 2,
          pageSize: 50,
          totalPages: 1,
        },
      });

    const items = await inventoryService.getAllTransferSource('pos-1');

    expect(mockedGet).toHaveBeenCalledTimes(2);
    expect(items).toHaveLength(2);
    expect(mockedGet).toHaveBeenNthCalledWith(1, '/inventory/transfer-source', {
      params: { pointOfSaleId: 'pos-1', page: 1, pageSize: 50 },
    });
    expect(mockedGet).toHaveBeenNthCalledWith(2, '/inventory/transfer-source', {
      params: { pointOfSaleId: 'pos-1', page: 2, pageSize: 50 },
    });
  });
});

describe('inventoryService batch adjustment', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('should post the batch adjustment to /inventory/adjustments', async () => {
    mockedPost.mockResolvedValue({
      data: {
        success: true,
        lines: [
          {
            productId: 'p1',
            quantityBefore: 10,
            quantityAfter: 12,
            quantityChange: 2,
          },
        ],
      },
    });

    const request = {
      pointOfSaleId: 'pos-1',
      reason: 'Conteo',
      lines: [{ productId: 'p1', quantityChange: 2 }],
    };

    const result = await inventoryService.adjustStockBatch(request);

    expect(mockedPost).toHaveBeenCalledWith('/inventory/adjustments', request);
    expect(result.success).toBe(true);
    expect(result.lines).toHaveLength(1);
  });
});
