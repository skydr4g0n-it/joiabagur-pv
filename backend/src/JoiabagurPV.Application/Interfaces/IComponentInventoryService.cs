using JoiabagurPV.Application.DTOs.Components;
using JoiabagurPV.Application.DTOs.Products;
using JoiabagurPV.Domain.Entities;

namespace JoiabagurPV.Application.Interfaces;

public interface IComponentInventoryService
{
    Task<ComponentInventoryRowDto> AssignAsync(AssignComponentInventoryRequest request, CancellationToken cancellationToken = default);

    Task UnassignAsync(Guid inventoryId, CancellationToken cancellationToken = default);

    Task<PaginatedResultDto<ComponentInventoryRowDto>> ListAsync(
        Guid pointOfSaleId,
        int page,
        int pageSize,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task AdjustAsync(AdjustComponentInventoryRequest request, Guid userId, CancellationToken cancellationToken = default);

    Task<PaginatedResultDto<ComponentInventoryMovementDto>> ListMovementsAsync(
        Guid pointOfSaleId,
        DateTime? from,
        DateTime? to,
        int page,
        int pageSize,
        Guid userId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<SaleComponentPlan> PlanSaleAsync(
        Product product,
        PointOfSale pointOfSale,
        Guid? componentId,
        bool declinedFinding,
        decimal? explicitPrice,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Decrements component stock inside the caller's transaction. Returns an error message when stock is short.
    /// </summary>
    Task<string?> DecrementForSaleAsync(
        Guid componentId,
        Guid pointOfSaleId,
        Guid saleId,
        int quantity,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task RestoreForReturnAsync(
        Guid componentId,
        Guid pointOfSaleId,
        Guid returnId,
        int quantity,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves associated findings with a product transfer inside the caller's transaction.
    /// Returns an error message and writes nothing when stock is short or no default is marked.
    /// </summary>
    Task<string?> TransferWithProductsAsync(
        IReadOnlyList<ProductTransferComponentLine> lines,
        Guid originPointOfSaleId,
        Guid destinationPointOfSaleId,
        Guid transferId,
        Guid userId,
        string originReason,
        string destinationReason,
        CancellationToken cancellationToken = default);
}
