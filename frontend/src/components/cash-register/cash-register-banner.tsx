import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { AlertTriangle } from 'lucide-react';
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert';
import { Button } from '@/components/ui/button';
import { ROUTES } from '@/routing/routes';
import { useAuth } from '@/providers/auth-provider';
import { useCart } from '@/providers/cart-provider';
import { pointOfSaleService } from '@/services/point-of-sale.service';
import { cashRegisterService } from '@/services/cash-register.service';
import type { PointOfSale } from '@/types/point-of-sale.types';
import {
  CASH_REGISTER_STATUS_INVALIDATED,
  type CashRegisterStatusInvalidatedDetail,
} from '@/lib/cash-register-status-events';
import type { CashRegisterStatus } from '@/types/cash-register.types';

function pickBannerTarget(
  points: PointOfSale[],
  cartPosId: string | null
): { pos: PointOfSale; status: CashRegisterStatus | null } | null {
  const cashEnabled = points.filter((p) => p.allowCashRegister);
  if (cashEnabled.length === 0) return null;

  if (cartPosId) {
    const pos = cashEnabled.find((p) => p.id === cartPosId);
    if (pos) return { pos, status: null };
    return null;
  }

  if (cashEnabled.length === 1) {
    return { pos: cashEnabled[0], status: null };
  }

  return null;
}

export function CashRegisterBanner() {
  const { user } = useAuth();
  const isAdministrator = user?.role === 'Administrator';
  const { pointOfSaleId: cartPosId } = useCart();
  const location = useLocation();
  const [pointsOfSale, setPointsOfSale] = useState<PointOfSale[]>([]);
  const [status, setStatus] = useState<CashRegisterStatus | null>(null);
  const [statusTick, setStatusTick] = useState(0);

  useEffect(() => {
    void pointOfSaleService.getPointsOfSale().then(setPointsOfSale).catch(() => setPointsOfSale([]));
  }, []);

  const target = useMemo(
    () => pickBannerTarget(pointsOfSale, cartPosId),
    [pointsOfSale, cartPosId]
  );

  const posId = target?.pos.id;

  const refreshStatus = useCallback(() => {
    setStatusTick((t) => t + 1);
  }, []);

  useEffect(() => {
    const onFocus = () => refreshStatus();
    window.addEventListener('focus', onFocus);
    return () => window.removeEventListener('focus', onFocus);
  }, [refreshStatus]);

  useEffect(() => {
    const onInvalidated = (event: Event) => {
      const detail = (event as CustomEvent<CashRegisterStatusInvalidatedDetail>).detail;
      if (!posId) return;
      if (detail?.pointOfSaleId && detail.pointOfSaleId !== posId) return;
      refreshStatus();
    };
    window.addEventListener(CASH_REGISTER_STATUS_INVALIDATED, onInvalidated);
    return () => window.removeEventListener(CASH_REGISTER_STATUS_INVALIDATED, onInvalidated);
  }, [posId, refreshStatus]);

  useEffect(() => {
    if (!posId || !target?.pos.allowCashRegister) {
      setStatus(null);
      return;
    }
    let cancelled = false;
    void cashRegisterService
      .getStatus(posId)
      .then((next) => {
        if (!cancelled) setStatus(next);
      })
      .catch(() => {
        if (!cancelled) setStatus(null);
      });
    return () => {
      cancelled = true;
    };
  }, [posId, target?.pos.allowCashRegister, location.pathname, statusTick]);

  if (isAdministrator || !target?.pos.allowCashRegister || !status) {
    return null;
  }

  if (status.isOpen && !status.hasLeftoverOpenSession) {
    return null;
  }

  const closed = !status.isOpen;

  return (
    <Alert variant={closed ? 'destructive' : 'default'} className="mb-4">
      <AlertTriangle className="h-4 w-4" />
      <AlertTitle>{closed ? 'Caja cerrada' : 'Sesión de caja abierta'}</AlertTitle>
      <AlertDescription className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
        <span>
          {closed
            ? `Hay que abrir la caja en ${target.pos.name} antes de vender, emitir tarjetas o registrar devoluciones.`
            : `La sesión de caja en ${target.pos.name} sigue abierta. Ciérrala cuando termines.`}
        </span>
        <Button variant="outline" size="sm" asChild>
          <Link to={ROUTES.CASH}>Ir a Caja</Link>
        </Button>
      </AlertDescription>
    </Alert>
  );
}