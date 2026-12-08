using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Application.DTOs.Components;

public class ComponentInventoryRowDto
{
    public Guid Id { get; set; }
    public Guid ComponentId { get; set; }
    public Guid PointOfSaleId { get; set; }
    public required string Description { get; set; }
    public ProductComponentKind Kind { get; set; }
    public int Quantity { get; set; }
    public bool IsActive { get; set; }
    public decimal? MasterSalePrice { get; set; }
}

public class AssignComponentInventoryRequest
{
    public Guid ComponentId { get; set; }
    public Guid PointOfSaleId { get; set; }
}

public class AdjustComponentInventoryRequest
{
    public Guid PointOfSaleId { get; set; }
    public required string Reason { get; set; }
    public List<ComponentInventoryDeltaRequest> Lines { get; set; } = new();
}

public class ComponentInventoryDeltaRequest
{
    public Guid ComponentInventoryId { get; set; }
    public int Delta { get; set; }
}

public class ComponentInventoryMovementDto
{
    public Guid Id { get; set; }
    public Guid ComponentInventoryId { get; set; }
    public Guid ComponentId { get; set; }
    public required string Description { get; set; }
    public MovementType MovementType { get; set; }
    public int QuantityChange { get; set; }
    public int QuantityBefore { get; set; }
    public int QuantityAfter { get; set; }
    public string? Reason { get; set; }
    public Guid? SaleId { get; set; }
    public Guid? ReturnId { get; set; }
    public Guid? TransferId { get; set; }
    public DateTime MovementDate { get; set; }
}

public class SaleComponentPlan
{
    public decimal Price { get; init; }
    public bool PriceWasOverridden { get; init; }
    public decimal? OriginalProductPrice { get; init; }
    public Guid? ComponentId { get; init; }
    public decimal? ComponentPriceDelta { get; init; }
    public bool DecrementComponent { get; init; }
}

public class ProductTransferComponentLine
{
    public Guid ProductId { get; init; }
    public required string ProductName { get; init; }
    public int Quantity { get; init; }
}
