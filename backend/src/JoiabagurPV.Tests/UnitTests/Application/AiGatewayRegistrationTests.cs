using FluentAssertions;
using JoiabagurPV.Application.Configuration;
using JoiabagurPV.Application.Extensions;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace JoiabagurPV.Tests.UnitTests.Application;

/// <summary>
/// Start-up validation removes misconfiguration before the first enrich-batch call.
/// </summary>
public class AiGatewayRegistrationTests
{
    private const string ValidSecret = "test-jwt-secret-0123456789abcdefghij";

    private static ServiceProvider BuildProvider(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ITraceContextAccessor>(new FixedTraceContextAccessor());
        services.AddAiGateway(configuration);

        return services.BuildServiceProvider();
    }

    private static Action ValidateStartup(ServiceProvider provider) =>
        () => provider.GetRequiredService<IStartupValidator>().Validate();

    private static Dictionary<string, string?> EnabledGateway(params (string Key, string? Value)[] extra)
    {
        var settings = new Dictionary<string, string?> { ["AiGateway:Enabled"] = "true" };
        foreach (var (key, value) in extra)
        {
            settings[key] = value;
        }

        return settings;
    }

    /// <summary>
    /// Legacy LLM enrich is only registered when rule-based catalog classification is disabled.
    /// </summary>
    private static Dictionary<string, string?> LegacyEnabledGateway(params (string Key, string? Value)[] extra)
    {
        var settings = EnabledGateway(extra);
        settings[$"{CatalogClassificationOptions.SectionName}:Enabled"] = "false";
        return settings;
    }

    [Fact]
    public void AddAiGateway_WhenSecretMissing_FailsOnStart()
    {
        using var provider = BuildProvider(LegacyEnabledGateway(
            ("AiGateway:BaseUrl", "http://localhost:8001")));

        ValidateStartup(provider).Should().Throw<OptionsValidationException>()
            .WithMessage("*JwtSecret*");
    }

    [Fact]
    public void AddAiGateway_WhenSecretTooShortForHs256_FailsOnStart()
    {
        using var provider = BuildProvider(LegacyEnabledGateway(
            ("AiGateway:BaseUrl", "http://localhost:8001"),
            ("AiGateway:JwtSecret", "short")));

        ValidateStartup(provider).Should().Throw<OptionsValidationException>()
            .WithMessage("*JwtSecret*");
    }

    [Fact]
    public void AddAiGateway_WhenBaseUrlIsNotAbsolute_FailsOnStart()
    {
        using var provider = BuildProvider(LegacyEnabledGateway(
            ("AiGateway:BaseUrl", "localhost:8001"),
            ("AiGateway:JwtSecret", ValidSecret)));

        ValidateStartup(provider).Should().Throw<OptionsValidationException>()
            .WithMessage("*BaseUrl*");
    }

    [Fact]
    public void AddAiGateway_WithValidConfiguration_ResolvesTheClient()
    {
        using var provider = BuildProvider(LegacyEnabledGateway(
            ("AiGateway:BaseUrl", "http://localhost:8001"),
            ("AiGateway:JwtSecret", ValidSecret)));

        ValidateStartup(provider).Should().NotThrow();
        provider.GetRequiredService<IAiGatewayClient>().Should().NotBeNull();
        provider.GetRequiredService<IAiServiceTokenFactory>().Should().NotBeNull();
    }

    [Fact]
    public void AddAiGateway_WhenDisabled_RegistersNothingAndDoesNotValidate()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["AiGateway:Enabled"] = "false"
        });

        provider.GetService<IStartupValidator>().Should().BeNull();
        provider.GetService<IAiGatewayClient>().Should().BeNull();
    }

    [Fact]
    public void AddAiGateway_RegistersTheEnrichmentClientWithItsOwnConfiguredBudget()
    {
        using var provider = BuildProvider(LegacyEnabledGateway(
            ("AiGateway:BaseUrl", "http://localhost:8001"),
            ("AiGateway:JwtSecret", ValidSecret),
            ("AiGateway:EnrichTimeoutMs", "45000")));

        ValidateStartup(provider).Should().NotThrow();

        provider.GetRequiredService<IHttpClientFactory>()
            .CreateClient(AiGatewayClient.EnrichClientName)
            .Should().NotBeNull();

        provider.GetRequiredService<IOptions<AiGatewayOptions>>().Value.EnrichTimeoutMs
            .Should().Be(45_000);
    }

    [Fact]
    public void AddAiGateway_WhenEnrichBudgetIsNotPositive_FailsOnStart()
    {
        using var provider = BuildProvider(LegacyEnabledGateway(
            ("AiGateway:BaseUrl", "http://localhost:8001"),
            ("AiGateway:JwtSecret", ValidSecret),
            ("AiGateway:EnrichTimeoutMs", "0")));

        ValidateStartup(provider).Should().Throw<OptionsValidationException>()
            .WithMessage("*enrichment time budget*");
    }

    [Fact]
    public void AddAiGateway_WhenCatalogClassificationEnabled_DoesNotRegisterLegacyClient()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            [$"{CatalogClassificationOptions.SectionName}:Enabled"] = "true",
            ["AiGateway:Enabled"] = "true",
            ["AiGateway:BaseUrl"] = "http://localhost:8001",
            ["AiGateway:JwtSecret"] = ValidSecret,
        });

        provider.GetService<IStartupValidator>().Should().BeNull();
        provider.GetService<IAiGatewayClient>().Should().BeNull();
    }

    private sealed class FixedTraceContextAccessor : ITraceContextAccessor
    {
        public string CurrentTraceId => "trace-registration-test";
    }
}

/// <summary>
/// Start-up validation of the review thresholds.
/// </summary>
public class ProfileReviewRegistrationTests
{
    private static ServiceProvider BuildProvider(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection();
        services.AddProfileReview(configuration);

        return services.BuildServiceProvider();
    }

    private static Action ValidateStartup(ServiceProvider provider) =>
        () => provider.GetRequiredService<IStartupValidator>().Validate();

    [Theory]
    [InlineData("1.5")]
    [InlineData("-0.1")]
    public void AddProfileReview_WhenTagThresholdIsOutOfRange_FailsOnStart(string value)
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ProfileReview:TagAutoApproveThreshold"] = value
        });

        ValidateStartup(provider).Should().Throw<OptionsValidationException>()
            .WithMessage("*TagAutoApproveThreshold*");
    }

    [Fact]
    public void AddProfileReview_WhenMinimumConfidenceIsOutOfRange_FailsOnStart()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ProfileReview:MinimumFieldConfidence"] = "2"
        });

        ValidateStartup(provider).Should().Throw<OptionsValidationException>()
            .WithMessage("*MinimumFieldConfidence*");
    }

    [Fact]
    public void AddProfileReview_WithNoConfiguration_UsesTheDocumentedDefaults()
    {
        using var provider = BuildProvider([]);

        ValidateStartup(provider).Should().NotThrow();

        var options = provider.GetRequiredService<IOptions<ProfileReviewOptions>>().Value;
        options.TagAutoApproveThreshold.Should().Be(0.80);
        options.MinimumFieldConfidence.Should().Be(0.50);
    }

    [Fact]
    public void AddProfileReview_ReadsTheThresholdFromConfiguration()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ProfileReview:TagAutoApproveThreshold"] = "0.65"
        });

        provider.GetRequiredService<IOptions<ProfileReviewOptions>>().Value
            .TagAutoApproveThreshold.Should().Be(0.65);
    }
}