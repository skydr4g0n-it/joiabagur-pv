/**
 * Clasificación de catálogo — cola de revisión humana (reglas, sin IA).
 */

import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { Check, Loader2, X } from 'lucide-react';
import { toast } from 'sonner';

import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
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

import { catalogClassificationService } from '@/services/catalog-classification.service';
import type { CatalogClassificationQueueItem, CatalogVocabulary } from '@/types/catalog-classification.types';
import {
  PRODUCT_COMPONENT_KIND,
  PRODUCT_COMPONENT_KIND_LABEL,
} from '@/types/catalog-classification.types';
import { ROUTES } from '@/routing/routes';
import {
  ClassificationComponentTagField,
  ClassificationTagOriginLegend,
} from './classification-component-tag-field';

export default function ClassificationReviewPage() {
  const [loading, setLoading] = useState(true);
  const [vocabulary, setVocabulary] = useState<CatalogVocabulary | null>(null);
  const [items, setItems] = useState<CatalogClassificationQueueItem[]>([]);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [pieceTypeId, setPieceTypeId] = useState('');
  const [materialIds, setMaterialIds] = useState<string[]>([]);
  const [stoneIds, setStoneIds] = useState<string[]>([]);
  const [chainIds, setChainIds] = useState<string[]>([]);
  const [threadIds, setThreadIds] = useState<string[]>([]);
  const [arosIds, setArosIds] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);

  const selected = useMemo(
    () => items.find((item) => item.productId === selectedId) ?? null,
    [items, selectedId],
  );

  const loadQueue = useCallback(async () => {
    setLoading(true);
    try {
      const [vocab, queue] = await Promise.all([
        catalogClassificationService.getVocabulary(),
        catalogClassificationService.getReviewQueue(),
      ]);
      setVocabulary(vocab);
      setItems(queue.items);
      if (queue.items.length > 0 && !selectedId) {
        setSelectedId(queue.items[0].productId);
      }
    } catch {
      toast.error('No se pudo cargar la cola de clasificación.');
    } finally {
      setLoading(false);
    }
  }, [selectedId]);

  useEffect(() => {
    void loadQueue();
  }, [loadQueue]);

  useEffect(() => {
    if (!selected) {
      return;
    }
    setPieceTypeId(selected.jewelryPieceTypeId ?? '');
    setMaterialIds(selected.materialTags.map((t) => t.id));
    setStoneIds(selected.stoneTags.map((t) => t.id));
    setChainIds(selected.chainTags.map((t) => t.id));
    setThreadIds(selected.threadTags.map((t) => t.id));
    setArosIds((selected.arosTags ?? []).map((t) => t.id));
  }, [selected]);

  const handleReject = async () => {
    if (!selected) {
      return;
    }
    setSaving(true);
    try {
      await catalogClassificationService.recordReview({
        productId: selected.productId,
        verdict: 'rejected',
        reviewDurationMs: 1_000,
      });
      toast.success('Clasificación rechazada.');
      setSelectedId(null);
      await loadQueue();
    } catch {
      toast.error('No se pudo rechazar la propuesta.');
    } finally {
      setSaving(false);
    }
  };

  const handleAccept = async () => {
    if (!selected || !pieceTypeId) {
      toast.error('Seleccione un tipo de pieza.');
      return;
    }
    setSaving(true);
    const started = Date.now();
    try {
      await catalogClassificationService.approveAndAccept({
        productId: selected.productId,
        verdict: 'approved',
        reviewDurationMs: Math.max(1, Date.now() - started),
        jewelryPieceTypeId: pieceTypeId,
        materialIds,
        stoneIds,
        chainIds,
        threadIds,
        arosIds,
      });
      toast.success('Clasificación aceptada en el catálogo.');
      setSelectedId(null);
      await loadQueue();
    } catch {
      toast.error('No se pudo aceptar la clasificación.');
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return (
      <div className="flex min-h-[320px] items-center justify-center text-muted-foreground">
        <Loader2 className="mr-2 h-5 w-5 animate-spin" />
        Cargando cola…
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold tracking-tight">Clasificación de catálogo</h1>
        <p className="text-muted-foreground">
          Revise propuestas generadas por reglas antes de publicarlas en el producto.
        </p>
      </div>

      <div className="grid gap-6 lg:grid-cols-[1.2fr_1fr]">
        <Card>
          <CardHeader>
            <CardTitle>Cola pendiente</CardTitle>
            <CardDescription>{items.length} borrador(es) en esta página</CardDescription>
          </CardHeader>
          <CardContent>
            {items.length === 0 ? (
              <p className="text-sm text-muted-foreground">No hay clasificaciones pendientes.</p>
            ) : (
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>SKU</TableHead>
                    <TableHead>Nombre</TableHead>
                    <TableHead>Estado</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {items.map((item) => (
                    <TableRow
                      key={item.draftId}
                      className={item.productId === selectedId ? 'bg-muted/50' : undefined}
                      onClick={() => setSelectedId(item.productId)}
                    >
                      <TableCell className="font-mono text-xs">{item.sku}</TableCell>
                      <TableCell>{item.name}</TableCell>
                      <TableCell>
                        <Badge variant="outline">{item.reviewStatus}</Badge>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Revisión</CardTitle>
            <CardDescription>
              {selected ? (
                <>
                  {selected.sku} —{' '}
                  <Link className="underline" to={ROUTES.PRODUCTS.EDIT(selected.productId)}>
                    abrir ficha
                  </Link>
                </>
              ) : (
                'Seleccione un producto de la cola'
              )}
            </CardDescription>
          </CardHeader>
          <CardContent className="space-y-4">
            {selected && (
              <>
                <div className="space-y-2">
                  <Label>Tipo de pieza</Label>
                  <Select value={pieceTypeId} onValueChange={setPieceTypeId}>
                    <SelectTrigger>
                      <SelectValue placeholder="Tipo de pieza" />
                    </SelectTrigger>
                    <SelectContent>
                      {vocabulary?.pieceTypes.map((pt) => (
                        <SelectItem key={pt.id} value={pt.id}>
                          {pt.displayName}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>

                <ClassificationTagOriginLegend />

                <ClassificationComponentTagField
                  label="Materiales"
                  kind={PRODUCT_COMPONENT_KIND.Material}
                  resetKey={selected.productId}
                  tags={selected.materialTags}
                  selectedIds={materialIds}
                  onChange={setMaterialIds}
                />
                <ClassificationComponentTagField
                  label="Piedras"
                  kind={PRODUCT_COMPONENT_KIND.Piedra}
                  resetKey={selected.productId}
                  tags={selected.stoneTags}
                  selectedIds={stoneIds}
                  onChange={setStoneIds}
                />
                <ClassificationComponentTagField
                  label={PRODUCT_COMPONENT_KIND_LABEL[PRODUCT_COMPONENT_KIND.Cadena]}
                  kind={PRODUCT_COMPONENT_KIND.Cadena}
                  resetKey={selected.productId}
                  tags={selected.chainTags}
                  selectedIds={chainIds}
                  onChange={setChainIds}
                />
                <ClassificationComponentTagField
                  label={PRODUCT_COMPONENT_KIND_LABEL[PRODUCT_COMPONENT_KIND.Hilo]}
                  kind={PRODUCT_COMPONENT_KIND.Hilo}
                  resetKey={selected.productId}
                  tags={selected.threadTags}
                  selectedIds={threadIds}
                  onChange={setThreadIds}
                />
                <ClassificationComponentTagField
                  label="Aros"
                  kind={PRODUCT_COMPONENT_KIND.Aros}
                  resetKey={selected.productId}
                  tags={selected.arosTags ?? []}
                  selectedIds={arosIds}
                  onChange={setArosIds}
                />

                <div className="flex gap-2 pt-2">
                  <Button disabled={saving} onClick={handleAccept}>
                    <Check className="mr-2 h-4 w-4" />
                    Aceptar y publicar
                  </Button>
                  <Button variant="outline" disabled={saving} onClick={handleReject}>
                    <X className="mr-2 h-4 w-4" />
                    Rechazar
                  </Button>
                </div>
              </>
            )}
          </CardContent>
        </Card>
      </div>
    </div>
  );
}