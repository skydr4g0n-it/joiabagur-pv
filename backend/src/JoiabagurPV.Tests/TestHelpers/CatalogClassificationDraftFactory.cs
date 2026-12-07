using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Tests.TestHelpers;

public static class CatalogClassificationDraftFactory
{
    public const string EmptyIdJson = "[]";

    public static ProductCatalogClassification Create(
        Guid productId,
        string sourceHash = "test-hash",
        ProfileReviewStatus status = ProfileReviewStatus.Pending,
        string materialsJson = EmptyIdJson,
        string stonesJson = EmptyIdJson,
        string chainJson = EmptyIdJson,
        string threadJson = EmptyIdJson,
        string proposedSnapshot = "{}",
        Guid? pieceTypeId = null) =>
        new()
        {
            ProductId = productId,
            MaterialsJson = materialsJson,
            StonesJson = stonesJson,
            ChainComponentIdsJson = chainJson,
            ThreadComponentIdsJson = threadJson,
            ProposedSnapshotJson = proposedSnapshot,
            SourceHash = sourceHash,
            ReviewStatus = status,
            ReviewOrigin = ProfileReviewOrigin.AutoBulk,
            JewelryPieceTypeId = pieceTypeId,
        };
}