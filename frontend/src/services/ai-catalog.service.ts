/**
 * @deprecated Legacy LLM catalog enrichment. Use `catalog-classification.service` instead.
 */

import apiClient from './api.service';
import type { EnrichBatchRequest, EnrichBatchResponse } from '@/types/ai-catalog.types';

const ENRICH_BATCH_ENDPOINT = '/ai/catalog/enrich-batch';

export const aiCatalogService = {
  enrichBatch: async (request: EnrichBatchRequest): Promise<EnrichBatchResponse> => {
    const response = await apiClient.post<EnrichBatchResponse>(ENRICH_BATCH_ENDPOINT, request);
    return response.data;
  },
};

export default aiCatalogService;