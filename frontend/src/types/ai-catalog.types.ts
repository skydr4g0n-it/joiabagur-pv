/**
 * Catalog AI enrichment (batch) DTOs — mirrors backend EnrichBatch* types.
 */

export type ProfileReviewMode = 'Routed' | 'AutoBulk';

export interface EnrichBatchRequest {
  productIds: string[];
  reviewMode?: ProfileReviewMode;
  force?: boolean;
}

export interface EnrichBatchProfileResult {
  productId: string;
  reviewStatus: string | null;
  fieldsPendingReview: string[];
}

export interface EnrichBatchResponse {
  requested: number;
  enriched: number;
  skippedUnchanged: number;
  skippedConcurrent: number;
  failed: number;
  profiles: EnrichBatchProfileResult[];
}

/** Review status strings returned on catalog list items and enrich results. */
export type AiProfileReviewStatus = 'Pending' | 'Approved' | 'Rejected';