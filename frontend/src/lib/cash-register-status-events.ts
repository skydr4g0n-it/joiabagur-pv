/** Notify layouts/hooks that cash register status may have changed (open, close, adjust). */
export const CASH_REGISTER_STATUS_INVALIDATED = 'jpv:cash-register-status-invalidated';

export type CashRegisterStatusInvalidatedDetail = { pointOfSaleId?: string };

export function notifyCashRegisterStatusInvalidated(pointOfSaleId?: string): void {
  if (typeof window === 'undefined') return;
  window.dispatchEvent(
    new CustomEvent(CASH_REGISTER_STATUS_INVALIDATED, { detail: { pointOfSaleId } }),
  );
}