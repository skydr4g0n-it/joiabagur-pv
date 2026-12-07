namespace JoiabagurPV.Domain.Entities;

/// <summary>
/// Seeded lookup for jewelry piece types (anillo, colgante, etc.).
/// </summary>
public class JewelryPieceType : BaseEntity
{
    /// <summary>Stable lowercase code used in classification rules and APIs.</summary>
    public required string Code { get; set; }

    /// <summary>Spanish display label for administrators.</summary>
    public required string DisplayName { get; set; }

    public int SortOrder { get; set; }
}