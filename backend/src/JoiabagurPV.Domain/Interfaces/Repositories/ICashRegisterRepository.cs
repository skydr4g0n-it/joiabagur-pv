using JoiabagurPV.Domain.Entities;

namespace JoiabagurPV.Domain.Interfaces.Repositories;

public interface ICashRegisterRepository
{
    Task<CashMovement?> GetLatestMovementAsync(Guid pointOfSaleId);

    Task<CashMovement?> GetOpeningForSessionAsync(Guid sessionId);

    Task<List<CashMovement>> GetSessionMovementsAsync(Guid sessionId);

    Task AddMovementAsync(CashMovement movement);

    Task AddDiscrepancyAsync(CashDiscrepancy discrepancy);

    Task<(List<CashMovement> Items, int TotalCount)> GetMovementsPageAsync(
        Guid pointOfSaleId,
        int page,
        int pageSize,
        DateTime? movementFromInclusive = null,
        DateTime? movementToExclusive = null);

    Task<bool> IsSessionOpenAsync(Guid pointOfSaleId);

    Task<CashMovement?> GetLastClosingAsync(Guid pointOfSaleId);

    Task<decimal> ComputeExpectedCashAsync(
        Guid pointOfSaleId,
        Guid sessionId,
        DateTime openingTimestamp,
        DateTime? closeExclusive);
}