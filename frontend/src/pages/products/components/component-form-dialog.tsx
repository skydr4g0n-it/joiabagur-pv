/**
 * Component Form Dialog - EP10 HU-EP10-001
 * Create/Edit component dialog with validation
 */

import { useEffect } from 'react';
import { useForm, Controller } from 'react-hook-form';
import { z } from 'zod';
import { zodResolver } from '@hookform/resolvers/zod';
import { componentService } from '@/services/component.service';
import type { ProductComponent } from '@/types/component.types';
import { PRODUCT_COMPONENT_KIND, PRODUCT_COMPONENT_KIND_LABEL } from '@/types/catalog-classification.types';
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogFooter,
} from '@/components/ui/dialog';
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
import { toast } from 'sonner';

const kindValues = [
  PRODUCT_COMPONENT_KIND.Material,
  PRODUCT_COMPONENT_KIND.Piedra,
  PRODUCT_COMPONENT_KIND.Cadena,
  PRODUCT_COMPONENT_KIND.Hilo,
  PRODUCT_COMPONENT_KIND.Otros,
  PRODUCT_COMPONENT_KIND.Aros,
] as const;

const componentSchema = z.object({
  description: z
    .string()
    .min(1, 'La descripción es obligatoria')
    .max(35, 'Máximo 35 caracteres'),
  kind: z.union([
    z.literal(PRODUCT_COMPONENT_KIND.Material),
    z.literal(PRODUCT_COMPONENT_KIND.Piedra),
    z.literal(PRODUCT_COMPONENT_KIND.Cadena),
    z.literal(PRODUCT_COMPONENT_KIND.Hilo),
    z.literal(PRODUCT_COMPONENT_KIND.Otros),
    z.literal(PRODUCT_COMPONENT_KIND.Aros),
  ]),
  costPrice: z
    .union([z.number().min(0, 'Debe ser >= 0'), z.nan(), z.null()])
    .optional()
    .nullable()
    .transform((val) => (val === undefined || Number.isNaN(val) ? null : val)),
  salePrice: z
    .union([z.number().min(0, 'Debe ser >= 0'), z.nan(), z.null()])
    .optional()
    .nullable()
    .transform((val) => (val === undefined || Number.isNaN(val) ? null : val)),
});

type ComponentFormValues = z.infer<typeof componentSchema>;

interface ComponentFormDialogProps {
  open: boolean;
  onClose: (success?: boolean) => void;
  component: ProductComponent | null;
}

export function ComponentFormDialog({ open, onClose, component }: ComponentFormDialogProps) {
  const isEditing = !!component;

  const {
    register,
    handleSubmit,
    reset,
    control,
    formState: { errors, isSubmitting },
  } = useForm<ComponentFormValues>({
    resolver: zodResolver(componentSchema),
    defaultValues: {
      description: '',
      kind: PRODUCT_COMPONENT_KIND.Material,
      costPrice: null,
      salePrice: null,
    },
  });

  useEffect(() => {
    if (open) {
      reset({
        description: component?.description ?? '',
        kind: (component?.kind as ComponentFormValues['kind']) ?? PRODUCT_COMPONENT_KIND.Material,
        costPrice: component?.costPrice ?? null,
        salePrice: component?.salePrice ?? null,
      });
    }
  }, [open, component, reset]);

  const onSubmit = async (data: ComponentFormValues) => {
    try {
      if (isEditing) {
        await componentService.updateComponent(component!.id, {
          description: data.description,
          kind: data.kind,
          costPrice: data.costPrice,
          salePrice: data.salePrice,
          isActive: component!.isActive,
        });
        toast.success('Componente actualizado correctamente');
      } else {
        await componentService.createComponent({
          description: data.description,
          kind: data.kind,
          costPrice: data.costPrice,
          salePrice: data.salePrice,
        });
        toast.success('Componente creado correctamente');
      }
      onClose(true);
    } catch (error: unknown) {
      const message = error instanceof Error ? error.message : 'Error al guardar el componente';
      toast.error(message);
    }
  };

  return (
    <Dialog open={open} onOpenChange={(open) => onClose(open)}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>
            {isEditing ? 'Editar Componente' : 'Nuevo Componente'}
          </DialogTitle>
        </DialogHeader>

        <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
          <div className="space-y-2">
            <Label htmlFor="description">Descripción *</Label>
            <Input
              id="description"
              placeholder="Ej: Oro 18k"
              maxLength={35}
              {...register('description')}
            />
            {errors.description && (
              <p className="text-sm text-destructive">{errors.description.message}</p>
            )}
          </div>

          <div className="space-y-2">
            <Label htmlFor="kind">Tipo *</Label>
            <Controller
              name="kind"
              control={control}
              render={({ field }) => (
                <Select
                  value={String(field.value)}
                  onValueChange={(value) => field.onChange(Number(value))}
                >
                  <SelectTrigger id="kind">
                    <SelectValue placeholder="Seleccionar tipo" />
                  </SelectTrigger>
                  <SelectContent>
                    {kindValues.map((value) => (
                      <SelectItem key={value} value={String(value)}>
                        {PRODUCT_COMPONENT_KIND_LABEL[value]}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              )}
            />
            {errors.kind && (
              <p className="text-sm text-destructive">{errors.kind.message}</p>
            )}
          </div>

          <div className="grid grid-cols-2 gap-4">
            <div className="space-y-2">
              <Label htmlFor="costPrice">Precio Coste (€)</Label>
              <Input
                id="costPrice"
                type="number"
                step="0.0001"
                min="0"
                placeholder="Opcional"
                {...register('costPrice', { valueAsNumber: true })}
              />
              {errors.costPrice && (
                <p className="text-sm text-destructive">{errors.costPrice.message}</p>
              )}
            </div>

            <div className="space-y-2">
              <Label htmlFor="salePrice">Precio Venta (€)</Label>
              <Input
                id="salePrice"
                type="number"
                step="0.0001"
                min="0"
                placeholder="Opcional"
                {...register('salePrice', { valueAsNumber: true })}
              />
              {errors.salePrice && (
                <p className="text-sm text-destructive">{errors.salePrice.message}</p>
              )}
            </div>
          </div>

          <DialogFooter>
            <Button type="button" variant="outline" onClick={() => onClose()}>
              Cancelar
            </Button>
            <Button type="submit" disabled={isSubmitting}>
              {isSubmitting ? 'Guardando...' : isEditing ? 'Actualizar' : 'Crear'}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}