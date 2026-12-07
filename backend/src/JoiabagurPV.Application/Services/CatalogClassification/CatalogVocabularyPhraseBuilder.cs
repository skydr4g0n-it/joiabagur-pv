using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>
/// Builds longest-phrase match lists from reference terms and synonyms.
/// </summary>
public static class CatalogVocabularyPhraseBuilder
{
    public static IReadOnlyList<CatalogVocabularyPhrase> ForTerms(
        IEnumerable<CatalogVocabularyTerm> terms,
        CatalogVocabularyDomain domain)
    {
        var phrases = new List<CatalogVocabularyPhrase>();
        foreach (var term in terms.Where(t => t.Domain == domain).OrderBy(t => t.SortOrder))
        {
            AddPhrase(phrases, term.CanonicalCode, term.DisplayLabel, term.SortOrder);
            foreach (var synonym in term.Synonyms)
            {
                AddPhrase(phrases, synonym.SynonymText, term.DisplayLabel, term.SortOrder);
            }
        }

        return phrases;
    }

    public static IReadOnlyList<(string FoldedPhrase, string PieceTypeCode)> ForPieceTypes(
        IEnumerable<JewelryPieceType> pieceTypes,
        IEnumerable<JewelryPieceTypeSynonym> synonyms)
    {
        var byId = pieceTypes.ToDictionary(p => p.Id);
        var phrases = new List<(string, string)>();

        foreach (var pieceType in pieceTypes.OrderBy(p => p.SortOrder))
        {
            AddPiecePhrase(phrases, CatalogTextNormalizer.Fold(pieceType.Code), pieceType.Code);
            AddPiecePhrase(phrases, CatalogTextNormalizer.Fold(pieceType.DisplayName), pieceType.Code);
        }

        foreach (var synonym in synonyms)
        {
            if (!byId.TryGetValue(synonym.PieceTypeId, out var pieceType))
            {
                continue;
            }

            AddPiecePhrase(phrases, synonym.SynonymText, pieceType.Code);
        }

        return phrases;
    }

    private static void AddPhrase(
        List<CatalogVocabularyPhrase> phrases,
        string folded,
        string displayLabel,
        int sortKey)
    {
        var normalized = CatalogTextNormalizer.Fold(folded);
        if (string.IsNullOrEmpty(normalized))
        {
            return;
        }

        if (phrases.Any(p => CatalogTextNormalizer.Fold(p.FoldedPhrase) == normalized))
        {
            return;
        }

        phrases.Add(new CatalogVocabularyPhrase(normalized, displayLabel, sortKey));
    }

    private static void AddPiecePhrase(List<(string, string)> phrases, string folded, string code)
    {
        if (string.IsNullOrEmpty(folded))
        {
            return;
        }

        if (phrases.Any(p => p.Item1 == folded && p.Item2 == code))
        {
            return;
        }

        phrases.Add((folded, code));
    }
}