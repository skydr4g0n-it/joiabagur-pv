/**
 * Cash register page — open, adjust, close, history
 */

import { useCallback, useEffect, useMemo, useState } from 'react';
import { ChevronLeft, ChevronRight, Loader2, Vault } from 'lucide-react';
import { toast } from 'sonner';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog';
import { Textarea } from '@/components/ui/textarea';
import { Alert, AlertDescription } from '@/components/ui/alert';
import { RadioGroup, RadioGroupItem } from '@/components/ui/radio-group';
import { notifyCashRegisterStatusInvalidated } from '@/lib/cash-register-status-events';
import { formatCurrency } from '@/lib/format-currency';
import { cn } from '@/lib/utils';
import {
  type CountResolutionMode,
  parseCountAmount,
  validateCountSubmit,
} from '@/pages/cash/cash-count-resolution';
import {
  formatDiscrepancyDifference,
  resolveCashMovementDiscrepancy,
} from '@/pages/cash/cash-movement-discrepancy';
import { pointOfSaleService } from '@/services/point-of-sale.service';
import {
  cashRegisterService,
  getCashRegisterDiscrepancy,
} from '@/services/cash-register.service';
import type { PointOfSale } from '@/types/point-of-sale.types';
import {
  CashMovementType,
  type CashMovement,
  type CashRegisterStatus,
} from '@/types/cash-register.types';

const HISTORY_PAGE_SIZE = 20;

function movementLabel(type: CashMovementType): string {
  switch (type) {
    case CashMovementType.Opening:
      return 'Apertura';
    case CashMovementType.CashIn:
      return 'Entrada';
    case CashMovementType.CashOut:
      return 'Salida';
    case CashMovementType.Closing:
      return 'Cierre';
    default:
      return 'Movimiento';
  }
}

function parseAmount(value: string): number {
  return parseCountAmount(value);
}

function resetCountDialogState() {
  return {
    countedAmount: '',
    comment: '',
    resolution: 'favorableRecount' as CountResolutionMode,
    discrepancyContext: null as { expected: number; counted?: number } | null,
    formError: '',
  };
}

export function CashRegisterPage() {
  const [pointsOfSale, setPointsOfSale] = useState<PointOfSale[]>([]);
  const [selectedPosId, setSelectedPosId] = useState('');
  const [status, setStatus] = useState<CashRegisterStatus | null>(null);
  const [movements, setMovements] = useState<CashMovement[]>([]);
  const [historyPage, setHistoryPage] = useState(1);
  const [historyTotalPages, setHistoryTotalPages] = useState(1);
  const [historyTotalCount, setHistoryTotalCount] = useState(0);
  const [movementFrom, setMovementFrom] = useState('');
  const [movementTo, setMovementTo] = useState('');
  const [historyLoading, setHistoryLoading] = useState(false);
  const [loading, setLoading] = useState(true);

  const [countDialog, setCountDialog] = useState<'open' | 'close' | null>(null);
  const [countedAmount, setCountedAmount] = useState('');
  const [comment, setComment] = useState('');
  const [resolution, setResolution] = useState<CountResolutionMode>('favorableRecount');
  const [discrepancyContext, setDiscrepancyContext] = useState<{
    expected: number;
    counted?: number;
  } | null>(null);
  const [formError, setFormError] = useState('');
  const [adjustAmount, setAdjustAmount] = useState('');
  const [adjustReason, setAdjustReason] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const cashPoints = useMemo(
    () => pointsOfSale.filter((p) => p.allowCashRegister && p.isActive),
    [pointsOfSale]
  );

  const referenceExpected = useMemo(() => {
    if (!status || !countDialog) return null;
    if (countDialog === 'close' && status.isOpen && status.expectedCash != null) {
      return status.expectedCash;
    }
    if (countDialog === 'open' && !status.isOpen && status.lastCloseAmount != null) {
      return status.lastCloseAmount;
    }
    return null;
  }, [status, countDialog]);

  const effectiveExpected = discrepancyContext?.expected ?? referenceExpected;
  const showResolutionChoice = effectiveExpected != null;

  const applyCountDialogReset = () => {
    const reset = resetCountDialogState();
    setCountedAmount(reset.countedAmount);
    setComment(reset.comment);
    setResolution(reset.resolution);
    setDiscrepancyContext(reset.discrepancyContext);
    setFormError(reset.formError);
  };

  const loadMovements = useCallback(
    async (posId: string, page: number) => {
      setHistoryLoading(true);
      try {
        const history = await cashRegisterService.getMovements(
          posId,
          page,
          HISTORY_PAGE_SIZE,
          {
            from: movementFrom || undefined,
            to: movementTo || undefined,
          },
        );
        setMovements(history.items);
        setHistoryPage(history.page);
        setHistoryTotalPages(history.totalPages);
        setHistoryTotalCount(history.totalCount);
      } finally {
        setHistoryLoading(false);
      }
    },
    [movementFrom, movementTo],
  );

  const loadStatus = useCallback(async (posId: string) => {
    const nextStatus = await cashRegisterService.getStatus(posId);
    setStatus(nextStatus);
  }, []);

  const refreshAfterMutation = useCallback(
    async (posId: string, movementsPage = historyPage) => {
      await loadStatus(posId);
      notifyCashRegisterStatusInvalidated(posId);
      await loadMovements(posId, movementsPage);
    },
    [historyPage, loadMovements, loadStatus],
  );

  useEffect(() => {
    void (async () => {
      setLoading(true);
      try {
        const list = await pointOfSaleService.getPointsOfSale();
        setPointsOfSale(list);
        const enabled = list.filter((p) => p.allowCashRegister && p.isActive);
        if (enabled.length > 0) {
          setSelectedPosId(enabled[0].id);
        }
      } catch {
        toast.error('No se pudieron cargar los puntos de venta');
      } finally {
        setLoading(false);
      }
    })();
  }, []);

  useEffect(() => {
    if (!selectedPosId) return;
    setHistoryPage(1);
    void loadStatus(selectedPosId).catch(() => {
      toast.error('No se pudo cargar el estado de la caja');
    });
  }, [selectedPosId, loadStatus]);

  useEffect(() => {
    if (!selectedPosId) return;
    void loadMovements(selectedPosId, historyPage).catch(() => {
      toast.error('No se pudo cargar el historial');
    });
  }, [selectedPosId, historyPage, loadMovements]);

  const handleCountSubmit = async () => {
    if (!selectedPosId || !countDialog) return;
    const amount = parseAmount(countedAmount);
    if (Number.isNaN(amount) || amount < 0) {
      setFormError('Introduce un importe válido.');
      return;
    }

    const validation = validateCountSubmit(
      {
        amount,
        expectedReference: effectiveExpected,
        resolution,
        comment,
        hasResolutionChoice: showResolutionChoice,
      },
      formatCurrency,
    );

    if (!validation.ok) {
      setFormError(validation.formError);
      return;
    }

    setFormError('');
    setSubmitting(true);
    try {
      const request = {
        countedAmount: amount,
        comment: validation.comment,
        confirmDiscrepancy: validation.confirmDiscrepancy,
      };
      const next =
        countDialog === 'open'
          ? await cashRegisterService.open(selectedPosId, request)
          : await cashRegisterService.close(selectedPosId, request);
      setCountDialog(null);
      applyCountDialogReset();
      setHistoryPage(1);
      await refreshAfterMutation(selectedPosId, 1);
      toast.success(countDialog === 'open' ? 'Caja abierta' : 'Caja cerrada');
    } catch (error) {
      const discrepancy = getCashRegisterDiscrepancy(error);
      if (discrepancy) {
        setDiscrepancyContext({
          expected: discrepancy.expectedAmount,
          counted: discrepancy.countedAmount,
        });
        setResolution('confirmDiscrepancy');
        setFormError(
          `El conteo (${formatCurrency(discrepancy.countedAmount)}) no coincide con lo esperado (${formatCurrency(discrepancy.expectedAmount)}). Elija cómo continuar.`
        );
      } else {
        const err = error as { message?: string };
        setFormError(err.message || 'Error al guardar');
      }
    } finally {
      setSubmitting(false);
    }
  };

  const handleAdjust = async () => {
    if (!selectedPosId) return;
    const amount = parseAmount(adjustAmount);
    if (Number.isNaN(amount) || amount === 0) {
      toast.error('Introduce un importe distinto de cero');
      return;
    }
    if (!adjustReason.trim()) {
      toast.error('Indica un motivo para el ajuste');
      return;
    }
    setSubmitting(true);
    try {
      await cashRegisterService.adjust(selectedPosId, {
        amount,
        reason: adjustReason.trim(),
      });
      setAdjustAmount('');
      setAdjustReason('');
      await refreshAfterMutation(selectedPosId);
      toast.success('Ajuste registrado');
    } catch (error) {
      const err = error as { response?: { data?: { error?: string } }; message?: string };
      toast.error(err.response?.data?.error || err.message || 'No se pudo registrar el ajuste');
    } finally {
      setSubmitting(false);
    }
  };

  if (loading) {
    return (
      <div className="flex justify-center py-16">
        <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <PageHeader />

      <Card>
        <CardHeader>
          <CardTitle>Punto de venta</CardTitle>
          <CardDescription>Solo puntos de venta con gestión de caja activada</CardDescription>
        </CardHeader>
        <CardContent className="space-y-4">
          {cashPoints.length === 0 ? (
            <p className="text-muted-foreground">No hay puntos de venta con gestión de caja.</p>
          ) : (
            <>
              <Select value={selectedPosId} onValueChange={setSelectedPosId}>
                <SelectTrigger>
                  <SelectValue placeholder="Selecciona un punto de venta" />
                </SelectTrigger>
                <SelectContent>
                  {cashPoints.map((pos) => (
                    <SelectItem key={pos.id} value={pos.id}>
                      {pos.name} ({pos.code})
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>

              {status && (
                <div
                  className={cn(
                    'rounded-xl border-2 p-5 space-y-3',
                    status.isOpen
                      ? 'border-emerald-500/40 bg-emerald-50/80 dark:bg-emerald-950/25'
                      : 'border-muted-foreground/25 bg-muted/40',
                  )}
                  data-testid="cash-register-status"
                >
                  <div className="flex flex-wrap items-center gap-3">
                    <div
                      className={cn(
                        'flex h-11 w-11 items-center justify-center rounded-full',
                        status.isOpen
                          ? 'bg-emerald-600 text-white'
                          : 'bg-muted-foreground/20 text-muted-foreground',
                      )}
                    >
                      <Vault className="h-5 w-5" aria-hidden />
                    </div>
                    <div className="min-w-0">
                      <Badge variant={status.isOpen ? 'success' : 'secondary'} size="lg">
                        {status.isOpen ? 'Caja abierta' : 'Caja cerrada'}
                      </Badge>
                      <p className="mt-1 text-sm text-muted-foreground">
                        {status.isOpen ? 'Efectivo esperado en caja' : 'Último cierre registrado'}
                      </p>
                    </div>
                  </div>
                  <p className="text-3xl font-bold tracking-tight" data-testid="current-cash">
                    {formatCurrency(
                      status.isOpen && status.expectedCash != null
                        ? status.expectedCash
                        : status.currentCash,
                    )}
                  </p>
                  {status.hasLeftoverOpenSession && status.isOpen && (
                    <p className="text-sm font-medium text-amber-800 dark:text-amber-200">
                      Hay una sesión abierta de un día anterior. Ciérrala antes de abrir de nuevo.
                    </p>
                  )}
                </div>
              )}

              <div className="flex flex-wrap gap-2">
                <Button
                  type="button"
                  disabled={!status || status.isOpen || submitting}
                  onClick={() => {
                    applyCountDialogReset();
                    setCountDialog('open');
                  }}
                >
                  Abrir caja
                </Button>
                <Button
                  type="button"
                  variant="secondary"
                  disabled={!status?.isOpen || submitting}
                  onClick={() => {
                    applyCountDialogReset();
                    setCountDialog('close');
                    setCountedAmount(status?.expectedCash?.toString() ?? '');
                  }}
                >
                  Cerrar caja
                </Button>
              </div>

              {status?.isOpen && (
                <Card className="border-dashed bg-muted/30 shadow-none">
                  <CardHeader className="pb-3">
                    <CardTitle className="text-base">Ajuste de efectivo</CardTitle>
                    <CardDescription>
                      Entrada o salida manual con motivo (no sustituye abrir o cerrar caja).
                    </CardDescription>
                  </CardHeader>
                  <CardContent className="grid gap-3 md:grid-cols-2">
                    <div className="space-y-2">
                      <Label htmlFor="adjust-amount">Importe (+ entrada, − salida)</Label>
                      <Input
                        id="adjust-amount"
                        inputMode="decimal"
                        value={adjustAmount}
                        onChange={(e) => setAdjustAmount(e.target.value)}
                      />
                    </div>
                    <div className="space-y-2">
                      <Label htmlFor="adjust-reason">Motivo</Label>
                      <Input
                        id="adjust-reason"
                        value={adjustReason}
                        onChange={(e) => setAdjustReason(e.target.value)}
                      />
                    </div>
                    <div className="md:col-span-2">
                      <Button type="button" disabled={submitting} onClick={() => void handleAdjust()}>
                        Registrar ajuste
                      </Button>
                    </div>
                  </CardContent>
                </Card>
              )}
            </>
          )}
        </CardContent>
      </Card>

      {selectedPosId && (
        <Card>
          <CardHeader>
            <CardTitle>Historial</CardTitle>
            <CardDescription>
              Aperturas, ajustes y cierres (página de {HISTORY_PAGE_SIZE} movimientos)
            </CardDescription>
          </CardHeader>
          <CardContent className="space-y-4">
            <div className="flex flex-wrap items-end gap-3">
              <div className="space-y-1">
                <Label htmlFor="movement-from">Desde</Label>
                <Input
                  id="movement-from"
                  type="date"
                  value={movementFrom}
                  onChange={(e) => {
                    setMovementFrom(e.target.value);
                    setHistoryPage(1);
                  }}
                  className="w-[10.5rem]"
                />
              </div>
              <div className="space-y-1">
                <Label htmlFor="movement-to">Hasta</Label>
                <Input
                  id="movement-to"
                  type="date"
                  value={movementTo}
                  onChange={(e) => {
                    setMovementTo(e.target.value);
                    setHistoryPage(1);
                  }}
                  className="w-[10.5rem]"
                />
              </div>
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={!movementFrom && !movementTo}
                onClick={() => {
                  setMovementFrom('');
                  setMovementTo('');
                  setHistoryPage(1);
                }}
              >
                Quitar filtro
              </Button>
              <p className="text-sm text-muted-foreground ms-auto">
                {historyTotalCount} movimiento{historyTotalCount === 1 ? '' : 's'}
              </p>
            </div>
            {historyLoading && (
              <div className="flex justify-center py-6">
                <Loader2 className="h-6 w-6 animate-spin text-muted-foreground" />
              </div>
            )}
            <Table className={historyLoading ? 'opacity-50' : undefined}>
              <TableHeader>
                <TableRow>
                  <TableHead>Fecha</TableHead>
                  <TableHead>Tipo</TableHead>
                  <TableHead>Usuario</TableHead>
                  <TableHead className="text-right">Importe</TableHead>
                  <TableHead className="text-right">Descuadre</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {movements.map((m) => {
                  const discrepancy = resolveCashMovementDiscrepancy(m);
                  return (
                  <TableRow
                    key={m.id}
                    className={cn(m.hasDiscrepancy && 'bg-amber-50 dark:bg-amber-950/30')}
                    data-discrepancy={m.hasDiscrepancy ? 'true' : undefined}
                  >
                    <TableCell>{new Date(m.movementDate).toLocaleString('es-ES')}</TableCell>
                    <TableCell>
                      {movementLabel(m.movementType)}
                      {m.discrepancyComment && (
                        <p className="text-xs text-amber-800 dark:text-amber-200 mt-1">
                          {m.discrepancyComment}
                        </p>
                      )}
                    </TableCell>
                    <TableCell>{m.userName}</TableCell>
                    <TableCell className="text-right">{formatCurrency(m.amount)}</TableCell>
                    <TableCell className="text-right">
                      {discrepancy ? (
                        <span
                          className="text-sm font-medium text-amber-900 dark:text-amber-100"
                          data-testid="discrepancy-difference"
                          title={`Esperado ${formatCurrency(discrepancy.expectedAmount)}, contado ${formatCurrency(discrepancy.countedAmount)}`}
                        >
                          {formatDiscrepancyDifference(discrepancy.difference)}
                        </span>
                      ) : (
                        <span className="text-muted-foreground">—</span>
                      )}
                    </TableCell>
                  </TableRow>
                  );
                })}
              </TableBody>
            </Table>
            {historyTotalPages > 1 && (
              <div className="flex flex-wrap items-center justify-between gap-2 pt-2">
                <p className="text-sm text-muted-foreground">
                  Página {historyPage} de {historyTotalPages}
                </p>
                <div className="flex gap-2">
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    disabled={historyPage <= 1 || historyLoading}
                    onClick={() => setHistoryPage((p) => Math.max(1, p - 1))}
                  >
                    <ChevronLeft className="h-4 w-4" />
                    Anterior
                  </Button>
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    disabled={historyPage >= historyTotalPages || historyLoading}
                    onClick={() => setHistoryPage((p) => Math.min(historyTotalPages, p + 1))}
                  >
                    Siguiente
                    <ChevronRight className="h-4 w-4" />
                  </Button>
                </div>
              </div>
            )}
          </CardContent>
        </Card>
      )}

      <Dialog
        open={countDialog !== null}
        onOpenChange={(open) => {
          if (!open) {
            setCountDialog(null);
            applyCountDialogReset();
          }
        }}
      >
        <DialogContent>
          <DialogHeader>
            <DialogTitle>{countDialog === 'open' ? 'Abrir caja' : 'Cerrar caja'}</DialogTitle>
          </DialogHeader>
          <div className="space-y-3">
            {showResolutionChoice && effectiveExpected != null && (
              <p className="text-sm text-muted-foreground">
                Importe esperado:{' '}
                <span className="font-medium text-foreground">
                  {formatCurrency(effectiveExpected)}
                </span>
              </p>
            )}

            {showResolutionChoice && (
              <RadioGroup
                value={resolution}
                onValueChange={(value) => {
                  setResolution(value as CountResolutionMode);
                  setFormError('');
                }}
                className="gap-3"
              >
                <div className="flex items-start gap-2">
                  <RadioGroupItem value="favorableRecount" id="resolution-favorable" />
                  <Label htmlFor="resolution-favorable" className="font-normal leading-snug">
                    Recuento favorable: el efectivo contado coincide con lo esperado (sin comentario).
                  </Label>
                </div>
                <div className="flex items-start gap-2">
                  <RadioGroupItem value="confirmDiscrepancy" id="resolution-discrepancy" />
                  <Label htmlFor="resolution-discrepancy" className="font-normal leading-snug">
                    Confirmar descuadre: el conteo difiere y debe indicar un comentario.
                  </Label>
                </div>
              </RadioGroup>
            )}

            {formError && (
              <Alert variant="destructive" data-testid="count-form-error">
                <AlertDescription>{formError}</AlertDescription>
              </Alert>
            )}

            <div className="space-y-2">
              <Label htmlFor="counted-amount">Importe contado</Label>
              <Input
                id="counted-amount"
                inputMode="decimal"
                value={countedAmount}
                onChange={(e) => {
                  setCountedAmount(e.target.value);
                  setFormError('');
                }}
              />
            </div>
            {showResolutionChoice && resolution === 'confirmDiscrepancy' && (
              <div className="space-y-2">
                <Label htmlFor="discrepancy-comment">Comentario del descuadre</Label>
                <Textarea
                  id="discrepancy-comment"
                  value={comment}
                  onChange={(e) => {
                    setComment(e.target.value);
                    setFormError('');
                  }}
                />
              </div>
            )}
          </div>
          <DialogFooter>
            <Button type="button" variant="outline" onClick={() => setCountDialog(null)} disabled={submitting}>
              Cancelar
            </Button>
            <Button type="button" disabled={submitting} onClick={() => void handleCountSubmit()}>
              {submitting ? 'Guardando…' : 'Confirmar'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}

function PageHeader() {
  return (
    <div>
      <h1 className="text-2xl font-bold tracking-tight">Caja</h1>
      <p className="text-muted-foreground">Apertura, ajustes, cierre e historial del efectivo</p>
    </div>
  );
}

export default CashRegisterPage;