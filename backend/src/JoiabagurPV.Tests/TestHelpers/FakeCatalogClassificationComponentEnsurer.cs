using System.Text.Json;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Application.Services.CatalogClassification;
using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Tests.TestHelpers;

/// <summary>Deterministic in-memory component resolution for analyze unit tests.</summary>
public sealed class FakeCatalogClassificationComponentEnsurer : ICatalogClassificationComponentEnsurer
{
    private readonly Dictionary<(ProductComponentKind Kind, string Label), Guid> _ids = new();
    private readonly HashSet<(string Label, ProductComponentKind Kind)> _conflicts = new();

    public void SetKindConflict(string label, ProductComponentKind existingKind)
    {
        _conflicts.Add((label, existingKind));
    }

    public Task<ComponentEnsureOutcome> EnsureLabelsAsync(
        IReadOnlyList<string> labels,
        ProductComponentKind kind,
        CancellationToken cancellationToken = default)
    {
        var ids = new List<Guid>(labels.Count);
        foreach (var label in labels)
        {
            ids.Add(EnsureOne(label, kind));
        }

        return Task.FromResult(new ComponentEnsureOutcome(ids));
    }

    public Task<Guid?> EnsureOptionalLabelAsync(
        string? label,
        ProductComponentKind kind,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            return Task.FromResult<Guid?>(null);
        }

        return Task.FromResult<Guid?>(EnsureOne(label, kind));
    }

    public Task<ComponentEnsureOutcome> RewriteLegacyLabelsAsync(
        string labelsJson,
        ProductComponentKind kind,
        CancellationToken cancellationToken = default)
    {
        var legacy = JsonSerializer.Deserialize<List<string>>(labelsJson) ?? [];
        return EnsureLabelsAsync(legacy, kind, cancellationToken);
    }

    private Guid EnsureOne(string label, ProductComponentKind kind)
    {
        foreach (var conflict in _conflicts)
        {
            if (string.Equals(conflict.Label, label, StringComparison.OrdinalIgnoreCase)
                && conflict.Kind != kind)
            {
                throw new CatalogClassificationComponentEnsurer.EnsureFailedException(
                    $"Ya existe un componente «{label}» con otro tipo.");
            }
        }

        var key = (kind, label);
        if (_ids.TryGetValue(key, out var existing))
        {
            return existing;
        }

        var id = Guid.NewGuid();
        _ids[key] = id;
        return id;
    }

    public Guid IdFor(string label, ProductComponentKind kind) => _ids[(kind, label)];
}