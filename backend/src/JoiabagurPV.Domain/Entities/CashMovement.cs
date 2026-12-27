using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Domain.Entities;

/// <summary>
/// Cash register ledger entry for a point of sale (opening, adjustment, or closing).
/// </summary>
public class CashMovement : BaseEntity
{
    public Guid PointOfSaleId { get; set; }

    public Guid UserId { get; set; }

    /// <summary>
    /// Shared identifier for all movements in one open/close session.
    /// Created at opening and reused until closing.
    /// </summary>
    public Guid SessionId { get; set; }

    public CashMovementType MovementType { get; set; }

    /// <summary>
    /// Physical count for opening/closing, or adjustment amount (always positive).
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Required for cash-in and cash-out adjustments.
    /// </summary>
    public string? Reason { get; set; }

    public DateTime MovementDate { get; set; }

    public virtual PointOfSale PointOfSale { get; set; } = null!;

    public virtual User User { get; set; } = null!;

    public virtual CashDiscrepancy? Discrepancy { get; set; }
}