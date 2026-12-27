/**
 * Point of Sale Edit Page
 */

import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, Loader2 } from 'lucide-react';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Alert, AlertDescription } from '@/components/ui/alert';
import { pointOfSaleService } from '@/services/point-of-sale.service';
import type { PointOfSale } from '@/types/point-of-sale.types';
import { ROUTES } from '@/routing/routes';
import {
  PointOfSaleForm,
  pointOfSaleToFormData,
  type PointOfSaleFormData,
} from './components/point-of-sale-form';

export function PointOfSaleEditPage() {
  const navigate = useNavigate();
  const { id } = useParams<{ id: string }>();
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [pointOfSale, setPointOfSale] = useState<PointOfSale | null>(null);

  useEffect(() => {
    if (!id) {
      setLoadError('Punto de venta no encontrado');
      setIsLoading(false);
      return;
    }

    let cancelled = false;
    (async () => {
      setIsLoading(true);
      setLoadError(null);
      try {
        const data = await pointOfSaleService.getPointOfSale(id);
        if (!cancelled) {
          setPointOfSale(data);
        }
      } catch {
        if (!cancelled) {
          setLoadError('No se pudo cargar el punto de venta');
          setPointOfSale(null);
        }
      } finally {
        if (!cancelled) {
          setIsLoading(false);
        }
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [id]);

  const handleSubmit = async (data: PointOfSaleFormData) => {
    if (!pointOfSale) {
      return;
    }
    setIsSubmitting(true);
    try {
      await pointOfSaleService.updatePointOfSale(pointOfSale.id, {
        name: data.name,
        address: data.address || undefined,
        phone: data.phone || undefined,
        email: data.email || undefined,
        isActive: data.isActive,
        allowManualPriceEdit: data.allowManualPriceEdit,
        allowAdminSale: data.allowAdminSale,
        allowComponentSelection: data.allowComponentSelection,
        allowCashRegister: data.allowCashRegister,
      });
      toast.success('Punto de venta actualizado correctamente');
      navigate(ROUTES.POINTS_OF_SALE.ROOT);
    } catch (error: unknown) {
      const err = error as { message?: string; response?: { data?: { errors?: string[] } } };
      const errorMessage =
        err?.message ||
        err?.response?.data?.errors?.[0] ||
        'Error al guardar el punto de venta';
      toast.error(errorMessage);
      console.error('Failed to update point of sale:', error);
    } finally {
      setIsSubmitting(false);
    }
  };

  if (isLoading) {
    return (
      <div className="flex min-h-[400px] items-center justify-center">
        <Loader2 className="size-8 animate-spin text-muted-foreground" />
      </div>
    );
  }

  if (loadError || !pointOfSale) {
    return (
      <div className="mx-auto max-w-lg space-y-4 pt-8">
        <Alert variant="destructive">
          <AlertDescription>{loadError ?? 'Punto de venta no encontrado'}</AlertDescription>
        </Alert>
        <Button asChild variant="outline">
          <Link to={ROUTES.POINTS_OF_SALE.ROOT}>Volver a puntos de venta</Link>
        </Button>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <Button variant="ghost" size="icon" asChild>
          <Link to={ROUTES.POINTS_OF_SALE.ROOT} aria-label="Volver a puntos de venta">
            <ArrowLeft className="size-4" />
          </Link>
        </Button>
        <h1 className="text-2xl font-bold tracking-tight">Editar Punto de Venta</h1>
      </div>

      <Card>
        <CardHeader>
          <CardTitle>Datos del punto de venta</CardTitle>
          <CardDescription>Actualiza la información del punto de venta.</CardDescription>
        </CardHeader>
        <CardContent>
          <PointOfSaleForm
            mode="edit"
            initialValues={pointOfSaleToFormData(pointOfSale)}
            isSubmitting={isSubmitting}
            onCancel={() => navigate(ROUTES.POINTS_OF_SALE.ROOT)}
            onSubmit={handleSubmit}
          />
        </CardContent>
      </Card>
    </div>
  );
}

export default PointOfSaleEditPage;