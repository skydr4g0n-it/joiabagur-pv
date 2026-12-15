/**
 * Component stock for Hilo, Cadena, and Aros at every point of sale.
 */
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select';
import { pointOfSaleService } from '@/services/point-of-sale.service';
import { componentService } from '@/services/component.service';
import {
  componentInventoryService,
  type ComponentInventoryRow,
} from '@/services/component-inventory.service';
import type { PointOfSale } from '@/types/point-of-sale.types';
import type { ProductComponent } from '@/types/component.types';
import { ROUTES } from '@/routing/routes';

const FINDING_KINDS = new Set([3, 4, 6]);

export function ComponentInventoryPage() {
  const [pointsOfSale, setPointsOfSale] = useState<PointOfSale[]>([]);
  const [pointOfSaleId, setPointOfSaleId] = useState('');
  const [rows, setRows] = useState<ComponentInventoryRow[]>([]);
  const [reason, setReason] = useState('');
  const [deltas, setDeltas] = useState<Record<string, string>>({});
  const [assignOpen, setAssignOpen] = useState(false);
  const [search, setSearch] = useState('');
  const [matches, setMatches] = useState<ProductComponent[]>([]);
  const [blockMessage, setBlockMessage] = useState('');

  useEffect(() => {
    pointOfSaleService.getPointsOfSale().then((list) => {
      setPointsOfSale(list);
      if (list[0]) setPointOfSaleId(list[0].id);
    });
  }, []);

  const loadRows = async (posId: string) => {
    if (!posId) return;
    const page = await componentInventoryService.list(posId);
    setRows(page.items);
  };

  useEffect(() => {
    if (pointOfSaleId) void loadRows(pointOfSaleId);
  }, [pointOfSaleId]);

  useEffect(() => {
    const timer = setTimeout(async () => {
      if (search.length < 2) {
        setMatches([]);
        return;
      }
      const results = await componentService.searchComponents(search);
      setMatches(results.filter((item) => FINDING_KINDS.has(item.kind)));
    }, 300);
    return () => clearTimeout(timer);
  }, [search]);

  const assign = async (component: ProductComponent) => {
    await componentInventoryService.assign(component.id, pointOfSaleId);
    toast.success(`"${component.description}" asignado`);
    setAssignOpen(false);
    setSearch('');
    await loadRows(pointOfSaleId);
  };

  const unassign = async (row: ComponentInventoryRow) => {
    if (row.quantity > 0) {
      setBlockMessage('No se puede desasignar un componente con cantidad mayor que 0.');
      return;
    }
    setBlockMessage('');
    await componentInventoryService.unassign(row.id);
    await loadRows(pointOfSaleId);
  };

  const adjust = async () => {
    const lines = rows
      .map((row) => ({ componentInventoryId: row.id, delta: Number(deltas[row.id] || 0) }))
      .filter((line) => line.delta !== 0);
    if (!reason.trim() || lines.length === 0) {
      toast.error('Indica un motivo y al menos un cambio');
      return;
    }
    await componentInventoryService.adjust(pointOfSaleId, reason.trim(), lines);
    setReason('');
    setDeltas({});
    toast.success('Ajuste registrado');
    await loadRows(pointOfSaleId);
  };

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold">Stock de componentes</h1>
          <p className="text-muted-foreground">
            Fornitura de colgante, fornitura de pulsera/tobillera y aros en cada punto de venta
          </p>
        </div>
        <Button variant="outline" asChild>
          <Link to={ROUTES.INVENTORY.ROOT}>Volver</Link>
        </Button>
      </div>

      <div className="flex flex-wrap items-end gap-3">
        <div className="space-y-1">
          <Label>Punto de venta</Label>
          <Select value={pointOfSaleId} onValueChange={setPointOfSaleId}>
            <SelectTrigger className="w-64" aria-label="Punto de venta">
              <SelectValue placeholder="Selecciona" />
            </SelectTrigger>
            <SelectContent>
              {pointsOfSale.map((pos) => (
                <SelectItem key={pos.id} value={pos.id}>
                  {pos.name}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
        <Button type="button" onClick={() => setAssignOpen(true)}>
          Asignar
        </Button>
      </div>

      {blockMessage && <p role="alert">{blockMessage}</p>}

      <table className="w-full text-sm">
        <thead>
          <tr className="border-b text-left">
            <th className="py-2">Componente</th>
            <th>Cantidad</th>
            <th>Delta</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.id} className="border-b">
              <td className="py-2">{row.description}</td>
              <td>{row.quantity}</td>
              <td>
                <Input
                  aria-label={`Delta ${row.description}`}
                  className="w-24"
                  value={deltas[row.id] ?? ''}
                  onChange={(event) =>
                    setDeltas((current) => ({ ...current, [row.id]: event.target.value }))
                  }
                />
              </td>
              <td>
                <Button type="button" variant="outline" onClick={() => unassign(row)}>
                  Desasignar
                </Button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      <div className="flex flex-wrap items-end gap-3">
        <div className="space-y-1">
          <Label htmlFor="adjust-reason">Motivo</Label>
          <Input id="adjust-reason" value={reason} onChange={(event) => setReason(event.target.value)} />
        </div>
        <Button type="button" onClick={adjust}>
          Confirmar ajuste
        </Button>
      </div>

      {assignOpen && (
        <div className="space-y-2 rounded-md border p-3">
          <Label htmlFor="component-search">Buscar componente</Label>
          <Input
            id="component-search"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            placeholder="Fornitura de colgante"
          />
          {matches.map((component) => (
            <Button key={component.id} type="button" variant="outline" onClick={() => assign(component)}>
              {component.description}
            </Button>
          ))}
        </div>
      )}
    </div>
  );
}

export default ComponentInventoryPage;
