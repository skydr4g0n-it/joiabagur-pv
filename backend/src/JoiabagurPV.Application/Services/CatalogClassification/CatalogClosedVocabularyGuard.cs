using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>Validates review/accept fields against seeded closed vocabulary.</summary>
internal static class CatalogClosedVocabularyGuard
{
    public static async Task ValidateAsync(
        IRepository<CatalogVocabularyTerm> terms,
        IRepository<JewelryPieceType> pieceTypes,
        Guid? jewelryPieceTypeId,
        IReadOnlyList<string> materials,
        IReadOnlyList<string> stones,
        string? chainTerm,
        string? threadTerm,
        CancellationToken cancellationToken)
    {
        if (jewelryPieceTypeId is null)
        {
            throw new ArgumentException(
                "La aceptación requiere un tipo de pieza.",
                nameof(jewelryPieceTypeId));
        }

        var pieceExists = await pieceTypes.GetAll()
            .AnyAsync(pt => pt.Id == jewelryPieceTypeId, cancellationToken);
        if (!pieceExists)
        {
            throw new ArgumentException(
                "El tipo de pieza indicado no existe en el catálogo de referencia.",
                nameof(jewelryPieceTypeId));
        }

        var vocabulary = await terms.GetAll().ToListAsync(cancellationToken);

        static HashSet<string> Labels(IEnumerable<CatalogVocabularyTerm> source, CatalogVocabularyDomain domain) =>
            source
                .Where(term => term.Domain == domain)
                .Select(term => term.DisplayLabel)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var materialLabels = Labels(vocabulary, CatalogVocabularyDomain.Material);
        var stoneLabels = Labels(vocabulary, CatalogVocabularyDomain.Stone);
        var chainLabels = Labels(vocabulary, CatalogVocabularyDomain.Chain);
        var threadLabels = Labels(vocabulary, CatalogVocabularyDomain.Thread);

        foreach (var material in materials)
        {
            if (!materialLabels.Contains(material))
            {
                throw new ArgumentException(
                    $"El material «{material}» no pertenece al vocabulario cerrado.",
                    nameof(materials));
            }
        }

        foreach (var stone in stones)
        {
            if (!stoneLabels.Contains(stone))
            {
                throw new ArgumentException(
                    $"La piedra «{stone}» no pertenece al vocabulario cerrado.",
                    nameof(stones));
            }
        }

        if (chainTerm is not null && !chainLabels.Contains(chainTerm))
        {
            throw new ArgumentException(
                $"El término de cadena «{chainTerm}» no pertenece al vocabulario cerrado.",
                nameof(chainTerm));
        }

        if (threadTerm is not null && !threadLabels.Contains(threadTerm))
        {
            throw new ArgumentException(
                $"El término de hilo «{threadTerm}» no pertenece al vocabulario cerrado.",
                nameof(threadTerm));
        }
    }
}