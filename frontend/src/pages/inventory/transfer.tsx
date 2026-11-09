/**
 * Stock transfer between points of sale (administrator).
 */
import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { ArrowLeft, ArrowRightLeft, Loader2 } from 'lucide-react';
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
import { TransferSourceItem } from '@/types/inventory.types';
import { ROUTES } from '@/routing/routes';

export function InventoryTransferPage() {
  const navigate = useNavigate();
  const [pointsOfSale, setPointsOfSale] = useState<PointOfSale[]>([]);
  const [originPosId, setOriginPosId] = useState('');
  const [destinationPosId, setDestinationPosId] = useState('');
  const [sourceItems, setSourceItems] = useState<TransferSourceItem[]>([]);
  const [quantities, setQuantities] = useState<Record<string, number>>({});
  const [destinationProductIds, setDestinationProductIds] = useState<Set<string>>(new Set());
  const [filter, setFilter] = useState('');
  const [note, setNote] = useState('');
  const [loadingPos, setLoadingPos] = useState(true);
  const [loadingSource, setLoadingSource] = useState(false);
  const [loadingDestination, setLoadingDestination] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [showConfirm, setShowConfirm] = useState(false);

  useEffect(() => {
    const load = async () => {
      try {
        const pos = await pointOfSaleService.getPointsOfSale(false);
        setPointsOfSale(pos);
        if (pos.length >= 2) {
          setOriginPosId(pos[0].id);
          setDestinationPosId(pos[1].id);
        }
      } catch {
        toast.error('Error al cargar puntos de venta');
      } finally {
        setLoadingPos(false);
      }
    };
    load();
  }, []);

  const loadOriginSource = useCallback(async () => {
    if (!originPosId) return;
    setLoadingSource(true);
    setSourceItems([]);
    setQuantities({});
    try {
      const items = await inventoryService.getAllTransferSource(originPosId);
      setSourceItems(items);
      const initial: Record<string, number> = {};
      items.forEach((item) => {
        initial[item.productId] = 0;
      });
      setQuantities(initial);
    } catch {
      toast.error('Error al cargar stock transferible en origen');
    } finally {
      setLoadingSource(false);
    }
  }, [originPosId]);

  const loadDestinationProducts = useCallback(async () => {
    if (!destinationPosId) return;
    setLoadingDestination(true);
    try {
      const stock = await inventoryService.getAllStock(destinationPosId, 50);
      setDestinationProductIds(new Set(stock.items.map((i) => i.productId)));
    } catch {
      toast.error('Error al cargar stock del destino');
      setDestinationProductIds(new Set());
    } finally {
      setLoadingDestination(false);
    }
  }, [destinationPosId]);

  useEffect(() => {
    if (originPosId) {
      loadOriginSource();
    }
  }, [originPosId, loadOriginSource]);

  useEffect(() => {
    if (destinationPosId) {
      loadDestinationProducts();
    }
  }, [destinationPosId, loadDestinationProducts]);

  const filteredItems = useMemo(() => {
    const q = filter.trim().toLowerCase();
    if (!q) return sourceItems;
    return sourceItems.filter(
      (item) =>
        item.productName.toLowerCase().includes(q) ||
        item.productSku.toLowerCase().includes(q)
    );
  }, [sourceItems, filter]);

  const linesToSubmit = useMemo(
    () =>
      sourceItems
        .filter((item) => (quantities[item.productId] ?? 0) > 0)
        .map((item) => ({
          productId: item.productId,
          quantity: quantities[item.productId] ?? 0,
        })),
    [sourceItems, quantities]
  );

  const summary = useMemo(() => {
    const productCount = linesToSubmit.length;
    const units = linesToSubmit.reduce((sum, line) => sum + line.quantity, 0);
    const newAssignments = linesToSubmit.filter(
      (line) => !destinationProductIds.has(line.productId)
    ).length;
    return { productCount, units, newAssignments };
  }, [linesToSubmit, destinationProductIds]);

  const tableReady = !loadingSource && sourceItems.length >= 0;

  const setQuantity = (productId: string, value: number, max: number) => {
    const clamped = Math.min(Math.max(0, Math.floor(value)), max);
    setQuantities((prev) => ({ ...prev, [productId]: clamped }));
  };

  const moveAllStock = () => {
    const next: Record<string, number> = {};
    sourceItems.forEach((item) => {
      next[item.productId] = item.quantity;
    });
    setQuantities(next);
  };

  const clearAll = () => {
    const next: Record<string, number> = {};
    sourceItems.forEach((item) => {
      next[item.productId] = 0;
    });
    setQuantities(next);
  };

  const handleConfirmTransfer = async () => {
    if (!originPosId || !destinationPosId || linesToSubmit.length === 0) return;
    setSubmitting(true);
    try {
      const result = await inventoryService.transferStock({
        originPointOfSaleId: originPosId,
        destinationPointOfSaleId: destinationPosId,
        note: note.trim() || undefined,
        lines: linesToSubmit,
      });
      if (!result.success) {
        toast.error(result.errorMessage ?? 'No se pudo completar el traslado');
        await loadOriginSource();
        return;
      }
      toast.success('Traslado aplicado correctamente');
      setShowConfirm(false);
      navigate(ROUTES.INVENTORY.STOCK);
    } catch (error: unknown) {
      const message =
        (error as { response?: { data?: { error?: string } } })?.response?.data?.error ??
        'Error al aplicar el traslado';
      toast.error(message);
      await loadOriginSource();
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
          <h1 className="text-2xl font-bold tracking-tight">Trasladar inventario</h1>
          <p className="text-muted-foreground">
            Mueva stock entre dos puntos de venta en una sola operación
          </p>
        </div>
      </div>

      <Card>
        <CardHeader>
          <CardTitle className="flex items-center gap-2 text-lg">
            <ArrowRightLeft className="h-5 w-5" />
            Origen y destino
          </CardTitle>
        </CardHeader>
        <CardContent className="grid gap-4 md:grid-cols-2">
          <div className="space-y-2">
            <Label>Punto de venta origen</Label>
            <Select value={originPosId} onValueChange={setOriginPosId}>
              <SelectTrigger>
                <SelectValue placeholder="Seleccione origen" />
              </SelectTrigger>
              <SelectContent>
                {pointsOfSale.map((pos) => (
                  <SelectItem key={pos.id} value={pos.id}>{pos.name}</SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
          <div className="space-y-2">
            <Label>Punto de venta destino</Label>
            <Select value={destinationPosId} onValueChange={setDestinationPosId}>
              <SelectTrigger>
                <SelectValue placeholder="Seleccione destino" />
              </SelectTrigger>
              <SelectContent>
                {pointsOfSale.map((pos) => (
                  <SelectItem key={pos.id} value={pos.id}>{pos.name}</SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
          <div className="space-y-2 md:col-span-2">
            <Label>Nota opcional</Label>
            <Textarea value={note} onChange={(e) => setNote(e.target.value)} maxLength={400} />
          </div>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle className="text-lg">Productos a trasladar</CardTitle>
          <CardDescription>
            {loadingSource
              ? 'Cargando todo el stock transferible del origen...'
              : `${sourceItems.length} productos cargados`}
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
            <Button type="button" variant="outline" onClick={moveAllStock} disabled={!tableReady}>
              Mover todo el stock
            </Button>
            <Button type="button" variant="outline" onClick={clearAll} disabled={!tableReady}>
              Poner a cero
            </Button>
          </div>

          {loadingSource ? (
            <div className="flex items-center gap-2 text-muted-foreground">
              <Loader2 className="h-4 w-4 animate-spin" />
              Cargando páginas del origen...
            </div>
          ) : (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>SKU</TableHead>
                  <TableHead>Producto</TableHead>
                  <TableHead>Stock origen</TableHead>
                  <TableHead className="w-32">Cantidad a mover</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filteredItems.map((item) => (
                  <TableRow key={item.productId}>
                    <TableCell className="font-mono text-sm">{item.productSku}</TableCell>
                    <TableCell>{item.productName}</TableCell>
                    <TableCell>{item.quantity}</TableCell>
                    <TableCell>
                      <Input
                        type="number"
                        min={0}
                        max={item.quantity}
                        value={quantities[item.productId] ?? 0}
                        onChange={(e) =>
                          setQuantity(item.productId, Number(e.target.value), item.quantity)
                        }
                      />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}

          <div className="flex justify-end">
            <Button
              onClick={() => setShowConfirm(true)}
              disabled={
                !tableReady ||
                loadingDestination ||
                linesToSubmit.length === 0 ||
                originPosId === destinationPosId
              }
            >
              Aplicar traslado
            </Button>
          </div>
        </CardContent>
      </Card>

      <AlertDialog open={showConfirm} onOpenChange={setShowConfirm}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Confirmar traslado</AlertDialogTitle>
            <AlertDialogDescription asChild>
              <div className="space-y-2 text-sm">
                <p>Productos con cantidad &gt; 0: <strong>{summary.productCount}</strong></p>
                <p>Unidades totales: <strong>{summary.units}</strong></p>
                <p>Nuevas asignaciones en destino: <strong>{summary.newAssignments}</strong></p>
              </div>
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel disabled={submitting}>Cancelar</AlertDialogCancel>
            <AlertDialogAction onClick={handleConfirmTransfer} disabled={submitting}>
              {submitting ? 'Aplicando...' : 'Confirmar'}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}

export default InventoryTransferPage;
