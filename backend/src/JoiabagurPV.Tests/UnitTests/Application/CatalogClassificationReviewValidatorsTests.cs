using FluentAssertions;
using FluentValidation.TestHelper;
using JoiabagurPV.Application.DTOs.CatalogClassification;
using JoiabagurPV.Application.Validators;

namespace JoiabagurPV.Tests.UnitTests.Application;

public class CatalogClassificationReviewValidatorsTests
{
    [Fact]
    public void RecordReview_ValidatesCoreFields_WithoutLegacySizeOrTags()
    {
        var validator = new RecordCatalogClassificationReviewRequestValidator();
        var request = new RecordCatalogClassificationReviewRequest
        {
            ProductId = Guid.NewGuid(),
            Verdict = "approved",
            ReviewDurationMs = 1_000,
            MaterialIds = [Guid.NewGuid()],
            StoneIds = [Guid.NewGuid()],
        };

        var result = validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void AnalyzeBatch_5001Ids_Returns400()
    {
        var validator = new AnalyzeClassificationBatchRequestValidator();
        var request = new AnalyzeClassificationBatchRequest
        {
            ProductIds = [.. Enumerable.Range(0, AnalyzeClassificationBatchRequest.MaxBatchSize + 1)
                .Select(_ => Guid.NewGuid())],
        };

        var result = validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.ProductIds.Count);
    }
}