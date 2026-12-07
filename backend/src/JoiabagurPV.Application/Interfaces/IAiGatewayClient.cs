using JoiabagurPV.Application.DTOs.Ai;

namespace JoiabagurPV.Application.Interfaces;

/// <summary>
/// Outbound integration with the jpv-ai catalog enrichment API (slice B).
/// </summary>
/// <remarks>
/// Additional gateway operations from SVL (search, assist, families) are intentionally omitted
/// in this change and will be added when those capabilities are ported.
/// </remarks>
[Obsolete("Legacy LLM catalog enrichment. Use ICatalogClassificationService for rule-based classification.")]
public interface IAiGatewayClient
{
    /// <summary>
    /// Asks jpv-ai to propose enriched profiles for a batch of products.
    /// </summary>
    Task<AiEnrichResponse> EnrichAsync(
        AiEnrichRequest request,
        AiCallScope scope,
        CancellationToken cancellationToken = default);
}