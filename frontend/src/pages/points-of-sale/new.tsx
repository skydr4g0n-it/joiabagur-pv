/**
 * Point of Sale Create Page
 */

import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { ArrowLeft } from 'lucide-react';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { pointOfSaleService } from '@/services/point-of-sale.service';
import { ROUTES } from '@/routing/routes';
import { PointOfSaleForm, type PointOfSaleFormData } from './components/point-of-sale-form';

export function PointOfSaleCreatePage() {
  const navigate = useNavigate();
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async (data: PointOfSaleFormData) => {
    setIsSubmitting(true);
    try {
      await pointOfSaleService.createPointOfSale({
        name: data.name,
        code: data.code,
        address: data.address || undefined,
        phone: data.phone || undefined,
        email: data.email || undefined,
        allowManualPriceEdit: data.allowManualPriceEdit,
        allowAdminSale: data.allowAdminSale,
        allowComponentSelection: data.allowComponentSelection,
        allowCashRegister: data.allowCashRegister,
      });
      toast.success('Punto de venta creado correctamente');
      navigate(ROUTES.POINTS_OF_SALE.ROOT);
    } catch (error: unknown) {
      const err = error as { message?: string; response?: { data?: { errors?: string[] } } };
      const errorMessage =
        err?.message ||
        err?.response?.data?.errors?.[0] ||
        'Error al guardar el punto de venta';
      toast.error(errorMessage);
      console.error('Failed to create point of sale:', error);
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <Button variant="ghost" size="icon" asChild>
          <Link to={ROUTES.POINTS_OF_SALE.ROOT} aria-label="Volver a puntos de venta">
            <ArrowLeft className="size-4" />
          </Link>
        </Button>
        <h1 className="text-2xl font-bold tracking-tight">Crear Punto de Venta</h1>
      </div>

      <Card>
        <CardHeader>
          <CardTitle>Datos del punto de venta</CardTitle>
          <CardDescription>Completa la información para crear un nuevo punto de venta.</CardDescription>
        </CardHeader>
        <CardContent>
          <PointOfSaleForm
            mode="create"
            isSubmitting={isSubmitting}
            onCancel={() => navigate(ROUTES.POINTS_OF_SALE.ROOT)}
            onSubmit={handleSubmit}
          />
        </CardContent>
      </Card>
    </div>
  );
}

export default PointOfSaleCreatePage;