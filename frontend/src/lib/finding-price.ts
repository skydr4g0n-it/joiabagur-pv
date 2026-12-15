/**
 * Sale finding price: official product price plus the master sale-price delta.
 * A null master sale price counts as 0. The default finding keeps the official price.
 */
export interface FindingPriceInput {
  officialPrice: number;
  defaultSalePrice: number | null;
  selectedSalePrice: number | null;
  declinedFinding: boolean;
  selectionEnabled: boolean;
  explicitPrice?: number | null;
  allowManualPriceEdit?: boolean;
}

export function resolveFindingPrice(input: FindingPriceInput): number {
  const defaultSale = input.defaultSalePrice ?? 0;
  const selectedSale = input.selectedSalePrice ?? 0;
  let delta = 0;
  if (input.selectionEnabled) {
    delta = input.declinedFinding ? -defaultSale : selectedSale - defaultSale;
  }
  const base = roundMoney(input.officialPrice + delta);
  if (
    input.allowManualPriceEdit &&
    input.explicitPrice != null &&
    !Number.isNaN(input.explicitPrice) &&
    roundMoney(input.explicitPrice) !== base
  ) {
    return roundMoney(input.explicitPrice);
  }
  return base;
}

export function findingKindForPiece(pieceTypeCode: string | null | undefined): number | null {
  switch ((pieceTypeCode ?? '').toLowerCase()) {
    case 'pulsera':
      return 4;
    case 'colgante':
      return 3;
    case 'pendientes':
      return 6;
    default:
      return null;
  }
}

export function pieceTypeCodeFromProduct(product: {
  jewelryPieceTypeDisplayName?: string | null;
} | null | undefined): string | null {
  const name = product?.jewelryPieceTypeDisplayName?.trim().toLowerCase() ?? '';
  if (name === 'pulsera' || name === 'colgante' || name === 'pendientes') return name;
  return null;
}

export function roundMoney(value: number): number {
  return Math.round((value + Number.EPSILON) * 100) / 100;
}

export interface FindingOption {
  id: string;
  description: string;
  salePrice: number | null;
  quantity: number;
}

export interface FindingChoice {
  componentId: string | null;
  declinedFinding: boolean;
}

const EMPTY_LABEL: Record<string, string> = {
  pulsera: 'Sin fornitura de pulsera/tobillera',
  colgante: 'Sin fornitura de colgante',
  pendientes: 'Sin aros',
};

export function emptyFindingLabel(pieceTypeCode: string | null | undefined): string | null {
  if (!pieceTypeCode) return null;
  return EMPTY_LABEL[pieceTypeCode] ?? null;
}

/** Show the selector only when the POS allows it and some matching finding is in stock. */
export function findingSelectorVisible(
  selectionEnabled: boolean,
  options: FindingOption[],
): boolean {
  return selectionEnabled && options.some((option) => option.quantity > 0);
}

export function initialFindingChoice(
  options: FindingOption[],
  defaultId: string | null,
): FindingChoice {
  const inStock = options.filter((option) => option.quantity > 0);
  const preferred = inStock.find((option) => option.id === defaultId);
  if (preferred) return { componentId: preferred.id, declinedFinding: false };
  return { componentId: null, declinedFinding: true };
}

/** True when the chosen finding cannot cover the requested quantity. */
export function findingStockShort(requested: number, available: number | null): boolean {
  if (available == null) return false;
  return available < requested;
}

export function associatedFindingAvailable(
  options: FindingOption[],
  defaultId: string | null,
): number | null {
  if (options.length === 0) return null;
  if (options.length === 1) return options[0].quantity;
  const preferred = options.find((option) => option.id === defaultId);
  return preferred ? preferred.quantity : 0;
}

export function checkoutBlockedByFinding(input: {
  selectionEnabled: boolean;
  options: FindingOption[];
  defaultId: string | null;
  choice: FindingChoice | null;
  requested: number;
}): boolean {
  const visible = findingSelectorVisible(input.selectionEnabled, input.options);
  if (visible) {
    if (!input.choice || input.choice.declinedFinding || !input.choice.componentId) return false;
    const selected = input.options.find((option) => option.id === input.choice?.componentId);
    return findingStockShort(input.requested, selected?.quantity ?? 0);
  }
  if (!input.selectionEnabled) {
    return findingStockShort(
      input.requested,
      associatedFindingAvailable(input.options, input.defaultId),
    );
  }
  return false;
}

export function saleComponentPayload(
  selectionEnabled: boolean,
  selectorVisible: boolean,
  choice: FindingChoice | null,
): { componentId?: string; declinedFinding?: boolean } {
  if (!selectionEnabled || !selectorVisible || !choice) return {};
  if (choice.declinedFinding || !choice.componentId) return { declinedFinding: true };
  return { componentId: choice.componentId };
}
