/**
 * Default expiry for gift-card settlement on a return (mirrors backend ReturnGiftCardSettlementDefaults).
 */
export function computeDefaultReturnGiftCardExpiry(daysRemainingPerSale: number[]): string {
  const tomorrowUtc = () => {
    const d = new Date();
    d.setUTCDate(d.getUTCDate() + 1);
    return d.toISOString().slice(0, 10);
  };

  if (daysRemainingPerSale.length === 0) {
    return tomorrowUtc();
  }

  const minDays = Math.min(...daysRemainingPerSale);
  if (minDays <= 0) {
    return tomorrowUtc();
  }

  const d = new Date();
  d.setUTCDate(d.getUTCDate() + minDays);
  return d.toISOString().slice(0, 10);
}

export function minReturnGiftCardExpiryDateUtc(): string {
  const d = new Date();
  d.setUTCDate(d.getUTCDate() + 1);
  return d.toISOString().slice(0, 10);
}