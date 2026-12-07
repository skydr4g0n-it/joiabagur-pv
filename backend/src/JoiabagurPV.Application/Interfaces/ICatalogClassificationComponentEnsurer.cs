using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Application.Interfaces;

/// <summary>Ensures master components exist for classification terms.</summary>
public interface ICatalogClassificationComponentEnsurer
{
    Task<ComponentEnsureOutcome> EnsureLabelsAsync(
        IReadOnlyList<string> labels,
        ProductComponentKind kind,
        CancellationToken cancellationToken = default);

    Task<Guid?> EnsureOptionalLabelAsync(
        string? label,
        ProductComponentKind kind,
        CancellationToken cancellationToken = default);

    Task<ComponentEnsureOutcome> RewriteLegacyLabelsAsync(
        string labelsJson,
        ProductComponentKind kind,
        CancellationToken cancellationToken = default);
}

public sealed record ComponentEnsureOutcome(IReadOnlyList<Guid> Ids);