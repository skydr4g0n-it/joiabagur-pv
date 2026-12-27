import { describe, it, expect } from 'vitest';
import { amountsEqual, parseCountAmount, validateCountSubmit } from './cash-count-resolution';

const eur = (n: number) => `${n.toFixed(2)} €`;

describe('cash-count-resolution', () => {
  it('parses decimal amounts', () => {
    expect(parseCountAmount('155,50')).toBe(155.5);
    expect(parseCountAmount('100')).toBe(100);
  });

  it('allows favorable recount when amount matches expected', () => {
    const result = validateCountSubmit(
      {
        amount: 155,
        expectedReference: 155,
        resolution: 'favorableRecount',
        comment: '',
        hasResolutionChoice: true,
      },
      eur,
    );
    expect(result).toEqual({ ok: true, confirmDiscrepancy: false });
  });

  it('rejects favorable recount when amount differs', () => {
    const result = validateCountSubmit(
      {
        amount: 100,
        expectedReference: 155,
        resolution: 'favorableRecount',
        comment: '',
        hasResolutionChoice: true,
      },
      eur,
    );
    expect(result.ok).toBe(false);
  });

  it('requires comment when confirming discrepancy', () => {
    const result = validateCountSubmit(
      {
        amount: 100,
        expectedReference: 155,
        resolution: 'confirmDiscrepancy',
        comment: '',
        hasResolutionChoice: true,
      },
      eur,
    );
    expect(result.ok).toBe(false);
    if (!result.ok) {
      expect(result.formError).toMatch(/comentario/i);
    }
  });

  it('accepts confirm discrepancy with comment', () => {
    const result = validateCountSubmit(
      {
        amount: 100,
        expectedReference: 155,
        resolution: 'confirmDiscrepancy',
        comment: 'Faltaba efectivo',
        hasResolutionChoice: true,
      },
      eur,
    );
    expect(result).toEqual({
      ok: true,
      confirmDiscrepancy: true,
      comment: 'Faltaba efectivo',
    });
  });

  it('rejects confirm discrepancy when amount matches expected', () => {
    const result = validateCountSubmit(
      {
        amount: 155,
        expectedReference: 155,
        resolution: 'confirmDiscrepancy',
        comment: 'innecesario',
        hasResolutionChoice: true,
      },
      eur,
    );
    expect(result.ok).toBe(false);
    if (!result.ok) {
      expect(result.formError).toMatch(/recuento favorable/i);
    }
  });

  it('skips resolution rules when there is no reference amount', () => {
    const result = validateCountSubmit(
      {
        amount: 80,
        expectedReference: null,
        resolution: 'confirmDiscrepancy',
        comment: '',
        hasResolutionChoice: false,
      },
      eur,
    );
    expect(result).toEqual({ ok: true, confirmDiscrepancy: false });
  });

  it('compares amounts with cent precision', () => {
    expect(amountsEqual(155.001, 155)).toBe(true);
  });
});