/**
 * Client validation for cash open/close count dialogs.
 */

export type CountResolutionMode = 'favorableRecount' | 'confirmDiscrepancy';

export function parseCountAmount(value: string): number {
  const normalized = value.replace(',', '.');
  const n = Number.parseFloat(normalized);
  return Number.isFinite(n) ? n : Number.NaN;
}

export function amountsEqual(a: number, b: number): boolean {
  return Math.round(a * 100) === Math.round(b * 100);
}

export type ValidateCountSubmitInput = {
  amount: number;
  expectedReference: number | null;
  resolution: CountResolutionMode;
  comment: string;
  hasResolutionChoice: boolean;
};

export type ValidateCountSubmitResult =
  | { ok: true; confirmDiscrepancy: boolean; comment?: string }
  | { ok: false; formError: string };

export function validateCountSubmit(
  input: ValidateCountSubmitInput,
  formatMoney: (amount: number) => string,
): ValidateCountSubmitResult {
  if (!input.hasResolutionChoice || input.expectedReference == null) {
    return { ok: true, confirmDiscrepancy: false };
  }

  const expected = input.expectedReference;

  if (input.resolution === 'favorableRecount') {
    if (!amountsEqual(input.amount, expected)) {
      return {
        ok: false,
        formError: `El importe debe coincidir con lo esperado (${formatMoney(expected)}).`,
      };
    }
    return { ok: true, confirmDiscrepancy: false };
  }

  if (amountsEqual(input.amount, expected)) {
    return {
      ok: false,
      formError: 'No hay descuadre con ese importe. Elija «Recuento favorable».',
    };
  }

  if (!input.comment.trim()) {
    return {
      ok: false,
      formError: 'Debe indicar un comentario para confirmar el descuadre.',
    };
  }

  return { ok: true, confirmDiscrepancy: true, comment: input.comment.trim() };
}