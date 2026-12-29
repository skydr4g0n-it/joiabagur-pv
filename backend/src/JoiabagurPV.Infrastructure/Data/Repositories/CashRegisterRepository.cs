using JoiabagurPV.Domain.CashRegister;
using JoiabagurPV.Domain.Constants;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JoiabagurPV.Infrastructure.Data.Repositories;

public class CashRegisterRepository : ICashRegisterRepository
{
    private readonly ApplicationDbContext _context;

    public CashRegisterRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<CashMovement?> GetLatestMovementAsync(Guid pointOfSaleId)
    {
        return _context.CashMovements
            .Include(m => m.Discrepancy)
            .Where(m => m.PointOfSaleId == pointOfSaleId)
            .OrderByDescending(m => m.MovementDate)
            .ThenByDescending(m => m.CreatedAt)
            .FirstOrDefaultAsync();
    }

    public Task<CashMovement?> GetOpeningForSessionAsync(Guid sessionId)
    {
        return _context.CashMovements
            .FirstOrDefaultAsync(m => m.SessionId == sessionId && m.MovementType == CashMovementType.Opening);
    }

    public Task<List<CashMovement>> GetSessionMovementsAsync(Guid sessionId)
    {
        return _context.CashMovements
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.MovementDate)
            .ThenBy(m => m.CreatedAt)
            .ToListAsync();
    }

    public async Task AddMovementAsync(CashMovement movement)
    {
        await _context.CashMovements.AddAsync(movement);
    }

    public async Task AddDiscrepancyAsync(CashDiscrepancy discrepancy)
    {
        await _context.CashDiscrepancies.AddAsync(discrepancy);
    }

    public async Task<(List<CashMovement> Items, int TotalCount)> GetMovementsPageAsync(
        Guid pointOfSaleId,
        int page,
        int pageSize,
        DateTime? movementFromInclusive = null,
        DateTime? movementToExclusive = null)
    {
        var query = _context.CashMovements
            .Include(m => m.User)
            .Include(m => m.Discrepancy)
            .Where(m => m.PointOfSaleId == pointOfSaleId);

        if (movementFromInclusive.HasValue)
        {
            query = query.Where(m => m.MovementDate >= movementFromInclusive.Value);
        }

        if (movementToExclusive.HasValue)
        {
            query = query.Where(m => m.MovementDate < movementToExclusive.Value);
        }

        query = query
            .OrderByDescending(m => m.MovementDate)
            .ThenByDescending(m => m.CreatedAt);

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task<bool> IsSessionOpenAsync(Guid pointOfSaleId)
    {
        var latest = await GetLatestMovementAsync(pointOfSaleId);
        return latest != null && CashMovementRules.IsOpenState(latest.MovementType);
    }

    public Task<CashMovement?> GetLastClosingAsync(Guid pointOfSaleId)
    {
        return _context.CashMovements
            .Where(m => m.PointOfSaleId == pointOfSaleId && m.MovementType == CashMovementType.Closing)
            .OrderByDescending(m => m.MovementDate)
            .ThenByDescending(m => m.CreatedAt)
            .FirstOrDefaultAsync();
    }

    public async Task<decimal> ComputeExpectedCashAsync(
        Guid pointOfSaleId,
        Guid sessionId,
        DateTime openingTimestamp,
        DateTime? closeExclusive)
    {
        var opening = await GetOpeningForSessionAsync(sessionId);
        if (opening == null)
            return 0m;

        var windowEnd = closeExclusive ?? DateTime.UtcNow;

        var sessionMovements = await GetSessionMovementsAsync(sessionId);
        var cashIn = sessionMovements
            .Where(m => m.MovementType == CashMovementType.CashIn)
            .Sum(m => m.Amount);
        var cashOut = sessionMovements
            .Where(m => m.MovementType == CashMovementType.CashOut)
            .Sum(m => m.Amount);

        var cashMethodId = await _context.PaymentMethods
            .Where(pm => pm.Code == CashRegisterConstants.CashPaymentMethodCode)
            .Select(pm => pm.Id)
            .FirstAsync();

        var exchangeSaleIds = await GetExchangeCreatedSaleIdsAsync(pointOfSaleId, openingTimestamp, windowEnd);
        exchangeSaleIds.UnionWith(await GetClassicExchangeCreatedSaleIdsAsync(pointOfSaleId, openingTimestamp, windowEnd));

        var sales = await _context.Sales
            .Include(s => s.Product)
            .Include(s => s.PaymentMethod)
            .Where(s => s.PointOfSaleId == pointOfSaleId
                && s.SaleDate >= openingTimestamp
                && s.SaleDate < windowEnd
                && s.PaymentMethodId == cashMethodId)
            .ToListAsync();

        var saleIds = sales.Select(s => s.Id).ToList();
        var coverageMap = await GetNetCoverageBySaleAsync(saleIds);

        decimal productCash = 0m;
        decimal issuanceCash = 0m;
        foreach (var sale in sales)
        {
            if (exchangeSaleIds.Contains(sale.Id))
                continue;

            var gross = sale.Price * sale.Quantity;
            var netCoverage = coverageMap.GetValueOrDefault(sale.Id, 0m);
            var cashCollected = Math.Max(0m, gross - netCoverage);

            if (sale.Product.SystemProductKind == SystemProductKind.GiftCard)
                issuanceCash += gross;
            else
                productCash += cashCollected;
        }

        var exchangeCash = await _context.GiftCardExchangeOperations
            .Where(o => o.PointOfSaleId == pointOfSaleId
                && o.PaymentMethodId == cashMethodId
                && o.CreatedAt >= openingTimestamp
                && o.CreatedAt < windowEnd)
            .SumAsync(o => o.CashDue);

        var classicExchangeCash = await _context.ClassicExchangeOperations
            .Where(o => o.PointOfSaleId == pointOfSaleId
                && o.PaymentMethodId == cashMethodId
                && o.CreatedAt >= openingTimestamp
                && o.CreatedAt < windowEnd)
            .SumAsync(o => o.CashDue);

        var cashRefundReturns = await _context.Returns
            .Include(r => r.ReturnSales)
            .Where(r => r.PointOfSaleId == pointOfSaleId
                && r.SettlementType == ReturnSettlementType.MoneyRefund
                && r.RefundPaymentMethodId == cashMethodId
                && r.ReturnDate >= openingTimestamp
                && r.ReturnDate < windowEnd)
            .ToListAsync();
        var cashRefunds = cashRefundReturns.Sum(r => r.ReturnSales.Sum(rs => rs.Quantity * rs.UnitPrice));

        var exchangeReturns = await _context.Returns
            .Include(r => r.ReturnSales)
            .Where(r => r.PointOfSaleId == pointOfSaleId
                && r.SettlementType == ReturnSettlementType.Exchange
                && r.ReturnDate >= openingTimestamp
                && r.ReturnDate < windowEnd)
            .ToListAsync();
        var exchangeReturnSaleIds = exchangeReturns
            .SelectMany(r => r.ReturnSales)
            .Select(rs => rs.SaleId)
            .Distinct()
            .ToList();
        var cashOriginalSaleIds = exchangeReturnSaleIds.Count == 0
            ? new HashSet<Guid>()
            : await _context.Sales
                .Where(s => exchangeReturnSaleIds.Contains(s.Id) && s.PaymentMethodId == cashMethodId)
                .Select(s => s.Id)
                .ToHashSetAsync();
        var exchangeCashReturned = exchangeReturns.Sum(r => r.ReturnSales
            .Where(rs => cashOriginalSaleIds.Contains(rs.SaleId))
            .Sum(rs => rs.Quantity * rs.UnitPrice));

        return opening.Amount + productCash + issuanceCash + exchangeCash + classicExchangeCash
            + cashIn - cashOut - cashRefunds - exchangeCashReturned;
    }

    private async Task<HashSet<Guid>> GetExchangeCreatedSaleIdsAsync(
        Guid pointOfSaleId,
        DateTime from,
        DateTime to)
    {
        var csvRows = await _context.GiftCardExchangeOperations
            .Where(o => o.PointOfSaleId == pointOfSaleId && o.CreatedAt >= from && o.CreatedAt < to)
            .Select(o => o.NewSaleIdsCsv)
            .ToListAsync();

        var ids = new HashSet<Guid>();
        foreach (var csv in csvRows)
        {
            foreach (var part in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (Guid.TryParse(part, out var id))
                    ids.Add(id);
            }
        }

        return ids;
    }

    private async Task<HashSet<Guid>> GetClassicExchangeCreatedSaleIdsAsync(
        Guid pointOfSaleId,
        DateTime from,
        DateTime to)
    {
        var csvRows = await _context.ClassicExchangeOperations
            .Where(o => o.PointOfSaleId == pointOfSaleId && o.CreatedAt >= from && o.CreatedAt < to)
            .Select(o => o.NewSaleIdsCsv)
            .ToListAsync();

        var ids = new HashSet<Guid>();
        foreach (var csv in csvRows)
        {
            foreach (var part in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (Guid.TryParse(part, out var id))
                    ids.Add(id);
            }
        }

        return ids;
    }

    private async Task<Dictionary<Guid, decimal>> GetNetCoverageBySaleAsync(List<Guid> saleIds)
    {
        if (saleIds.Count == 0)
            return new Dictionary<Guid, decimal>();

        var coverageRows = await _context.GiftCardCoverageEntries
            .Where(e => saleIds.Contains(e.SaleId))
            .GroupBy(e => e.SaleId)
            .Select(g => new
            {
                SaleId = g.Key,
                Apply = g.Where(e => e.EntryType == GiftCardCoverageEntryType.Apply).Sum(e => e.Amount),
                Release = g.Where(e => e.EntryType == GiftCardCoverageEntryType.Release).Sum(e => e.Amount)
            })
            .ToListAsync();

        return coverageRows.ToDictionary(r => r.SaleId, r => r.Apply - r.Release);
    }
}