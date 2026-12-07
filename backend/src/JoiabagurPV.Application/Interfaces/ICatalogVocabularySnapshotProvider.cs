using JoiabagurPV.Application.Services.CatalogClassification;

namespace JoiabagurPV.Application.Interfaces;

/// <summary>Loads phrase indexes used by the rule classifier.</summary>
public interface ICatalogVocabularySnapshotProvider
{
    Task<CatalogVocabularySnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default);
}