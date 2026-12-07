using JoiabagurPV.Application.DTOs.CatalogClassification;

namespace JoiabagurPV.Application.Interfaces;

/// <summary>Human review of rule-based classification drafts before accept publishes to catalog.</summary>
public interface ICatalogClassificationReviewService
{
    Task<CatalogClassificationQueueDto> GetQueueAsync(
        CatalogClassificationQueueRequest request,
        CancellationToken cancellationToken = default);

    Task<RecordCatalogClassificationReviewResponse> RecordReviewAsync(
        RecordCatalogClassificationReviewRequest request,
        Guid reviewerId,
        CancellationToken cancellationToken = default);

    Task<RejectedCatalogClassificationDto> GetRejectedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<RecordCatalogClassificationReviewResponse> RestoreRejectedAsync(
        RestoreRejectedCatalogClassificationRequest request,
        Guid reviewerId,
        CancellationToken cancellationToken = default);

    Task<AcceptCatalogClassificationResponse> AcceptAsync(
        AcceptCatalogClassificationRequest request,
        Guid reviewerId,
        CancellationToken cancellationToken = default);
}