namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>Piece types shown in review and vocabulary pickers (design D4).</summary>
internal static class CatalogClassificationSelectablePieceTypes
{
    /// <summary>Used in LINQ-to-EF queries; must stay a primitive array for SQL translation.</summary>
    internal static readonly string[] SelectableCodes =
    [
        "anillo",
        "pendientes",
        "colgante",
        "pulsera",
        "tobillera",
        "cadena",
        "gemelos",
        "llavero",
    ];

    private static readonly HashSet<string> Codes = new(SelectableCodes, StringComparer.Ordinal);

    public static bool IsSelectable(string code) => Codes.Contains(code);
}