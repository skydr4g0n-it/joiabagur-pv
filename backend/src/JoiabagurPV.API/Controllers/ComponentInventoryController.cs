using JoiabagurPV.Application.DTOs.Components;
using JoiabagurPV.Application.DTOs.Products;
using JoiabagurPV.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoiabagurPV.API.Controllers;

[ApiController]
[Route("api/component-inventory")]
[Authorize]
public class ComponentInventoryController : ControllerBase
{
    private readonly IComponentInventoryService _service;
    private readonly ICurrentUserService _currentUser;

    public ComponentInventoryController(IComponentInventoryService service, ICurrentUserService currentUser)
    {
        _service = service;
        _currentUser = currentUser;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResultDto<ComponentInventoryRowDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List([FromQuery] Guid pointOfSaleId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        if (!_currentUser.UserId.HasValue)
        {
            return Unauthorized();
        }

        try
        {
            var result = await _service.ListAsync(pointOfSaleId, page, pageSize, _currentUser.UserId.Value, _currentUser.IsAdmin);
            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet("movements")]
    [ProducesResponseType(typeof(PaginatedResultDto<ComponentInventoryMovementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Movements(
        [FromQuery] Guid pointOfSaleId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        if (!_currentUser.UserId.HasValue)
        {
            return Unauthorized();
        }

        try
        {
            var result = await _service.ListMovementsAsync(
                pointOfSaleId, from, to, page, pageSize, _currentUser.UserId.Value, _currentUser.IsAdmin);
            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost("assign")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Assign([FromBody] AssignComponentInventoryRequest request)
    {
        try
        {
            var row = await _service.AssignAsync(request);
            return Ok(row);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpPost("{id:guid}/unassign")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Unassign(Guid id)
    {
        try
        {
            await _service.UnassignAsync(id);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpPost("adjustments")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Adjust([FromBody] AdjustComponentInventoryRequest request)
    {
        if (!_currentUser.UserId.HasValue)
        {
            return Unauthorized();
        }

        try
        {
            await _service.AdjustAsync(request, _currentUser.UserId.Value);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }
}
