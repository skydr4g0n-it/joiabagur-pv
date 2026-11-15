namespace JoiabagurPV.Application.DTOs.Inventory;

/// <summary>
/// A single product line in a batch stock adjustment.
/// </summary>
public class BatchStockAdjustmentLineRequest
{
    public Guid ProductId { get; set; }
    public int QuantityChange { get; set; }
}

/// <summary>
/// Batch adjustment request for one point of sale.
/// </summary>
public class BatchStockAdjustmentRequest
{
    public Guid PointOfSaleId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public List<BatchStockAdjustmentLineRequest> Lines { get; set; } = new();
}

/// <summary>
/// Applied line in a batch adjustment result.
/// </summary>
public class BatchStockAdjustmentLineResult
{
    public Guid ProductId { get; set; }
    public int QuantityBefore { get; set; }
    public int QuantityAfter { get; set; }
    public int QuantityChange { get; set; }
}

/// <summary>
/// Result of a batch stock adjustment.
/// </summary>
public class BatchStockAdjustmentResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public List<BatchStockAdjustmentLineResult> Lines { get; set; } = new();
}