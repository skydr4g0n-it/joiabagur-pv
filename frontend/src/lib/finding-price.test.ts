import { describe, expect, it } from 'vitest';
import {
  emptyFindingLabel,
  findingSelectorVisible,
  initialFindingChoice,
  resolveFindingPrice,
} from './finding-price';

const chains = [
  { id: 'a', description: 'Cadena A', salePrice: 10, quantity: 4 },
  { id: 'b', description: 'Cadena B', salePrice: 20, quantity: 2 },
  { id: 'c', description: 'Cadena C', salePrice: 5, quantity: 0 },
];

describe('resolveFindingPrice', () => {
  it('should keep the official price when the default chain is selected', () => {
    expect(
      resolveFindingPrice({
        officialPrice: 100,
        defaultSalePrice: 10,
        selectedSalePrice: 10,
        declinedFinding: false,
        selectionEnabled: true,
      }),
    ).toBe(100);
  });

  it('should add the difference when a dearer chain is selected', () => {
    expect(
      resolveFindingPrice({
        officialPrice: 100,
        defaultSalePrice: 10,
        selectedSalePrice: 20,
        declinedFinding: false,
        selectionEnabled: true,
      }),
    ).toBe(110);
  });

  it('should subtract the default sale price when the operator chooses sin cadena', () => {
    expect(
      resolveFindingPrice({
        officialPrice: 100,
        defaultSalePrice: 10,
        selectedSalePrice: null,
        declinedFinding: true,
        selectionEnabled: true,
      }),
    ).toBe(90);
  });

  it('should price a sale with selection off at the official price', () => {
    expect(
      resolveFindingPrice({
        officialPrice: 100,
        defaultSalePrice: 10,
        selectedSalePrice: 20,
        declinedFinding: true,
        selectionEnabled: false,
      }),
    ).toBe(100);
  });

  it('should price a new pendant from the chain sale-price delta', () => {
    expect(
      resolveFindingPrice({
        officialPrice: 100,
        defaultSalePrice: 10,
        selectedSalePrice: 20,
        declinedFinding: false,
        selectionEnabled: true,
      }),
    ).toBe(110);
  });
});

describe('finding selector', () => {
  it('should hide the selector when every chain has zero stock', () => {
    expect(
      findingSelectorVisible(
        true,
        chains.map((chain) => ({ ...chain, quantity: 0 })),
      ),
    ).toBe(false);
  });

  it('preselects the default chain when it is in stock', () => {
    expect(initialFindingChoice(chains, 'a')).toEqual({
      componentId: 'a',
      declinedFinding: false,
    });
  });

  it('should offer Sin fornitura de colgante when the piece is a colgante', () => {
    expect(emptyFindingLabel('colgante')).toBe('Sin fornitura de colgante');
  });

  it('preselects sin cadena when the default is out of stock', () => {
    expect(initialFindingChoice(chains, 'c')).toEqual({
      componentId: null,
      declinedFinding: true,
    });
  });
});
