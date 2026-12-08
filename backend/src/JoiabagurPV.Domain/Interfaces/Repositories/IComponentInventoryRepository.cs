using JoiabagurPV.Domain.Entities;

namespace JoiabagurPV.Domain.Interfaces.Repositories;

public interface IComponentInventoryRepository : IRepository<ComponentInventory>
{
    Task<ComponentInventory?> FindAsync(Guid componentId, Guid pointOfSaleId, CancellationToken cancellationToken = default);

    Task<ComponentInventory?> LockAsync(Guid componentId, Guid pointOfSaleId, CancellationToken cancellationToken = default);

    Task<(List<ComponentInventory> Items, int TotalCount)> ListByPointOfSaleAsync(
        Guid pointOfSaleId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<List<ComponentInventoryMovement>> ListMovementsAsync(
        Guid pointOfSaleId,
        DateTime from,
        DateTime? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> CountMovementsAsync(
        Guid pointOfSaleId,
        DateTime from,
        DateTime? to,
        CancellationToken cancellationToken = default);

    Task AddMovementAsync(ComponentInventoryMovement movement, CancellationToken cancellationToken = default);
}
