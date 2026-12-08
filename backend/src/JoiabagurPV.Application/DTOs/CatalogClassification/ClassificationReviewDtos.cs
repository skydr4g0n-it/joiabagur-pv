using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Application.DTOs.CatalogClassification;

/// <summary>Paginated pending classification review queue.</summary>
public class CatalogClassificationQueueRequest
{
    public const int MaxPageSize = 50;

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = MaxPageSize;
}

/// <summary>Component tag in the review UI.</summary>
public class CatalogClassificationComponentTagDto
{
    public Guid Id { get; set; }

    public string Description { get; set; } = string.Empty;

    /// <summary><c>assigned</c> or <c>suggested</c>.</summary>
    public string Origin { get; set; } = string.Empty;
}

/// <summary>One draft in the review queue.</summary>
public class CatalogClassificationQueueItemDto
{
    public Guid DraftId { get; set; }

    public Guid ProductId { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool HasDescription { get; set; }

    public Guid? JewelryPieceTypeId { get; set; }

    public string? PieceTypeDisplayName { get; set; }

    public List<CatalogClassificationComponentTagDto> MaterialTags { get; set; } = [];

    public List<CatalogClassificationComponentTagDto> StoneTags { get; set; } = [];

    public List<CatalogClassificationComponentTagDto> ChainTags { get; set; } = [];

    public List<CatalogClassificationComponentTagDto> ThreadTags { get; set; } = [];

    public List<CatalogClassificationComponentTagDto> ArosTags { get; set; } = [];

    public string ProposedSnapshotJson { get; set; } = "{}";

    public string ReviewStatus { get; set; } = string.Empty;

    public string ReviewOrigin { get; set; } = string.Empty;
}

public class CatalogClassificationQueueDto
{
    public List<CatalogClassificationQueueItemDto> Items { get; set; } = [];

    public int TotalCount { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}

/// <summary>Reviewer judgement on one classification draft (does not publish to product).</summary>
public class RecordCatalogClassificationReviewRequest
{
    public Guid ProductId { get; set; }

    public string Verdict { get; set; } = "approved";

    public int? ReviewDurationMs { get; set; }

    public Guid? JewelryPieceTypeId { get; set; }

    public List<Guid> MaterialIds { get; set; } = [];

    public List<Guid> StoneIds { get; set; } = [];

    public List<Guid> ChainIds { get; set; } = [];

    public List<Guid> ThreadIds { get; set; } = [];

    public List<Guid> ArosIds { get; set; } = [];
}

public class RecordCatalogClassificationReviewResponse
{
    public Guid ProductId { get; set; }

    public string ReviewStatus { get; set; } = string.Empty;

    public int CorrectedFields { get; set; }

    public int? ReviewDurationMs { get; set; }
}

public class RestoreRejectedCatalogClassificationRequest
{
    public Guid ProductId { get; set; }

    public int? ReviewDurationMs { get; set; }
}

public class RejectedCatalogClassificationDto
{
    public List<CatalogClassificationQueueItemDto> Items { get; set; } = [];

    public int TotalCount { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}

/// <summary>Publishes an approved draft to the product and syncs classification assignments.</summary>
public class AcceptCatalogClassificationRequest
{
    public Guid ProductId { get; set; }

    public List<Guid> MaterialIds { get; set; } = [];

    public List<Guid> StoneIds { get; set; } = [];

    public List<Guid> ChainIds { get; set; } = [];

    public List<Guid> ThreadIds { get; set; } = [];

    public List<Guid> ArosIds { get; set; } = [];
}

public class AcceptCatalogClassificationResponse
{
    public Guid ProductId { get; set; }

    public Guid? JewelryPieceTypeId { get; set; }

    public int AssignmentsAdded { get; set; }

    public int AssignmentsRemoved { get; set; }
}