namespace JoiabagurPV.Application.DTOs.Products;

/// <summary>
/// Lightweight DTO for product list display (catalog view).
/// Contains essential fields for catalog browsing without full product details.
/// </summary>
public class ProductListDto
{
    public Guid Id { get; set; }
    public required string SKU { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public string? PrimaryPhotoUrl { get; set; }
    public string? CollectionName { get; set; }
    public bool IsActive { get; set; }
    public int AvailableQuantity { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// AI profile review status for catalog badges: null when the product has no profile yet.
    /// </summary>
    public string? AiProfileReviewStatus { get; set; }

    /// <summary>Accepted jewelry piece type identifier; null when the product has not been classified via accept.</summary>
    public Guid? JewelryPieceTypeId { get; set; }

    /// <summary>Display label for <see cref="JewelryPieceTypeId"/>; null when unclassified.</summary>
    public string? JewelryPieceTypeDisplayName { get; set; }

    /// <summary>Rule-based classification draft review status; null when no draft exists.</summary>
    public string? CatalogClassificationReviewStatus { get; set; }
}

