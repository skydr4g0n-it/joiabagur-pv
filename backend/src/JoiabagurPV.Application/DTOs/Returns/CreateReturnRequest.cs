using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Application.DTOs.Returns;

/// <summary>
/// Request DTO for creating a return.
/// </summary>
public class CreateReturnRequest
{
    /// <summary>
    /// The product being returned.
    /// </summary>
    public Guid ProductId { get; set; }

    /// <summary>
    /// The point of sale where the return is registered.
    /// Must match the POS where original sale(s) occurred.
    /// </summary>
    public Guid PointOfSaleId { get; set; }

    /// <summary>
    /// Total quantity being returned.
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Category of the return (required).
    /// </summary>
    public ReturnCategory Category { get; set; }

    /// <summary>
    /// Optional free-text reason for the return.
    /// Max 500 characters.
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Sale associations with quantities per sale.
    /// Total quantity from all associations must equal Quantity.
    /// </summary>
    public List<SaleAssociationRequest> SaleAssociations { get; set; } = new();

    /// <summary>
    /// Optional photo data (for documenting return condition).
    /// Base64 encoded string or null if no photo.
    /// </summary>
    public string? PhotoBase64 { get; set; }

    /// <summary>
    /// Original file name for the photo.
    /// </summary>
    public string? PhotoFileName { get; set; }

    /// <summary>
    /// Required settlement for classic returns (money refund, gift card, or exchange).
    /// </summary>
    public ReturnSettlementType SettlementType { get; set; }

    /// <summary>
    /// Payment method for a money refund (must be active on the POS and not GIFT_CARD).
    /// </summary>
    public Guid? RefundPaymentMethodId { get; set; }

    /// <summary>
    /// Gift-card settlement details when <see cref="SettlementType"/> is GiftCard.
    /// </summary>
    public ReturnGiftCardSettlementRequest? GiftCardSettlement { get; set; }

    /// <summary>
    /// Classic exchange details when <see cref="SettlementType"/> is Exchange.
    /// </summary>
    public ClassicExchangeSettlementRequest? Exchange { get; set; }
}

/// <summary>
/// Gift-card settlement parameters on a return.
/// </summary>
public class ReturnGiftCardSettlementRequest
{
    public DateOnly ExpiryDate { get; set; }

    public string? HolderName { get; set; }
}

/// <summary>
/// Classic exchange settlement on a return.
/// </summary>
public class ClassicExchangeSettlementRequest
{
    public Guid PaymentMethodId { get; set; }

    /// <summary>
    /// When the replacement total is lower, how to compensate the difference. Omitted means none.
    /// </summary>
    public ClassicExchangeDifferenceCompensation? DifferenceCompensation { get; set; }

    public List<ClassicExchangeReplacementRequest> NewProducts { get; set; } = new();
}

/// <summary>
/// A replacement product line for classic exchange.
/// </summary>
public class ClassicExchangeReplacementRequest
{
    public Guid ProductId { get; set; }

    public int Quantity { get; set; }

    public Guid? ComponentId { get; set; }

    public bool DeclinedFinding { get; set; }
}

/// <summary>
/// Request DTO for associating a sale with a return.
/// </summary>
public class SaleAssociationRequest
{
    /// <summary>
    /// The sale to associate with the return.
    /// </summary>
    public Guid SaleId { get; set; }

    /// <summary>
    /// Quantity to return from this specific sale.
    /// </summary>
    public int Quantity { get; set; }
}
