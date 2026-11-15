using JoiabagurPV.Application.DTOs.Inventory;

namespace JoiabagurPV.Application.Interfaces;

/// <summary>
/// Service interface for inventory management operations.
/// </summary>
public interface IInventoryService
{
    #region Assignment Operations

    /// <summary>
    /// Assigns a product to a point of sale.
    /// </summary>
    /// <param name="request">The assignment request.</param>
    /// <returns>The assignment result.</returns>
    Task<AssignmentResult> AssignProductAsync(AssignProductRequest request);

    /// <summary>
    /// Assigns multiple products to a point of sale.
    /// </summary>
    /// <param name="request">The bulk assignment request.</param>
    /// <returns>The bulk assignment result.</returns>
    Task<BulkAssignmentResult> AssignProductsAsync(BulkAssignProductsRequest request);

    /// <summary>
    /// Unassigns a product from a point of sale (soft delete).
    /// </summary>
    /// <param name="request">The unassignment request.</param>
    /// <returns>The assignment result.</returns>
    Task<AssignmentResult> UnassignProductAsync(UnassignProductRequest request);

    /// <summary>
    /// Gets products assigned to a point of sale.
    /// </summary>
    /// <param name="pointOfSaleId">The point of sale ID.</param>
    /// <param name="page">Page number (1-based).</param>
    /// <param name="pageSize">Page size (max 50).</param>
    /// <returns>Paginated list of assigned inventory records.</returns>
    Task<PaginatedInventoryResult> GetAssignedProductsAsync(Guid pointOfSaleId, int page = 1, int pageSize = 50);

    #endregion

    #region Stock Query Operations

    /// <summary>
    /// Gets stock for a point of sale.
    /// </summary>
    /// <param name="pointOfSaleId">The point of sale ID.</param>
    /// <param name="page">Page number (1-based).</param>
    /// <param name="pageSize">Page size (max 50).</param>
    /// <returns>Paginated list of inventory records.</returns>
    Task<PaginatedInventoryResult> GetStockByPointOfSaleAsync(Guid pointOfSaleId, int page = 1, int pageSize = 50);

    /// <summary>
    /// Gets centralized stock view (aggregated by product).
    /// </summary>
    /// <param name="page">Page number (1-based).</param>
    /// <param name="pageSize">Page size (max 50).</param>
    /// <returns>Paginated list of centralized stock records.</returns>
    Task<PaginatedCentralizedStockResult> GetCentralizedStockAsync(int page = 1, int pageSize = 50);

    /// <summary>
    /// Gets stock breakdown for a product across all points of sale.
    /// </summary>
    /// <param name="productId">The product ID.</param>
    /// <returns>Centralized stock with breakdown.</returns>
    Task<CentralizedStockDto?> GetStockBreakdownAsync(Guid productId);

    /// <summary>
    /// Searches inventory by product name or SKU for a specific point of sale.
    /// </summary>
    /// <param name="pointOfSaleId">The point of sale ID.</param>
    /// <param name="query">The search query (product name or SKU).</param>
    /// <returns>List of matching inventory records.</returns>
    Task<List<InventoryDto>> SearchInventoryAsync(Guid pointOfSaleId, string query);

    #endregion

    #region Stock Adjustment Operations

    /// <summary>
    /// Adjusts stock for a product at a point of sale.
    /// </summary>
    /// <param name="request">The adjustment request.</param>
    /// <param name="userId">The ID of the user making the adjustment.</param>
    /// <returns>The adjustment result.</returns>
    Task<StockAdjustmentResult> AdjustStockAsync(StockAdjustmentRequest request, Guid userId);

    /// <summary>
    /// Applies a batch stock adjustment at one point of sale in one transaction.
    /// </summary>
    Task<BatchStockAdjustmentResult> AdjustBatchAsync(BatchStockAdjustmentRequest request, Guid userId);

    #endregion

    #region Stock Transfer Operations

    /// <summary>
    /// Lists active origin stock with quantity greater than zero for transfers.
    /// </summary>
    Task<PaginatedTransferSourceResult> GetTransferSourceAsync(Guid pointOfSaleId, int page = 1, int pageSize = 50);

    /// <summary>
    /// Transfers stock between two active points of sale in one transaction.
    /// </summary>
    Task<StockTransferResult> TransferAsync(StockTransferRequest request, Guid userId);

    #endregion

    #region Sales Integration Operations

    /// <summary>
    /// Creates a sale movement and updates stock automatically.
    /// Used by sales-management to record inventory movements during sale.
    /// </summary>
    /// <param name="productId">The ID of the product sold.</param>
    /// <param name="pointOfSaleId">The ID of the point of sale.</param>
    /// <param name="saleId">The ID of the sale.</param>
    /// <param name="quantity">The quantity sold (positive number).</param>
    /// <param name="userId">The ID of the user who made the sale.</param>
    /// <returns>The movement creation result.</returns>
    Task<SaleMovementResult> CreateSaleMovementAsync(
        Guid productId, 
        Guid pointOfSaleId, 
        Guid saleId, 
        int quantity, 
        Guid userId);

    /// <summary>
    /// Creates a return movement and updates stock automatically.
    /// Used by returns-management to record inventory movements during return.
    /// </summary>
    /// <param name="productId">The ID of the product returned.</param>
    /// <param name="pointOfSaleId">The ID of the point of sale.</param>
    /// <param name="returnId">The ID of the return.</param>
    /// <param name="quantity">The quantity returned (positive number).</param>
    /// <param name="userId">The ID of the user who registered the return.</param>
    /// <returns>The movement creation result.</returns>
    Task<SaleMovementResult> CreateReturnMovementAsync(
        Guid productId,
        Guid pointOfSaleId,
        Guid returnId,
        int quantity,
        Guid userId);

    #endregion
}

