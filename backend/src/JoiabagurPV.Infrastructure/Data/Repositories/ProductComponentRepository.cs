using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JoiabagurPV.Infrastructure.Data.Repositories;

/// <summary>
/// Repository implementation for ProductComponent entity operations.
/// </summary>
public class ProductComponentRepository : Repository<ProductComponent>, IProductComponentRepository
{
    private readonly ApplicationDbContext _context;

    public ProductComponentRepository(ApplicationDbContext context) : base(context)
    {
        _context = context;
    }

    /// <inheritdoc/>
    public async Task<bool> DescriptionExistsAsync(string description, Guid? excludeId = null)
    {
        var normalized = (description ?? string.Empty).Trim().ToUpperInvariant();
        var query = _context.ProductComponents
            .Where(c => c.Description.ToUpper() == normalized);

        if (excludeId.HasValue)
        {
            query = query.Where(c => c.Id != excludeId.Value);
        }

        return await query.AnyAsync();
    }

    /// <inheritdoc/>
    public async Task<ProductComponent?> FindByDescriptionAsync(
        string description,
        CancellationToken cancellationToken = default)
    {
        var normalized = (description ?? string.Empty).Trim().ToUpperInvariant();
        return await _context.ProductComponents
            .FirstOrDefaultAsync(
                c => c.Description.ToUpper() == normalized,
                cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<List<ProductComponent>> SearchActiveAsync(
        string query,
        int maxResults = 20,
        ProductComponentKind? kind = null)
    {
        var normalized = (query ?? string.Empty).Trim().ToUpperInvariant();
        var q = _context.ProductComponents
            .Where(c => c.IsActive && c.Description.ToUpper().Contains(normalized));

        if (kind is not null)
        {
            q = q.Where(c => c.Kind == kind);
        }

        return await q
            .OrderBy(c => c.Description)
            .Take(maxResults)
            .ToListAsync();
    }
}
