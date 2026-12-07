using JoiabagurPV.Application.DTOs.CatalogClassification;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;

namespace JoiabagurPV.Application.Services.CatalogClassification;

internal static class CatalogClassificationReviewTagBuilder
{
    public static List<CatalogClassificationComponentTagDto> BuildTags(
        ProductComponentKind kind,
        IReadOnlyList<Guid> suggestedIds,
        IReadOnlyList<ProductComponentAssignment> assignments,
        IReadOnlyDictionary<Guid, ProductComponent> masters)
    {
        var assignedIds = assignments
            .Where(a => a.Component?.Kind == kind)
            .Select(a => a.ComponentId)
            .ToHashSet();

        var orderedIds = new List<Guid>();
        var seen = new HashSet<Guid>();
        foreach (var id in suggestedIds.Concat(assignedIds))
        {
            if (seen.Add(id))
            {
                orderedIds.Add(id);
            }
        }

        var tags = new List<CatalogClassificationComponentTagDto>(orderedIds.Count);
        foreach (var id in orderedIds)
        {
            if (!masters.TryGetValue(id, out var master))
            {
                continue;
            }

            tags.Add(new CatalogClassificationComponentTagDto
            {
                Id = id,
                Description = master.Description,
                Origin = assignedIds.Contains(id) ? "assigned" : "suggested",
            });
        }

        return tags;
    }
}