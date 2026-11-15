using FluentValidation.TestHelper;
using JoiabagurPV.Application.DTOs.Inventory;
using JoiabagurPV.Application.Validators;

namespace JoiabagurPV.Tests.UnitTests.Application;

public class BatchStockAdjustmentRequestValidatorTests
{
    private readonly BatchStockAdjustmentRequestValidator _validator = new();

    [Fact]
    public void BatchStockAdjustmentRequestValidator_DuplicateProduct_Fails()
    {
        var productId = Guid.NewGuid();
        var request = new BatchStockAdjustmentRequest
        {
            PointOfSaleId = Guid.NewGuid(),
            Reason = "Conteo",
            Lines =
            {
                new BatchStockAdjustmentLineRequest { ProductId = productId, QuantityChange = 1 },
                new BatchStockAdjustmentLineRequest { ProductId = productId, QuantityChange = 2 }
            }
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Lines);
    }

    [Fact]
    public void BatchStockAdjustmentRequestValidator_ZeroQuantity_Fails()
    {
        var request = new BatchStockAdjustmentRequest
        {
            PointOfSaleId = Guid.NewGuid(),
            Reason = "Conteo",
            Lines =
            {
                new BatchStockAdjustmentLineRequest { ProductId = Guid.NewGuid(), QuantityChange = 0 }
            }
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Lines[0].QuantityChange");
    }

    [Fact]
    public void BatchStockAdjustmentRequestValidator_EmptyLines_Fails()
    {
        var request = new BatchStockAdjustmentRequest
        {
            PointOfSaleId = Guid.NewGuid(),
            Reason = "Conteo",
            Lines = []
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Lines);
    }

    [Fact]
    public void BatchStockAdjustmentRequestValidator_ReasonTooLong_Fails()
    {
        var request = new BatchStockAdjustmentRequest
        {
            PointOfSaleId = Guid.NewGuid(),
            Reason = new string('x', 501),
            Lines =
            {
                new BatchStockAdjustmentLineRequest { ProductId = Guid.NewGuid(), QuantityChange = 1 }
            }
        };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Reason);
    }
}