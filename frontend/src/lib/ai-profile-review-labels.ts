import type { AiProfileReviewStatus } from '@/types/ai-catalog.types';

const LABELS: Record<AiProfileReviewStatus, string> = {
  Pending: 'Revisión pendiente',
  Approved: 'Aprobado',
  Rejected: 'Rechazado',
};

export function aiProfileReviewBadgeLabel(
  status: string | null | undefined,
): string | null {
  if (!status) {
    return null;
  }
  return LABELS[status as AiProfileReviewStatus] ?? status;
}

export function aiProfileReviewBadgeVariant(
  status: string | null | undefined,
): 'default' | 'secondary' | 'destructive' | 'outline' {
  switch (status) {
    case 'Pending':
      return 'secondary';
    case 'Approved':
      return 'default';
    case 'Rejected':
      return 'destructive';
    default:
      return 'outline';
  }
}