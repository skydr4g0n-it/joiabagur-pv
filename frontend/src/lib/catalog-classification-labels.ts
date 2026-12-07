import type { CatalogClassificationReviewStatus } from '@/types/catalog-classification.types';

const LABELS: Record<CatalogClassificationReviewStatus, string> = {
  Pending: 'Clasificación pendiente',
  Approved: 'Clasificado',
  Rejected: 'Clasificación rechazada',
};

export function catalogClassificationBadgeLabel(
  status: string | null | undefined,
): string | null {
  if (!status) {
    return null;
  }
  return LABELS[status as CatalogClassificationReviewStatus] ?? status;
}

export function catalogClassificationBadgeVariant(
  status: string | null | undefined,
): 'default' | 'secondary' | 'destructive' | 'outline' {
  switch (status) {
    case 'Pending':
      return 'default';
    case 'Approved':
      return 'secondary';
    case 'Rejected':
      return 'destructive';
    default:
      return 'outline';
  }
}