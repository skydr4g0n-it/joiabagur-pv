import { describe, it, expect } from 'vitest';
import { getCashRegisterDiscrepancy, isCashRegisterDiscrepancy } from '@/services/cash-register.service';

describe('getCashRegisterDiscrepancy', () => {
  it('reads amounts from ApiError shaped rejections', () => {
    const error = {
      message: 'Conflict',
      statusCode: 409,
      cashRegisterDiscrepancy: { expectedAmount: 155, countedAmount: 100 },
    };
    expect(isCashRegisterDiscrepancy(error)).toBe(true);
    expect(getCashRegisterDiscrepancy(error)).toEqual({
      expectedAmount: 155,
      countedAmount: 100,
    });
  });

  it('reads amounts from raw axios errors in tests', () => {
    const error = {
      response: { status: 409, data: { expectedAmount: 10, countedAmount: 8 } },
    };
    expect(getCashRegisterDiscrepancy(error)).toEqual({
      expectedAmount: 10,
      countedAmount: 8,
    });
  });
});