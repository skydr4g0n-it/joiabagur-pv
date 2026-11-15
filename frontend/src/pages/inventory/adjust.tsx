/**
 * Batch stock adjustment by point of sale (administrator).
 */
import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { ArrowLeft, Loader2, PenLine } from 'lucide-react';
import { toast } from 'sonner';

import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog';
import { Skeleton } from '@/components/ui/skeleton';

import { inventoryService } from '@/services/inventory.service';
import { pointOfSaleService } from '@/services/point-of-sale.service';
import { PointOfSale } from '@/types/point-of-sale.types';
import { Inventory } from '@/types/inventory.types';
import { ROUTES } from '@/routing/routes';

export function InventoryAdjustPage() {
  const navigate = useNavigate();
  const [pointsOfSale, setPointsOfSale] = useState<PointOfSale[]>([]);
  const [selectedPosId, setSelectedPosId] = useState('');
  const [stockItems, setStockItems] = useState<Inventory[]>([]);
  const [deltas, setDeltas] = useState<Record<string, number>>({});
  const [filter, setFilter] = useState('');
  const [reason, setReason] = useState('');
  const [loadingPos, setLoadingPos] = useState(true);
  const [loadingStock, setLoadingStock] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [showConfirm, setShowConfirm] = useState(false);

  useEffect(() => {
    const load = async () => {
      try {
        const pos = await pointOfSaleService.getPointsOfSale(false);
        setPointsOfSale(pos);
      } catch {
        toast.error('Error al cargar los puntos de venta');
      } finally {
        setLoadingPos(false);
      }
    };
    load();
  }, []);

  const loadStock = useCallback(async () => {
    if (!selectedPosId) return;
    setLoadingStock(true);
    setStockItems([]);
    setDeltas({});
    try {
      const result = await inventoryService.getAllStock(selectedPosId, 50);
      setStockItems(result.items);
      const initial: Record<string, number> = {};
      result.items.forEach((item) => {
        initial[item.productId] = 0;
      });
      setDeltas(initial);
    } catch {
      toast.error('Error al cargar el stock del punto de venta');
    } finally {
      setLoadingStock(false);
    }
  }, [selectedPosId]);

  useEffect(() => {
    if (selectedPosId) {
      setFilter('');
      setReason('');
      loadStock();
    } else {
      setStockItems([]);
      setDeltas({});
      setFilter('');
      setReason('');
    }
  }, [selectedPosId, loadStock]);

  const filteredItems = useMemo(() => {
    const q = filter.trim().toLowerCase();
    if (!q) return stockItems;
    return stockItems.filter(
      (item) =>
        item.productName.toLowerCase().includes(q) ||
        item.productSku.toLowerCase().includes(q)
    );
  }, [stockItems, filter]);

  const linesToSubmit = useMemo(
    () =>
      stockItems
        .filter((item) => (deltas[item.productId] ?? 0) !== 0)
        .map((item) => ({
          productId: item.productId,
          quantityChange: deltas[item.productId] ?? 0,
        })),
    [stockItems, deltas]
  );

  const summary = useMemo(() => {
    const productCount = linesToSubmit.length;
    const deltaSum = linesToSubmit.reduce((sum, line) => sum + line.quantityChange, 0);
    return { productCount, deltaSum };
  }, [linesToSubmit]);

  const hasNegativeResult = useMemo(
    () =>
      stockItems.some((item) => {
        const delta = deltas[item.productId] ?? 0;
        return item.quantity + delta < 0;
      }),
    [stockItems, deltas]
  );

  const tableReady = !loadingStock && Boolean(selectedPosId);

  const setDelta = (productId: string, value: number) => {
    const parsed = Number.isFinite(value) ? Math.trunc(value) : 0;
    setDeltas((prev) => ({ ...prev, [productId]: parsed }));
  };

  const clearAllDeltas = () => {
    const next: Record<string, number> = {};
    stockItems.forEach((item) => {
      next[item.productId] = 0;
    });
    setDeltas(next);
  };

  const trimmedReason = reason.trim();

  const canOpenConfirm =
    tableReady &&
    linesToSubmit.length > 0 &&
    trimmedReason.length > 0 &&
    trimmedReason.length <= 500 &&
    !hasNegativeResult;

  const handleOpenConfirm = () => {
    if (!canOpenConfirm) return;
    setShowConfirm(true);
  };

  const handleConfirmAdjustment = async () => {
    if (!selectedPosId || linesToSubmit.length === 0) return;
    setSubmitting(true);
    try {
      const result = await inventoryService.adjustStockBatch({
        pointOfSaleId: selectedPosId,
        reason: trimmedReason,
        lines: linesToSubmit,
      });
      if (!result.success) {
        toast.error(result.errorMessage ?? 'No se pudo aplicar el ajuste');
        await loadStock();
        return;
      }
      toast.success('Ajuste aplicado correctamente');
      setShowConfirm(false);
      navigate(ROUTES.INVENTORY.STOCK);
    } catch (error: unknown) {
      const message =
        (error as { response?: { data?: { error?: string } } })?.response?.data?.error ??
        'Error al aplicar el ajuste';
      toast.error(message);
      await loadStock();
    } finally {
      setSubmitting(false);
    }
  };

  if (loadingPos) {
    return (
      <div className="space-y-6">
        <Skeleton className="h-8 w-48" />
        <Skeleton className="h-64 w-full" />
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <Button variant="ghost" size="sm" asChild>
          <Link to={ROUTES.INVENTORY.STOCK}>
            <ArrowLeft className="mr-2 h-4 w-4" />
            Volver al stock
          </Link>
        </Button>
        <div>
          <h1 className="text-2xl font-bold tracking-tight">Ajustar Stock</h1>
          <p className="text-muted-foreground">
            Corrija cantidades de todos los productos asignados en un punto de venta
          </p>
        </div>
      </div>

      <Card>
        <CardHeader>
          <CardTitle className="flex items-center gap-2 text-lg">
            <PenLine className="h-5 w-5" />
            Punto de venta
          </CardTitle>
        </CardHeader>
        <CardContent>
          <Label className="sr-only">Punto de venta</Label>
          <Select value={selectedPosId} onValueChange={setSelectedPosId}>
            <SelectTrigger className="max-w-sm">
              <SelectValue placeholder="Seleccione un punto de venta" />
            </SelectTrigger>
            <SelectContent>
              {pointsOfSale.map((pos) => (
                <SelectItem key={pos.id} value={pos.id}>
                  {pos.name} ({pos.code})
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </CardContent>
      </Card>

      {selectedPosId && (
        <>
          <Card>
            <CardHeader>
              <CardTitle className="text-lg">Motivo del ajuste</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              <Textarea
                value={reason}
                onChange={(e) => setReason(e.target.value)}
                placeholder="Motivo compartido para todas las líneas (máximo 500 caracteres)"
                maxLength={500}
                rows={3}
                disabled={!tableReady}
              />
              <p className="text-sm text-muted-foreground">{reason.length}/500 caracteres</p>
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle className="text-lg">Productos asignados</CardTitle>
              <CardDescription>
                {loadingStock
                  ? 'Cargando todo el stock del punto de venta...'
                  : `${stockItems.length} productos cargados`}
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="flex flex-wrap gap-2">
                <Input
                  placeholder="Filtrar por nombre o SKU"
                  value={filter}
                  onChange={(e) => setFilter(e.target.value)}
                  disabled={!tableReady}
                  className="max-w-sm"
                />
                <Button
                  type="button"
                  variant="outline"
                  onClick={clearAllDeltas}
                  disabled={!tableReady}
                >
                  Poner a cero
                </Button>
                <Button
                  type="button"
                  onClick={handleOpenConfirm}
                  disabled={!canOpenConfirm || submitting}
                >
                  Aplicar ajuste
                </Button>
              </div>

              {loadingStock ? (
                <div className="flex items-center gap-2 text-muted-foreground">
                  <Loader2 className="h-4 w-4 animate-spin" />
                  Cargando páginas del stock...
                </div>
              ) : (
                <Table>
                  <TableHeader>
                    <TableRow>
                      <TableHead>SKU</TableHead>
                      <TableHead>Producto</TableHead>
                      <TableHead>Stock actual</TableHead>
                      <TableHead className="w-32">Delta</TableHead>
                      <TableHead>Resultado</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {filteredItems.map((item) => {
                      const delta = deltas[item.productId] ?? 0;
                      const resultQty = item.quantity + delta;
                      return (
                        <TableRow key={item.productId}>
                          <TableCell className="font-mono text-sm">{item.productSku}</TableCell>
                          <TableCell>{item.productName}</TableCell>
                          <TableCell>{item.quantity}</TableCell>
                          <TableCell>
                            <Input
                              type="number"
                              value={delta}
                              onChange={(e) => setDelta(item.productId, Number(e.target.value))}
                            />
                          </TableCell>
                          <TableCell className={resultQty < 0 ? 'text-destructive' : ''}>
                            {resultQty}
                          </TableCell>
                        </TableRow>
                      );
                    })}
                  </TableBody>
                </Table>
              )}
            </CardContent>
          </Card>
        </>
      )}

      <AlertDialog open={showConfirm} onOpenChange={setShowConfirm}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Confirmar ajuste</AlertDialogTitle>
            <AlertDialogDescription asChild>
              <div className="space-y-2 text-sm">
                <p>
                  Productos con delta distinto de 0: <strong>{summary.productCount}</strong>
                </p>
                <p>
                  Suma de los deltas: <strong>{summary.deltaSum > 0 ? '+' : ''}{summary.deltaSum}</strong>
                </p>
                <p>Motivo: {trimmedReason}</p>
              </div>
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={submitting}>Cancelar</AlertDialogCancel>
            <AlertDialogAction onClick={handleConfirmAdjustment} disabled={submitting}>
              {submitting ? 'Aplicando...' : 'Confirmar'}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}

export default InventoryAdjustPage;