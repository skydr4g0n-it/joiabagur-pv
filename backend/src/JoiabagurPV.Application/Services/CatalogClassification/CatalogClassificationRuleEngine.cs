namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>
/// Deterministic rule classification over normalized product text.
/// </summary>
public static class CatalogClassificationRuleEngine
{
    public static CatalogClassificationProposal Analyze(
        string? name,
        string? description,
        CatalogVocabularySnapshot vocabulary)
    {
        var pieceTypeCode = CatalogVocabularyMatcher.MatchPieceTypeCode(
            name,
            description,
            vocabulary.PieceTypePhrases);

        Guid? pieceTypeId = null;
        if (pieceTypeCode == "collar")
        {
            pieceTypeCode = "colgante";
        }

        if (pieceTypeCode is not null
            && vocabulary.PieceTypeIdByCode.TryGetValue(pieceTypeCode, out var id))
        {
            pieceTypeId = id;
        }

        var materials = CatalogVocabularyMatcher.MatchAll(
            name,
            description,
            vocabulary.MaterialPhrases);

        var stones = CatalogVocabularyMatcher.MatchAll(
            name,
            description,
            vocabulary.StonePhrases);

        string? chain = null;
        string? thread = null;

        if (CatalogPieceTypeEligibility.AllowsChain(pieceTypeCode))
        {
            chain = CatalogVocabularyMatcher.MatchFirst(
                name,
                description,
                vocabulary.ChainPhrases);
        }

        if (CatalogPieceTypeEligibility.AllowsThread(pieceTypeCode))
        {
            thread = CatalogVocabularyMatcher.MatchFirst(
                name,
                description,
                vocabulary.ThreadPhrases);
        }

        return new CatalogClassificationProposal(
            pieceTypeId,
            pieceTypeCode,
            materials,
            stones,
            chain,
            thread);
    }
}