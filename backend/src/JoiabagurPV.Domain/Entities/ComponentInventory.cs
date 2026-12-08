namespace JoiabagurPV.Domain.Entities;

/// <summary>
/// Stock of a Hilo, Cadena, or Aros component at one point of sale.
/// Separate from product <see cref="Inventory"/>.
/// </summary>
public class ComponentInventory : BaseEntity
{
    /// <summary>Master component whose stock this row tracks.</summary>
    public Guid ComponentId { get; set; }

    /// <summary>Point of sale that holds this stock.</summary>
    public Guid PointOfSaleId { get; set; }

    /// <summary>Current quantity. Must stay non-negative.</summary>
    public int Quantity { get; set; }

    /// <summary>False when the component is unassigned from this point of sale.</summary>
    public bool IsActive { get; set; } = true;

    public virtual ProductComponent Component { get; set; } = null!;

    public virtual PointOfSale PointOfSale { get; set; } = null!;

    public virtual ICollection<ComponentInventoryMovement> Movements { get; set; } = new List<ComponentInventoryMovement>();
}
