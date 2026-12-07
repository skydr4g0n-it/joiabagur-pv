using System.Text.Json;

namespace JoiabagurPV.Application.Services.CatalogClassification;

/// <summary>Serialize and parse component-id JSON arrays on classification drafts.</summary>
internal static class CatalogClassificationDraftIds
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static string EmptyJson => "[]";

    public static string Serialize(IReadOnlyList<Guid> ids) =>
        JsonSerializer.Serialize(ids, JsonOptions);

    public static List<Guid> Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            var asGuids = JsonSerializer.Deserialize<List<Guid>>(json, JsonOptions);
            if (asGuids is not null && asGuids.Count > 0)
            {
                return asGuids;
            }
        }
        catch (JsonException)
        {
            // Legacy label arrays fall through.
        }

        var legacy = JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? [];
        return legacy.Where(LooksLikeGuid).Select(Guid.Parse).ToList();
    }

    public static bool ContainsLegacyLabels(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json == EmptyJson)
        {
            return false;
        }

        try
        {
            var asGuids = JsonSerializer.Deserialize<List<Guid>>(json, JsonOptions);
            if (asGuids is not null && asGuids.Count > 0)
            {
                return false;
            }
        }
        catch (JsonException)
        {
            // continue
        }

        var legacy = JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? [];
        return legacy.Exists(label => !LooksLikeGuid(label));
    }

    private static bool LooksLikeGuid(string value) =>
        Guid.TryParse(value, out _);
}