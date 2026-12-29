import type { ApiError } from '@/types/api.types';

/** Best-effort API error message for toast copy (validation arrays, message, error). */
export function readApiErrorMessage(error: unknown, fallback: string): string {
  const apiErr = error as ApiError;
  if (
    apiErr?.message &&
    !apiErr.message.startsWith('Request failed with status code') &&
    apiErr.message !== 'Network Error'
  ) {
    return apiErr.message;
  }

  const data = (error as { response?: { data?: unknown } })?.response?.data;
  if (!data || typeof data !== 'object') {
    return fallback;
  }

  const record = data as Record<string, unknown>;
  if (typeof record.message === 'string' && record.message.trim()) {
    return record.message;
  }
  if (typeof record.Message === 'string' && record.Message.trim()) {
    return record.Message;
  }
  if (typeof record.error === 'string' && record.error.trim()) {
    return record.error;
  }
  if (Array.isArray(record.errors) && record.errors.length > 0) {
    return String(record.errors[0]);
  }

  return fallback;
}