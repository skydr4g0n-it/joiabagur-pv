using JoiabagurPV.Application.DTOs.CashRegister;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoiabagurPV.API.Controllers;

[ApiController]
[Route("api/points-of-sale/{pointOfSaleId:guid}/cash-register")]
[Authorize]
public class PointOfSaleCashRegisterController : ControllerBase
{
    private readonly ICashRegisterService _cashRegisterService;
    private readonly ICurrentUserService _currentUserService;

    public PointOfSaleCashRegisterController(
        ICashRegisterService cashRegisterService,
        ICurrentUserService currentUserService)
    {
        _cashRegisterService = cashRegisterService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(CashRegisterStatusDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus(Guid pointOfSaleId)
    {
        if (!TryGetUser(out var userId))
            return Unauthorized();

        try
        {
            var status = await _cashRegisterService.GetStatusAsync(pointOfSaleId, userId, _currentUserService.IsAdmin);
            return Ok(status);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("open")]
    public async Task<IActionResult> Open(Guid pointOfSaleId, [FromBody] CashCountRequest request)
    {
        return await ExecuteCountAction(pointOfSaleId, request, _cashRegisterService.OpenAsync);
    }

    [HttpPost("close")]
    public async Task<IActionResult> Close(Guid pointOfSaleId, [FromBody] CashCountRequest request)
    {
        return await ExecuteCountAction(pointOfSaleId, request, _cashRegisterService.CloseAsync);
    }

    [HttpPost("adjustments")]
    public async Task<IActionResult> Adjust(Guid pointOfSaleId, [FromBody] CashAdjustmentRequest request)
    {
        if (!TryGetUser(out var userId))
            return Unauthorized();

        try
        {
            var status = await _cashRegisterService.AdjustAsync(pointOfSaleId, request, userId, _currentUserService.IsAdmin);
            return Ok(status);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("movements")]
    [ProducesResponseType(typeof(CashMovementListDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMovements(
        Guid pointOfSaleId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = CashRegisterPaging.DefaultPageSize,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null)
    {
        if (!TryGetUser(out var userId))
            return Unauthorized();

        try
        {
            var result = await _cashRegisterService.GetMovementsAsync(
                pointOfSaleId,
                page,
                pageSize,
                userId,
                _currentUserService.IsAdmin,
                from,
                to);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    private async Task<IActionResult> ExecuteCountAction(
        Guid pointOfSaleId,
        CashCountRequest request,
        Func<Guid, CashCountRequest, Guid, bool, Task<CashRegisterStatusDto>> action)
    {
        if (!TryGetUser(out var userId))
            return Unauthorized();

        try
        {
            var status = await action(pointOfSaleId, request, userId, _currentUserService.IsAdmin);
            return Ok(status);
        }
        catch (CashRegisterDiscrepancyException ex)
        {
            return Conflict(new CashRegisterDiscrepancyResponse
            {
                ExpectedAmount = ex.ExpectedAmount,
                CountedAmount = ex.CountedAmount
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    private bool TryGetUser(out Guid userId)
    {
        if (_currentUserService.UserId is Guid id)
        {
            userId = id;
            return true;
        }

        userId = default;
        return false;
    }
}