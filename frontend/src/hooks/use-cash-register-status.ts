import { useCallback, useEffect, useState } from 'react';
import { useLocation } from 'react-router-dom';
import { useAuth } from '@/providers/auth-provider';
import {
  CASH_REGISTER_STATUS_INVALIDATED,
  type CashRegisterStatusInvalidatedDetail,
} from '@/lib/cash-register-status-events';
import { cashRegisterService } from '@/services/cash-register.service';
import type { CashRegisterStatus } from '@/types/cash-register.types';

export function useCashRegisterStatus(pointOfSaleId: string | null | undefined, enabled: boolean) {
  const { user } = useAuth();
  const isAdministrator = user?.role === 'Administrator';
  const location = useLocation();
  const [status, setStatus] = useState<CashRegisterStatus | null>(null);
  const [loading, setLoading] = useState(false);

  const refresh = useCallback(async () => {
    if (!enabled || !pointOfSaleId) {
      setStatus(null);
      return;
    }
    setLoading(true);
    try {
      const next = await cashRegisterService.getStatus(pointOfSaleId);
      setStatus(next);
    } catch {
      setStatus(null);
    } finally {
      setLoading(false);
    }
  }, [enabled, pointOfSaleId]);

  useEffect(() => {
    void refresh();
  }, [refresh, location.pathname]);

  useEffect(() => {
    if (!enabled || !pointOfSaleId) return;
    const onInvalidated = (event: Event) => {
      const detail = (event as CustomEvent<CashRegisterStatusInvalidatedDetail>).detail;
      if (detail?.pointOfSaleId && detail.pointOfSaleId !== pointOfSaleId) return;
      void refresh();
    };
    window.addEventListener(CASH_REGISTER_STATUS_INVALIDATED, onInvalidated);
    return () => window.removeEventListener(CASH_REGISTER_STATUS_INVALIDATED, onInvalidated);
  }, [enabled, pointOfSaleId, refresh]);

  const registerBlocksOperations = enabled && status !== null && !status.isOpen;
  /** Operators see banner/inline alerts; admins are still blocked at submit/API only. */
  const showRegisterClosedAlert = registerBlocksOperations && !isAdministrator;

  return {
    status,
    loading,
    refresh,
    registerBlocksOperations,
    showRegisterClosedAlert,
  };
}