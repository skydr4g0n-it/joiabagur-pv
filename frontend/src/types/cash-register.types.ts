/**
 * Cash register (EP8) API types
 */

export enum CashMovementType {
  Opening = 0,
  CashIn = 1,
  CashOut = 2,
  Closing = 3,
}

export interface CashRegisterStatus {
  allowCashRegister: boolean;
  isOpen: boolean;
  currentCash: number;
  expectedCash: number | null;
  lastCloseAmount: number | null;
  hasLeftoverOpenSession: boolean;
}

export interface CashCountRequest {
  countedAmount: number;
  comment?: string;
  confirmDiscrepancy?: boolean;
}

export interface CashAdjustmentRequest {
  amount: number;
  reason: string;
}

export interface CashMovement {
  id: string;
  movementType: CashMovementType;
  amount: number;
  reason?: string | null;
  movementDate: string;
  userName: string;
  hasDiscrepancy: boolean;
  discrepancyComment?: string | null;
  discrepancyExpectedAmount?: number | null;
  discrepancyCountedAmount?: number | null;
  discrepancyDifference?: number | null;
}

export interface CashMovementList {
  items: CashMovement[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface CashRegisterDiscrepancyPayload {
  expectedAmount: number;
  countedAmount: number;
}

export const CASH_REGISTER_CLOSED_MESSAGE = 'Hay que abrir la caja antes de continuar.';