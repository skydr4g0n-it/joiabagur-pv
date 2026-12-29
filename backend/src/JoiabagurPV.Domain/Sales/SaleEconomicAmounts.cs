namespace JoiabagurPV.Domain.Sales;

/// <summary>
/// Shared rules for revenue, commission, and dashboard economic sale amounts.
/// </summary>
public static class SaleEconomicAmounts
{
    /// <summary>
    /// Economic amount for a sale row (replacement exchanges count as zero; return-origin coverage is not subtracted).
    /// </summary>
    public static decimal GetSaleEconomicAmount(
        decimal gross,
        decimal subtractableNetCoverage,
        bool isIssuanceSale,
        bool isExchangeReplacementSale)
    {
        if (isExchangeReplacementSale)
            return 0m;

        if (isIssuanceSale || subtractableNetCoverage <= 0)
            return gross;

        return gross - subtractableNetCoverage;
    }

    /// <summary>
    /// Cash due from a dearer classic or gift-card exchange counts on the operation date.
    /// </summary>
    public static decimal GetExchangeOperationEconomicAmount(decimal cashDue) => Math.Max(0m, cashDue);
}