using JoiabagurPV.Application.DTOs.Ai;
using JoiabagurPV.Application.Exceptions;
using JoiabagurPV.Application.Interfaces;

namespace JoiabagurPV.Application.Services;

/// <summary>
/// Placeholder when <c>AiGateway:Enabled</c> is false so enrich-batch can fail without calling jpv-ai.
/// </summary>
public sealed class DisabledProductAiProfileService : IProductAiProfileService
{
    /// <inheritdoc/>
    public Task<EnrichBatchResponse> EnrichBatchAsync(
        EnrichBatchRequest request,
        Guid userId,
        string role,
        CancellationToken cancellationToken = default) =>
        throw new AiGatewayConfigurationException(
            "Catalog enrichment is disabled: set AiGateway:Enabled to true and configure BaseUrl and JwtSecret.");
}