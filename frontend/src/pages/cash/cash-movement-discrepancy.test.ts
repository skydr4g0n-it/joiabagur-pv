import { describe, expect, it } from 'vitest';
import {
  formatDiscrepancyDifference,
  resolveCashMovementDiscrepancy,
} from '@/pages/cash/cash-movement-discrepancy';
import { CashMovementType, type CashMovement } from '@/types/cash-register.types';

describe('resolveCashMovementDiscrepancy', () => {
  const base: CashMovement = {
    id: '1',
    movementType: CashMovementType.Closing,
    amount: 80,
    movementDate: '',
    userName: 'u',
    hasDiscrepancy: true,
  };

  it('uses discrepancyDifference when present', () => {
    const details = resolveCashMovementDiscrepancy({
      ...base,
      discrepancyDifference: -20,
    });
    expect(details).toEqual({
      expectedAmount: 100,
      countedAmount: 80,
      difference: -20,
    });
  });

  it('derives difference from expected and counted amounts', () => {
    const details = resolveCashMovementDiscrepancy({
      ...base,
      discrepancyExpectedAmount: 155,
      discrepancyCountedAmount: 100,
    });
    expect(details?.difference).toBe(-55);
  });

  it('reads PascalCase API fields', () => {
    const details = resolveCashMovementDiscrepancy({
      ...base,
      DiscrepancyDifference: -20,
    } as CashMovement & Record<string, unknown>);
    expect(details?.difference).toBe(-20);
  });
});

describe('formatDiscrepancyDifference', () => {
  it('prefixes sign for non-zero values', () => {
    expect(formatDiscrepancyDifference(-20)).toMatch(/^−/);
    expect(formatDiscrepancyDifference(5)).toMatch(/^\+/);
  });
});