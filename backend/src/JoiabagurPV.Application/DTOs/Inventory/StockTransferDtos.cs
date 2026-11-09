namespace JoiabagurPV.Application.DTOs.Inventory;

/// <summary>
/// A single product line in a stock transfer commit.
/// </summary>
public class StockTransferLineRequest
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}

/// <summary>
/// Commit request to transfer stock between two points of sale.
/// </summary>
public class StockTransferRequest
{
    public Guid OriginPointOfSaleId { get; set; }
    public Guid DestinationPointOfSaleId { get; set; }
    public string? Note { get; set; }
    public List<StockTransferLineRequest> Lines { get; set; } = new();
}

/// <summary>
/// Result of a stock transfer commit.
/// </summary>
public class StockTransferResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public Guid? TransferId { get; set; }
}

/// <summary>
/// Transferable origin stock row (active inventory with quantity &gt; 0).
/// </summary>
public class TransferSourceItemDto
{
    public Guid ProductId { get; set; }
    public string ProductSku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

/// <summary>
/// Paged transferable origin stock for the transfer screen.
/// </summary>
public class PaginatedTransferSourceResult
{
    public bool Success { get; set; } = true;
    public string? ErrorMessage { get; set; }
    public List<TransferSourceItemDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
}
