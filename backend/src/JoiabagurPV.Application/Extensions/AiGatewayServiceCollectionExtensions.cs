using System.Net;
using JoiabagurPV.Application.Configuration;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.Timeout;

namespace JoiabagurPV.Application.Extensions;

/// <summary>
/// Registers the jpv-ai gateway for catalog enrichment (slice B).
/// </summary>
public static class AiGatewayServiceCollectionExtensions
{
    /// <summary>
    /// Adds the AI gateway client and validates its configuration during host start-up.
    /// </summary>
    public static IServiceCollection AddAiGateway(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var catalogEnabled = configuration.GetValue(
            $"{CatalogClassificationOptions.SectionName}:{nameof(CatalogClassificationOptions.Enabled)}",
            defaultValue: true);

        if (catalogEnabled)
        {
            return services;
        }

        var section = configuration.GetSection(AiGatewayOptions.SectionName);

        if (!section.GetValue(nameof(AiGatewayOptions.Enabled), false))
        {
            return services;
        }

        services
            .AddOptions<AiGatewayOptions>()
            .Bind(section)
            .Validate(
                o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out var uri)
                     && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps),
                $"{AiGatewayOptions.SectionName}:BaseUrl must be an absolute http or https URI (for example http://localhost:8001).")
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.JwtSecret),
                $"{AiGatewayOptions.SectionName}:JwtSecret is not configured. It must match the JWT_SECRET of the jpv-ai service literally.")
            .Validate(
                o => o.JwtSecret.Length >= AiGatewayOptions.MinimumSecretLength,
                $"{AiGatewayOptions.SectionName}:JwtSecret is too short for HS256; at least {AiGatewayOptions.MinimumSecretLength} characters are required.")
            .Validate(
                o => o.TokenTtlSeconds > 0 && o.EnrichTimeoutMs > 0,
                $"{AiGatewayOptions.SectionName} time-to-live and enrichment time budget must be positive.")
            .ValidateOnStart();

        var options = section.Get<AiGatewayOptions>() ?? new AiGatewayOptions();

        services.TryAddTimeProvider();
        services.AddScoped<IAiServiceTokenFactory, AiServiceTokenFactory>();
        services.AddScoped<IAiGatewayClient, AiGatewayClient>();
        services.AddScoped<IProductAiProfileService, ProductAiProfileService>();

        services
            .AddHttpClient(AiGatewayClient.EnrichClientName, client =>
            {
                client.BaseAddress = new Uri(options.BaseUrl);
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
            .AddResilienceHandler("ai-enrich-pipeline", builder =>
            {
                builder.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    FailureRatio = options.BreakerFailureRatio,
                    MinimumThroughput = options.BreakerMinimumThroughput,
                    SamplingDuration = TimeSpan.FromSeconds(options.BreakerSamplingDurationSeconds),
                    BreakDuration = TimeSpan.FromSeconds(options.BreakerBreakDurationSeconds),
                    ShouldHandle = args => ValueTask.FromResult(IsRetryable(args.Outcome))
                });

                builder.AddTimeout(TimeSpan.FromMilliseconds(options.EnrichTimeoutMs));
            });

        return services;
    }

    private static bool IsRetryable(Outcome<HttpResponseMessage> outcome)
    {
        if (outcome.Exception is HttpRequestException or TimeoutRejectedException)
        {
            return true;
        }

        var status = outcome.Result?.StatusCode;
        if (status is null)
        {
            return false;
        }

        if (status == HttpStatusCode.RequestTimeout)
        {
            return true;
        }

        return (int)status >= 500 && status != HttpStatusCode.NotImplemented;
    }

    private static IServiceCollection TryAddTimeProvider(this IServiceCollection services)
    {
        if (services.All(d => d.ServiceType != typeof(TimeProvider)))
        {
            services.AddSingleton(TimeProvider.System);
        }

        return services;
    }
}