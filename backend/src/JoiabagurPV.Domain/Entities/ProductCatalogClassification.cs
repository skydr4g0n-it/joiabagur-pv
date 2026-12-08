using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Domain.Entities;

/// <summary>
/// Rule-based classification draft for one product until an administrator accepts or rejects it.
/// </summary>
public class ProductCatalogClassification : BaseEntity
{
    public Guid ProductId { get; set; }

    /// <summary>Proposed or reviewer-corrected piece type.</summary>
    public Guid? JewelryPieceTypeId { get; set; }

    /// <summary>JSON array of material component ids in proposal order.</summary>
    public required string MaterialsJson { get; set; }

    /// <summary>JSON array of stone component ids.</summary>
    public required string StonesJson { get; set; }

    /// <summary>JSON array of chain component ids when piece type allows cadena.</summary>
    public required string ChainComponentIdsJson { get; set; }

    /// <summary>JSON array of thread component ids when piece type allows hilo.</summary>
    public required string ThreadComponentIdsJson { get; set; }

    /// <summary>JSON array of earring-finding component ids when the piece type is pendientes.</summary>
    public string ArosComponentIdsJson { get; set; } = "[]";

    /// <summary>Immutable snapshot of the last rule analyze output.</summary>
    public required string ProposedSnapshotJson { get; set; }

    /// <summary>SHA-256 of product classification inputs (SKU, name, description, collection id).</summary>
    public required string SourceHash { get; set; }

    public ProfileReviewStatus ReviewStatus { get; set; }

    public ProfileReviewOrigin ReviewOrigin { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public int? ReviewDurationMs { get; set; }
}