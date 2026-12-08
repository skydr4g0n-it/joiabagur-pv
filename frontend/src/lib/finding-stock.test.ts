import { describe, expect, it } from 'vitest';
import { findingStockShort } from './finding-price';

describe('finding checkout stock', () => {
  it('should disable checkout when the selected chain quantity is short', () => {
    expect(findingStockShort(2, 1)).toBe(true);
    expect(findingStockShort(2, 4)).toBe(false);
  });
});
