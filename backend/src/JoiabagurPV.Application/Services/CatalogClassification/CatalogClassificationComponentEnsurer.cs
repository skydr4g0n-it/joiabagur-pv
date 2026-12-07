using System.Text.Json;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>Creates or reactivates master components for rule-classification terms.</summary>
public sealed class CatalogClassificationComponentEnsurer : ICatalogClassificationComponentEnsurer
{
    private readonly IProductComponentRepository _components;

    public CatalogClassificationComponentEnsurer(IProductComponentRepository components)
    {
        _components = components;
    }

    public sealed class EnsureFailedException(string message) : Exception(message);

    public async Task<ComponentEnsureOutcome> EnsureLabelsAsync(
        IReadOnlyList<string> labels,
        ProductComponentKind kind,
        CancellationToken cancellationToken = default)
    {
        var ids = new List<Guid>(labels.Count);
        foreach (var label in labels)
        {
            ids.Add(await EnsureLabelAsync(label, kind, cancellationToken));
        }

        return new ComponentEnsureOutcome(ids);
    }

    public async Task<Guid?> EnsureOptionalLabelAsync(
        string? label,
        ProductComponentKind kind,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            return null;
        }

        return await EnsureLabelAsync(label, kind, cancellationToken);
    }

    public async Task<Guid> EnsureLabelAsync(
        string label,
        ProductComponentKind kind,
        CancellationToken cancellationToken = default)
    {
        var description = label.Trim();
        if (description.Length > 35)
        {
            throw new EnsureFailedException(
                $"La descripción «{description}» supera el máximo de 35 caracteres.");
        }

        var existing = await _components.FindByDescriptionAsync(description, cancellationToken);
        if (existing is not null)
        {
            if (existing.Kind != kind)
            {
                throw new EnsureFailedException(
                    $"Ya existe un componente «{description}» con otro tipo.");
            }

            if (!existing.IsActive)
            {
                existing.IsActive = true;
                await _components.UpdateAsync(existing);
            }

            return existing.Id;
        }

        var created = new ProductComponent
        {
            Description = description,
            Kind = kind,
            IsActive = true,
            CostPrice = null,
            SalePrice = null,
        };

        await _components.AddAsync(created);
        return created.Id;
    }

    public async Task<ComponentEnsureOutcome> RewriteLegacyLabelsAsync(
        string labelsJson,
        ProductComponentKind kind,
        CancellationToken cancellationToken = default)
    {
        if (!CatalogClassificationDraftIds.ContainsLegacyLabels(labelsJson))
        {
            return new ComponentEnsureOutcome(CatalogClassificationDraftIds.Deserialize(labelsJson));
        }

        var labels = JsonSerializer.Deserialize<List<string>>(labelsJson)
            ?? [];

        return await EnsureLabelsAsync(labels, kind, cancellationToken);
    }
}