namespace JoiabagurPV.Domain.Returns;

/// <summary>
/// Default gift-card expiry when settling a return as a new card.
/// </summary>
public static class ReturnGiftCardSettlementDefaults
{
    /// <summary>
    /// Uses the smallest remaining return-window days among selected sales; zero days maps to tomorrow (UTC).
    /// </summary>
    public static DateOnly ComputeDefaultExpiry(IEnumerable<int> daysRemainingPerSale)
    {
        var days = daysRemainingPerSale.ToList();
        if (days.Count == 0)
            return TomorrowUtc();

        var minDays = days.Min();
        return minDays <= 0
            ? TomorrowUtc()
            : DateOnly.FromDateTime(DateTime.UtcNow.AddDays(minDays));
    }

    private static DateOnly TomorrowUtc() =>
        DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
}