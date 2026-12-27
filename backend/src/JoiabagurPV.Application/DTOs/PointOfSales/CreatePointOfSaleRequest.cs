namespace JoiabagurPV.Application.DTOs.PointOfSales;

/// <summary>
/// Request DTO for creating a new point of sale.
/// </summary>
public class CreatePointOfSaleRequest
{
    /// <summary>
    /// The display name for the point of sale.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// The unique code identifier.
    /// </summary>
    public required string Code { get; set; }

    /// <summary>
    /// The physical address (optional).
    /// </summary>
    public string? Address { get; set; }

    /// <summary>
    /// The contact phone number (optional).
    /// </summary>
    public string? Phone { get; set; }

    /// <summary>
    /// The contact email (optional).
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Whether operators can manually edit sale prices at this point of sale.
    /// Defaults to false.
    /// </summary>
    public bool AllowManualPriceEdit { get; set; } = false;

    /// <summary>
    /// Whether an administrator may register sales at this point of sale. Defaults to true.
    /// </summary>
    public bool AllowAdminSale { get; set; } = true;

    /// <summary>
    /// Whether the sale screen offers a finding choice. Defaults to false. Independent of manual price edit.
    /// </summary>
    public bool AllowComponentSelection { get; set; }

    public bool AllowCashRegister { get; set; }
}
