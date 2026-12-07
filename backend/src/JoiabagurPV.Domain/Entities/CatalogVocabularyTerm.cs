using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Domain.Entities;

/// <summary>
/// Canonical closed-vocabulary term (material, stone, chain, or thread).
/// </summary>
public class CatalogVocabularyTerm : BaseEntity
{
    public CatalogVocabularyDomain Domain { get; set; }

    /// <summary>Normalized canonical key (e.g. <c>baño de oro</c>).</summary>
    public required string CanonicalCode { get; set; }

    /// <summary>Display label stored on auto-created components (e.g. Baño de oro).</summary>
    public required string DisplayLabel { get; set; }

    public int SortOrder { get; set; }

    public ICollection<CatalogVocabularySynonym> Synonyms { get; set; } = new List<CatalogVocabularySynonym>();
}