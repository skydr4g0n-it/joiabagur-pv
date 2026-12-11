import { roundMoney } from '@/lib/finding-price';
import type { CartLine } from '@/types/sales.types';

type CartLinePricing = Pick<CartLine, 'price' | 'chargedPrice' | 'productPrice'>;

/** Unit price shown in cart UI and totals: manual override wins over component-adjusted base. */
export function cartLineUnitPrice(line: CartLinePricing): number {
  return line.price ?? line.chargedPrice ?? line.productPrice;
}

/** Price sent to bulk checkout when it differs from the server-computed base. */
export function cartLineExplicitBulkPrice(line: CartLinePricing): number | undefined {
  if (line.price === undefined) return undefined;
  const base = line.chargedPrice ?? line.productPrice;
  return roundMoney(line.price) !== roundMoney(base) ? line.price : undefined;
}