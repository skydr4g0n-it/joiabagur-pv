/**
 * Returns Module Types (EP5)
 */

/**
 * Return category enum values.
 */
export enum ReturnCategory {
  Defectuoso = 1,
  TamañoIncorrecto = 2,
  NoSatisfecho = 3,
  Otro = 4,
}

/**
 * Category display names mapping.
 */
export const ReturnCategoryLabels: Record<ReturnCategory, string> = {
  [ReturnCategory.Defectuoso]: 'Defectuoso',
  [ReturnCategory.TamañoIncorrecto]: 'Tamaño Incorrecto',
  [ReturnCategory.NoSatisfecho]: 'No Satisfecho',
  [ReturnCategory.Otro]: 'Otro',
};

export enum ReturnSettlementType {
  MoneyRefund = 1,
  GiftCard = 2,
  Exchange = 3,
}

export const ReturnSettlementTypeLabels: Record<ReturnSettlementType, string> = {
  [ReturnSettlementType.MoneyRefund]: 'Reembolso en dinero',
  [ReturnSettlementType.GiftCard]: 'Nueva tarjeta regalo',
  [ReturnSettlementType.Exchange]: 'Cambio por otro producto',
};

export const INSUFFICIENT_CASH_FOR_REFUND_MESSAGE =
  'No hay suficiente efectivo en caja para realizar el reembolso.';

export enum ClassicExchangeDifferenceCompensation {
  None = 0,
  GiftCard = 1,
  MoneyRefund = 2,
}

export const ClassicExchangeDifferenceCompensationLabels: Record<
  ClassicExchangeDifferenceCompensation,
  string
> = {
  [ClassicExchangeDifferenceCompensation.None]: 'Sin compensación',
  [ClassicExchangeDifferenceCompensation.GiftCard]: 'Tarjeta regalo por la diferencia',
  [ClassicExchangeDifferenceCompensation.MoneyRefund]: 'Reembolso de la diferencia',
};

/**
 * Sale association for creating a return.
 */
export interface SaleAssociationRequest {
  saleId: string;
  quantity: number;
}

export interface ReturnGiftCardSettlementRequest {
  expiryDate: string;
  holderName?: string;
}

export interface ClassicExchangeReplacementRequest {
  productId: string;
  quantity: number;
  componentId?: string;
  declinedFinding?: boolean;
}

export interface ClassicExchangeSettlementRequest {
  paymentMethodId: string;
  differenceCompensation?: ClassicExchangeDifferenceCompensation;
  newProducts: ClassicExchangeReplacementRequest[];
}

/**
 * Request to create a new return.
 */
export interface CreateReturnRequest {
  productId: string;
  pointOfSaleId: string;
  quantity: number;
  category: ReturnCategory;
  reason?: string;
  saleAssociations: SaleAssociationRequest[];
  photoBase64?: string;
  photoFileName?: string;
  settlementType: ReturnSettlementType;
  refundPaymentMethodId?: string;
  giftCardSettlement?: ReturnGiftCardSettlementRequest;
  exchange?: ClassicExchangeSettlementRequest;
}

/**
 * Response from creating a return.
 */
export interface CreateReturnResponse {
  returnData: Return;
  newStockQuantity?: number;
}

/**
 * Return-sale association details.
 */
export interface ReturnSale {
  saleId: string;
  saleDate: string;
  quantity: number;
  unitPrice: number;
  subtotal: number;
  paymentMethodName: string;
}

/**
 * Return details.
 */
export interface Return {
  id: string;
  productId: string;
  productSku: string;
  productName: string;
  pointOfSaleId: string;
  pointOfSaleName: string;
  userId: string;
  userName: string;
  quantity: number;
  category: ReturnCategory;
  categoryName: string;
  reason?: string;
  totalValue: number;
  hasPhoto: boolean;
  returnDate: string;
  createdAt: string;
  associatedSales: ReturnSale[];
  settlementType?: ReturnSettlementType;
  refundPaymentMethodId?: string;
  refundPaymentMethodName?: string;
  settlementGiftCardId?: string;
  exchangeCashDue?: number;
  exchangeDifferenceAmount?: number;
  exchangeDifferenceCompensation?: ClassicExchangeDifferenceCompensation;
}

/**
 * Request for returns history with filters.
 */
export interface ReturnsHistoryFilterRequest {
  startDate?: string;
  endDate?: string;
  pointOfSaleId?: string;
  productId?: string;
  page?: number;
  pageSize?: number;
}

/**
 * Paginated returns history response.
 */
export interface ReturnsHistoryResponse {
  returns: Return[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

/**
 * Eligible sale for return.
 */
export interface EligibleSale {
  saleId: string;
  saleDate: string;
  originalQuantity: number;
  returnedQuantity: number;
  availableForReturn: number;
  unitPrice: number;
  paymentMethodName: string;
  paymentMethodId: string;
  daysRemaining: number;
  giftCardCode?: string | null;
  giftCardId?: string | null;
}

/**
 * Response for eligible sales query.
 */
export interface EligibleSalesResponse {
  eligibleSales: EligibleSale[];
  totalAvailableForReturn: number;
  defaultRefundPaymentMethodId?: string | null;
}
