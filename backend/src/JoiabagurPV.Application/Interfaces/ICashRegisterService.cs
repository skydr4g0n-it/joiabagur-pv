using JoiabagurPV.Application.DTOs.CashRegister;

namespace JoiabagurPV.Application.Interfaces;

public interface ICashRegisterService
{
    Task<CashRegisterStatusDto> GetStatusAsync(Guid pointOfSaleId, Guid userId, bool isAdmin);

    Task<CashRegisterStatusDto> OpenAsync(
        Guid pointOfSaleId,
        CashCountRequest request,
        Guid userId,
        bool isAdmin);

    Task<CashRegisterStatusDto> CloseAsync(
        Guid pointOfSaleId,
        CashCountRequest request,
        Guid userId,
        bool isAdmin);

    Task<CashRegisterStatusDto> AdjustAsync(
        Guid pointOfSaleId,
        CashAdjustmentRequest request,
        Guid userId,
        bool isAdmin);

    Task<CashMovementListDto> GetMovementsAsync(
        Guid pointOfSaleId,
        int page,
        int pageSize,
        Guid userId,
        bool isAdmin,
        DateOnly? movementFrom = null,
        DateOnly? movementTo = null);

    Task EnsureOpenIfEnabledAsync(Guid pointOfSaleId);
}