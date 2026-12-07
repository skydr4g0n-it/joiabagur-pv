namespace JoiabagurPV.Application.DTOs.Products;

/// <summary>
/// Data transfer object for product information.
/// </summary>
public class ProductDto
{
    public Guid Id { get; set; }
    public required string SKU { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public Guid? CollectionId { get; set; }
    public string? CollectionName { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<ProductPhotoDto> Photos { get; set; } = new();

    /// <summary>Accepted jewelry piece type identifier; null when the product has not been classified via accept.</summary>
    public Guid? JewelryPieceTypeId { get; set; }

    /// <summary>Display label for <see cref="JewelryPieceTypeId"/>; null when unclassified.</summary>
    public string? JewelryPieceTypeDisplayName { get; set; }

    /// <summary>Rule-based classification draft review status; null when no draft exists.</summary>
    public string? CatalogClassificationReviewStatus { get; set; }
}

/// <summary>
/// Data transfer object for collection information.
/// </summary>
public class CollectionDto
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int ProductCount { get; set; }
}




