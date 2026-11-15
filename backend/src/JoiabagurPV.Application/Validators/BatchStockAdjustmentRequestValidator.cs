using FluentValidation;
using JoiabagurPV.Application.DTOs.Inventory;

namespace JoiabagurPV.Application.Validators;

/// <summary>
/// Validator for <see cref="BatchStockAdjustmentRequest"/>.
/// </summary>
public class BatchStockAdjustmentRequestValidator : AbstractValidator<BatchStockAdjustmentRequest>
{
    public BatchStockAdjustmentRequestValidator()
    {
        RuleFor(x => x.PointOfSaleId)
            .NotEmpty()
            .WithMessage("El ID del punto de venta es requerido.");

        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("El motivo del ajuste es requerido.")
            .MaximumLength(500)
            .WithMessage("El motivo del ajuste no puede exceder 500 caracteres.");

        RuleFor(x => x.Lines)
            .NotNull()
            .Must(lines => lines != null && lines.Count > 0)
            .WithMessage("No hay productos que ajustar");

        RuleFor(x => x.Lines)
            .Must(lines => lines!.Select(l => l.ProductId).Distinct().Count() == lines.Count)
            .WithMessage("El producto está repetido en el lote")
            .When(x => x.Lines != null && x.Lines.Count > 0);

        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId)
                .NotEmpty()
                .WithMessage("El ID del producto es requerido.");

            line.RuleFor(l => l.QuantityChange)
                .NotEqual(0)
                .WithMessage("El cambio de cantidad no puede ser cero.");
        });
    }
}