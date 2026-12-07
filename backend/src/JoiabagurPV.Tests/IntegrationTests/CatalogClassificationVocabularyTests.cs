using System.Net.Http.Json;
using FluentAssertions;
using JoiabagurPV.Application.DTOs.Auth;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class CatalogClassificationVocabularyTests : IAsyncLifetime
{
    private const string VocabularyEndpoint = "/api/products/catalog-classification/vocabulary";

    private readonly ApiWebApplicationFactory _factory;

    public CatalogClassificationVocabularyTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        _factory.CreateClient().Dispose();
        await _factory.ResetDatabaseAsync();

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (!await context.JewelryPieceTypes.AnyAsync(pt => pt.Code == "anillo"))
        {
            context.JewelryPieceTypes.Add(new JewelryPieceType
            {
                Id = Guid.NewGuid(),
                Code = "anillo",
                DisplayName = "Anillo",
                SortOrder = 1,
            });
        }

        if (!await context.JewelryPieceTypes.AnyAsync(pt => pt.Code == "collar"))
        {
            context.JewelryPieceTypes.Add(new JewelryPieceType
            {
                Id = Guid.NewGuid(),
                Code = "collar",
                DisplayName = "Collar",
                SortOrder = 99,
            });
        }

        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetVocabulary_UsesEfQueryable_ReturnsSelectablePieceTypesOnly()
    {
        var admin = await AuthenticateAsync(_factory, "admin", "Admin123!");
        var response = await admin.GetAsync(VocabularyEndpoint);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        json.Should().Contain("anillo");
        json.Should().NotContain("\"collar\"");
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