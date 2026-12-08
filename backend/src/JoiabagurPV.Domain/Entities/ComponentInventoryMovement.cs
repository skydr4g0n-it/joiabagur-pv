using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Domain.Entities;

/// <summary>
/// Audit row for a change in <see cref="ComponentInventory"/> quantity.
/// Reuses <see cref="MovementType"/> Sale, Return, Adjustment, and Transfer.
/// </summary>
public class ComponentInventoryMovement : BaseEntity
{
    public Guid ComponentInventoryId { get; set; }

    public MovementType MovementType { get; set; }

    /// <summary>Signed quantity change (positive adds stock).</summary>
    public int QuantityChange { get; set; }

    public int QuantityBefore { get; set; }

    public int QuantityAfter { get; set; }

    /// <summary>Required for adjustments. Max 500 characters.</summary>
    public string? Reason { get; set; }

    public Guid UserId { get; set; }

    public Guid? SaleId { get; set; }

    public Guid? ReturnId { get; set; }

    /// <summary>Shared identifier for paired Transfer movements in one product transfer.</summary>
    public Guid? TransferId { get; set; }

    public DateTime MovementDate { get; set; }

    public virtual ComponentInventory ComponentInventory { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
