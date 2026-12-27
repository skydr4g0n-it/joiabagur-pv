/**
 * Shared point of sale form fields for create and edit pages
 */

import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { zodResolver } from '@hookform/resolvers/zod';
import {
  Form,
  FormControl,
  FormField,
  FormItem,
  FormLabel,
  FormMessage,
  FormDescription,
} from '@/components/ui/form';
import { Input } from '@/components/ui/input';
import { Button } from '@/components/ui/button';
import { Switch } from '@/components/ui/switch';
import type { PointOfSale } from '@/types/point-of-sale.types';

export const pointOfSaleSchema = z.object({
  name: z
    .string()
    .min(2, 'El nombre debe tener al menos 2 caracteres')
    .max(100, 'El nombre no puede exceder 100 caracteres'),
  code: z
    .string()
    .min(2, 'El código debe tener al menos 2 caracteres')
    .max(50, 'El código no puede exceder 50 caracteres')
    .regex(/^[A-Z0-9_-]+$/i, 'El código debe ser alfanumérico (puede incluir _ y -)'),
  address: z.string().max(200, 'La dirección no puede exceder 200 caracteres').optional(),
  phone: z.string().max(20, 'El teléfono no puede exceder 20 caracteres').optional(),
  email: z.string().email('Email inválido').optional().or(z.literal('')),
  isActive: z.boolean(),
  allowManualPriceEdit: z.boolean(),
  allowAdminSale: z.boolean(),
  allowComponentSelection: z.boolean(),
  allowCashRegister: z.boolean(),
});

export type PointOfSaleFormData = z.infer<typeof pointOfSaleSchema>;

const createDefaultValues: PointOfSaleFormData = {
  name: '',
  code: '',
  address: '',
  phone: '',
  email: '',
  isActive: true,
  allowManualPriceEdit: false,
  allowAdminSale: true,
  allowComponentSelection: false,
  allowCashRegister: false,
};

export function pointOfSaleToFormData(pointOfSale: PointOfSale): PointOfSaleFormData {
  return {
    name: pointOfSale.name,
    code: pointOfSale.code.toUpperCase(),
    address: pointOfSale.address || '',
    phone: pointOfSale.phone || '',
    email: pointOfSale.email || '',
    isActive: pointOfSale.isActive,
    allowManualPriceEdit: pointOfSale.allowManualPriceEdit,
    allowAdminSale: pointOfSale.allowAdminSale,
    allowComponentSelection: pointOfSale.allowComponentSelection ?? false,
    allowCashRegister: pointOfSale.allowCashRegister ?? false,
  };
}

interface PointOfSaleFormProps {
  mode: 'create' | 'edit';
  initialValues?: PointOfSaleFormData;
  isSubmitting: boolean;
  onCancel: () => void;
  onSubmit: (data: PointOfSaleFormData) => void | Promise<void>;
}

export function PointOfSaleForm({
  mode,
  initialValues,
  isSubmitting,
  onCancel,
  onSubmit,
}: PointOfSaleFormProps) {
  const isEditMode = mode === 'edit';

  const form = useForm<PointOfSaleFormData>({
    resolver: zodResolver(pointOfSaleSchema),
    defaultValues: initialValues ?? createDefaultValues,
    ...(initialValues ? { values: initialValues } : {}),
  });

  return (
    <Form {...form}>
      <form onSubmit={form.handleSubmit(onSubmit)} className="space-y-4">
        <FormField
          control={form.control}
          name="name"
          render={({ field }) => (
            <FormItem>
              <FormLabel>Nombre *</FormLabel>
              <FormControl>
                <Input placeholder="Tienda Centro, Hotel Plaza, etc." {...field} />
              </FormControl>
              <FormDescription>Nombre descriptivo del punto de venta</FormDescription>
              <FormMessage />
            </FormItem>
          )}
        />

        <FormField
          control={form.control}
          name="code"
          render={({ field }) => (
            <FormItem>
              <FormLabel>Código *</FormLabel>
              <FormControl>
                <Input
                  placeholder="CENTRO-001, HOTEL-PLZ, etc."
                  {...field}
                  className="uppercase"
                  onChange={(e) => field.onChange(e.target.value.toUpperCase())}
                  disabled={isEditMode}
                />
              </FormControl>
              <FormDescription>
                {isEditMode
                  ? 'El código no puede modificarse después de la creación'
                  : 'Código único del punto de venta (alfanumérico, _ y - permitidos)'}
              </FormDescription>
              <FormMessage />
            </FormItem>
          )}
        />

        <FormField
          control={form.control}
          name="address"
          render={({ field }) => (
            <FormItem>
              <FormLabel>Dirección</FormLabel>
              <FormControl>
                <Input placeholder="Calle Principal 123, Madrid" {...field} />
              </FormControl>
              <FormMessage />
            </FormItem>
          )}
        />

        <div className="grid grid-cols-2 gap-4">
          <FormField
            control={form.control}
            name="phone"
            render={({ field }) => (
              <FormItem>
                <FormLabel>Teléfono</FormLabel>
                <FormControl>
                  <Input placeholder="+34 600 123 456" {...field} />
                </FormControl>
                <FormMessage />
              </FormItem>
            )}
          />

          <FormField
            control={form.control}
            name="email"
            render={({ field }) => (
              <FormItem>
                <FormLabel>Email</FormLabel>
                <FormControl>
                  <Input placeholder="contacto@ejemplo.com" type="email" {...field} />
                </FormControl>
                <FormMessage />
              </FormItem>
            )}
          />
        </div>

        {isEditMode && (
          <FormField
            control={form.control}
            name="isActive"
            render={({ field }) => (
              <FormItem className="flex items-center justify-between rounded-lg border p-3">
                <div className="space-y-0.5">
                  <FormLabel>Punto de Venta Activo</FormLabel>
                  <FormDescription>
                    Los puntos de venta inactivos no aparecerán en las listas para nuevas operaciones
                  </FormDescription>
                </div>
                <FormControl>
                  <Switch
                    checked={field.value}
                    onCheckedChange={field.onChange}
                    disabled={isSubmitting}
                  />
                </FormControl>
              </FormItem>
            )}
          />
        )}

        <FormField
          control={form.control}
          name="allowAdminSale"
          render={({ field }) => (
            <FormItem className="flex items-center justify-between rounded-lg border p-3">
              <div className="space-y-0.5">
                <FormLabel>Disponible para el administrador</FormLabel>
                <FormDescription>
                  Un administrador puede vender y emitir tarjetas regalo aquí cuando el punto de venta
                  está activo. Un operador asignado puede hacerlo aunque el interruptor esté apagado.
                </FormDescription>
              </div>
              <FormControl>
                <Switch
                  checked={field.value}
                  onCheckedChange={field.onChange}
                  disabled={isSubmitting}
                />
              </FormControl>
            </FormItem>
          )}
        />

        <FormField
          control={form.control}
          name="allowComponentSelection"
          render={({ field }) => (
            <FormItem className="flex items-center justify-between rounded-lg border p-3">
              <div className="space-y-0.5">
                <FormLabel>Elegir el componente al vender</FormLabel>
                <FormDescription>
                  En un colgante, una pulsera o unos pendientes se elige el componente o ninguno, y el
                  precio suma su diferencia. Apagado, no hay selector y se descuenta el componente
                  asociado al precio oficial.
                </FormDescription>
              </div>
              <FormControl>
                <Switch
                  checked={field.value}
                  onCheckedChange={field.onChange}
                  disabled={isSubmitting}
                />
              </FormControl>
            </FormItem>
          )}
        />

        <FormField
          control={form.control}
          name="allowCashRegister"
          render={({ field }) => (
            <FormItem className="flex items-center justify-between rounded-lg border p-3">
              <div className="space-y-0.5">
                <FormLabel>Gestión de caja</FormLabel>
                <FormDescription>
                  Hay que abrir la caja para vender, emitir o canjear tarjetas y registrar devoluciones.
                  Al cerrar se cuenta el efectivo.
                </FormDescription>
              </div>
              <FormControl>
                <Switch
                  checked={field.value}
                  onCheckedChange={field.onChange}
                  disabled={isSubmitting}
                />
              </FormControl>
            </FormItem>
          )}
        />

        <FormField
          control={form.control}
          name="allowManualPriceEdit"
          render={({ field }) => (
            <FormItem className="flex items-center justify-between rounded-lg border p-3">
              <div className="space-y-0.5">
                <FormLabel>Precio editable en la venta</FormLabel>
                <FormDescription>
                  Quien vende aquí puede escribir un precio distinto del oficial más la diferencia del
                  componente. Apagado, el precio queda fijo.
                </FormDescription>
              </div>
              <FormControl>
                <Switch
                  checked={field.value}
                  onCheckedChange={field.onChange}
                  disabled={isSubmitting}
                />
              </FormControl>
            </FormItem>
          )}
        />

        <div className="flex justify-end gap-2 pt-2">
          <Button type="button" variant="outline" onClick={onCancel} disabled={isSubmitting}>
            Cancelar
          </Button>
          <Button type="submit" disabled={isSubmitting}>
            {isSubmitting ? 'Guardando...' : isEditMode ? 'Actualizar' : 'Crear'}
          </Button>
        </div>
      </form>
    </Form>
  );
}