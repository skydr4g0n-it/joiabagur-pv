namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>
/// Which piece types may carry chain or thread proposals (design D5).
/// </summary>
public static class CatalogPieceTypeEligibility
{
    private static readonly HashSet<string> ChainEligible = new(StringComparer.Ordinal)
    {
        "colgante",
        "cadena",
    };

    private static readonly HashSet<string> ThreadEligible = new(StringComparer.Ordinal)
    {
        "colgante",
        "pulsera",
        "tobillera",
    };

    public static bool AllowsChain(string? pieceTypeCode) =>
        pieceTypeCode is not null && ChainEligible.Contains(pieceTypeCode);

    public static bool AllowsThread(string? pieceTypeCode) =>
        pieceTypeCode is not null && ThreadEligible.Contains(pieceTypeCode);

    public static bool AllowsAros(string? pieceTypeCode) =>
        pieceTypeCode == "pendientes";
}