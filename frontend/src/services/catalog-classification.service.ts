/**
 * Rule-based catalog classification (admin). Replaces legacy AI enrich for catalog metadata.
 */

import apiClient from './api.service';
import type {
  AcceptCatalogClassificationRequest,
  AnalyzeClassificationBatchRequest,
  AnalyzeClassificationBatchResponse,
  CatalogClassificationQueue,
  CatalogVocabulary,
  RecordCatalogClassificationReviewRequest,
} from '@/types/catalog-classification.types';

const BASE = '/products/catalog-classification';

export const catalogClassificationService = {
  getVocabulary: async (): Promise<CatalogVocabulary> => {
    const response = await apiClient.get<CatalogVocabulary>(`${BASE}/vocabulary`);
    return response.data;
  },

  analyzeBatch: async (
    request: AnalyzeClassificationBatchRequest,
  ): Promise<AnalyzeClassificationBatchResponse> => {
    const response = await apiClient.post<AnalyzeClassificationBatchResponse>(
      `${BASE}/analyze-batch`,
      {
        productIds: request.productIds,
        force: request.force ?? false,
      },
    );
    return response.data;
  },

  analyzeProduct: async (
    productId: string,
    force = false,
  ): Promise<AnalyzeClassificationBatchResponse> => {
    const response = await apiClient.post<AnalyzeClassificationBatchResponse>(
      `${BASE}/analyze/${productId}`,
      null,
      { params: { force } },
    );
    return response.data;
  },

  getReviewQueue: async (page = 1, pageSize = 50): Promise<CatalogClassificationQueue> => {
    const response = await apiClient.get<CatalogClassificationQueue>(`${BASE}/review-queue`, {
      params: { page, pageSize },
    });
    return response.data;
  },

  recordReview: async (
    request: RecordCatalogClassificationReviewRequest,
  ): Promise<{ productId: string; reviewStatus: string }> => {
    const response = await apiClient.post(`${BASE}/reviews`, request);
    return response.data;
  },

  acceptReview: async (
    request: AcceptCatalogClassificationRequest,
  ): Promise<{ productId: string }> => {
    const response = await apiClient.post(`${BASE}/reviews/accept`, request);
    return response.data;
  },

  approveAndAccept: async (
    review: RecordCatalogClassificationReviewRequest,
  ): Promise<{ productId: string }> => {
    await catalogClassificationService.recordReview({
      ...review,
      verdict: 'approved',
    });
    return catalogClassificationService.acceptReview({
      productId: review.productId,
      materialIds: review.materialIds ?? [],
      stoneIds: review.stoneIds ?? [],
      chainIds: review.chainIds ?? [],
      threadIds: review.threadIds ?? [],
      arosIds: review.arosIds ?? [],
    });
  },
};

export default catalogClassificationService;