using JoiabagurPV.Application.DTOs.Components;
using JoiabagurPV.Application.DTOs.Returns;
using JoiabagurPV.Domain.Constants;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.GiftCards;

namespace JoiabagurPV.Application.Services;

public partial class ReturnService
{
    private async Task<CreateReturnResult?> ValidateSettlementBeforeTransactionAsync(
        CreateReturnRequest request,
        List<(Sale Sale, int Quantity)> saleAssociations,
        PointOfSale returnPos)
    {
        if (!Enum.IsDefined(typeof(ReturnSettlementType), request.SettlementType))
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "Debe seleccionar una liquidación válida para la devolución."
            };
        }

        var coverageFlags = new List<bool>();
        foreach (var (sale, _) in saleAssociations)
        {
            coverageFlags.Add(await _giftCardRepository.SaleHasGiftCardCoverageAsync(sale.Id));
        }

        if (coverageFlags.Any(c => c) && coverageFlags.Any(c => !c))
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "No se puede mezclar ventas cubiertas por tarjeta regalo con ventas sin cobertura en una misma devolución."
            };
        }

        return request.SettlementType switch
        {
            ReturnSettlementType.MoneyRefund => await ValidateMoneyRefundAsync(request),
            ReturnSettlementType.GiftCard => ValidateGiftCardSettlement(request),
            ReturnSettlementType.Exchange => await ValidateExchangeSettlementAsync(request, saleAssociations, returnPos),
            _ => new CreateReturnResult { Success = false, ErrorMessage = "Liquidación no soportada." }
        };
    }

    private async Task<CreateReturnResult?> ValidateMoneyRefundAsync(CreateReturnRequest request)
    {
        if (!request.RefundPaymentMethodId.HasValue || request.RefundPaymentMethodId == Guid.Empty)
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "Debe seleccionar un método de pago para el reembolso."
            };
        }

        try
        {
            await _paymentMethodValidationService.ValidatePaymentMethodAsync(
                request.RefundPaymentMethodId.Value,
                request.PointOfSaleId);
        }
        catch (InvalidOperationException ex)
        {
            return new CreateReturnResult { Success = false, ErrorMessage = ex.Message };
        }

        var method = await _paymentMethodRepository.GetByIdAsync(request.RefundPaymentMethodId.Value);
        if (method?.Code == GiftCardConstants.GiftCardPaymentMethodCode)
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "No se puede reembolsar con el método de tarjeta regalo."
            };
        }

        return null;
    }

    private static CreateReturnResult? ValidateGiftCardSettlement(CreateReturnRequest request)
    {
        if (request.GiftCardSettlement == null)
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "Debe indicar los datos de la tarjeta regalo."
            };
        }

        if (!GiftCardEconomics.IsValidExpiryForIssuance(request.GiftCardSettlement.ExpiryDate))
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "La fecha de caducidad debe ser posterior a hoy."
            };
        }

        if (request.GiftCardSettlement.HolderName?.Length > 100)
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "El nombre del titular no puede exceder 100 caracteres."
            };
        }

        return null;
    }

    private async Task<CreateReturnResult?> ValidateExchangeSettlementAsync(
        CreateReturnRequest request,
        List<(Sale Sale, int Quantity)> saleAssociations,
        PointOfSale returnPos)
    {
        if (request.Exchange == null || request.Exchange.NewProducts.Count == 0)
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "Debe indicar al menos un producto de reemplazo."
            };
        }

        if (request.Exchange.PaymentMethodId == Guid.Empty)
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "Debe seleccionar un método de pago para el cambio."
            };
        }

        try
        {
            await _paymentMethodValidationService.ValidatePaymentMethodAsync(
                request.Exchange.PaymentMethodId, request.PointOfSaleId);
        }
        catch (InvalidOperationException ex)
        {
            return new CreateReturnResult { Success = false, ErrorMessage = ex.Message };
        }

        foreach (var np in request.Exchange.NewProducts)
        {
            if (np.Quantity <= 0)
            {
                return new CreateReturnResult
                {
                    Success = false,
                    ErrorMessage = "Cada producto de reemplazo debe tener cantidad mayor que cero."
                };
            }

            if (saleAssociations.Any(sa => sa.Sale.ProductId == np.ProductId))
            {
                return new CreateReturnResult
                {
                    Success = false,
                    ErrorMessage = "El producto nuevo tiene que ser distinto del devuelto."
                };
            }

            var product = await _productRepository.GetByIdAsync(np.ProductId);
            if (product == null || !product.IsActive || product.SystemProductKind != null)
            {
                return new CreateReturnResult
                {
                    Success = false,
                    ErrorMessage = "El producto de reemplazo no es válido."
                };
            }

            var stock = await _stockValidationService.ValidateStockAvailabilityAsync(
                np.ProductId, request.PointOfSaleId, np.Quantity);
            if (!stock.IsValid)
            {
                return new CreateReturnResult
                {
                    Success = false,
                    ErrorMessage = stock.ErrorMessage ?? "Stock insuficiente."
                };
            }

            try
            {
                _ = await _componentInventoryService.PlanSaleAsync(
                    product, returnPos, np.ComponentId, np.DeclinedFinding, null);
            }
            catch (ArgumentException ex)
            {
                return new CreateReturnResult { Success = false, ErrorMessage = ex.Message };
            }
        }

        var returnedTotal = saleAssociations.Sum(x => x.Sale.Price * x.Quantity);
        var newTotal = await ComputeExchangeReplacementTotalAsync(request, returnPos);
        var difference = Math.Max(0m, returnedTotal - newTotal);
        if (returnedTotal <= newTotal
            && request.Exchange!.DifferenceCompensation is ClassicExchangeDifferenceCompensation.GiftCard
                or ClassicExchangeDifferenceCompensation.MoneyRefund)
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "No se puede compensar una diferencia cuando el cambio no es más barato."
            };
        }

        var compensation = ResolveExchangeDifferenceCompensation(request.Exchange!, difference);

        if (difference == 0m && compensation != ClassicExchangeDifferenceCompensation.None)
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "No se puede compensar una diferencia cuando el cambio no es más barato."
            };
        }

        if (difference > 0m && compensation == ClassicExchangeDifferenceCompensation.GiftCard)
        {
            if (request.GiftCardSettlement == null)
            {
                return new CreateReturnResult
                {
                    Success = false,
                    ErrorMessage = "Debe indicar los datos de la tarjeta regalo."
                };
            }

            var giftValidation = ValidateGiftCardSettlement(request);
            if (giftValidation != null)
                return giftValidation;
        }

        if (difference > 0m && compensation == ClassicExchangeDifferenceCompensation.MoneyRefund)
        {
            var refundValidation = await ValidateMoneyRefundAsync(request);
            if (refundValidation != null)
                return refundValidation;
        }

        return null;
    }

    private static ClassicExchangeDifferenceCompensation ResolveExchangeDifferenceCompensation(
        ClassicExchangeSettlementRequest exchange,
        decimal difference)
    {
        if (difference <= 0m)
            return ClassicExchangeDifferenceCompensation.None;

        if (!exchange.DifferenceCompensation.HasValue)
            return ClassicExchangeDifferenceCompensation.None;

        return exchange.DifferenceCompensation.Value;
    }

    private async Task<decimal> ComputeExchangeReplacementTotalAsync(
        CreateReturnRequest request,
        PointOfSale returnPos)
    {
        var exchange = request.Exchange!;
        decimal newTotal = 0m;
        foreach (var np in exchange.NewProducts)
        {
            var product = await _productRepository.GetByIdAsync(np.ProductId);
            var plan = await _componentInventoryService.PlanSaleAsync(
                product!, returnPos, np.ComponentId, np.DeclinedFinding, null);
            newTotal += plan.Price * np.Quantity;
        }

        return newTotal;
    }

    private void ApplySettlementFieldsOnReturn(Return returnEntity, CreateReturnRequest request)
    {
        returnEntity.SettlementType = request.SettlementType;
        returnEntity.RefundPaymentMethodId = request.SettlementType == ReturnSettlementType.MoneyRefund
            ? request.RefundPaymentMethodId
            : null;
    }

    private async Task<CreateReturnResult?> ApplySettlementAfterInventoryAsync(
        CreateReturnRequest request,
        Return returnEntity,
        List<(Sale Sale, int Quantity)> saleAssociations,
        PointOfSale returnPos,
        Guid userId)
    {
        var settledAmount = saleAssociations.Sum(x => x.Sale.Price * x.Quantity);

        switch (request.SettlementType)
        {
            case ReturnSettlementType.MoneyRefund:
                return await ApplyMoneyRefundSettlementAsync(request, settledAmount, returnPos);
            case ReturnSettlementType.GiftCard:
                return await ApplyGiftCardSettlementAsync(request, returnEntity, settledAmount, userId);
            case ReturnSettlementType.Exchange:
                return await ApplyExchangeSettlementAsync(request, returnEntity, saleAssociations, returnPos, userId);
            default:
                return new CreateReturnResult { Success = false, ErrorMessage = "Liquidación no soportada." };
        }
    }

    private async Task<CreateReturnResult?> ApplyMoneyRefundSettlementAsync(
        CreateReturnRequest request,
        decimal settledAmount,
        PointOfSale returnPos)
    {
        if (!returnPos.AllowCashRegister)
            return null;

        var cashMethod = await _paymentMethodRepository.GetByCodeAsync(CashRegisterConstants.CashPaymentMethodCode);
        if (cashMethod == null || request.RefundPaymentMethodId != cashMethod.Id)
            return null;

        var latest = await _cashRegisterRepository.GetLatestMovementAsync(returnPos.Id);
        if (latest == null)
            return null;

        var opening = await _cashRegisterRepository.GetOpeningForSessionAsync(latest.SessionId);
        if (opening == null)
            return null;

        var expected = await _cashRegisterRepository.ComputeExpectedCashAsync(
            returnPos.Id,
            latest.SessionId,
            opening.MovementDate,
            null);

        if (settledAmount > expected)
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = CashRegisterConstants.InsufficientCashForRefundMessage
            };
        }

        return null;
    }

    private async Task<CreateReturnResult?> ApplyGiftCardSettlementAsync(
        CreateReturnRequest request,
        Return returnEntity,
        decimal settledAmount,
        Guid userId)
    {
        var cardResult = await CreateReturnOriginGiftCardAsync(
            request,
            settledAmount,
            request.GiftCardSettlement!,
            userId);
        if (cardResult.Error != null)
            return cardResult.Error;

        returnEntity.SettlementGiftCardId = cardResult.CardId;
        await _returnRepository.UpdateAsync(returnEntity);
        await _unitOfWork.SaveChangesAsync();
        _pendingSettlementGiftCardId = cardResult.CardId;
        return null;
    }

    private async Task<CreateReturnResult?> ApplyExchangeSettlementAsync(
        CreateReturnRequest request,
        Return returnEntity,
        List<(Sale Sale, int Quantity)> saleAssociations,
        PointOfSale returnPos,
        Guid userId)
    {
        var exchange = request.Exchange!;
        var returnedTotal = saleAssociations.Sum(x => x.Sale.Price * x.Quantity);
        var newProducts = new List<(Product Product, int Quantity, SaleComponentPlan Plan)>();
        foreach (var np in exchange.NewProducts)
        {
            var product = await _productRepository.GetByIdAsync(np.ProductId);
            var plan = await _componentInventoryService.PlanSaleAsync(
                product!, returnPos, np.ComponentId, np.DeclinedFinding, null);
            newProducts.Add((product!, np.Quantity, plan));
        }

        var newTotal = newProducts.Sum(p => p.Plan.Price * p.Quantity);
        var cashDue = Math.Max(0m, newTotal - returnedTotal);
        var differenceAmount = Math.Max(0m, returnedTotal - newTotal);
        if (returnedTotal <= newTotal
            && exchange.DifferenceCompensation is ClassicExchangeDifferenceCompensation.GiftCard
                or ClassicExchangeDifferenceCompensation.MoneyRefund)
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "No se puede compensar una diferencia cuando el cambio no es más barato."
            };
        }

        var differenceCompensation = ResolveExchangeDifferenceCompensation(exchange, differenceAmount);

        if (differenceAmount == 0m && differenceCompensation != ClassicExchangeDifferenceCompensation.None)
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "No se puede compensar una diferencia cuando el cambio no es más barato."
            };
        }

        if (differenceCompensation == ClassicExchangeDifferenceCompensation.MoneyRefund && returnPos.AllowCashRegister)
        {
            var cashCheck = await EnsureCashRefundAvailableAsync(
                returnPos,
                request.RefundPaymentMethodId!.Value,
                differenceAmount);
            if (cashCheck != null)
                return cashCheck;
        }

        var now = DateTime.UtcNow;
        var bulkId = Guid.NewGuid();
        var newSaleIds = new List<Guid>();

        foreach (var (product, qty, plan) in newProducts)
        {
            var sale = new Sale
            {
                ProductId = product.Id,
                PointOfSaleId = request.PointOfSaleId,
                UserId = userId,
                PaymentMethodId = exchange.PaymentMethodId,
                Price = plan.Price,
                Quantity = qty,
                ComponentId = plan.ComponentId,
                ComponentPriceDelta = plan.ComponentPriceDelta,
                PriceWasOverridden = plan.PriceWasOverridden,
                OriginalProductPrice = plan.OriginalProductPrice,
                BulkOperationId = bulkId,
                SaleDate = now
            };
            sale = await _saleRepository.AddAsync(sale);
            await _unitOfWork.SaveChangesAsync();

            var movement = await _inventoryService.CreateSaleMovementAsync(
                product.Id, request.PointOfSaleId, sale.Id, qty, userId);
            if (!movement.Success)
            {
                return new CreateReturnResult
                {
                    Success = false,
                    ErrorMessage = movement.ErrorMessage ?? "Error al crear el movimiento de inventario."
                };
            }

            if (plan.DecrementComponent && plan.ComponentId.HasValue)
            {
                var componentError = await _componentInventoryService.DecrementForSaleAsync(
                    plan.ComponentId.Value, request.PointOfSaleId, sale.Id, qty, userId);
                if (componentError != null)
                {
                    return new CreateReturnResult { Success = false, ErrorMessage = componentError };
                }
            }

            newSaleIds.Add(sale.Id);
        }

        Guid? differenceCardId = null;
        if (differenceCompensation == ClassicExchangeDifferenceCompensation.GiftCard)
        {
            var cardResult = await CreateReturnOriginGiftCardAsync(
                request,
                differenceAmount,
                request.GiftCardSettlement!,
                userId);
            if (cardResult.Error != null)
                return cardResult.Error;
            differenceCardId = cardResult.CardId;
            returnEntity.SettlementGiftCardId = differenceCardId;
        }
        else if (differenceCompensation == ClassicExchangeDifferenceCompensation.MoneyRefund)
        {
            returnEntity.RefundPaymentMethodId = request.RefundPaymentMethodId;
        }

        var operation = new ClassicExchangeOperation
        {
            PointOfSaleId = request.PointOfSaleId,
            PaymentMethodId = exchange.PaymentMethodId,
            CashDue = cashDue,
            DifferenceAmount = differenceAmount,
            DifferenceCompensation = differenceCompensation,
            DifferenceRefundPaymentMethodId = differenceCompensation == ClassicExchangeDifferenceCompensation.MoneyRefund
                ? request.RefundPaymentMethodId
                : null,
            DifferenceGiftCardId = differenceCardId,
            NewSaleIdsCsv = string.Join(',', newSaleIds),
            ReturnIdsCsv = returnEntity.Id.ToString()
        };
        await _giftCardRepository.AddClassicExchangeOperationAsync(operation);
        await _unitOfWork.SaveChangesAsync();

        returnEntity.ClassicExchangeOperationId = operation.Id;
        await _returnRepository.UpdateAsync(returnEntity);
        await _unitOfWork.SaveChangesAsync();

        _pendingExchangeCashDue = cashDue;
        if (differenceCardId.HasValue)
            _pendingSettlementGiftCardId = differenceCardId;
        return null;
    }

    private async Task<CreateReturnResult?> EnsureCashRefundAvailableAsync(
        PointOfSale returnPos,
        Guid refundPaymentMethodId,
        decimal refundAmount)
    {
        var cashMethod = await _paymentMethodRepository.GetByCodeAsync(CashRegisterConstants.CashPaymentMethodCode);
        if (cashMethod == null || refundPaymentMethodId != cashMethod.Id)
            return null;

        var latest = await _cashRegisterRepository.GetLatestMovementAsync(returnPos.Id);
        if (latest == null)
            return null;

        var opening = await _cashRegisterRepository.GetOpeningForSessionAsync(latest.SessionId);
        if (opening == null)
            return null;

        var expected = await _cashRegisterRepository.ComputeExpectedCashAsync(
            returnPos.Id,
            latest.SessionId,
            opening.MovementDate,
            null);

        if (refundAmount > expected)
        {
            return new CreateReturnResult
            {
                Success = false,
                ErrorMessage = CashRegisterConstants.InsufficientCashForRefundMessage
            };
        }

        return null;
    }

    private async Task<(Guid? CardId, CreateReturnResult? Error)> CreateReturnOriginGiftCardAsync(
        CreateReturnRequest request,
        decimal amount,
        ReturnGiftCardSettlementRequest settlement,
        Guid userId)
    {
        GiftCard? card = null;
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var code = _giftCardCodeGenerator.GenerateCode();
            if (await _giftCardRepository.GetByCodeAsync(code) != null)
                continue;

            card = new GiftCard
            {
                Code = code,
                PointOfSaleId = request.PointOfSaleId,
                HolderName = settlement.HolderName,
                NominalAmount = amount,
                SpendableBalance = amount,
                ExpiryDate = settlement.ExpiryDate,
                IssuanceSaleId = null,
                Origin = GiftCardOrigin.Return,
                IssuedByUserId = userId
            };
            card = await _giftCardRepository.AddAsync(card);
            await _unitOfWork.SaveChangesAsync();
            break;
        }

        if (card == null)
        {
            return (null, new CreateReturnResult
            {
                Success = false,
                ErrorMessage = "No se pudo generar un código único de tarjeta regalo."
            });
        }

        return (card.Id, null);
    }

    private Guid? _pendingSettlementGiftCardId;
    private decimal? _pendingExchangeCashDue;

    private (Guid? GiftCardId, decimal? CashDue) ConsumePendingSettlementResult()
    {
        var card = _pendingSettlementGiftCardId;
        var cash = _pendingExchangeCashDue;
        _pendingSettlementGiftCardId = null;
        _pendingExchangeCashDue = null;
        return (card, cash);
    }
}