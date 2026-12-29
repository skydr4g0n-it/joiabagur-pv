namespace JoiabagurPV.Domain.Enums;

/// <summary>
/// Whether a gift card was sold at issuance or created from a return settlement.
/// </summary>
public enum GiftCardOrigin
{
    Purchase = 1,
    Return = 2
}