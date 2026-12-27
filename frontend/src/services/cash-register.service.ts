/**
 * Cash register API service
 */

import { apiClient } from './api.service';
import type { ApiError } from '@/types/api.types';
import {
  CashMovementType,
  type CashMovement,
  type CashAdjustmentRequest,
  type CashCountRequest,
  type CashMovementList,
  type CashRegisterDiscrepancyPayload,
  type CashRegisterStatus,
} from '@/types/cash-register.types';

function readString(value: unknown): string | undefined {
  return typeof value === 'string' ? value : undefined;
}

function readNumber(value: unknown): number | undefined {
  return typeof value === 'number' && !Number.isNaN(value) ? value : undefined;
}

function mapCashMovement(raw: Record<string, unknown>): CashMovement {
  const amount = readNumber(raw.amount) ?? readNumber(raw.Amount) ?? 0;
  const counted =
    readNumber(raw.discrepancyCountedAmount) ?? readNumber(raw.DiscrepancyCountedAmount) ?? amount;
  const expected =
    readNumber(raw.discrepancyExpectedAmount) ?? readNumber(raw.DiscrepancyExpectedAmount);
  let difference =
    readNumber(raw.discrepancyDifference) ?? readNumber(raw.DiscrepancyDifference);
  if (difference == null && expected != null) {
    difference = counted - expected;
  }

  return {
    id: readString(raw.id) ?? readString(raw.Id) ?? '',
    movementType: (readNumber(raw.movementType) ??
      readNumber(raw.MovementType) ??
      CashMovementType.Opening) as CashMovementType,
    amount,
    reason: readString(raw.reason) ?? readString(raw.Reason) ?? null,
    movementDate: readString(raw.movementDate) ?? readString(raw.MovementDate) ?? '',
    userName: readString(raw.userName) ?? readString(raw.UserName) ?? '',
    hasDiscrepancy: Boolean(raw.hasDiscrepancy ?? raw.HasDiscrepancy),
    discrepancyComment:
      readString(raw.discrepancyComment) ?? readString(raw.DiscrepancyComment) ?? null,
    discrepancyExpectedAmount: expected ?? null,
    discrepancyCountedAmount: counted,
    discrepancyDifference: difference ?? null,
  };
}

function mapCashMovementList(raw: Record<string, unknown>): CashMovementList {
  const itemsRaw = raw.items ?? raw.Items;
  const items = Array.isArray(itemsRaw)
    ? itemsRaw.map((item) => mapCashMovement(item as Record<string, unknown>))
    : [];

  return {
    items,
    page: readNumber(raw.page) ?? readNumber(raw.Page) ?? 1,
    pageSize: readNumber(raw.pageSize) ?? readNumber(raw.PageSize) ?? 20,
    totalCount: readNumber(raw.totalCount) ?? readNumber(raw.TotalCount) ?? items.length,
    totalPages: readNumber(raw.totalPages) ?? readNumber(raw.TotalPages) ?? 1,
  };
}

function basePath(pointOfSaleId: string): string {
  return `/points-of-sale/${pointOfSaleId}/cash-register`;
}

export async function getCashRegisterStatus(pointOfSaleId: string): Promise<CashRegisterStatus> {
  const { data } = await apiClient.get<CashRegisterStatus>(basePath(pointOfSaleId));
  return data;
}

export async function openCashRegister(
  pointOfSaleId: string,
  request: CashCountRequest
): Promise<CashRegisterStatus> {
  const { data } = await apiClient.post<CashRegisterStatus>(`${basePath(pointOfSaleId)}/open`, request);
  return data;
}

export async function closeCashRegister(
  pointOfSaleId: string,
  request: CashCountRequest
): Promise<CashRegisterStatus> {
  const { data } = await apiClient.post<CashRegisterStatus>(`${basePath(pointOfSaleId)}/close`, request);
  return data;
}

export async function adjustCashRegister(
  pointOfSaleId: string,
  request: CashAdjustmentRequest
): Promise<CashRegisterStatus> {
  const { data } = await apiClient.post<CashRegisterStatus>(
    `${basePath(pointOfSaleId)}/adjustments`,
    request
  );
  return data;
}

export interface CashMovementListFilters {
  from?: string;
  to?: string;
}

export async function getCashMovements(
  pointOfSaleId: string,
  page = 1,
  pageSize = 20,
  filters?: CashMovementListFilters,
): Promise<CashMovementList> {
  const params: Record<string, string | number> = { page, pageSize };
  if (filters?.from) params.from = filters.from;
  if (filters?.to) params.to = filters.to;

  const { data } = await apiClient.get<Record<string, unknown>>(
    `${basePath(pointOfSaleId)}/movements`,
    { params },
  );
  return mapCashMovementList(data);
}

export function getCashRegisterDiscrepancy(error: unknown): CashRegisterDiscrepancyPayload | null {
  const apiErr = error as ApiError;
  if (apiErr?.cashRegisterDiscrepancy) {
    return apiErr.cashRegisterDiscrepancy;
  }
  const axiosShape = error as { response?: { status?: number; data?: CashRegisterDiscrepancyPayload } };
  if (axiosShape?.response?.status === 409 && axiosShape.response.data) {
    return axiosShape.response.data;
  }
  return null;
}

export function isCashRegisterDiscrepancy(error: unknown): boolean {
  return getCashRegisterDiscrepancy(error) !== null;
}

export const cashRegisterService = {
  getStatus: getCashRegisterStatus,
  open: openCashRegister,
  close: closeCashRegister,
  adjust: adjustCashRegister,
  getMovements: getCashMovements,
};