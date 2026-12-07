using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using JoiabagurPV.Application.DTOs.Auth;
using JoiabagurPV.Application.DTOs.CatalogClassification;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Infrastructure.Data;
using JoiabagurPV.Tests.TestHelpers;
using JoiabagurPV.Tests.TestHelpers.Mothers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class CatalogClassificationAnalyzeControllerTests : IAsyncLifetime
{
    private const string AnalyzeBatchEndpoint = "/api/products/catalog-classification/analyze-batch";
    private const string AnalyzeSingleEndpoint = "/api/products/catalog-classification/analyze";

    private readonly ApiWebApplicationFactory _factory;

    private Product _product = null!;

    public CatalogClassificationAnalyzeControllerTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        _factory.CreateClient().Dispose();
        await _factory.ResetDatabaseAsync();

        using var mother = new TestDataMother(_factory.Services);
        var pos = await mother.PointOfSale()
            .WithCode("ANALYZE-POS")
            .WithName("Analyze POS")
            .WithAddress("Test")
            .WithPhone("600111222")
            .CreateAsync();

        await mother.User()
            .WithUsername("classoperator")
            .AsOperator()
            .AssignedTo(pos.Id)
            .CreateAsync();

        _product = await mother.Product()
            .WithSku("ANALYZE-1")
            .WithName("Anillo plata de ley")
            .WithDescription("Anillo en plata 925 con amatista.")
            .CreateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task AnalyzeBatch_AsOperator_Returns403()
    {
        var operatorClient = await AuthenticateAsync("classoperator", "Test123!");
        var response = await operatorClient.PostAsJsonAsync(
            AnalyzeBatchEndpoint,
            new AnalyzeClassificationBatchRequest { ProductIds = [_product.Id] });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AnalyzeBatch_DoesNotInvokeAiGateway()
    {
        using var factory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services.AddScoped<IAiGatewayClient>(_ => new ExplodingGateway())));

        var admin = await AuthenticateAgainstAsync(factory, "admin", "Admin123!");
        var response = await admin.PostAsJsonAsync(
            AnalyzeBatchEndpoint,
            new AnalyzeClassificationBatchRequest { ProductIds = [_product.Id] });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await context.ProductCatalogClassifications.CountAsync())
            .Should().Be(1, "rule analyze must persist a draft without calling jpv-ai");
    }

    private sealed class ExplodingGateway : ThrowingAiGatewayClient
    {
        public override Task<JoiabagurPV.Application.DTOs.Ai.AiEnrichResponse> EnrichAsync(
            JoiabagurPV.Application.DTOs.Ai.AiEnrichRequest request,
            JoiabagurPV.Application.DTOs.Ai.AiCallScope scope,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("AI gateway must not be called for rule-based analyze.");
    }

    private static async Task<HttpClient> AuthenticateAgainstAsync(
        WebApplicationFactory<Program> factory, string username, string password)
    {
        var login = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Username = username, Password = password });
        login.EnsureSuccessStatusCode();

        var authenticated = factory.CreateClient();
        foreach (var cookie in login.Headers.GetValues("Set-Cookie"))
        {
            var parts = cookie.Split(';')[0].Split('=');
            if (parts.Length == 2)
            {
                authenticated.DefaultRequestHeaders.Add("Cookie", $"{parts[0]}={parts[1]}");
            }
        }

        return authenticated;
    }

    private Task<HttpClient> AuthenticateAsync(string username, string password) =>
        AuthenticateAgainstAsync(_factory, username, password);
}