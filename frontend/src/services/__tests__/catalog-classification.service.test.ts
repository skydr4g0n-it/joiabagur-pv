import { describe, it, expect, vi, beforeEach } from 'vitest';
import apiClient from '../api.service';
import { catalogClassificationService } from '../catalog-classification.service';

vi.mock('../api.service', () => ({
  default: {
    get: vi.fn(),
    post: vi.fn(),
  },
}));

describe('catalogClassificationService', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('calls analyze-batch with product ids', async () => {
    vi.mocked(apiClient.post).mockResolvedValue({
      data: {
        requested: 1,
        analyzed: 1,
        skippedUnchanged: 0,
        skippedConcurrent: 0,
        failed: 0,
        products: [],
      },
    });

    await catalogClassificationService.analyzeBatch({ productIds: ['id-1'] });

    expect(apiClient.post).toHaveBeenCalledWith('/products/catalog-classification/analyze-batch', {
      productIds: ['id-1'],
      force: false,
    });
  });

  it('loads vocabulary from API', async () => {
    vi.mocked(apiClient.get).mockResolvedValue({
      data: { pieceTypes: [], materials: [], stones: [], chainTerms: [], threadTerms: [] },
    });

    await catalogClassificationService.getVocabulary();

    expect(apiClient.get).toHaveBeenCalledWith('/products/catalog-classification/vocabulary');
  });
});