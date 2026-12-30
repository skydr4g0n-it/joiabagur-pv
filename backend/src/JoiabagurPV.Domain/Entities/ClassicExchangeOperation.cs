using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Domain.Entities;

/// <summary>
/// Idempotent record of a classic return exchange (replacement sales and cash due).
/// </summary>
public class ClassicExchangeOperation : BaseEntity
{
    public Guid PointOfSaleId { get; set; }

    public Guid PaymentMethodId { get; set; }

    /// <summary>
    /// Cash collected for a dearer exchange; zero when same price or cheaper.
    /// </summary>
    public decimal CashDue { get; set; }

    /// <summary>
    /// Returned total minus replacement total when the exchange is cheaper; zero otherwise.
    /// </summary>
    public decimal DifferenceAmount { get; set; }

    /// <summary>
    /// Compensation for <see cref="DifferenceAmount"/> on a cheaper exchange.
    /// </summary>
    public ClassicExchangeDifferenceCompensation DifferenceCompensation { get; set; }

    /// <summary>
    /// Refund method when <see cref="DifferenceCompensation"/> is money.
    /// </summary>
    public Guid? DifferenceRefundPaymentMethodId { get; set; }

    /// <summary>
    /// Return-origin card created for the difference when compensation is gift card.
    /// </summary>
    public Guid? DifferenceGiftCardId { get; set; }

    /// <summary>
    /// Comma-separated sale identifiers created as replacements.
    /// </summary>
    public required string NewSaleIdsCsv { get; set; }

    /// <summary>
    /// Comma-separated return identifiers created for the exchange.
    /// </summary>
    public required string ReturnIdsCsv { get; set; }

    public virtual PointOfSale PointOfSale { get; set; } = null!;

    public virtual PaymentMethod PaymentMethod { get; set; } = null!;

    public virtual PaymentMethod? DifferenceRefundPaymentMethod { get; set; }

    public virtual GiftCard? DifferenceGiftCard { get; set; }
}