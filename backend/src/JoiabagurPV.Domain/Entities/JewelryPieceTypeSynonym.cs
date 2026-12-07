namespace JoiabagurPV.Domain.Entities;

/// <summary>
/// Folded synonym that resolves to a <see cref="JewelryPieceType"/> code.
/// </summary>
public class JewelryPieceTypeSynonym : BaseEntity
{
    public Guid PieceTypeId { get; set; }

    public JewelryPieceType PieceType { get; set; } = null!;

    public required string SynonymText { get; set; }
}