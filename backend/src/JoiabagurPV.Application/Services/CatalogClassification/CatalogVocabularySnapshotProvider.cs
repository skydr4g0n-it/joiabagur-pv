using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <inheritdoc cref="ICatalogVocabularySnapshotProvider"/>
public class CatalogVocabularySnapshotProvider : ICatalogVocabularySnapshotProvider
{
    private readonly IRepository<JewelryPieceType> _pieceTypes;
    private readonly IRepository<JewelryPieceTypeSynonym> _pieceTypeSynonyms;
    private readonly IRepository<CatalogVocabularyTerm> _terms;

    public CatalogVocabularySnapshotProvider(
        IRepository<JewelryPieceType> pieceTypes,
        IRepository<JewelryPieceTypeSynonym> pieceTypeSynonyms,
        IRepository<CatalogVocabularyTerm> terms)
    {
        _pieceTypes = pieceTypes;
        _pieceTypeSynonyms = pieceTypeSynonyms;
        _terms = terms;
    }

    /// <inheritdoc/>
    public async Task<CatalogVocabularySnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var pieceTypes = await _pieceTypes.GetAll()
            .OrderBy(p => p.SortOrder)
            .ToListAsync(cancellationToken);

        var pieceTypeSynonyms = await _pieceTypeSynonyms.GetAll().ToListAsync(cancellationToken);

        var terms = await _terms.GetAll()
            .Include(t => t.Synonyms)
            .OrderBy(t => t.SortOrder)
            .ToListAsync(cancellationToken);

        return new CatalogVocabularySnapshot
        {
            PieceTypeIdByCode = pieceTypes.ToDictionary(p => p.Code, p => p.Id, StringComparer.Ordinal),
            PieceTypePhrases = CatalogVocabularyPhraseBuilder.ForPieceTypes(pieceTypes, pieceTypeSynonyms),
            MaterialPhrases = CatalogVocabularyPhraseBuilder.ForTerms(terms, CatalogVocabularyDomain.Material),
            StonePhrases = CatalogVocabularyPhraseBuilder.ForTerms(terms, CatalogVocabularyDomain.Stone),
            ChainPhrases = CatalogVocabularyPhraseBuilder.ForTerms(terms, CatalogVocabularyDomain.Chain),
            ThreadPhrases = CatalogVocabularyPhraseBuilder.ForTerms(terms, CatalogVocabularyDomain.Thread),
        };
    }
}