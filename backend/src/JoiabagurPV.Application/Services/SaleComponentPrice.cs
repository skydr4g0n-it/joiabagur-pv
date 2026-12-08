namespace JoiabagurPV.Application.Services;

/// <summary>
/// Shared sale price for a thread, chain, or aros choice.
/// Delta is the selected master sale price minus the default master sale price.
/// A null master sale price counts as 0. An explicit no-component choice subtracts the default.
/// Selection off keeps the official price and a delta of 0.
/// </summary>
public static class SaleComponentPrice
{
    public readonly record struct Resolution(
        decimal Price,
        decimal Delta,
        bool PriceWasOverridden,
        decimal? OriginalProductPrice);

    public static Resolution Resolve(
        decimal officialPrice,
        decimal? defaultMasterSalePrice,
        decimal? selectedMasterSalePrice,
        bool declinedFinding,
        bool selectionEnabled,
        decimal? explicitPrice,
        bool allowManualPriceEdit)
    {
        decimal delta;
        if (!selectionEnabled)
        {
            delta = 0m;
        }
        else if (declinedFinding)
        {
            delta = -Round(defaultMasterSalePrice ?? 0m);
        }
        else
        {
            delta = Round((selectedMasterSalePrice ?? 0m) - (defaultMasterSalePrice ?? 0m));
        }

        var basePrice = Round(officialPrice + delta);
        if (basePrice <= 0m)
        {
            throw new ArgumentException("El precio resultante debe ser mayor que 0.");
        }

        if (explicitPrice.HasValue && !allowManualPriceEdit)
        {
            throw new ArgumentException("Este punto de venta no permite editar el precio manualmente.");
        }

        if (allowManualPriceEdit && explicitPrice.HasValue && explicitPrice.Value != basePrice)
        {
            return new Resolution(explicitPrice.Value, delta, true, officialPrice);
        }

        return new Resolution(basePrice, delta, false, null);
    }

    public static decimal Round(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
