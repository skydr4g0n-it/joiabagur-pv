using JoiabagurPV.Application.DTOs.CatalogClassification;

namespace JoiabagurPV.Application.Interfaces;

/// <summary>Read-only access to seeded classification vocabulary.</summary>
public interface ICatalogVocabularyQueryService
{
    /// <summary>Returns piece types and closed term lists in display order.</summary>
    Task<CatalogVocabularyDto> GetVocabularyAsync(CancellationToken cancellationToken = default);
}