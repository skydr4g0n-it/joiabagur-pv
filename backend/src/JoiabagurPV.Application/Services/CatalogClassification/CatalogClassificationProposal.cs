namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>Rule-engine output for one product before persistence.</summary>
public sealed record CatalogClassificationProposal(
    Guid? JewelryPieceTypeId,
    string? PieceTypeCode,
    IReadOnlyList<string> Materials,
    IReadOnlyList<string> Stones,
    string? ChainTerm,
    string? ThreadTerm);