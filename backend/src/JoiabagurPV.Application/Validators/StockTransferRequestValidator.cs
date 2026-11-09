using FluentValidation;
using JoiabagurPV.Application.DTOs.Inventory;

namespace JoiabagurPV.Application.Validators;

/// <summary>
/// Validator for <see cref="StockTransferRequest"/>.
/// </summary>
public class StockTransferRequestValidator : AbstractValidator<StockTransferRequest>
{
    public StockTransferRequestValidator()
    {
        RuleFor(x => x.OriginPointOfSaleId)
            .NotEmpty()
            .WithMessage("El ID del punto de venta de origen es requerido.");

        RuleFor(x => x.DestinationPointOfSaleId)
            .NotEmpty()
            .WithMessage("El ID del punto de venta de destino es requerido.");

        RuleFor(x => x)
            .Must(x => x.OriginPointOfSaleId != x.DestinationPointOfSaleId)
            .WithMessage("El origen y el destino deben ser distintos");

        RuleFor(x => x.Lines)
            .NotNull()
            .WithMessage("Debe indicar al menos una línea de producto.");

        RuleFor(x => x.Lines)
            .Must(lines => lines.Select(l => l.ProductId).Distinct().Count() == lines.Count)
            .WithMessage("No puede haber productos duplicados en el traslado.")
            .When(x => x.Lines != null && x.Lines.Count > 0);

        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId)
                .NotEmpty()
                .WithMessage("El ID del producto es requerido.");

            line.RuleFor(l => l.Quantity)
                .GreaterThanOrEqualTo(0)
                .WithMessage("La cantidad no puede ser negativa.");
        });
    }
}
