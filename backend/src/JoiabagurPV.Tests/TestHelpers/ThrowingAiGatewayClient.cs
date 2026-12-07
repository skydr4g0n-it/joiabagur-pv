using JoiabagurPV.Application.DTOs.Ai;
using JoiabagurPV.Application.Interfaces;

namespace JoiabagurPV.Tests.TestHelpers;

/// <summary>
/// Base for hand-written doubles of <see cref="IAiGatewayClient"/> (slice B: enrich only).
/// </summary>
public abstract class ThrowingAiGatewayClient : IAiGatewayClient
{
    public virtual Task<AiEnrichResponse> EnrichAsync(
        AiEnrichRequest request,
        AiCallScope scope,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(nameof(EnrichAsync));
}