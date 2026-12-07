using FluentValidation;
using JoiabagurPV.Application.DTOs.Ai;
using JoiabagurPV.Application.Exceptions;
using JoiabagurPV.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoiabagurPV.API.Controllers;

/// <summary>
/// Catalog AI enrichment (batch) and administrator profile review (slice B).
/// </summary>
[ApiController]
[Route("api/ai/catalog")]
[Authorize(Roles = "Administrator")]
public class AiCatalogController : ControllerBase
{
    private readonly IProductAiProfileService _profileService;
    private readonly IProfileReviewService _profileReviewService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IValidator<EnrichBatchRequest> _validator;
    private readonly IValidator<ProfileReviewQueueRequest> _queueValidator;
    private readonly IValidator<RecordProfileReviewRequest> _reviewValidator;
    private readonly IValidator<BulkApproveProfilesRequest> _bulkValidator;
    private readonly IValidator<RestoreRejectedProfileRequest> _restoreValidator;
    private readonly ILogger<AiCatalogController> _logger;

    public AiCatalogController(
        IProductAiProfileService profileService,
        IProfileReviewService profileReviewService,
        ICurrentUserService currentUserService,
        IValidator<EnrichBatchRequest> validator,
        IValidator<ProfileReviewQueueRequest> queueValidator,
        IValidator<RecordProfileReviewRequest> reviewValidator,
        IValidator<BulkApproveProfilesRequest> bulkValidator,
        IValidator<RestoreRejectedProfileRequest> restoreValidator,
        ILogger<AiCatalogController> logger)
    {
        _profileService = profileService;
        _profileReviewService = profileReviewService;
        _currentUserService = currentUserService;
        _validator = validator;
        _queueValidator = queueValidator;
        _reviewValidator = reviewValidator;
        _bulkValidator = bulkValidator;
        _restoreValidator = restoreValidator;
        _logger = logger;
    }
    /// <summary>
    /// Enriches a batch of products and stores their AI profiles.
    /// </summary>
    /// <param name="request">Products, review mode and whether to ignore the input hash.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Counters and the per-product outcome.</returns>
    [Obsolete("Use POST /api/products/catalog-classification/analyze-batch instead.")]
    [HttpPost("enrich-batch")]
    [ProducesResponseType(typeof(EnrichBatchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> EnrichBatch(
        [FromBody] EnrichBatchRequest? request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        // SuppressModelStateInvalidFilter is on: a body that does not bind still
        // reaches the action as null, and FluentValidation then throws ArgumentNullException.
        if (request is null)
        {
            return BadRequest(new { errors = new[] { "A batch body is required." } });
        }

        // Validated explicitly: this project registers validators but wires no automatic
        // pipeline, so an uninvoked validator is worse than none — it looks like validation.
        var validationResult = await _validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new { errors = validationResult.Errors.Select(e => e.ErrorMessage) });
        }

        try
        {
            var response = await _profileService.EnrichBatchAsync(
                request,
                _currentUserService.UserId.Value,
                _currentUserService.Role ?? "Administrator",
                cancellationToken);

            return Ok(response);
        }
        catch (AiGatewayConfigurationException exception)
        {
            _logger.LogWarning(exception, "enrich_batch_gateway_disabled");

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = exception.Message });
        }
        catch (AiNotImplementedException exception)
        {
            _logger.LogWarning(exception, "enrich_batch_not_implemented");

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    message = "Catalog enrichment is not available: the jpv-ai service does not "
                        + "implement enrich yet."
                });
        }
        catch (AiUnavailableException exception)
        {
            _logger.LogWarning(exception, "enrich_batch_ai_unavailable");

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "The AI service is unavailable. No profile was created or modified." });
        }
    }

    /// <summary>
    /// Draws the stratified batch a reviewer works through. Writes nothing.
    /// </summary>
    /// <param name="request">Stratum filter, page, and the seed and quota overrides.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The batch, with what each stratum holds and what it contributed.</returns>
    /// <remarks>
    /// Drawn from AutoBulk profiles that are not rejected (Pending or Approved). Human review
    /// moves origin to Human; the indexing feed still keys on Approved status separately.
    /// </remarks>
    [HttpGet("profile-review-queue")]
    [ProducesResponseType(typeof(ProfileReviewQueueDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetProfileReviewQueue(
        [FromQuery] ProfileReviewQueueRequest? request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        var query = request ?? new ProfileReviewQueueRequest();

        // Validated explicitly: this project registers validators but wires no automatic
        // pipeline, so an uninvoked validator is worse than none — it looks like validation.
        var validationResult = await _queueValidator.ValidateAsync(query, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new { errors = validationResult.Errors.Select(e => e.ErrorMessage) });
        }

        return Ok(await _profileReviewService.GetQueueAsync(query, cancellationToken));
    }

    /// <summary>
    /// Records one reviewer's judgement on one profile, with the time it took.
    /// </summary>
    /// <param name="request">The values in force after the review, and the measured duration.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The direction of every reviewed field.</returns>
    [HttpPost("profile-reviews")]
    [ProducesResponseType(typeof(RecordProfileReviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RecordProfileReview(
        [FromBody] RecordProfileReviewRequest? request,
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

        var validationResult = await _reviewValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new { errors = validationResult.Errors.Select(e => e.ErrorMessage) });
        }

        try
        {
            // The reviewer comes from the authenticated caller and never from the body: a
            // request that could name its own reviewer would let the metric be attributed to
            // somebody who reviewed nothing.
            var response = await _profileReviewService.RecordReviewAsync(
                request, _currentUserService.UserId.Value, cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { errors = new[] { exception.Message } });
        }
    }

    /// <summary>
    /// Approves one field across many profiles of one stratum.
    /// </summary>
    /// <param name="request">The field, the stratum, and the profiles.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What was marked.</returns>
    /// <remarks>
    /// Bounded to one field within one stratum, and refused otherwise. Approving three hundred
    /// colour tags at once is cheap and legitimate; bulk-approving a whole stratum empties the
    /// change of its content, because a stratum approved wholesale yields a correction rate of
    /// zero that says nothing about the extractor.
    /// </remarks>
    [HttpPost("profile-reviews/bulk")]
    [ProducesResponseType(typeof(BulkApproveProfilesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> BulkApproveProfiles(
        [FromBody] BulkApproveProfilesRequest? request,
        CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        if (request is null)
        {
            return BadRequest(new { errors = new[] { "A bulk approval body is required." } });
        }

        var validationResult = await _bulkValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new { errors = validationResult.Errors.Select(e => e.ErrorMessage) });
        }

        try
        {
            var response = await _profileReviewService.BulkApproveAsync(
                request, _currentUserService.UserId.Value, cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { errors = new[] { exception.Message } });
        }
    }

    /// <summary>
    /// Lists the rejected profiles, to be asked the inverted question.
    /// </summary>
    /// <param name="page">Page, one-based.</param>
    /// <param name="pageSize">Items per page, capped at fifty.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The rejected profiles. They consume no stratum's quota.</returns>
    [HttpGet("profile-reviews/rejected")]
    [ProducesResponseType(typeof(RejectedProfilesDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetRejectedProfiles(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = ProfileReviewQueueRequest.MaxPageSize,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        return Ok(await _profileReviewService.GetRejectedAsync(page, pageSize, cancellationToken));
    }

    /// <summary>
    /// Returns a wrongly rejected profile to approved, recording who decided it.
    /// </summary>
    /// <param name="request">The product, and the duration when the judgement was timed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>What the profile now claims.</returns>
    [HttpPost("profile-reviews/restore")]
    [ProducesResponseType(typeof(RecordProfileReviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RestoreRejectedProfile(
        [FromBody] RestoreRejectedProfileRequest? request,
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

        var validationResult = await _restoreValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(new { errors = validationResult.Errors.Select(e => e.ErrorMessage) });
        }

        try
        {
            var response = await _profileReviewService.RestoreRejectedAsync(
                request, _currentUserService.UserId.Value, cancellationToken);

            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { errors = new[] { exception.Message } });
        }
    }

    /// <summary>
    /// The correction rate and the review times the delivery checklist asks for.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The rate per field, per stratum and per direction, and the two time populations.</returns>
    /// <remarks>
    /// Computed from the two stored columns rather than tallied in a screen: the rate is the
    /// difference between the raw proposal and the values in force, and a figure that lives in
    /// component state is gone when the tab closes.
    /// </remarks>
    [HttpGet("profile-review-metrics")]
    [ProducesResponseType(typeof(ProfileReviewMetricsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetProfileReviewMetrics(CancellationToken cancellationToken)
    {
        if (!_currentUserService.UserId.HasValue)
        {
            return Unauthorized(new { message = "User not authenticated." });
        }

        return Ok(await _profileReviewService.GetMetricsAsync(cancellationToken));
    }
}
