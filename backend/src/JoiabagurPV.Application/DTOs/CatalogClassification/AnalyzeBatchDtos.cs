namespace JoiabagurPV.Application.DTOs.CatalogClassification;

/// <summary>Request to analyze a batch of products with rule-based classification.</summary>
public class AnalyzeClassificationBatchRequest
{
    /// <summary>Products to analyze. At most <see cref="MaxBatchSize"/>.</summary>
    public List<Guid> ProductIds { get; set; } = [];

    /// <summary>Re-run rules even when product inputs have not changed since the stored draft.</summary>
    public bool Force { get; set; }

    /// <summary>Maximum products per batch.</summary>
    public const int MaxBatchSize = 5000;
}

/// <summary>Per-product outcome in a classification analyze batch.</summary>
public record AnalyzeClassificationProductResult(
    Guid ProductId,
    string? ReviewStatus);

/// <summary>Outcome counters for a classification analyze batch.</summary>
public record AnalyzeClassificationBatchResponse(
    int Requested,
    int Analyzed,
    int SkippedUnchanged,
    int SkippedConcurrent,
    int Failed,
    IReadOnlyList<AnalyzeClassificationProductResult> Products);