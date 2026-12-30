/**
 * New Return Page (EP5)
 * Form for registering a new product return
 */
import { useState, useEffect, useCallback, useRef } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  ArrowLeft,
  Search,
  RotateCcw,
  Camera,
  X,
  AlertCircle,
  AlertTriangle,
  CheckCircle2,
  Package,
  ExternalLink,
} from 'lucide-react';
import { toast } from 'sonner';

import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select';
import { Checkbox } from '@/components/ui/checkbox';
import { Badge } from '@/components/ui/badge';
import { Skeleton } from '@/components/ui/skeleton';
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert';
import { useCashRegisterStatus } from '@/hooks/use-cash-register-status';
import { CASH_REGISTER_CLOSED_MESSAGE } from '@/types/cash-register.types';

import { useAuth } from '@/providers/auth-provider';
import { readApiErrorMessage } from '@/lib/api-error-message';
import { returnsService } from '@/services/returns.service';
import { productService } from '@/services/product.service';
import { pointOfSaleService } from '@/services/point-of-sale.service';
import { paymentMethodService } from '@/services/payment-method.service';
import {
  CoveredSaleExchangeHint,
  ReturnSettlementStep,
  newExchangeLine,
  type ClassicExchangeLineState,
} from './return-settlement-step';
import {
  findingSelectorVisible,
  resolveFindingPrice,
  saleComponentPayload,
  checkoutBlockedByFinding,
} from '@/lib/finding-price';
import { ROUTES } from '@/routing/routes';
import type { Product } from '@/types/product.types';
import type { PointOfSale } from '@/types/point-of-sale.types';
import type { EligibleSale, CreateReturnRequest } from '@/types/returns.types';
import {
  ReturnCategory,
  ReturnCategoryLabels,
  ReturnSettlementType,
  INSUFFICIENT_CASH_FOR_REFUND_MESSAGE,
  ClassicExchangeDifferenceCompensation,
} from '@/types/returns.types';

interface SaleSelection {
  saleId: string;
  selected: boolean;
  quantity: number;
  maxQuantity: number;
  unitPrice: number;
}

export function NewReturnPage() {
  const navigate = useNavigate();
  const { user } = useAuth();
  const isAdmin = user?.role === 'Administrator';

  // Form state
  const [loading, setLoading] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [searchQuery, setSearchQuery] = useState('');
  const [searchResults, setSearchResults] = useState<Product[]>([]);
  const [searching, setSearching] = useState(false);
  const [selectedProduct, setSelectedProduct] = useState<Product | null>(null);
  const [pointsOfSale, setPointsOfSale] = useState<PointOfSale[]>([]);
  const [selectedPosId, setSelectedPosId] = useState<string>('');
  const [eligibleSales, setEligibleSales] = useState<EligibleSale[]>([]);
  const [defaultRefundPaymentMethodId, setDefaultRefundPaymentMethodId] = useState<string | null>(null);
  const [loadingEligibleSales, setLoadingEligibleSales] = useState(false);
  const [paymentMethods, setPaymentMethods] = useState<{ id: string; name: string }[]>([]);
  const [settlementType, setSettlementType] = useState<ReturnSettlementType>(
    ReturnSettlementType.MoneyRefund,
  );
  const [refundPaymentMethodId, setRefundPaymentMethodId] = useState('');
  const [giftCardExpiry, setGiftCardExpiry] = useState('');
  const [giftCardHolder, setGiftCardHolder] = useState('');
  const [exchangePaymentMethodId, setExchangePaymentMethodId] = useState('');
  const [exchangeLines, setExchangeLines] = useState<ClassicExchangeLineState[]>([newExchangeLine()]);
  const [exchangeDifferenceCompensation, setExchangeDifferenceCompensation] =
    useState<ClassicExchangeDifferenceCompensation>(ClassicExchangeDifferenceCompensation.None);
  const [cashRefundError, setCashRefundError] = useState<string | null>(null);
  const [lastCreatedGiftCardId, setLastCreatedGiftCardId] = useState<string | null>(null);
  const [saleSelections, setSaleSelections] = useState<SaleSelection[]>([]);
  const [category, setCategory] = useState<ReturnCategory>(ReturnCategory.Defectuoso);
  const [reason, setReason] = useState('');
  const [photoBase64, setPhotoBase64] = useState<string>('');
  const [photoFileName, setPhotoFileName] = useState<string>('');
  const fileInputRef = useRef<HTMLInputElement>(null);
  const searchTimeoutRef = useRef<NodeJS.Timeout | null>(null);
  const selectedPos = pointsOfSale.find((p) => p.id === selectedPosId);
  const { registerBlocksOperations, showRegisterClosedAlert } = useCashRegisterStatus(
    selectedPosId,
    selectedPos?.allowCashRegister === true
  );

  // Load points of sale on mount
  useEffect(() => {
    const loadPOS = async () => {
      try {
        const pos = await pointOfSaleService.getPointsOfSale();
        setPointsOfSale(pos.filter(p => p.isActive));
        // If operator, auto-select their assigned POS
        if (!isAdmin && pos.length === 1) {
          setSelectedPosId(pos[0].id);
        }
      } catch (error) {
        toast.error('Error al cargar puntos de venta');
        console.error(error);
      }
    };
    loadPOS();
  }, [isAdmin]);

  useEffect(() => {
    if (!selectedPosId) {
      setPaymentMethods([]);
      return;
    }
    paymentMethodService
      .getPointOfSalePaymentMethods(selectedPosId, true)
      .then((rows) =>
        setPaymentMethods(
          rows
            .filter((r) => r.isActive && r.paymentMethod?.code !== 'GIFT_CARD')
            .map((r) => ({
              id: r.paymentMethodId,
              name: r.paymentMethod?.name ?? '',
            })),
        ),
      )
      .catch(() => setPaymentMethods([]));
  }, [selectedPosId]);

  // Search products with debounce
  const handleSearch = useCallback(async (query: string) => {
    if (query.length < 2) {
      setSearchResults([]);
      return;
    }

    setSearching(true);
    try {
      const results = await productService.searchProducts(query);
      // Convert ProductListItem[] to Product[] for compatibility
      setSearchResults(results.filter(p => p.isActive) as unknown as Product[]);
    } catch (error) {
      console.error('Error searching products:', error);
    } finally {
      setSearching(false);
    }
  }, []);

  useEffect(() => {
    if (searchTimeoutRef.current) {
      clearTimeout(searchTimeoutRef.current);
    }
    searchTimeoutRef.current = setTimeout(() => {
      handleSearch(searchQuery);
    }, 300);

    return () => {
      if (searchTimeoutRef.current) {
        clearTimeout(searchTimeoutRef.current);
      }
    };
  }, [searchQuery, handleSearch]);

  // Load eligible sales when product and POS are selected
  useEffect(() => {
    const loadEligibleSales = async () => {
      if (!selectedProduct || !selectedPosId) {
        setEligibleSales([]);
        setSaleSelections([]);
        return;
      }

      setLoadingEligibleSales(true);
      try {
        const response = await returnsService.getEligibleSales(selectedProduct.id, selectedPosId);
        setEligibleSales(response.eligibleSales);
        setDefaultRefundPaymentMethodId(response.defaultRefundPaymentMethodId ?? null);
        // Initialize selections
        setSaleSelections(response.eligibleSales.map(sale => ({
          saleId: sale.saleId,
          selected: false,
          quantity: 0,
          maxQuantity: sale.availableForReturn,
          unitPrice: sale.unitPrice,
        })));
      } catch (error: unknown) {
        const err = error as { response?: { status?: number } };
        if (err?.response?.status === 403) {
          toast.error('No tiene acceso a este punto de venta');
        } else {
          toast.error('Error al cargar ventas elegibles');
        }
        console.error(error);
      } finally {
        setLoadingEligibleSales(false);
      }
    };
    loadEligibleSales();
  }, [selectedProduct, selectedPosId]);

  // Handle product selection
  const handleSelectProduct = (product: Product) => {
    setSelectedProduct(product);
    setSearchQuery('');
    setSearchResults([]);
  };

  const saleById = (saleId: string) => eligibleSales.find((s) => s.saleId === saleId);

  // Handle sale selection toggle
  const handleToggleSale = (saleId: string) => {
    const meta = saleById(saleId);
    if (meta?.giftCardCode) {
      return;
    }
    const togglingCovered = Boolean(meta?.giftCardCode);
    setSaleSelections(prev => {
      const currentlySelected = prev.find((s) => s.saleId === saleId);
      const newSelected = !currentlySelected?.selected;

      return prev.map(s => {
        if (s.saleId === saleId) {
          return {
            ...s,
            selected: newSelected,
            quantity: newSelected ? Math.min(1, s.maxQuantity) : 0,
          };
        }
        if (!newSelected) {
          return s;
        }
        const otherMeta = saleById(s.saleId);
        const otherCovered = Boolean(otherMeta?.giftCardCode);
        if (togglingCovered !== otherCovered && s.selected) {
          return { ...s, selected: false, quantity: 0 };
        }
        return s;
      });
    });
  };

  // Handle quantity change for a sale
  const handleQuantityChange = (saleId: string, quantity: number) => {
    setSaleSelections(prev => prev.map(s => {
      if (s.saleId === saleId) {
        const validQuantity = Math.max(0, Math.min(quantity, s.maxQuantity));
        return {
          ...s,
          quantity: validQuantity,
          selected: validQuantity > 0,
        };
      }
      return s;
    }));
  };

  // Handle photo upload
  const handlePhotoChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;

    if (!file.type.startsWith('image/')) {
      toast.error('Por favor seleccione una imagen');
      return;
    }

    if (file.size > 5 * 1024 * 1024) {
      toast.error('La imagen no debe exceder 5MB');
      return;
    }

    const reader = new FileReader();
    reader.onload = () => {
      const base64 = (reader.result as string).split(',')[1];
      setPhotoBase64(base64);
      setPhotoFileName(file.name);
    };
    reader.readAsDataURL(file);
  };

  const selectedSalesWithMeta = saleSelections
    .filter((s) => s.selected && s.quantity > 0)
    .map((s) => ({ selection: s, meta: saleById(s.saleId) }))
    .filter((row): row is { selection: SaleSelection; meta: EligibleSale } => Boolean(row.meta));

  const totalQuantity = saleSelections.reduce((sum, s) => sum + (s.selected ? s.quantity : 0), 0);
  const totalValue = saleSelections.reduce((sum, s) => sum + (s.selected ? s.quantity * s.unitPrice : 0), 0);

  const uncoveredSelected = selectedSalesWithMeta.filter((r) => !r.meta.giftCardCode);
  const coveredOnlySelected =
    selectedSalesWithMeta.length > 0 && selectedSalesWithMeta.every((r) => Boolean(r.meta.giftCardCode));
  const classicFlowReady = uncoveredSelected.length > 0 && totalQuantity > 0;

  const allowComponentSelection = selectedPos?.allowComponentSelection === true;
  const uncoveredReturnTotal = uncoveredSelected.reduce(
    (sum, r) => sum + r.selection.quantity * r.selection.unitPrice,
    0,
  );

  // Format currency
  const formatCurrency = (amount: number) => {
    return new Intl.NumberFormat('es-ES', {
      style: 'currency',
      currency: 'EUR',
    }).format(amount);
  };

  // Format date
  const formatDate = (dateString: string) => {
    return new Date(dateString).toLocaleDateString('es-ES', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
    });
  };

  const buildExchangePayload = () => {
    const validLines = exchangeLines.filter((l) => l.product);
    if (validLines.length === 0) return null;

    const exchangeNewTotal = validLines.reduce((sum, line) => {
      const product = line.product!;
      const selectorVisible = findingSelectorVisible(allowComponentSelection, line.findingOptions);
      const selectedFinding = line.findingOptions.find((o) => o.id === line.findingChoice?.componentId);
      const defaultFinding = line.findingOptions.find((o) => o.id === line.defaultFindingId);
      const unit = resolveFindingPrice({
        officialPrice: product.price,
        defaultSalePrice: defaultFinding?.salePrice ?? null,
        selectedSalePrice: line.findingChoice?.declinedFinding
          ? null
          : selectedFinding?.salePrice ?? null,
        declinedFinding: line.findingChoice?.declinedFinding ?? false,
        selectionEnabled: selectorVisible,
      });
      return sum + unit * line.quantity;
    }, 0);

    const cashDue = Math.max(0, exchangeNewTotal - uncoveredReturnTotal);
    const cheaper = exchangeNewTotal > 0 && exchangeNewTotal < uncoveredReturnTotal;
    const paymentMethodId =
      cashDue > 0 ? exchangePaymentMethodId : refundPaymentMethodId || paymentMethods[0]?.id;

    if (!paymentMethodId) {
      return null;
    }

    return {
      paymentMethodId,
      differenceCompensation: cheaper ? exchangeDifferenceCompensation : undefined,
      newProducts: validLines.map((line) => {
        const selectorVisible = findingSelectorVisible(allowComponentSelection, line.findingOptions);
        return {
          productId: line.product!.id,
          quantity: line.quantity,
          ...saleComponentPayload(allowComponentSelection, selectorVisible, line.findingChoice),
        };
      }),
    };
  };

  const exchangeBlocked = () => {
    if (settlementType !== ReturnSettlementType.Exchange) return false;
    return exchangeLines.some((line) => {
      if (!line.product) return true;
      return checkoutBlockedByFinding({
        selectionEnabled: allowComponentSelection,
        options: line.findingOptions,
        defaultId: line.defaultFindingId,
        choice: line.findingChoice,
        requested: line.quantity,
      });
    });
  };

  // Submit return
  const handleSubmit = async () => {
    if (!selectedProduct || !selectedPosId || !classicFlowReady) {
      toast.error('Complete todos los campos requeridos');
      return;
    }

    if (uncoveredSelected.length === 0) {
      toast.error('Las ventas con tarjeta regalo deben cambiarse desde el detalle de la tarjeta');
      return;
    }

    setCashRefundError(null);

    const selectedSales = uncoveredSelected.map((r) => r.selection);
    const quantity = selectedSales.reduce((sum, s) => sum + s.quantity, 0);

    if (settlementType === ReturnSettlementType.MoneyRefund && !refundPaymentMethodId) {
      toast.error('Seleccione un método de reembolso');
      return;
    }
    if (settlementType === ReturnSettlementType.GiftCard && !giftCardExpiry) {
      toast.error('Indique la fecha de caducidad de la tarjeta');
      return;
    }
    if (settlementType === ReturnSettlementType.Exchange) {
      const exchange = buildExchangePayload();
      if (!exchange) {
        toast.error('Añada al menos un producto de reemplazo y un método de pago si aplica');
        return;
      }
      if (exchangeBlocked()) {
        toast.error('Revise la selección de piezas complementarias en el cambio');
        return;
      }
      if (
        exchange.differenceCompensation === ClassicExchangeDifferenceCompensation.GiftCard &&
        !giftCardExpiry
      ) {
        toast.error('Indique la fecha de caducidad de la tarjeta');
        return;
      }
      if (
        exchange.differenceCompensation === ClassicExchangeDifferenceCompensation.MoneyRefund &&
        !refundPaymentMethodId
      ) {
        toast.error('Seleccione un método de reembolso');
        return;
      }
    }

    setSubmitting(true);
    let exchangePayload: ReturnType<typeof buildExchangePayload> = null;
    try {
      const request: CreateReturnRequest = {
        productId: selectedProduct.id,
        pointOfSaleId: selectedPosId,
        quantity,
        category,
        reason: reason.trim() || undefined,
        saleAssociations: selectedSales.map((s) => ({
          saleId: s.saleId,
          quantity: s.quantity,
        })),
        photoBase64: photoBase64 || undefined,
        photoFileName: photoFileName || undefined,
        settlementType,
      };

      if (settlementType === ReturnSettlementType.MoneyRefund) {
        request.refundPaymentMethodId = refundPaymentMethodId;
      } else if (settlementType === ReturnSettlementType.GiftCard) {
        request.giftCardSettlement = {
          expiryDate: giftCardExpiry,
          holderName: giftCardHolder.trim() || undefined,
        };
      } else if (settlementType === ReturnSettlementType.Exchange) {
        exchangePayload = buildExchangePayload()!;
        request.exchange = exchangePayload;
        if (exchangePayload.differenceCompensation === ClassicExchangeDifferenceCompensation.GiftCard) {
          request.giftCardSettlement = {
            expiryDate: giftCardExpiry,
            holderName: giftCardHolder.trim() || undefined,
          };
        } else if (
          exchangePayload.differenceCompensation === ClassicExchangeDifferenceCompensation.MoneyRefund
        ) {
          request.refundPaymentMethodId = refundPaymentMethodId;
        }
      }

      const result = await returnsService.createReturn(request);
      const cardId = result.returnData?.settlementGiftCardId;
      const exchangeGiftCard =
        settlementType === ReturnSettlementType.Exchange &&
        exchangePayload?.differenceCompensation === ClassicExchangeDifferenceCompensation.GiftCard;
      if (
        (settlementType === ReturnSettlementType.GiftCard || exchangeGiftCard) &&
        cardId
      ) {
        setLastCreatedGiftCardId(cardId);
        toast.success(`Tarjeta regalo creada. Nuevo stock: ${result.newStockQuantity ?? ''}`);
        window.open(ROUTES.GIFT_CARDS.DETAIL(cardId), '_blank', 'noopener,noreferrer');
      } else {
        toast.success(`Devolución registrada. Nuevo stock: ${result.newStockQuantity}`);
      }
      navigate(ROUTES.RETURNS.ROOT);
    } catch (error: unknown) {
      const message = readApiErrorMessage(error, 'Error al crear la devolución');
      if (message === INSUFFICIENT_CASH_FOR_REFUND_MESSAGE) {
        setCashRefundError(message);
      }
      toast.error(message);
      console.error(error);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex items-center gap-4">
        <Button variant="ghost" size="icon" asChild>
          <Link to={ROUTES.RETURNS.ROOT}>
            <ArrowLeft className="h-5 w-5" />
          </Link>
        </Button>
        <div>
          <h1 className="text-2xl font-bold tracking-tight">Nueva Devolución</h1>
          <p className="text-muted-foreground">
            Registra una devolución de producto
          </p>
        </div>
      </div>

      <Alert>
        <AlertCircle className="h-4 w-4" />
        <AlertDescription>
          Las ventas cubiertas por tarjeta regalo aparecen en la lista con su código; el cambio se hace
          desde el enlace de cambio de producto (no admite reembolso ni tarjeta nueva). La emisión de
          tarjetas no es devolvable.
        </AlertDescription>
      </Alert>

      <div className="grid gap-6 lg:grid-cols-3">
        {/* Main Form */}
        <div className="space-y-6 lg:col-span-2">
          {/* Step 1: Select Point of Sale */}
          <Card>
            <CardHeader>
              <CardTitle className="text-lg">1. Punto de Venta</CardTitle>
              <CardDescription>
                Seleccione el punto de venta donde se realizó la venta original
              </CardDescription>
            </CardHeader>
            <CardContent>
              <Select value={selectedPosId} onValueChange={setSelectedPosId}>
                <SelectTrigger>
                  <SelectValue placeholder="Seleccione un punto de venta" />
                </SelectTrigger>
                <SelectContent>
                  {pointsOfSale.map((pos) => (
                    <SelectItem key={pos.id} value={pos.id}>
                      {pos.name}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </CardContent>
          </Card>

          {/* Step 2: Search and Select Product */}
          <Card>
            <CardHeader>
              <CardTitle className="text-lg">2. Producto</CardTitle>
              <CardDescription>
                Busque el producto que se está devolviendo
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              {!selectedProduct ? (
                <>
                  <div className="relative">
                    <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                    <Input
                      placeholder="Buscar por SKU o nombre..."
                      value={searchQuery}
                      onChange={(e) => setSearchQuery(e.target.value)}
                      className="pl-9"
                    />
                  </div>

                  {searching && (
                    <div className="space-y-2">
                      {[1, 2, 3].map((i) => (
                        <Skeleton key={i} className="h-12 w-full" />
                      ))}
                    </div>
                  )}

                  {!searching && searchResults.length > 0 && (
                    <div className="space-y-2">
                      {searchResults.map((product) => (
                        <button
                          key={product.id}
                          onClick={() => handleSelectProduct(product)}
                          className="flex w-full items-center gap-3 rounded-lg border p-3 text-left transition-colors hover:bg-accent"
                        >
                          <Package className="h-8 w-8 text-muted-foreground" />
                          <div>
                            <div className="font-medium">{product.name}</div>
                            <div className="text-sm text-muted-foreground">
                              SKU: {product.sku} | {formatCurrency(product.price)}
                            </div>
                          </div>
                        </button>
                      ))}
                    </div>
                  )}
                </>
              ) : (
                <div className="flex items-center justify-between rounded-lg border bg-accent/50 p-3">
                  <div className="flex items-center gap-3">
                    <Package className="h-8 w-8 text-primary" />
                    <div>
                      <div className="font-medium">{selectedProduct.name}</div>
                      <div className="text-sm text-muted-foreground">
                        SKU: {selectedProduct.sku} | {formatCurrency(selectedProduct.price)}
                      </div>
                    </div>
                  </div>
                  <Button
                    variant="ghost"
                    size="icon"
                    onClick={() => {
                      setSelectedProduct(null);
                      setEligibleSales([]);
                      setSaleSelections([]);
                    }}
                  >
                    <X className="h-4 w-4" />
                  </Button>
                </div>
              )}
            </CardContent>
          </Card>

          {/* Step 3: Select Sales */}
          {selectedProduct && selectedPosId && (
            <Card>
              <CardHeader>
                <CardTitle className="text-lg">3. Ventas Elegibles</CardTitle>
                <CardDescription>
                  Seleccione las ventas de las cuales se está devolviendo el producto (últimos 30 días)
                </CardDescription>
              </CardHeader>
              <CardContent>
                {loadingEligibleSales ? (
                  <div className="space-y-2">
                    {[1, 2, 3].map((i) => (
                      <Skeleton key={i} className="h-16 w-full" />
                    ))}
                  </div>
                ) : eligibleSales.length === 0 ? (
                  <Alert>
                    <AlertCircle className="h-4 w-4" />
                    <AlertDescription>
                      No hay ventas elegibles para devolución de este producto en este punto de venta.
                      Solo se permiten devoluciones de ventas de los últimos 30 días.
                    </AlertDescription>
                  </Alert>
                ) : (
                  <div className="space-y-3">
                    {eligibleSales.map((sale, index) => {
                      const selection = saleSelections[index];
                      return (
                        <div
                          key={sale.saleId}
                          className={`rounded-lg border p-4 transition-colors ${
                            selection?.selected ? 'border-primary bg-primary/5' : ''
                          }`}
                        >
                          <div className="flex items-start gap-3">
                            <Checkbox
                              checked={selection?.selected || false}
                              disabled={Boolean(sale.giftCardCode)}
                              onCheckedChange={() => handleToggleSale(sale.saleId)}
                            />
                            <div className="flex-1">
                              <div className="flex items-center justify-between">
                                <div>
                                  <div className="font-medium">Venta del {formatDate(sale.saleDate)}</div>
                                  <div className="text-sm text-muted-foreground">
                                    {sale.paymentMethodName} | {formatCurrency(sale.unitPrice)}/unidad
                                  </div>
                                </div>
                                <Badge variant={sale.daysRemaining < 7 ? 'destructive' : 'secondary'}>
                                  {sale.daysRemaining} días restantes
                                </Badge>
                              </div>
                              <div className="mt-2 flex items-center gap-4 text-sm">
                                <span>Vendido: {sale.originalQuantity}</span>
                                <span>Ya devuelto: {sale.returnedQuantity}</span>
                                <span className="font-medium text-primary">
                                  Disponible: {sale.availableForReturn}
                                </span>
                              </div>
                              <CoveredSaleExchangeHint sale={sale} />
                              {selection?.selected && (
                                <div className="mt-3 flex items-center gap-2">
                                  <Label className="text-sm">Cantidad a devolver:</Label>
                                  <Input
                                    type="number"
                                    min={1}
                                    max={selection.maxQuantity}
                                    value={selection.quantity}
                                    onChange={(e) => handleQuantityChange(sale.saleId, parseInt(e.target.value) || 0)}
                                    className="w-20"
                                    disabled={Boolean(sale.giftCardCode)}
                                  />
                                  <span className="text-sm text-muted-foreground">
                                    / {selection.maxQuantity}
                                  </span>
                                </div>
                              )}
                            </div>
                          </div>
                        </div>
                      );
                    })}
                  </div>
                )}
              </CardContent>
            </Card>
          )}

          {coveredOnlySelected && (
            <Alert>
              <AlertDescription>
                Para ventas pagadas con tarjeta regalo use el enlace «Cambiar producto» en cada venta.
                No se puede registrar una devolución clásica para estas líneas.
              </AlertDescription>
            </Alert>
          )}

          {classicFlowReady && (
            <ReturnSettlementStep
              settlementType={settlementType}
              onSettlementTypeChange={(value) => {
                setSettlementType(value);
                if (value === ReturnSettlementType.Exchange && exchangeLines.length === 0) {
                  setExchangeLines([newExchangeLine()]);
                }
              }}
              returnedProductId={selectedProduct!.id}
              returnedTotal={uncoveredReturnTotal}
              pointOfSaleId={selectedPosId}
              allowComponentSelection={allowComponentSelection}
              selectedUncoveredSales={uncoveredSelected.map((r) => r.meta)}
              defaultRefundPaymentMethodId={defaultRefundPaymentMethodId}
              refundPaymentMethodId={refundPaymentMethodId}
              onRefundPaymentMethodIdChange={setRefundPaymentMethodId}
              paymentMethods={paymentMethods}
              giftCardExpiry={giftCardExpiry}
              onGiftCardExpiryChange={setGiftCardExpiry}
              giftCardHolder={giftCardHolder}
              onGiftCardHolderChange={setGiftCardHolder}
              exchangePaymentMethodId={exchangePaymentMethodId}
              onExchangePaymentMethodIdChange={setExchangePaymentMethodId}
              exchangeLines={exchangeLines}
              onExchangeLinesChange={setExchangeLines}
              exchangeDifferenceCompensation={exchangeDifferenceCompensation}
              onExchangeDifferenceCompensationChange={setExchangeDifferenceCompensation}
              cashRefundError={cashRefundError}
            />
          )}

          {/* Step 5: Return Details */}
          {classicFlowReady && (
            <Card>
              <CardHeader>
                <CardTitle className="text-lg">5. Detalles de la Devolución</CardTitle>
              </CardHeader>
              <CardContent className="space-y-4">
                <div className="space-y-2">
                  <Label>Categoría de Devolución *</Label>
                  <Select
                    value={category.toString()}
                    onValueChange={(v) => setCategory(parseInt(v) as ReturnCategory)}
                  >
                    <SelectTrigger>
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      {Object.entries(ReturnCategoryLabels).map(([value, label]) => (
                        <SelectItem key={value} value={value}>
                          {label}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>

                <div className="space-y-2">
                  <Label>Motivo (opcional)</Label>
                  <Textarea
                    placeholder="Describe el motivo de la devolución..."
                    value={reason}
                    onChange={(e) => setReason(e.target.value)}
                    maxLength={500}
                    rows={3}
                  />
                  <p className="text-xs text-muted-foreground">{reason.length}/500 caracteres</p>
                </div>

                <div className="space-y-2">
                  <Label>Foto (opcional)</Label>
                  <div className="flex items-center gap-4">
                    <input
                      ref={fileInputRef}
                      type="file"
                      accept="image/*"
                      onChange={handlePhotoChange}
                      className="hidden"
                    />
                    <Button
                      type="button"
                      variant="outline"
                      onClick={() => fileInputRef.current?.click()}
                    >
                      <Camera className="mr-2 h-4 w-4" />
                      {photoBase64 ? 'Cambiar foto' : 'Subir foto'}
                    </Button>
                    {photoFileName && (
                      <div className="flex items-center gap-2 text-sm">
                        <CheckCircle2 className="h-4 w-4 text-green-500" />
                        {photoFileName}
                        <Button
                          variant="ghost"
                          size="icon"
                          className="h-6 w-6"
                          onClick={() => {
                            setPhotoBase64('');
                            setPhotoFileName('');
                          }}
                        >
                          <X className="h-3 w-3" />
                        </Button>
                      </div>
                    )}
                  </div>
                </div>
              </CardContent>
            </Card>
          )}
        </div>

        {/* Summary Sidebar */}
        <div className="lg:col-span-1">
          <Card className="sticky top-6">
            <CardHeader>
              <CardTitle className="flex items-center gap-2">
                <RotateCcw className="h-5 w-5" />
                Resumen
              </CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              {selectedProduct ? (
                <>
                  <div>
                    <div className="text-sm text-muted-foreground">Producto</div>
                    <div className="font-medium">{selectedProduct.name}</div>
                    <div className="text-sm text-muted-foreground">SKU: {selectedProduct.sku}</div>
                  </div>

                  {selectedPosId && (
                    <div>
                      <div className="text-sm text-muted-foreground">Punto de Venta</div>
                      <div className="font-medium">
                        {pointsOfSale.find(p => p.id === selectedPosId)?.name}
                      </div>
                    </div>
                  )}

                  <div className="border-t pt-4">
                    <div className="flex justify-between text-sm">
                      <span>Cantidad a devolver</span>
                      <span className="font-medium">
                        {classicFlowReady
                          ? uncoveredSelected.reduce((s, r) => s + r.selection.quantity, 0)
                          : totalQuantity}
                      </span>
                    </div>
                    <div className="mt-2 flex justify-between">
                      <span>Valor liquidación</span>
                      <span className="text-lg font-bold text-primary">
                        {formatCurrency(classicFlowReady ? uncoveredReturnTotal : totalValue)}
                      </span>
                    </div>
                  </div>

                  {classicFlowReady && (
                    <div>
                      <div className="text-sm text-muted-foreground">Categoría</div>
                      <Badge>{ReturnCategoryLabels[category]}</Badge>
                    </div>
                  )}

                  {lastCreatedGiftCardId && (
                    <div className="rounded-md border p-3 text-sm">
                      <a
                        href={ROUTES.GIFT_CARDS.DETAIL(lastCreatedGiftCardId)}
                        target="_blank"
                        rel="noopener noreferrer"
                        className="inline-flex items-center gap-1 text-primary underline"
                        data-testid="created-gift-card-link"
                      >
                        Ver tarjeta creada
                        <ExternalLink className="h-3 w-3" />
                      </a>
                    </div>
                  )}

                  {showRegisterClosedAlert && (
                    <Alert variant="destructive">
                      <AlertTriangle className="h-4 w-4" />
                      <AlertTitle>Caja cerrada</AlertTitle>
                      <AlertDescription>{CASH_REGISTER_CLOSED_MESSAGE}</AlertDescription>
                    </Alert>
                  )}

                  <Button
                    className="w-full"
                    size="lg"
                    disabled={submitting || !classicFlowReady || registerBlocksOperations || exchangeBlocked()}
                    onClick={handleSubmit}
                  >
                    {submitting ? (
                      'Procesando...'
                    ) : (
                      <>
                        <RotateCcw className="mr-2 h-4 w-4" />
                        Registrar Devolución
                      </>
                    )}
                  </Button>
                </>
              ) : (
                <div className="text-center text-muted-foreground">
                  <Package className="mx-auto mb-2 h-12 w-12 opacity-50" />
                  <p>Seleccione un producto para comenzar</p>
                </div>
              )}
            </CardContent>
          </Card>
        </div>
      </div>
    </div>
  );
}

export default NewReturnPage;
