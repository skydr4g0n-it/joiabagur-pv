import { describe, expect, it } from 'vitest';
import { readApiErrorMessage } from '@/lib/api-error-message';

describe('readApiErrorMessage', () => {
  it('reads message from validation errors array', () => {
    const error = {
      response: { data: { errors: ['Stock insuficiente para Anillo (SKU1). Disponible: 0'] } },
    };
    expect(readApiErrorMessage(error, 'fallback')).toContain('Stock insuficiente');
  });

  it('reads message field from API payload', () => {
    const error = { response: { data: { message: 'El producto de reemplazo no es válido.' } } };
    expect(readApiErrorMessage(error, 'fallback')).toBe('El producto de reemplazo no es válido.');
  });
});