namespace JoiabagurPV.Domain.Enums;

/// <summary>
/// How a cheaper classic exchange compensates the returned-minus-replacement difference.
/// </summary>
public enum ClassicExchangeDifferenceCompensation
{
    None = 0,
    GiftCard = 1,
    MoneyRefund = 2,
}