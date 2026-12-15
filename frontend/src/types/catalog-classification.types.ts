export type CatalogClassificationReviewStatus = 'Pending' | 'Approved' | 'Rejected';

export type CatalogClassificationTagOrigin = 'assigned' | 'suggested';

export interface CatalogClassificationComponentTag {
  id: string;
  description: string;
  origin: CatalogClassificationTagOrigin;
}

export interface AnalyzeClassificationBatchRequest {
  productIds: string[];
  force?: boolean;
}

export interface AnalyzeClassificationProductResult {
  productId: string;
  reviewStatus: string | null;
}

export interface AnalyzeClassificationBatchResponse {
  requested: number;
  analyzed: number;
  skippedUnchanged: number;
  skippedConcurrent: number;
  failed: number;
  products: AnalyzeClassificationProductResult[];
}

export interface CatalogPieceTypeOption {
  id: string;
  code: string;
  displayName: string;
  sortOrder: number;
}

export interface CatalogVocabularyTermOption {
  id: string;
  canonicalCode: string;
  displayLabel: string;
  sortOrder: number;
}

export interface CatalogVocabulary {
  pieceTypes: CatalogPieceTypeOption[];
  materials: CatalogVocabularyTermOption[];
  stones: CatalogVocabularyTermOption[];
  chainTerms: CatalogVocabularyTermOption[];
  threadTerms: CatalogVocabularyTermOption[];
}

export interface CatalogClassificationQueueItem {
  draftId: string;
  productId: string;
  sku: string;
  name: string;
  description?: string | null;
  hasDescription: boolean;
  jewelryPieceTypeId?: string | null;
  pieceTypeDisplayName?: string | null;
  materialTags: CatalogClassificationComponentTag[];
  stoneTags: CatalogClassificationComponentTag[];
  chainTags: CatalogClassificationComponentTag[];
  threadTags: CatalogClassificationComponentTag[];
  arosTags: CatalogClassificationComponentTag[];
  proposedSnapshotJson: string;
  reviewStatus: string;
  reviewOrigin: string;
}

export interface CatalogClassificationQueue {
  items: CatalogClassificationQueueItem[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface RecordCatalogClassificationReviewRequest {
  productId: string;
  verdict: 'approved' | 'rejected';
  reviewDurationMs?: number;
  jewelryPieceTypeId?: string | null;
  materialIds?: string[];
  stoneIds?: string[];
  chainIds?: string[];
  threadIds?: string[];
  arosIds?: string[];
}

export interface AcceptCatalogClassificationRequest {
  productId: string;
  materialIds?: string[];
  stoneIds?: string[];
  chainIds?: string[];
  threadIds?: string[];
  arosIds?: string[];
}

export type ProductComponentKindCode = 1 | 2 | 3 | 4 | 5 | 6;

export const PRODUCT_COMPONENT_KIND = {
  Material: 1,
  Piedra: 2,
  Cadena: 3,
  Hilo: 4,
  Otros: 5,
  Aros: 6,
} as const;

export const PRODUCT_COMPONENT_KIND_LABEL: Record<ProductComponentKindCode, string> = {
  1: 'Material',
  2: 'Piedra',
  3: 'Fornitura de colgante',
  4: 'Fornitura de pulsera/tobillera',
  5: 'Otros',
  6: 'Aros',
};