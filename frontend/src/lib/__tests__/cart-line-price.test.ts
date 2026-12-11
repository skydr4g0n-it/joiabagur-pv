import { describe, it, expect } from 'vitest';
import { cartLineExplicitBulkPrice, cartLineUnitPrice } from '../cart-line-price';

describe('cartLineUnitPrice', () => {
  it('prefers manual override over component-adjusted charged price', () => {
    expect(
      cartLineUnitPrice({ productPrice: 100, chargedPrice: 130, price: 95 }),
    ).toBe(95);
  });

  it('uses charged price when there is no override', () => {
    expect(cartLineUnitPrice({ productPrice: 100, chargedPrice: 130 })).toBe(130);
  });

  it('falls back to catalog price', () => {
    expect(cartLineUnitPrice({ productPrice: 100 })).toBe(100);
  });
});

describe('cartLineExplicitBulkPrice', () => {
  it('returns override when it differs from charged base', () => {
    expect(
      cartLineExplicitBulkPrice({ productPrice: 100, chargedPrice: 130, price: 95 }),
    ).toBe(95);
  });

  it('omits price when override matches charged base', () => {
    expect(
      cartLineExplicitBulkPrice({ productPrice: 100, chargedPrice: 130, price: 130 }),
    ).toBeUndefined();
  });

  it('omits price when no override', () => {
    expect(cartLineExplicitBulkPrice({ productPrice: 100, chargedPrice: 130 })).toBeUndefined();
  });
});