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
    /// Comma-separated sale identifiers created as replacements.
    /// </summary>
    public required string NewSaleIdsCsv { get; set; }

    /// <summary>
    /// Comma-separated return identifiers created for the exchange.
    /// </summary>
    public required string ReturnIdsCsv { get; set; }

    public virtual PointOfSale PointOfSale { get; set; } = null!;

    public virtual PaymentMethod PaymentMethod { get; set; } = null!;
}