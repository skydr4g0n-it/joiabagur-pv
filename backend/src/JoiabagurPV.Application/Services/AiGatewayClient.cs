using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using JoiabagurPV.Application.Configuration;
using JoiabagurPV.Application.DTOs.Ai;
using JoiabagurPV.Application.Exceptions;
using JoiabagurPV.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace JoiabagurPV.Application.Services;

/// <summary>
/// Typed client for catalog enrichment via jpv-ai (slice B).
/// </summary>
public class AiGatewayClient : IAiGatewayClient
{
    /// <summary>Named client for catalog enrichment, with its own budget and breaker state.</summary>
    public const string EnrichClientName = "ai-enrich";

    /// <summary>Correlation header tying a rejected request to its origin.</summary>
    public const string TraceHeaderName = "X-Trace-Id";

    private const string EnrichPath = "/v1/enrich/products";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IAiServiceTokenFactory _tokenFactory;
    private readonly ITraceContextAccessor _traceContextAccessor;
    private readonly AiGatewayOptions _options;
    private readonly ILogger<AiGatewayClient> _logger;

    public AiGatewayClient(
        IHttpClientFactory httpClientFactory,
        IAiServiceTokenFactory tokenFactory,
        ITraceContextAccessor traceContextAccessor,
        IOptions<AiGatewayOptions> options,
        ILogger<AiGatewayClient> logger)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _tokenFactory = tokenFactory ?? throw new ArgumentNullException(nameof(tokenFactory));
        _traceContextAccessor = traceContextAccessor ?? throw new ArgumentNullException(nameof(traceContextAccessor));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task<AiEnrichResponse> EnrichAsync(
        AiEnrichRequest request,
        AiCallScope scope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(scope);

        if (scope.Kind != AiCallScopeKind.Catalog)
        {
            throw new ArgumentException(
                "Catalog enrichment requires a catalog scope. Enriching the catalog belongs to no "
                + "point of sale.",
                nameof(scope));
        }

        if (request.Products.Count is 0 or > AiEnrichRequest.MaxBatchSize)
        {
            throw new ArgumentException(
                $"A batch must hold between 1 and {AiEnrichRequest.MaxBatchSize} products, which is "
                + "the limit the frozen contract accepts.",
                nameof(request));
        }

        var traceId = _traceContextAccessor.CurrentTraceId;

        using var logScope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["trace_id"] = traceId,
            ["endpoint"] = EnrichPath
        });

        _logger.LogInformation(
            "ai_gateway_enrich_started {Role} {ProductCount}",
            scope.Role,
            request.Products.Count);

        var stopwatch = Stopwatch.StartNew();
        AiGatewayAttemptTracker.Begin();

        try
        {
            var client = _httpClientFactory.CreateClient(EnrichClientName);

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, EnrichPath)
            {
                Content = JsonContent.Create(request, options: AiGatewaySerialization.Options)
            };

            httpRequest.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _tokenFactory.Create(scope, traceId));
            httpRequest.Headers.TryAddWithoutValidation(TraceHeaderName, traceId);

            using var response = await client.SendAsync(httpRequest, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw TranslateStatus(response.StatusCode, stopwatch, EnrichPath);
            }

            var payload = await response.Content.ReadFromJsonAsync<AiEnrichResponse>(
                AiGatewaySerialization.Options,
                cancellationToken);

            if (payload is null)
            {
                throw Fail(AiGatewayOutcome.ServerError, stopwatch,
                    new AiUnavailableException("The AI service returned an empty enrichment body."));
            }

            stopwatch.Stop();

            _logger.LogInformation(
                "ai_gateway_enrich_completed {StatusCode} {LatencyMs} {ProfileCount} {TotalTokens} {PromptVersion}",
                (int)response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                payload.Profiles.Count,
                payload.Usage.TotalTokens,
                payload.PromptVersion);

            return payload;
        }
        catch (AiGatewayException)
        {
            throw;
        }
        catch (BrokenCircuitException ex)
        {
            throw Fail(AiGatewayOutcome.CircuitOpen, stopwatch,
                new AiUnavailableException("The AI enrichment circuit is open; no request was issued.", ex));
        }
        catch (TimeoutRejectedException ex)
        {
            throw Fail(AiGatewayOutcome.Timeout, stopwatch,
                new AiUnavailableException("The AI service did not answer within the enrichment time budget.", ex));
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw Fail(AiGatewayOutcome.Timeout, stopwatch,
                new AiUnavailableException("The AI service did not answer within the enrichment time budget.", ex));
        }
        catch (HttpRequestException ex)
        {
            throw Fail(AiGatewayOutcome.Transport, stopwatch,
                new AiUnavailableException("The AI service could not be reached.", ex));
        }
        finally
        {
            AiGatewayAttemptTracker.End();
        }
    }

    private AiGatewayException TranslateStatus(HttpStatusCode statusCode, Stopwatch stopwatch, string path)
    {
        if (statusCode == HttpStatusCode.Unauthorized)
        {
            return Fail(AiGatewayOutcome.Unauthorized, stopwatch,
                new AiGatewayConfigurationException(
                    "The AI service rejected the internal token. Check that AiGateway:JwtSecret matches "
                    + "the service's JWT_SECRET; the service does not disclose the cause by design."),
                LogLevel.Error);
        }

        if (statusCode == HttpStatusCode.NotImplemented)
        {
            return Fail(AiGatewayOutcome.NotImplemented, stopwatch,
                new AiNotImplementedException(
                    $"The AI service has no implementation for {path} yet."));
        }

        return Fail(AiGatewayOutcome.ServerError, stopwatch,
            new AiUnavailableException($"The AI service answered {(int)statusCode}."));
    }

    private TException Fail<TException>(
        AiGatewayOutcome outcome,
        Stopwatch stopwatch,
        TException exception,
        LogLevel level = LogLevel.Warning)
        where TException : AiGatewayException
    {
        stopwatch.Stop();

        _logger.Log(
            level,
            "ai_gateway_call_failed {Outcome} {LatencyMs} {Attempts} {BaseUrl}",
            outcome.ToString().ToLowerInvariant(),
            stopwatch.ElapsedMilliseconds,
            outcome == AiGatewayOutcome.CircuitOpen ? 0 : AiGatewayAttemptTracker.Attempts,
            _options.BaseUrl);

        return exception;
    }
}