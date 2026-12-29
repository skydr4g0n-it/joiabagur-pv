using JoiabagurPV.Application.DTOs.Returns;
using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Tests.TestHelpers;

public static class ReturnTestRequest
{
    public static CreateReturnRequest AsMoneyRefund(this CreateReturnRequest request, Guid paymentMethodId)
    {
        request.SettlementType = ReturnSettlementType.MoneyRefund;
        request.RefundPaymentMethodId = paymentMethodId;
        return request;
    }

    public static CreateReturnRequest AsGiftCardSettlement(
        this CreateReturnRequest request,
        DateOnly expiryDate,
        string? holderName = null)
    {
        request.SettlementType = ReturnSettlementType.GiftCard;
        request.GiftCardSettlement = new ReturnGiftCardSettlementRequest
        {
            ExpiryDate = expiryDate,
            HolderName = holderName
        };
        return request;
    }
}