namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>
/// In-memory indexes built from database seeds for one analyze pass.
/// </summary>
public sealed class CatalogVocabularySnapshot
{
    public required IReadOnlyDictionary<string, Guid> PieceTypeIdByCode { get; init; }

    public required IReadOnlyList<(string FoldedPhrase, string PieceTypeCode)> PieceTypePhrases { get; init; }

    public required IReadOnlyList<CatalogVocabularyPhrase> MaterialPhrases { get; init; }

    public required IReadOnlyList<CatalogVocabularyPhrase> StonePhrases { get; init; }

    public required IReadOnlyList<CatalogVocabularyPhrase> ChainPhrases { get; init; }

    public required IReadOnlyList<CatalogVocabularyPhrase> ThreadPhrases { get; init; }
}