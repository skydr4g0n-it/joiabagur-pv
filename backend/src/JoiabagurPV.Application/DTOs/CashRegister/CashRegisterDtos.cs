using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Application.DTOs.CashRegister;

public static class CashRegisterPaging
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;
}

public class CashRegisterStatusDto
{
    public bool AllowCashRegister { get; set; }

    public bool IsOpen { get; set; }

    public decimal CurrentCash { get; set; }

    public decimal? ExpectedCash { get; set; }

    public decimal? LastCloseAmount { get; set; }

    public bool HasLeftoverOpenSession { get; set; }
}

public class CashCountRequest
{
    public decimal CountedAmount { get; set; }

    public string? Comment { get; set; }

    public bool ConfirmDiscrepancy { get; set; }
}

public class CashAdjustmentRequest
{
    public decimal Amount { get; set; }

    public required string Reason { get; set; }
}

public class CashMovementDto
{
    public Guid Id { get; set; }

    public CashMovementType MovementType { get; set; }

    public decimal Amount { get; set; }

    public string? Reason { get; set; }

    public DateTime MovementDate { get; set; }

    public string UserName { get; set; } = string.Empty;

    public bool HasDiscrepancy { get; set; }

    public string? DiscrepancyComment { get; set; }

    public decimal? DiscrepancyExpectedAmount { get; set; }

    public decimal? DiscrepancyCountedAmount { get; set; }

    public decimal? DiscrepancyDifference { get; set; }
}

public class CashMovementListDto
{
    public List<CashMovementDto> Items { get; set; } = new();

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
}

public class CashRegisterDiscrepancyResponse
{
    public decimal ExpectedAmount { get; set; }

    public decimal CountedAmount { get; set; }
}