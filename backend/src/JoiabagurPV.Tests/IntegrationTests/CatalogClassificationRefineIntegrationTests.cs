using System.Text.Json;
using FluentAssertions;
using JoiabagurPV.Application.DTOs.Auth;
using JoiabagurPV.Application.DTOs.CatalogClassification;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Infrastructure.Data;
using JoiabagurPV.Tests.TestHelpers;
using JoiabagurPV.Tests.TestHelpers.Mothers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class CatalogClassificationRefineIntegrationTests : IAsyncLifetime
{
    private const string QueueEndpoint = "/api/products/catalog-classification/review-queue";

    private readonly ApiWebApplicationFactory _factory;

    public CatalogClassificationRefineIntegrationTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        _factory.CreateClient().Dispose();
        await _factory.ResetDatabaseAsync();

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var anillo = await context.JewelryPieceTypes.FirstOrDefaultAsync(pt => pt.Code == "anillo");
        if (anillo is null)
        {
            context.JewelryPieceTypes.Add(new JewelryPieceType
            {
                Id = Guid.NewGuid(),
                Code = "anillo",
                DisplayName = "Anillo",
                SortOrder = 1,
            });
            await context.SaveChangesAsync();
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetQueue_LegacyLabels_RewritesIds()
    {
        using var motherScope = _factory.Services.CreateScope();
        using var mother = new TestDataMother(motherScope.ServiceProvider);
        var product = await mother.Product()
            .WithSku("LEGACY-1")
            .WithName("Anillo plata")
            .CreateAsync();

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var pieceTypeId = await context.JewelryPieceTypes
                .Where(p => p.Code == "anillo")
                .Select(p => p.Id)
                .FirstAsync();

            context.ProductComponents.Add(new ProductComponent
            {
                Description = "Plata",
                Kind = ProductComponentKind.Material,
                IsActive = true,
            });
            await context.SaveChangesAsync();

            context.ProductCatalogClassifications.Add(
                CatalogClassificationDraftFactory.Create(
                    product.Id,
                    new string('d', 64),
                    ProfileReviewStatus.Pending,
                    materialsJson: """["Plata"]""",
                    pieceTypeId: pieceTypeId));

            await context.SaveChangesAsync();
        }

        var admin = await AuthenticateAsync(_factory, "admin", "Admin123!");
        var response = await admin.GetAsync(QueueEndpoint);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<CatalogClassificationQueueDto>();
        var item = body!.Items.Should().ContainSingle().Which;
        item.MaterialTags.Should().ContainSingle();
        item.MaterialTags[0].Description.Should().Be("Plata");

        using var verifyScope = _factory.Services.CreateScope();
        var stored = await verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .ProductCatalogClassifications
            .SingleAsync(d => d.ProductId == product.Id);

        JsonSerializer.Deserialize<List<Guid>>(stored.MaterialsJson).Should().ContainSingle();
    }

    private static async Task<HttpClient> AuthenticateAsync(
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
}