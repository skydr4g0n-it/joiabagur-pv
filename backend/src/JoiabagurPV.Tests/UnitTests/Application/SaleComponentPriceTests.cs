using FluentAssertions;
using JoiabagurPV.Application.Services;

namespace JoiabagurPV.Tests.UnitTests.Application;

public class SaleComponentPriceTests
{
    [Fact]
    public void Resolve_DefaultChain_KeepsOfficialPrice()
    {
        var result = SaleComponentPrice.Resolve(100m, 10m, 10m, false, true, null, false);

        result.Price.Should().Be(100m);
        result.Delta.Should().Be(0m);
        result.PriceWasOverridden.Should().BeFalse();
    }

    [Fact]
    public void Resolve_DearerChain_AddsDifference()
    {
        var result = SaleComponentPrice.Resolve(100m, 10m, 20m, false, true, null, false);

        result.Price.Should().Be(110m);
        result.Delta.Should().Be(10m);
    }

    [Fact]
    public void Resolve_CheaperChain_SubtractsDifference()
    {
        var result = SaleComponentPrice.Resolve(100m, 10m, 5m, false, true, null, false);

        result.Price.Should().Be(95m);
        result.Delta.Should().Be(-5m);
    }

    [Fact]
    public void Resolve_NoChain_SubtractsDefault()
    {
        var result = SaleComponentPrice.Resolve(100m, 10m, null, true, true, null, false);

        result.Price.Should().Be(90m);
        result.Delta.Should().Be(-10m);
    }

    [Fact]
    public void Resolve_FlagOff_KeepsOfficialPriceWithDeltaZero()
    {
        var result = SaleComponentPrice.Resolve(100m, 10m, 20m, false, false, null, false);

        result.Price.Should().Be(100m);
        result.Delta.Should().Be(0m);
    }

    [Fact]
    public void Resolve_EditedPrice_StoresOfficialAsOriginal()
    {
        var result = SaleComponentPrice.Resolve(100m, 10m, 20m, false, true, 120m, true);

        result.Price.Should().Be(120m);
        result.PriceWasOverridden.Should().BeTrue();
        result.OriginalProductPrice.Should().Be(100m);
        result.Delta.Should().Be(10m);
    }

    [Fact]
    public void Resolve_NonPositiveBase_Throws()
    {
        var act = () => SaleComponentPrice.Resolve(5m, 10m, null, true, true, null, false);

        act.Should().Throw<ArgumentException>();
    }
}
