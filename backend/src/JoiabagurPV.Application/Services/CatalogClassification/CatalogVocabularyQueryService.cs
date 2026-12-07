using JoiabagurPV.Application.DTOs.CatalogClassification;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <inheritdoc cref="ICatalogVocabularyQueryService"/>
public class CatalogVocabularyQueryService : ICatalogVocabularyQueryService
{
    private readonly IRepository<JewelryPieceType> _pieceTypes;
    private readonly IRepository<CatalogVocabularyTerm> _terms;

    public CatalogVocabularyQueryService(
        IRepository<JewelryPieceType> pieceTypes,
        IRepository<CatalogVocabularyTerm> terms)
    {
        _pieceTypes = pieceTypes;
        _terms = terms;
    }

    /// <inheritdoc/>
    public async Task<CatalogVocabularyDto> GetVocabularyAsync(CancellationToken cancellationToken = default)
    {
        var allPieceTypes = await _pieceTypes.GetAll()
            .OrderBy(p => p.SortOrder)
            .ToListAsync(cancellationToken);

        var pieceTypes = allPieceTypes
            .Where(p => CatalogClassificationSelectablePieceTypes.IsSelectable(p.Code))
            .Select(p => new CatalogPieceTypeOptionDto(p.Id, p.Code, p.DisplayName, p.SortOrder))
            .ToList();

        var terms = await _terms.GetAll()
            .OrderBy(t => t.SortOrder)
            .ToListAsync(cancellationToken);

        static IReadOnlyList<CatalogVocabularyTermOptionDto> MapDomain(
            IEnumerable<CatalogVocabularyTerm> source,
            CatalogVocabularyDomain domain) =>
            source
                .Where(t => t.Domain == domain)
                .Select(t => new CatalogVocabularyTermOptionDto(
                    t.Id,
                    t.CanonicalCode,
                    t.DisplayLabel,
                    t.SortOrder))
                .ToList();

        return new CatalogVocabularyDto(
            pieceTypes,
            MapDomain(terms, CatalogVocabularyDomain.Material),
            MapDomain(terms, CatalogVocabularyDomain.Stone),
            MapDomain(terms, CatalogVocabularyDomain.Chain),
            MapDomain(terms, CatalogVocabularyDomain.Thread));
    }
}