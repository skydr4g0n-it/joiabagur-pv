using JoiabagurPV.Application.Configuration;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Application.Services.CatalogClassification;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JoiabagurPV.Application.Extensions;

/// <summary>
/// Rule-based catalog classification (replaces LLM enrich for catalog).
/// </summary>
public static class CatalogClassificationServiceCollectionExtensions
{
    /// <summary>
    /// Registers vocabulary providers and classification analyze services.
    /// </summary>
    public static IServiceCollection AddCatalogClassification(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (configuration is not null)
        {
            services
                .AddOptions<CatalogClassificationOptions>()
                .Bind(configuration.GetSection(CatalogClassificationOptions.SectionName));
        }

        services.AddScoped<ICatalogVocabularySnapshotProvider, CatalogVocabularySnapshotProvider>();
        services.AddScoped<ICatalogVocabularyQueryService, CatalogVocabularyQueryService>();
        services.AddScoped<ICatalogClassificationComponentEnsurer, CatalogClassificationComponentEnsurer>();
        services.AddScoped<ICatalogClassificationService, CatalogClassificationService>();
        services.AddScoped<CatalogClassificationAcceptPublisher>();
        services.AddScoped<ICatalogClassificationReviewService, CatalogClassificationReviewService>();

        return services;
    }
}