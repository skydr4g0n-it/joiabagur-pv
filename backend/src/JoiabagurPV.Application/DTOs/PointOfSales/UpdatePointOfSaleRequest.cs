namespace JoiabagurPV.Application.DTOs.PointOfSales;

/// <summary>
/// Request DTO for updating an existing point of sale.
/// </summary>
public class UpdatePointOfSaleRequest
{
    /// <summary>
    /// The display name for the point of sale.
    /// </summary>
    public required string Name { get; set; }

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
    /// Whether the point of sale is active.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Whether operators can manually edit sale prices at this point of sale.
    /// </summary>
    public bool AllowManualPriceEdit { get; set; }

    /// <summary>
    /// Whether an administrator may register sales at this point of sale.
    /// </summary>
    public bool AllowAdminSale { get; set; } = true;

    /// <summary>
    /// Whether the sale screen offers a finding choice. Independent of manual price edit.
    /// </summary>
    public bool AllowComponentSelection { get; set; }

    public bool AllowCashRegister { get; set; }
}
