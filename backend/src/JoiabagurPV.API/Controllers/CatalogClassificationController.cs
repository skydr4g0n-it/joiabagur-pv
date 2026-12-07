using FluentValidation;
using JoiabagurPV.Application.DTOs.CatalogClassification;
using JoiabagurPV.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoiabagurPV.API.Controllers;

/// <summary>Rule-based catalog classification: review queue and draft judgements.</summary>
[ApiController]
[Route("api/products/catalog-classification")]
[Authorize(Roles = "Administrator")]
public class CatalogClassificationController : ControllerBase
{
    private readonly ICatalogClassificationService _classificationService;
    private readonly ICatalogVocabularyQueryService _vocabularyService;
    private readonly ICatalogClassificationReviewService _reviewService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IValidator<CatalogClassificationQueueRequest> _queueValidator;
    private readonly IValidator<AnalyzeClassificationBatchRequest> _analyzeValidator;
    private readonly IValidator<RecordCatalogClassificationReviewRequest> _reviewValidator;
    private readonly IValidator<RestoreRejectedCatalogClassificationRequest> _restoreValidator;
    private readonly IValidator<AcceptCatalogClassificationRequest> _acceptValidator;

    public CatalogClassificationController(
        ICatalogClassificationService classificationService,
        ICatalogVocabularyQueryService vocabularyService,
        ICatalogClassificationReviewService reviewService,
        ICurrentUserService currentUserService,
        IValidator<CatalogClassificationQueueRequest> queueValidator,
        IValidator<AnalyzeClassificationBatchRequest> analyzeValidator,
        IValidator<RecordCatalogClassificationReviewRequest> reviewValidator,
        IValidator<RestoreRejectedCatalogClassificationRequest> restoreValidator,
        IValidator<AcceptCatalogClassificationRequest> acceptValidator)
    {
        _classificationService = classificationService;
        _vocabularyService = vocabularyService;
        _reviewService = reviewService;
        _currentUserService = currentUserService;
        _queueValidator = queueValidator;
        _analyzeValidator = analyzeValidator;
        _reviewValidator = reviewValidator;
        _restoreValidator = restoreValidator;
        _acceptValidator = acceptValidator;
    }

    [HttpGet("vocabulary")]
    [ProducesResponseType(typeof(CatalogVocabularyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetVocabulary(CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        return Ok(await _vocabularyService.GetVocabularyAsync(cancellationToken));
    }

    [HttpPost("analyze-batch")]
    [ProducesResponseType(typeof(AnalyzeClassificationBatchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AnalyzeBatch(
        [FromBody] AnalyzeClassificationBatchRequest? request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        if (request is null)
        {
            return BadRequest(new { errors = new[] { "An analyze body is required." } });
        }

        var validation = await _analyzeValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(new { errors = validation.Errors.Select(e => e.ErrorMessage) });
        }

        try
        {
            return Ok(await _classificationService.AnalyzeBatchAsync(request, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { errors = new[] { exception.Message } });
        }
    }

    [HttpPost("analyze/{productId:guid}")]
    [ProducesResponseType(typeof(AnalyzeClassificationBatchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AnalyzeProduct(
        Guid productId,
        [FromQuery] bool force = false,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        try
        {
            return Ok(await _classificationService.AnalyzeProductAsync(
                productId,
                force,
                cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { errors = new[] { exception.Message } });
        }
    }

    [HttpGet("review-queue")]
    [ProducesResponseType(typeof(CatalogClassificationQueueDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetReviewQueue(
        [FromQuery] CatalogClassificationQueueRequest? request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        var query = request ?? new CatalogClassificationQueueRequest();
        var validation = await _queueValidator.ValidateAsync(query, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(new { errors = validation.Errors.Select(e => e.ErrorMessage) });
        }

        return Ok(await _reviewService.GetQueueAsync(query, cancellationToken));
    }

    [HttpPost("reviews")]
    [ProducesResponseType(typeof(RecordCatalogClassificationReviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RecordReview(
        [FromBody] RecordCatalogClassificationReviewRequest? request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        if (request is null)
        {
            return BadRequest(new { errors = new[] { "A review body is required." } });
        }

        var validation = await _reviewValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(new { errors = validation.Errors.Select(e => e.ErrorMessage) });
        }

        try
        {
            var response = await _reviewService.RecordReviewAsync(
                request,
                _currentUserService.UserId.Value,
                cancellationToken);
            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { errors = new[] { exception.Message } });
        }
    }

    [HttpGet("reviews/rejected")]
    [ProducesResponseType(typeof(RejectedCatalogClassificationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetRejected(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = CatalogClassificationQueueRequest.MaxPageSize,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        if (pageSize > CatalogClassificationQueueRequest.MaxPageSize)
        {
            return BadRequest(new
            {
                errors = new[]
                {
                    $"El tamaño de página debe estar entre 1 y {CatalogClassificationQueueRequest.MaxPageSize}."
                }
            });
        }

        return Ok(await _reviewService.GetRejectedAsync(page, pageSize, cancellationToken));
    }

    [HttpPost("reviews/accept")]
    [ProducesResponseType(typeof(AcceptCatalogClassificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AcceptReview(
        [FromBody] AcceptCatalogClassificationRequest? request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        if (request is null)
        {
            return BadRequest(new { errors = new[] { "An accept body is required." } });
        }

        var validation = await _acceptValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(new { errors = validation.Errors.Select(e => e.ErrorMessage) });
        }

        try
        {
            var response = await _reviewService.AcceptAsync(
                request,
                _currentUserService.UserId.Value,
                cancellationToken);
            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { errors = new[] { exception.Message } });
        }
    }

    [HttpPost("reviews/restore")]
    [ProducesResponseType(typeof(RecordCatalogClassificationReviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RestoreRejected(
        [FromBody] RestoreRejectedCatalogClassificationRequest? request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        if (request is null)
        {
            return BadRequest(new { errors = new[] { "A restore body is required." } });
        }

        var validation = await _restoreValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(new { errors = validation.Errors.Select(e => e.ErrorMessage) });
        }

        try
        {
            var response = await _reviewService.RestoreRejectedAsync(
                request,
                _currentUserService.UserId.Value,
                cancellationToken);
            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { errors = new[] { exception.Message } });
        }
    }
}