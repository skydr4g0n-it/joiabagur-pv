import type { CashMovement } from '@/types/cash-register.types';

export interface CashMovementDiscrepancyDetails {
  expectedAmount: number;
  countedAmount: number;
  difference: number;
}

function readNumber(value: unknown): number | undefined {
  if (typeof value === 'number' && !Number.isNaN(value)) {
    return value;
  }
  return undefined;
}

function readRawNumber(
  raw: Record<string, unknown>,
  camel: string,
  pascal: string,
): number | undefined {
  return readNumber(raw[camel]) ?? readNumber(raw[pascal]);
}

/** Resolves discrepancy amounts from API fields (camelCase or PascalCase). */
export function resolveCashMovementDiscrepancy(
  movement: CashMovement,
): CashMovementDiscrepancyDetails | null {
  if (!movement.hasDiscrepancy) {
    return null;
  }

  const raw = movement as CashMovement & Record<string, unknown>;
  let expected =
    readNumber(movement.discrepancyExpectedAmount) ??
    readRawNumber(raw, 'discrepancyExpectedAmount', 'DiscrepancyExpectedAmount');
  let counted =
    readNumber(movement.discrepancyCountedAmount) ??
    readRawNumber(raw, 'discrepancyCountedAmount', 'DiscrepancyCountedAmount') ??
    movement.amount;
  let difference =
    readNumber(movement.discrepancyDifference) ??
    readRawNumber(raw, 'discrepancyDifference', 'DiscrepancyDifference');

  if (difference == null && expected != null) {
    difference = counted - expected;
  }
  if (expected == null && difference != null) {
    expected = counted - difference;
  }
  if (difference == null || expected == null) {
    return null;
  }

  return { expectedAmount: expected, countedAmount: counted, difference };
}

export function formatDiscrepancyDifference(difference: number): string {
  const abs = new Intl.NumberFormat('es-ES', { style: 'currency', currency: 'EUR' }).format(
    Math.abs(difference),
  );
  if (difference > 0) return `+${abs}`;
  if (difference < 0) return `−${abs}`;
  return abs;
}