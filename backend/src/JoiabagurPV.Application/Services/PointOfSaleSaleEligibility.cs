using JoiabagurPV.Domain.Entities;

namespace JoiabagurPV.Application.Services;

/// <summary>
/// Shared point-of-sale eligibility rules for administrator and operator sales and gift-card issuance.
/// </summary>
public static class PointOfSaleSaleEligibility
{
    public const string InactiveMessage = "El punto de venta no está activo.";
    public const string AdminNotAllowedMessage =
        "Este punto de venta no está disponible para la venta del administrador.";

    /// <summary>
    /// Returns a validation error message, or null when the point of sale may be used for the sale operation.
    /// </summary>
    public static string? ValidateForSale(PointOfSale pointOfSale, bool isAdmin)
    {
        if (!pointOfSale.IsActive)
            return InactiveMessage;

        if (isAdmin && !pointOfSale.AllowAdminSale)
            return AdminNotAllowedMessage;

        return null;
    }
}
