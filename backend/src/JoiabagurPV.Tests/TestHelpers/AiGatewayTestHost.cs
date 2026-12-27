using JoiabagurPV.Application.Configuration;
using JoiabagurPV.Application.Extensions;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

namespace JoiabagurPV.Tests.TestHelpers;

/// <summary>
/// Builds the AI gateway as the API registers it, with outbound HTTP replaced by fakes.
/// </summary>
public static class AiGatewayTestHost
{
    public const string Secret = "test-jwt-secret-0123456789abcdefghij";

    public static ServiceProvider Build(
        FakeHttpMessageHandler handler,
        int enrichTimeoutMs = 120_000,
        int breakerMinimumThroughput = 2,
        double breakerFailureRatio = 0.1,
        int breakerSamplingDurationSeconds = 10,
        int breakerBreakDurationSeconds = 30,
        string? traceId = null,
        FakeHttpMessageHandler? enrichHandler = null,
        TimeProvider? timeProvider = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{CatalogClassificationOptions.SectionName}:Enabled"] = "false",
                ["AiGateway:Enabled"] = "true",
                ["AiGateway:BaseUrl"] = "http://localhost:8001",
                ["AiGateway:JwtSecret"] = Secret,
                ["AiGateway:TokenTtlSeconds"] = "300",
                ["AiGateway:BreakerMinimumThroughput"] = breakerMinimumThroughput.ToString(),
                ["AiGateway:BreakerFailureRatio"] = breakerFailureRatio.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["AiGateway:BreakerSamplingDurationSeconds"] = breakerSamplingDurationSeconds.ToString(),
                ["AiGateway:BreakerBreakDurationSeconds"] = breakerBreakDurationSeconds.ToString(),
                ["AiGateway:EnrichTimeoutMs"] = enrichTimeoutMs.ToString()
            })
            .Build();

        var services = new ServiceCollection();

        if (timeProvider is not null)
        {
            services.AddSingleton(timeProvider);
        }

        services.AddLogging();
        services.AddSingleton<ITraceContextAccessor>(new StubTraceContextAccessor(traceId ?? "trace-test-0001"));
        services.AddAiGateway(configuration);

        services.Configure<HttpClientFactoryOptions>(
            AiGatewayClient.EnrichClientName,
            options => options.HttpMessageHandlerBuilderActions.Add(
                b => b.PrimaryHandler = enrichHandler ?? handler));

        return services.BuildServiceProvider();
    }

    public static IAiGatewayClient Client(this ServiceProvider provider) =>
        provider.GetRequiredService<IAiGatewayClient>();

    private sealed class StubTraceContextAccessor : ITraceContextAccessor
    {
        public StubTraceContextAccessor(string traceId) => CurrentTraceId = traceId;

        public string CurrentTraceId { get; }
    }
}