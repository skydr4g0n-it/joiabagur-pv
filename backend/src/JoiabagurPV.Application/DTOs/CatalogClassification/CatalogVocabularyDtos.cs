namespace JoiabagurPV.Application.DTOs.CatalogClassification;

/// <summary>Closed vocabulary lists for classification UI and API validation.</summary>
public record CatalogVocabularyDto(
    IReadOnlyList<CatalogPieceTypeOptionDto> PieceTypes,
    IReadOnlyList<CatalogVocabularyTermOptionDto> Materials,
    IReadOnlyList<CatalogVocabularyTermOptionDto> Stones,
    IReadOnlyList<CatalogVocabularyTermOptionDto> ChainTerms,
    IReadOnlyList<CatalogVocabularyTermOptionDto> ThreadTerms);

/// <summary>Jewelry piece type from reference data.</summary>
public record CatalogPieceTypeOptionDto(
    Guid Id,
    string Code,
    string DisplayName,
    int SortOrder);

/// <summary>Canonical vocabulary term with display label.</summary>
public record CatalogVocabularyTermOptionDto(
    Guid Id,
    string CanonicalCode,
    string DisplayLabel,
    int SortOrder);