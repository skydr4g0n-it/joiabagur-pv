using FluentValidation;
using JoiabagurPV.Application.DTOs.CatalogClassification;

namespace JoiabagurPV.Application.Validators;

public class CatalogClassificationQueueRequestValidator
    : AbstractValidator<CatalogClassificationQueueRequest>
{
    public CatalogClassificationQueueRequestValidator()
    {
        RuleFor(request => request.Page)
            .GreaterThan(0)
            .WithMessage("La página debe ser mayor que cero.");

        RuleFor(request => request.PageSize)
            .InclusiveBetween(1, CatalogClassificationQueueRequest.MaxPageSize)
            .WithMessage(
                $"El tamaño de página debe estar entre 1 y {CatalogClassificationQueueRequest.MaxPageSize}.");
    }
}

public class RecordCatalogClassificationReviewRequestValidator
    : AbstractValidator<RecordCatalogClassificationReviewRequest>
{
    public RecordCatalogClassificationReviewRequestValidator()
    {
        RuleFor(request => request.ProductId)
            .NotEmpty()
            .WithMessage("La revisión debe nombrar el producto.");

        RuleFor(request => request.Verdict)
            .Must(verdict => verdict is "approved" or "rejected")
            .WithMessage("El veredicto debe ser 'approved' o 'rejected'.");

        RuleFor(request => request.ReviewDurationMs)
            .NotNull()
            .WithMessage("Una revisión individual debe traer su duración medida.")
            .GreaterThan(0)
            .When(request => request.ReviewDurationMs.HasValue)
            .WithMessage("La duración medida debe ser mayor que cero milisegundos.");
    }
}

public class AcceptCatalogClassificationRequestValidator
    : AbstractValidator<AcceptCatalogClassificationRequest>
{
    public AcceptCatalogClassificationRequestValidator()
    {
        RuleFor(request => request.ProductId)
            .NotEmpty()
            .WithMessage("La aceptación debe nombrar el producto.");
    }
}

public class RestoreRejectedCatalogClassificationRequestValidator
    : AbstractValidator<RestoreRejectedCatalogClassificationRequest>
{
    public RestoreRejectedCatalogClassificationRequestValidator()
    {
        RuleFor(request => request.ProductId)
            .NotEmpty()
            .WithMessage("La restauración debe nombrar el producto.");
    }
}