import { describe, it, expect } from 'vitest';
import { MovementType } from '@/types/inventory.types';
import { MOVEMENT_TYPE_LABELS } from './movements';

describe('InventoryMovementsPage transfer label', () => {
  it('should label a transfer movement as Traslado when history renders', () => {
    expect(MOVEMENT_TYPE_LABELS[MovementType.Transfer]).toBe('Traslado');
  });
});
