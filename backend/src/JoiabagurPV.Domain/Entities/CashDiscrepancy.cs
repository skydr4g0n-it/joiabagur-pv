namespace JoiabagurPV.Domain.Entities;

/// <summary>
/// Informational record when an opening or closing count differs from expected.
/// Does not post a cash movement.
/// </summary>
public class CashDiscrepancy : BaseEntity
{
    public Guid CashMovementId { get; set; }

    public decimal ExpectedAmount { get; set; }

    public decimal CountedAmount { get; set; }

    /// <summary>
    /// Counted minus expected.
    /// </summary>
    public decimal Difference { get; set; }

    public required string Comment { get; set; }

    public virtual CashMovement CashMovement { get; set; } = null!;
}