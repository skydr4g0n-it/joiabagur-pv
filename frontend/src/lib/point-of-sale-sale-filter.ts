import type { PointOfSale } from '@/types/point-of-sale.types';

/**
 * Points of sale shown on sale registration and gift-card issuance dropdowns.
 */
export function filterPointsOfSaleForSaleRegistration(
  pointsOfSale: PointOfSale[],
  isAdministrator: boolean,
): PointOfSale[] {
  if (isAdministrator) {
    return pointsOfSale.filter((pos) => pos.isActive && pos.allowAdminSale);
  }
  return pointsOfSale.filter((pos) => pos.isActive);
}
