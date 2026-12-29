using FluentAssertions;
using JoiabagurPV.Domain.Sales;

namespace JoiabagurPV.Tests.UnitTests.Domain;

public class SaleEconomicAmountsTests
{
    [Fact]
    public void GetSaleEconomicAmount_ClassicExchangeReplacement_ReturnsZero()
    {
        SaleEconomicAmounts.GetSaleEconomicAmount(120m, 0m, false, isExchangeReplacementSale: true)
            .Should().Be(0m);
    }

    [Fact]
    public void GetExchangeOperationEconomicAmount_GiftCardExchangeCashDue_ReturnsCashDue()
    {
        SaleEconomicAmounts.GetExchangeOperationEconomicAmount(30m).Should().Be(30m);
    }

    [Fact]
    public void GetSaleEconomicAmount_ReturnOriginCoverageNotSubtracted_ReturnsFullGross()
    {
        SaleEconomicAmounts.GetSaleEconomicAmount(75m, 0m, false, false).Should().Be(75m);
    }
}