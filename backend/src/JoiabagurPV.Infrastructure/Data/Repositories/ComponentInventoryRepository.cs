using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JoiabagurPV.Infrastructure.Data.Repositories;

public class ComponentInventoryRepository : Repository<ComponentInventory>, IComponentInventoryRepository
{
    public ComponentInventoryRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<ComponentInventory?> FindAsync(
        Guid componentId,
        Guid pointOfSaleId,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(i => i.Component)
            .FirstOrDefaultAsync(
                i => i.ComponentId == componentId && i.PointOfSaleId == pointOfSaleId,
                cancellationToken);
    }

    public async Task<ComponentInventory?> LockAsync(
        Guid componentId,
        Guid pointOfSaleId,
        CancellationToken cancellationToken = default)
    {
        await _context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            SELECT "Id" FROM "ComponentInventories"
            WHERE "ComponentId" = {componentId} AND "PointOfSaleId" = {pointOfSaleId}
            FOR UPDATE
            """,
            cancellationToken);

        var row = await FindAsync(componentId, pointOfSaleId, cancellationToken);
        if (row != null)
        {
            await _context.Entry(row).ReloadAsync(cancellationToken);
            await _context.Entry(row).Reference(i => i.Component).LoadAsync(cancellationToken);
        }

        return row;
    }

    public async Task<(List<ComponentInventory> Items, int TotalCount)> ListByPointOfSaleAsync(
        Guid pointOfSaleId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbSet
            .Include(i => i.Component)
            .Where(i => i.PointOfSaleId == pointOfSaleId && i.IsActive);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(i => i.Component.Description)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<List<ComponentInventoryMovement>> ListMovementsAsync(
        Guid pointOfSaleId,
        DateTime from,
        DateTime? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return await Movements(pointOfSaleId, from, to)
            .OrderByDescending(m => m.MovementDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountMovementsAsync(
        Guid pointOfSaleId,
        DateTime from,
        DateTime? to,
        CancellationToken cancellationToken = default)
    {
        return await Movements(pointOfSaleId, from, to).CountAsync(cancellationToken);
    }

    public async Task AddMovementAsync(ComponentInventoryMovement movement, CancellationToken cancellationToken = default)
    {
        await _context.ComponentInventoryMovements.AddAsync(movement, cancellationToken);
    }

    private IQueryable<ComponentInventoryMovement> Movements(Guid pointOfSaleId, DateTime from, DateTime? to)
    {
        var query = _context.ComponentInventoryMovements
            .Include(m => m.ComponentInventory)
            .ThenInclude(i => i.Component)
            .Where(m => m.ComponentInventory.PointOfSaleId == pointOfSaleId && m.MovementDate >= from);

        if (to.HasValue)
        {
            query = query.Where(m => m.MovementDate <= to.Value);
        }

        return query;
    }
}
