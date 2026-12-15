using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Application.Services;

/// <summary>
/// Resolves the Hilo, Cadena, or Aros that moves with a pulsera, colgante, or pendientes
/// when the operator does not choose one.
/// </summary>
public static class FindingAssociation
{
    public static ProductComponentKind? KindForPiece(string? pieceCode) => pieceCode switch
    {
        "pulsera" => ProductComponentKind.Hilo,
        "colgante" => ProductComponentKind.Cadena,
        "pendientes" => ProductComponentKind.Aros,
        _ => null
    };

    public static string KindLabel(ProductComponentKind kind) => kind switch
    {
        ProductComponentKind.Hilo => "Fornitura de pulsera/tobillera",
        ProductComponentKind.Cadena => "Fornitura de colgante",
        ProductComponentKind.Aros => "Aros",
        _ => kind.ToString()
    };

    public static bool IsFindingKind(ProductComponentKind kind) =>
        kind is ProductComponentKind.Hilo or ProductComponentKind.Cadena or ProductComponentKind.Aros;

    /// <summary>
    /// The associated finding is the only assignment of the matching kind, or the default when there are several.
    /// </summary>
    public static (ProductComponentAssignment? Finding, string? Error) Resolve(
        string productName,
        string? pieceCode,
        IReadOnlyList<ProductComponentAssignment> assignments)
    {
        var kind = KindForPiece(pieceCode);
        if (kind == null)
        {
            return (null, null);
        }

        var matches = assignments
            .Where(a => a.Component != null && a.Component.Kind == kind)
            .ToList();

        if (matches.Count == 0)
        {
            return (null, null);
        }

        if (matches.Count == 1)
        {
            return (matches[0], null);
        }

        var marked = matches.FirstOrDefault(a => a.IsDefault);
        if (marked == null)
        {
            return (null,
                $"El producto '{productName}' tiene más de un componente de tipo {KindLabel(kind.Value)} y ninguno está marcado como predeterminado.");
        }

        return (marked, null);
    }
}
