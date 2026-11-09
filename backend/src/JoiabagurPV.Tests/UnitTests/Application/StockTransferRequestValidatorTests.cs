using FluentAssertions;
using FluentValidation.TestHelper;
using JoiabagurPV.Application.DTOs.Inventory;
using JoiabagurPV.Application.Validators;

namespace JoiabagurPV.Tests.UnitTests.Application;

public class StockTransferRequestValidatorTests
{
    private readonly StockTransferRequestValidator _validator = new();

    [Fact]
    public void StockTransferRequestValidator_DuplicateProduct_Fails()
    {
        var productId = Guid.NewGuid();
        var request = new StockTransferRequest
        {
            OriginPointOfSaleId = Guid.NewGuid(),
            DestinationPointOfSaleId = Guid.NewGuid(),
            Lines =
            {
                new StockTransferLineRequest { ProductId = productId, Quantity = 1 },
                new StockTransferLineRequest { ProductId = productId, Quantity = 2 }
            }
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Lines);
    }

    [Fact]
    public void StockTransferRequestValidator_NegativeQuantity_Fails()
    {
        var request = new StockTransferRequest
        {
            OriginPointOfSaleId = Guid.NewGuid(),
            DestinationPointOfSaleId = Guid.NewGuid(),
            Lines =
            {
                new StockTransferLineRequest { ProductId = Guid.NewGuid(), Quantity = -1 }
            }
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Lines[0].Quantity");
    }
}
