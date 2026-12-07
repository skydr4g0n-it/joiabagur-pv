namespace JoiabagurPV.Domain.Entities;

/// <summary>
/// Accent- and case-folded synonym that resolves to a <see cref="CatalogVocabularyTerm"/>.
/// </summary>
public class CatalogVocabularySynonym : BaseEntity
{
    public Guid TermId { get; set; }

    public CatalogVocabularyTerm Term { get; set; } = null!;

    /// <summary>Folded synonym text used for longest-phrase matching.</summary>
    public required string SynonymText { get; set; }
}