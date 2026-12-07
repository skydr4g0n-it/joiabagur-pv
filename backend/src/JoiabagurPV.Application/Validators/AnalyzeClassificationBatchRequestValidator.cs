using FluentValidation;
using JoiabagurPV.Application.DTOs.CatalogClassification;

namespace JoiabagurPV.Application.Validators;

public class AnalyzeClassificationBatchRequestValidator
    : AbstractValidator<AnalyzeClassificationBatchRequest>
{
    public AnalyzeClassificationBatchRequestValidator()
    {
        RuleFor(request => request.ProductIds)
            .NotEmpty()
            .WithMessage("El análisis debe incluir al menos un producto.");

        RuleFor(request => request.ProductIds.Count)
            .LessThanOrEqualTo(AnalyzeClassificationBatchRequest.MaxBatchSize)
            .WithMessage(
                $"Como máximo {AnalyzeClassificationBatchRequest.MaxBatchSize} productos por lote.");
    }
}