using JoiabagurPV.Application.DTOs.CatalogClassification;

namespace JoiabagurPV.Application.Interfaces;

/// <summary>
/// Rule-based catalog classification: analyze product text and persist pending drafts.
/// </summary>
public interface ICatalogClassificationService
{
    /// <summary>Analyzes up to 50 products and upserts classification drafts.</summary>
    Task<AnalyzeClassificationBatchResponse> AnalyzeBatchAsync(
        AnalyzeClassificationBatchRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Analyzes one product by id.</summary>
    Task<AnalyzeClassificationBatchResponse> AnalyzeProductAsync(
        Guid productId,
        bool force = false,
        CancellationToken cancellationToken = default);
}