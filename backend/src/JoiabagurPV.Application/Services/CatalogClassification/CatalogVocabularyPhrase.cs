namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>
/// A folded phrase that resolves to a canonical display label when found in product text.
/// </summary>
public sealed record CatalogVocabularyPhrase(string FoldedPhrase, string DisplayLabel, int SortKey = 0);