using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace JoiabagurPV.Application.Extensions;

/// <summary>
/// Catalog AI profile enrichment and human review (slice B).
/// </summary>
public static class CatalogAiServiceCollectionExtensions
{
    /// <summary>
    /// Registers review policy, review service, and a disabled enrich placeholder until
    /// <see cref="AiGatewayServiceCollectionExtensions.AddAiGateway"/> replaces the enrich service.
    /// </summary>
    public static IServiceCollection AddCatalogAi(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IProfileReviewPolicy, ProfileReviewPolicy>();
        services.AddScoped<IProfileReviewService, ProfileReviewService>();
        services.AddScoped<IProductAiProfileService, DisabledProductAiProfileService>();

        return services;
    }
}