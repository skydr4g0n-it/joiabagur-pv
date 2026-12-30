/**
 * Settlement choice and fields for classic (uncovered) returns.
 */
import { useCallback, useEffect, useMemo, useState, type Dispatch, type SetStateAction } from 'react';
import { Link } from 'react-router-dom';
import { Plus, Search, Trash2, Package } from 'lucide-react';

import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Label } from '@/components/ui/label';
import { Input } from '@/components/ui/input';
import { Button } from '@/components/ui/button';
import { Alert, AlertDescription } from '@/components/ui/alert';
import { RadioGroup, RadioGroupItem } from '@/components/ui/radio-group';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select';

import { FindingChoiceField } from '@/components/sales/finding-choice';
import { formatCurrency } from '@/lib/format-currency';
import {
  checkoutBlockedByFinding,
  findingSelectorVisible,
  initialFindingChoice,
  pieceTypeCodeFromProduct,
  resolveFindingPrice,
  saleComponentPayload,
  type FindingChoice,
  type FindingOption,
} from '@/lib/finding-price';
import { computeDefaultReturnGiftCardExpiry, minReturnGiftCardExpiryDateUtc } from '@/lib/return-gift-card-expiry';
import { componentService } from '@/services/component.service';
import { componentInventoryService } from '@/services/component-inventory.service';
import { productService } from '@/services/product.service';
import { ROUTES } from '@/routing/routes';
import type { ProductListItem } from '@/types/product.types';
import type { EligibleSale } from '@/types/returns.types';
import {
  ReturnSettlementType,
  ReturnSettlementTypeLabels,
  INSUFFICIENT_CASH_FOR_REFUND_MESSAGE,
  ClassicExchangeDifferenceCompensation,
  ClassicExchangeDifferenceCompensationLabels,
} from '@/types/returns.types';

const GIFT_CARD_PAYMENT_CODE = 'GIFT_CARD';

export interface ClassicExchangeLineState {
  lineId: string;
  product: ProductListItem | null;
  quantity: number;
  findingOptions: FindingOption[];
  defaultFindingId: string | null;
  findingChoice: FindingChoice | null;
}

export interface ReturnSettlementStepProps {
  settlementType: ReturnSettlementType;
  onSettlementTypeChange: (value: ReturnSettlementType) => void;
  returnedProductId: string;
  returnedTotal: number;
  pointOfSaleId: string;
  allowComponentSelection: boolean;
  selectedUncoveredSales: EligibleSale[];
  defaultRefundPaymentMethodId?: string | null;
  refundPaymentMethodId: string;
  onRefundPaymentMethodIdChange: (id: string) => void;
  paymentMethods: { id: string; name: string }[];
  giftCardExpiry: string;
  onGiftCardExpiryChange: (value: string) => void;
  giftCardHolder: string;
  onGiftCardHolderChange: (value: string) => void;
  exchangePaymentMethodId: string;
  onExchangePaymentMethodIdChange: (id: string) => void;
  exchangeLines: ClassicExchangeLineState[];
  onExchangeLinesChange: Dispatch<SetStateAction<ClassicExchangeLineState[]>>;
  exchangeDifferenceCompensation: ClassicExchangeDifferenceCompensation;
  onExchangeDifferenceCompensationChange: (value: ClassicExchangeDifferenceCompensation) => void;
  cashRefundError?: string | null;
}

export function newExchangeLine(): ClassicExchangeLineState {
  return {
    lineId: globalThis.crypto?.randomUUID?.() ?? `line-${Date.now()}`,
    product: null,
    quantity: 1,
    findingOptions: [],
    defaultFindingId: null,
    findingChoice: null,
  };
}

export function ReturnSettlementStep({
  settlementType,
  onSettlementTypeChange,
  returnedProductId,
  returnedTotal,
  pointOfSaleId,
  allowComponentSelection,
  selectedUncoveredSales,
  defaultRefundPaymentMethodId,
  refundPaymentMethodId,
  onRefundPaymentMethodIdChange,
  paymentMethods,
  giftCardExpiry,
  onGiftCardExpiryChange,
  giftCardHolder,
  onGiftCardHolderChange,
  exchangePaymentMethodId,
  onExchangePaymentMethodIdChange,
  exchangeLines,
  onExchangeLinesChange,
  exchangeDifferenceCompensation,
  onExchangeDifferenceCompensationChange,
  cashRefundError,
}: ReturnSettlementStepProps) {
  const [productSearch, setProductSearch] = useState('');
  const [searchResults, setSearchResults] = useState<ProductListItem[]>([]);
  const [searchLoading, setSearchLoading] = useState(false);
  const [activeLineId, setActiveLineId] = useState<string | null>(null);

  useEffect(() => {
    if (settlementType !== ReturnSettlementType.MoneyRefund) return;
    if (refundPaymentMethodId) return;
    const fallback =
      defaultRefundPaymentMethodId ??
      selectedUncoveredSales[0]?.paymentMethodId ??
      paymentMethods[0]?.id ??
      '';
    if (fallback) {
      onRefundPaymentMethodIdChange(fallback);
    }
  }, [
    settlementType,
    defaultRefundPaymentMethodId,
    selectedUncoveredSales,
    paymentMethods,
    refundPaymentMethodId,
    onRefundPaymentMethodIdChange,
  ]);

  useEffect(() => {
    if (settlementType !== ReturnSettlementType.GiftCard) return;
    const days = selectedUncoveredSales.map((s) => s.daysRemaining);
    onGiftCardExpiryChange(computeDefaultReturnGiftCardExpiry(days));
  }, [settlementType, selectedUncoveredSales, onGiftCardExpiryChange]);

  useEffect(() => {
    const trimmed = productSearch.trim();
    if (!activeLineId || !pointOfSaleId || trimmed.length < 2) {
      setSearchResults([]);
      return;
    }

    setSearchLoading(true);
    const timeoutId = setTimeout(async () => {
      try {
        const results = await productService.searchProducts(trimmed, { pointOfSaleId });
        setSearchResults(
          results
            .filter((p) => p.id !== returnedProductId && (p.availableQuantity ?? 0) > 0)
            .slice(0, 10),
        );
      } catch {
        setSearchResults([]);
      } finally {
        setSearchLoading(false);
      }
    }, 300);

    return () => clearTimeout(timeoutId);
  }, [productSearch, activeLineId, returnedProductId, pointOfSaleId]);

  const loadFindingOptions = useCallback(
    async (product: ProductListItem, lineId: string) => {
      try {
        const piece = pieceTypeCodeFromProduct(product);
        const kind =
          piece === 'pulsera' ? 4 : piece === 'colgante' ? 3 : piece === 'pendientes' ? 6 : null;
        const [assignments, inventory] = await Promise.all([
          componentService.getProductComponents(product.id),
          componentInventoryService.list(pointOfSaleId),
        ]);
        const quantities = new Map(inventory.items.map((row) => [row.componentId, row.quantity]));
        const matching = kind == null ? [] : assignments.filter((item) => item.kind === kind);
        const options = matching.map((item) => ({
          id: item.componentId,
          description: item.componentDescription,
          salePrice: item.masterSalePrice,
          quantity: quantities.get(item.componentId) ?? 0,
        }));
        const defaultId = matching.find((item) => item.isDefault)?.componentId ?? null;
        onExchangeLinesChange((prev) =>
          prev.map((line) =>
            line.lineId === lineId
              ? {
                  ...line,
                  findingOptions: options,
                  defaultFindingId: defaultId,
                  findingChoice: initialFindingChoice(options, defaultId),
                }
              : line,
          ),
        );
      } catch {
        onExchangeLinesChange((prev) =>
          prev.map((line) =>
            line.lineId === lineId
              ? { ...line, findingOptions: [], defaultFindingId: null, findingChoice: null }
              : line,
          ),
        );
      }
    },
    [onExchangeLinesChange, pointOfSaleId],
  );

  const exchangeNewTotal = useMemo(() => {
    return exchangeLines.reduce((sum, line) => {
      if (!line.product) return sum;
      const piece = pieceTypeCodeFromProduct(line.product);
      const selectorVisible = findingSelectorVisible(allowComponentSelection, line.findingOptions);
      const selectedFinding = line.findingOptions.find((o) => o.id === line.findingChoice?.componentId);
      const defaultFinding = line.findingOptions.find((o) => o.id === line.defaultFindingId);
      const unit = resolveFindingPrice({
        officialPrice: line.product.price,
        defaultSalePrice: defaultFinding?.salePrice ?? null,
        selectedSalePrice: line.findingChoice?.declinedFinding
          ? null
          : selectedFinding?.salePrice ?? null,
        declinedFinding: line.findingChoice?.declinedFinding ?? false,
        selectionEnabled: selectorVisible,
      });
      return sum + unit * line.quantity;
    }, 0);
  }, [exchangeLines, allowComponentSelection]);

  const exchangeCashDue = Math.max(0, exchangeNewTotal - returnedTotal);
  const exchangeDifference = Math.max(0, returnedTotal - exchangeNewTotal);
  const cheaperExchange = exchangeNewTotal > 0 && exchangeNewTotal < returnedTotal;

  useEffect(() => {
    if (settlementType !== ReturnSettlementType.Exchange || !cheaperExchange) return;
    if (exchangeDifferenceCompensation !== ClassicExchangeDifferenceCompensation.GiftCard) return;
    const days = selectedUncoveredSales.map((s) => s.daysRemaining);
    onGiftCardExpiryChange(computeDefaultReturnGiftCardExpiry(days));
  }, [
    settlementType,
    cheaperExchange,
    exchangeDifferenceCompensation,
    selectedUncoveredSales,
    onGiftCardExpiryChange,
  ]);

  useEffect(() => {
    if (settlementType !== ReturnSettlementType.Exchange || !cheaperExchange) return;
    if (exchangeDifferenceCompensation !== ClassicExchangeDifferenceCompensation.MoneyRefund) return;
    if (refundPaymentMethodId) return;
    const fallback =
      defaultRefundPaymentMethodId ??
      selectedUncoveredSales[0]?.paymentMethodId ??
      paymentMethods[0]?.id ??
      '';
    if (fallback) {
      onRefundPaymentMethodIdChange(fallback);
    }
  }, [
    settlementType,
    cheaperExchange,
    exchangeDifferenceCompensation,
    defaultRefundPaymentMethodId,
    selectedUncoveredSales,
    paymentMethods,
    refundPaymentMethodId,
    onRefundPaymentMethodIdChange,
  ]);

  const clearLineProduct = (lineId: string) => {
    onExchangeLinesChange((prev) =>
      prev.map((line) =>
        line.lineId === lineId
          ? {
              ...line,
              product: null,
              quantity: 1,
              findingOptions: [],
              defaultFindingId: null,
              findingChoice: null,
            }
          : line,
      ),
    );
    setActiveLineId(lineId);
    setProductSearch('');
    setSearchResults([]);
  };

  const pickProductForLine = (lineId: string, product: ProductListItem) => {
    if ((product.availableQuantity ?? 0) <= 0) {
      return;
    }
    setProductSearch('');
    setSearchResults([]);
    setActiveLineId(null);
    onExchangeLinesChange((prev) =>
      prev.map((line) =>
        line.lineId === lineId ? { ...line, product, quantity: Math.max(1, line.quantity) } : line,
      ),
    );
    void loadFindingOptions(product, lineId);
  };

  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-lg">4. Liquidación</CardTitle>
        <CardDescription>
          Elija cómo se compensa al cliente por el importe devuelto ({formatCurrency(returnedTotal)})
        </CardDescription>
      </CardHeader>
      <CardContent className="space-y-6">
        <RadioGroup
          value={String(settlementType)}
          onValueChange={(v) => onSettlementTypeChange(Number(v) as ReturnSettlementType)}
          className="space-y-3"
        >
          {(
            [
              ReturnSettlementType.MoneyRefund,
              ReturnSettlementType.GiftCard,
              ReturnSettlementType.Exchange,
            ] as const
          ).map((type) => (
            <div key={type} className="flex items-center space-x-2 rounded-lg border p-3">
              <RadioGroupItem value={String(type)} id={`settlement-${type}`} />
              <Label htmlFor={`settlement-${type}`} className="cursor-pointer font-medium">
                {ReturnSettlementTypeLabels[type]}
              </Label>
            </div>
          ))}
        </RadioGroup>

        {settlementType === ReturnSettlementType.MoneyRefund && (
          <div className="space-y-2">
            <Label>Método de reembolso</Label>
            <Select value={refundPaymentMethodId} onValueChange={onRefundPaymentMethodIdChange}>
              <SelectTrigger data-testid="refund-payment-method">
                <SelectValue placeholder="Seleccionar método" />
              </SelectTrigger>
              <SelectContent>
                {paymentMethods.map((pm) => (
                  <SelectItem key={pm.id} value={pm.id}>
                    {pm.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
            {cashRefundError && (
              <Alert variant="destructive">
                <AlertDescription>
                  {cashRefundError === INSUFFICIENT_CASH_FOR_REFUND_MESSAGE
                    ? cashRefundError
                    : cashRefundError}
                </AlertDescription>
              </Alert>
            )}
          </div>
        )}

        {settlementType === ReturnSettlementType.GiftCard && (
          <div className="space-y-4">
            <div className="space-y-2">
              <Label>Fecha de caducidad</Label>
              <Input
                type="date"
                min={minReturnGiftCardExpiryDateUtc()}
                value={giftCardExpiry}
                onChange={(e) => onGiftCardExpiryChange(e.target.value)}
                data-testid="gift-card-expiry"
              />
            </div>
            <div className="space-y-2">
              <Label>Titular (opcional)</Label>
              <Input
                value={giftCardHolder}
                onChange={(e) => onGiftCardHolderChange(e.target.value)}
                maxLength={100}
                placeholder="Nombre del titular"
                data-testid="gift-card-holder"
              />
            </div>
          </div>
        )}

        {settlementType === ReturnSettlementType.Exchange && (
          <div className="space-y-4">
            {cheaperExchange && (
              <div className="space-y-3 rounded-lg border p-4" data-testid="cheaper-exchange-compensation">
                <Label className="text-base">
                  Compensación de la diferencia ({formatCurrency(exchangeDifference)})
                </Label>
                <RadioGroup
                  value={String(exchangeDifferenceCompensation)}
                  onValueChange={(v) =>
                    onExchangeDifferenceCompensationChange(
                      Number(v) as ClassicExchangeDifferenceCompensation,
                    )
                  }
                  className="space-y-2"
                >
                  {(
                    [
                      ClassicExchangeDifferenceCompensation.None,
                      ClassicExchangeDifferenceCompensation.GiftCard,
                      ClassicExchangeDifferenceCompensation.MoneyRefund,
                    ] as const
                  ).map((mode) => (
                    <div key={mode} className="flex items-center space-x-2">
                      <RadioGroupItem value={String(mode)} id={`exchange-diff-${mode}`} />
                      <Label htmlFor={`exchange-diff-${mode}`} className="cursor-pointer font-normal">
                        {ClassicExchangeDifferenceCompensationLabels[mode]}
                      </Label>
                    </div>
                  ))}
                </RadioGroup>

                {exchangeDifferenceCompensation === ClassicExchangeDifferenceCompensation.GiftCard && (
                  <div className="space-y-4 pt-2">
                    <div className="space-y-2">
                      <Label>Fecha de caducidad</Label>
                      <Input
                        type="date"
                        min={minReturnGiftCardExpiryDateUtc()}
                        value={giftCardExpiry}
                        onChange={(e) => onGiftCardExpiryChange(e.target.value)}
                        data-testid="exchange-gift-card-expiry"
                      />
                    </div>
                    <div className="space-y-2">
                      <Label>Titular (opcional)</Label>
                      <Input
                        value={giftCardHolder}
                        onChange={(e) => onGiftCardHolderChange(e.target.value)}
                        maxLength={100}
                        placeholder="Nombre del titular"
                        data-testid="exchange-gift-card-holder"
                      />
                    </div>
                  </div>
                )}

                {exchangeDifferenceCompensation === ClassicExchangeDifferenceCompensation.MoneyRefund && (
                  <div className="space-y-2 pt-2">
                    <Label>Método de reembolso</Label>
                    <Select value={refundPaymentMethodId} onValueChange={onRefundPaymentMethodIdChange}>
                      <SelectTrigger data-testid="exchange-refund-payment-method">
                        <SelectValue placeholder="Seleccionar método" />
                      </SelectTrigger>
                      <SelectContent>
                        {paymentMethods.map((pm) => (
                          <SelectItem key={pm.id} value={pm.id}>
                            {pm.name}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                    {cashRefundError && (
                      <Alert variant="destructive">
                        <AlertDescription>{cashRefundError}</AlertDescription>
                      </Alert>
                    )}
                  </div>
                )}
              </div>
            )}

            {exchangeLines.map((line, index) => {
              const piece = line.product ? pieceTypeCodeFromProduct(line.product) : null;
              const selectorVisible = findingSelectorVisible(allowComponentSelection, line.findingOptions);
              const blocked = line.product
                ? checkoutBlockedByFinding({
                    selectionEnabled: allowComponentSelection,
                    options: line.findingOptions,
                    defaultId: line.defaultFindingId,
                    choice: line.findingChoice,
                    requested: line.quantity,
                  })
                : false;

              return (
                <div key={line.lineId} className="space-y-3 rounded-lg border p-4">
                  <div className="flex items-center justify-between">
                    <span className="text-sm font-medium">Producto nuevo #{index + 1}</span>
                    {exchangeLines.length > 1 && (
                      <Button
                        type="button"
                        variant="ghost"
                        size="icon"
                        onClick={() =>
                          onExchangeLinesChange((prev) => prev.filter((l) => l.lineId !== line.lineId))
                        }
                      >
                        <Trash2 className="h-4 w-4" />
                      </Button>
                    )}
                  </div>

                  {line.product ? (
                    <div className="flex items-center gap-3 rounded-md bg-muted/50 p-2">
                      <Package className="h-8 w-8 text-muted-foreground" />
                      <div className="flex-1">
                        <div className="font-medium">{line.product.name}</div>
                        <div className="text-sm text-muted-foreground">SKU: {line.product.sku}</div>
                      </div>
                      <Button
                        type="button"
                        variant="outline"
                        size="sm"
                        onClick={() => clearLineProduct(line.lineId)}
                      >
                        Cambiar
                      </Button>
                    </div>
                  ) : (
                    <div className="relative">
                      <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                      <Input
                        className="pl-9"
                        placeholder="Buscar producto de reemplazo..."
                        value={activeLineId === line.lineId ? productSearch : ''}
                        onFocus={() => {
                          setActiveLineId(line.lineId);
                          setProductSearch('');
                        }}
                        onChange={(e) => {
                          setActiveLineId(line.lineId);
                          setProductSearch(e.target.value);
                        }}
                      />
                      {activeLineId === line.lineId && searchLoading && (
                        <p className="mt-1 text-xs text-muted-foreground">Buscando…</p>
                      )}
                      {activeLineId === line.lineId && searchResults.length > 0 && (
                        <div className="absolute z-10 mt-1 max-h-48 w-full overflow-auto rounded-md border bg-background shadow-lg">
                          {searchResults.map((product) => (
                            <button
                              key={product.id}
                              type="button"
                              className="flex w-full px-3 py-2 text-left text-sm hover:bg-muted"
                              onClick={() => pickProductForLine(line.lineId, product)}
                            >
                              {product.name} — {formatCurrency(product.price)}
                              <span className="text-muted-foreground">
                                {' '}
                                (stock: {product.availableQuantity ?? 0})
                              </span>
                            </button>
                          ))}
                        </div>
                      )}
                    </div>
                  )}

                  {line.product && (
                    <>
                      <div className="flex items-center gap-2">
                        <Label className="text-sm">Cantidad</Label>
                        <Input
                          type="number"
                          min={1}
                          className="w-20"
                          value={line.quantity}
                          onChange={(e) =>
                            onExchangeLinesChange((prev) =>
                              prev.map((l) =>
                                l.lineId === line.lineId
                                  ? { ...l, quantity: Math.max(1, parseInt(e.target.value, 10) || 1) }
                                  : l,
                              ),
                            )
                          }
                        />
                      </div>
                      {piece && (
                        <FindingChoiceField
                          pieceTypeCode={piece}
                          selectionEnabled={allowComponentSelection}
                          options={line.findingOptions}
                          choice={line.findingChoice}
                          onChange={(choice) =>
                            onExchangeLinesChange((prev) =>
                              prev.map((l) =>
                                l.lineId === line.lineId ? { ...l, findingChoice: choice } : l,
                              ),
                            )
                          }
                        />
                      )}
                      {blocked && (
                        <p className="text-sm text-destructive">
                          Seleccione una pieza complementaria disponible o indique que no lleva.
                        </p>
                      )}
                    </>
                  )}
                </div>
              );
            })}

            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => onExchangeLinesChange((prev) => [...prev, newExchangeLine()])}
            >
              <Plus className="mr-2 h-4 w-4" />
              Añadir otro producto
            </Button>

            <div className="rounded-md bg-muted/40 p-3 text-sm">
              <div className="flex justify-between">
                <span>Total devolución</span>
                <span>{formatCurrency(returnedTotal)}</span>
              </div>
              <div className="flex justify-between">
                <span>Total productos nuevos</span>
                <span>{formatCurrency(exchangeNewTotal)}</span>
              </div>
              <div className="mt-2 flex justify-between font-medium text-primary">
                <span>Diferencia a cobrar</span>
                <span data-testid="exchange-cash-due">{formatCurrency(exchangeCashDue)}</span>
              </div>
            </div>

            {exchangeCashDue > 0 && (
              <div className="space-y-2">
                <Label>Método de pago (diferencia)</Label>
                <Select
                  value={exchangePaymentMethodId}
                  onValueChange={onExchangePaymentMethodIdChange}
                >
                  <SelectTrigger data-testid="exchange-payment-method">
                    <SelectValue placeholder="Seleccionar método" />
                  </SelectTrigger>
                  <SelectContent>
                    {paymentMethods.map((pm) => (
                      <SelectItem key={pm.id} value={pm.id}>
                        {pm.name}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
            )}
          </div>
        )}
      </CardContent>
    </Card>
  );
}

export function CoveredSaleExchangeHint({
  sale,
}: {
  sale: EligibleSale;
}) {
  if (!sale.giftCardId || !sale.giftCardCode) return null;
  return (
    <div className="mt-2 flex flex-wrap items-center gap-2 text-sm">
      <span className="text-muted-foreground" data-testid="gift-card-coverage-label">
        Comprado con tarjeta {sale.giftCardCode}
      </span>
      <Button variant="link" className="h-auto p-0" asChild>
        <Link
          to={`${ROUTES.GIFT_CARDS.EXCHANGE(sale.giftCardId)}?saleId=${sale.saleId}`}
          target="_blank"
          rel="noopener noreferrer"
        >
          Cambiar producto
        </Link>
      </Button>
    </div>
  );
}

export { GIFT_CARD_PAYMENT_CODE };