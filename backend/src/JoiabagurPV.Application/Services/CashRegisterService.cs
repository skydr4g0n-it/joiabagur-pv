using JoiabagurPV.Application.DTOs.CashRegister;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.CashRegister;
using JoiabagurPV.Domain.Constants;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Exceptions;
using JoiabagurPV.Domain.Interfaces.Repositories;
namespace JoiabagurPV.Application.Services;

public class CashRegisterService : ICashRegisterService
{
    private readonly ICashRegisterRepository _cashRegisterRepository;
    private readonly IPointOfSaleRepository _pointOfSaleRepository;
    private readonly IUserPointOfSaleRepository _userPointOfSaleRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CashRegisterService(
        ICashRegisterRepository cashRegisterRepository,
        IPointOfSaleRepository pointOfSaleRepository,
        IUserPointOfSaleRepository userPointOfSaleRepository,
        IUnitOfWork unitOfWork)
    {
        _cashRegisterRepository = cashRegisterRepository;
        _pointOfSaleRepository = pointOfSaleRepository;
        _userPointOfSaleRepository = userPointOfSaleRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<CashRegisterStatusDto> GetStatusAsync(Guid pointOfSaleId, Guid userId, bool isAdmin)
    {
        var pos = await RequireAccessAsync(pointOfSaleId, userId, isAdmin);
        return await BuildStatusAsync(pos);
    }

    public async Task<CashRegisterStatusDto> OpenAsync(
        Guid pointOfSaleId,
        CashCountRequest request,
        Guid userId,
        bool isAdmin)
    {
        if (request.CountedAmount < 0)
            throw new DomainException("El importe contado no puede ser negativo.");

        var pos = await RequireAccessAsync(pointOfSaleId, userId, isAdmin);
        if (!pos.AllowCashRegister)
            throw new DomainException(CashRegisterConstants.CashManagementOffMessage);

        var latest = await _cashRegisterRepository.GetLatestMovementAsync(pointOfSaleId);
        if (latest != null && CashMovementRules.IsOpenState(latest.MovementType))
            throw new DomainException(CashRegisterConstants.AlreadyOpenMessage);

        decimal? expectedFromLastClose = null;
        if (latest?.MovementType == CashMovementType.Closing)
            expectedFromLastClose = latest.Amount;

        if (expectedFromLastClose.HasValue && expectedFromLastClose.Value != request.CountedAmount)
        {
            if (!request.ConfirmDiscrepancy)
                throw new CashRegisterDiscrepancyException(expectedFromLastClose.Value, request.CountedAmount);

            if (string.IsNullOrWhiteSpace(request.Comment))
                throw new DomainException(CashRegisterConstants.DiscrepancyCommentRequiredMessage);
        }

        var now = DateTime.UtcNow;
        var sessionId = Guid.NewGuid();
        var movement = new CashMovement
        {
            PointOfSaleId = pointOfSaleId,
            UserId = userId,
            SessionId = sessionId,
            MovementType = CashMovementType.Opening,
            Amount = request.CountedAmount,
            MovementDate = now
        };

        await _cashRegisterRepository.AddMovementAsync(movement);

        if (expectedFromLastClose.HasValue && expectedFromLastClose.Value != request.CountedAmount)
        {
            await _cashRegisterRepository.AddDiscrepancyAsync(new CashDiscrepancy
            {
                CashMovementId = movement.Id,
                ExpectedAmount = expectedFromLastClose.Value,
                CountedAmount = request.CountedAmount,
                Difference = request.CountedAmount - expectedFromLastClose.Value,
                Comment = request.Comment!.Trim()
            });
        }

        await _unitOfWork.SaveChangesAsync();
        return await BuildStatusAsync(pos);
    }

    public async Task<CashRegisterStatusDto> CloseAsync(
        Guid pointOfSaleId,
        CashCountRequest request,
        Guid userId,
        bool isAdmin)
    {
        if (request.CountedAmount < 0)
            throw new DomainException("El importe contado no puede ser negativo.");

        var pos = await RequireAccessAsync(pointOfSaleId, userId, isAdmin);
        if (!pos.AllowCashRegister)
            throw new DomainException(CashRegisterConstants.CashManagementOffMessage);

        var latest = await _cashRegisterRepository.GetLatestMovementAsync(pointOfSaleId);
        if (latest == null || !CashMovementRules.IsOpenState(latest.MovementType))
            throw new DomainException(CashRegisterConstants.RegisterClosedMessage);

        var opening = await _cashRegisterRepository.GetOpeningForSessionAsync(latest.SessionId)
            ?? throw new DomainException("Sesión de caja inválida.");

        var expected = await _cashRegisterRepository.ComputeExpectedCashAsync(
            pointOfSaleId,
            latest.SessionId,
            opening.MovementDate,
            closeExclusive: DateTime.UtcNow);

        if (expected != request.CountedAmount)
        {
            if (!request.ConfirmDiscrepancy)
                throw new CashRegisterDiscrepancyException(expected, request.CountedAmount);

            if (string.IsNullOrWhiteSpace(request.Comment))
                throw new DomainException(CashRegisterConstants.DiscrepancyCommentRequiredMessage);
        }

        var now = DateTime.UtcNow;
        var movement = new CashMovement
        {
            PointOfSaleId = pointOfSaleId,
            UserId = userId,
            SessionId = latest.SessionId,
            MovementType = CashMovementType.Closing,
            Amount = request.CountedAmount,
            MovementDate = now
        };

        await _cashRegisterRepository.AddMovementAsync(movement);

        if (expected != request.CountedAmount)
        {
            await _cashRegisterRepository.AddDiscrepancyAsync(new CashDiscrepancy
            {
                CashMovementId = movement.Id,
                ExpectedAmount = expected,
                CountedAmount = request.CountedAmount,
                Difference = request.CountedAmount - expected,
                Comment = request.Comment!.Trim()
            });
        }

        await _unitOfWork.SaveChangesAsync();
        return await BuildStatusAsync(pos);
    }

    public async Task<CashRegisterStatusDto> AdjustAsync(
        Guid pointOfSaleId,
        CashAdjustmentRequest request,
        Guid userId,
        bool isAdmin)
    {
        if (request.Amount == 0)
            throw new DomainException("El importe del ajuste no puede ser cero.");
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new DomainException("Debe indicar un motivo para el ajuste.");

        var pos = await RequireAccessAsync(pointOfSaleId, userId, isAdmin);
        if (!pos.AllowCashRegister)
            throw new DomainException(CashRegisterConstants.CashManagementOffMessage);

        var latest = await _cashRegisterRepository.GetLatestMovementAsync(pointOfSaleId);
        if (latest == null || !CashMovementRules.IsOpenState(latest.MovementType))
            throw new DomainException(CashRegisterConstants.RegisterClosedMessage);

        var opening = await _cashRegisterRepository.GetOpeningForSessionAsync(latest.SessionId)
            ?? throw new DomainException("Sesión de caja inválida.");

        var expectedBefore = await _cashRegisterRepository.ComputeExpectedCashAsync(
            pointOfSaleId,
            latest.SessionId,
            opening.MovementDate,
            null);

        var isCashOut = request.Amount < 0;
        var absAmount = Math.Abs(request.Amount);
        if (isCashOut && absAmount > expectedBefore)
            throw new DomainException("El retiro supera el efectivo esperado en caja.");

        var movement = new CashMovement
        {
            PointOfSaleId = pointOfSaleId,
            UserId = userId,
            SessionId = latest.SessionId,
            MovementType = isCashOut ? CashMovementType.CashOut : CashMovementType.CashIn,
            Amount = absAmount,
            Reason = request.Reason.Trim(),
            MovementDate = DateTime.UtcNow
        };

        await _cashRegisterRepository.AddMovementAsync(movement);
        await _unitOfWork.SaveChangesAsync();
        return await BuildStatusAsync(pos);
    }

    public async Task<CashMovementListDto> GetMovementsAsync(
        Guid pointOfSaleId,
        int page,
        int pageSize,
        Guid userId,
        bool isAdmin,
        DateOnly? movementFrom = null,
        DateOnly? movementTo = null)
    {
        await RequireAccessAsync(pointOfSaleId, userId, isAdmin);

        if (page < 1)
            page = 1;
        if (pageSize < 1)
            pageSize = CashRegisterPaging.DefaultPageSize;
        if (pageSize > CashRegisterPaging.MaxPageSize)
            pageSize = CashRegisterPaging.MaxPageSize;

        DateTime? fromUtc = movementFrom.HasValue
            ? DateTime.SpecifyKind(movementFrom.Value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc)
            : null;
        DateTime? toExclusiveUtc = movementTo.HasValue
            ? DateTime.SpecifyKind(movementTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc)
            : null;

        var (items, total) = await _cashRegisterRepository.GetMovementsPageAsync(
            pointOfSaleId,
            page,
            pageSize,
            fromUtc,
            toExclusiveUtc);
        return new CashMovementListDto
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
            Items = items.Select(m => new CashMovementDto
            {
                Id = m.Id,
                MovementType = m.MovementType,
                Amount = m.Amount,
                Reason = m.Reason,
                MovementDate = m.MovementDate,
                UserName = m.User?.Username ?? string.Empty,
                HasDiscrepancy = m.Discrepancy != null,
                DiscrepancyComment = m.Discrepancy?.Comment,
                DiscrepancyExpectedAmount = m.Discrepancy?.ExpectedAmount,
                DiscrepancyCountedAmount = m.Discrepancy?.CountedAmount,
                DiscrepancyDifference = m.Discrepancy != null
                    ? m.Discrepancy.CountedAmount - m.Discrepancy.ExpectedAmount
                    : null
            }).ToList()
        };
    }

    public async Task EnsureOpenIfEnabledAsync(Guid pointOfSaleId)
    {
        var pos = await _pointOfSaleRepository.GetByIdAsync(pointOfSaleId);
        if (pos == null)
            throw new DomainException("Punto de venta no encontrado");
        await CashRegisterGate.EnsureOpenIfEnabledAsync(pos, _cashRegisterRepository);
    }

    private async Task<PointOfSale> RequireAccessAsync(Guid pointOfSaleId, Guid userId, bool isAdmin)
    {
        var pos = await _pointOfSaleRepository.GetByIdAsync(pointOfSaleId);
        if (pos == null)
            throw new DomainException("Punto de venta no encontrado");

        if (!isAdmin)
        {
            var assigned = await _userPointOfSaleRepository.GetAssignmentAsync(userId, pointOfSaleId);
            if (assigned == null || !assigned.IsActive)
                throw new UnauthorizedAccessException(CashRegisterConstants.NoAccessMessage);
        }

        return pos;
    }

    private async Task<CashRegisterStatusDto> BuildStatusAsync(PointOfSale pos)
    {
        var latest = await _cashRegisterRepository.GetLatestMovementAsync(pos.Id);
        var isOpen = latest != null && CashMovementRules.IsOpenState(latest.MovementType);
        var lastClosingMovement = await _cashRegisterRepository.GetLastClosingAsync(pos.Id);
        var lastClose = lastClosingMovement?.Amount;

        decimal currentCash;
        decimal? expected = null;
        if (isOpen && latest != null)
        {
            var opening = await _cashRegisterRepository.GetOpeningForSessionAsync(latest.SessionId);
            if (opening != null)
            {
                expected = await _cashRegisterRepository.ComputeExpectedCashAsync(
                    pos.Id,
                    latest.SessionId,
                    opening.MovementDate,
                    null);
                currentCash = expected.Value;
            }
            else
            {
                currentCash = 0m;
            }
        }
        else
        {
            currentCash = lastClose ?? 0m;
        }

        var openingForSession = isOpen && latest != null
            ? await _cashRegisterRepository.GetOpeningForSessionAsync(latest.SessionId)
            : null;
        var leftoverSession = isOpen
            && openingForSession != null
            && openingForSession.MovementDate.Date < DateTime.UtcNow.Date;

        return new CashRegisterStatusDto
        {
            AllowCashRegister = pos.AllowCashRegister,
            IsOpen = isOpen,
            CurrentCash = currentCash,
            ExpectedCash = expected,
            LastCloseAmount = lastClose,
            HasLeftoverOpenSession = leftoverSession
        };
    }

}