namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>
/// Longest-phrase-first closed vocabulary extraction over normalized product text.
/// </summary>
public static class CatalogVocabularyMatcher
{
    public static string? MatchFirst(string? name, string? description, IReadOnlyList<CatalogVocabularyPhrase> phrases)
    {
        var haystack = CatalogTextNormalizer.Haystack(name, description);
        foreach (var phrase in OrderByLongest(phrases))
        {
            if (ContainsPhrase(haystack, FoldedForm(phrase)))
            {
                return phrase.DisplayLabel;
            }
        }

        return null;
    }

    public static string? MatchPieceTypeCode(
        string? name,
        string? description,
        IReadOnlyList<(string FoldedPhrase, string PieceTypeCode)> phrases)
    {
        var haystack = CatalogTextNormalizer.Haystack(name, description);
        foreach (var (folded, code) in phrases.OrderByDescending(p => p.FoldedPhrase.Length))
        {
            if (ContainsPhrase(haystack, folded))
            {
                return code;
            }
        }

        return null;
    }

    public static IReadOnlyList<string> MatchAll(string? name, string? description, IReadOnlyList<CatalogVocabularyPhrase> phrases)
    {
        var haystack = CatalogTextNormalizer.Haystack(name, description);
        var found = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var phrase in OrderByLongest(phrases))
        {
            var needle = $" {FoldedForm(phrase)} ";
            var index = haystack.IndexOf(needle, StringComparison.Ordinal);
            if (index < 0)
            {
                continue;
            }

            if (!seen.Add(phrase.DisplayLabel))
            {
                continue;
            }

            found.Add(phrase.DisplayLabel);
            haystack = haystack.Remove(index, needle.Length);
            haystack = haystack.Insert(index, " ");
        }

        return found;
    }

    private static IEnumerable<CatalogVocabularyPhrase> OrderByLongest(IReadOnlyList<CatalogVocabularyPhrase> phrases) =>
        phrases.OrderByDescending(p => FoldedForm(p).Length).ThenBy(p => p.SortKey);

    private static string FoldedForm(CatalogVocabularyPhrase phrase) =>
        CatalogTextNormalizer.Fold(phrase.FoldedPhrase);

    private static bool ContainsPhrase(string haystack, string foldedPhrase) =>
        haystack.Contains($" {foldedPhrase} ", StringComparison.Ordinal);
}