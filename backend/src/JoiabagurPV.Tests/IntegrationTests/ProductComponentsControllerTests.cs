using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using JoiabagurPV.Application.DTOs.Components;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Tests.TestHelpers;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class ProductComponentsControllerTests : IAsyncLifetime
{
    private readonly ApiWebApplicationFactory _factory;
    private HttpClient? _adminClient;

    public ProductComponentsControllerTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        _adminClient = await IntegrationTestAuth.CreateAuthenticatedClientAsync(_factory, "admin", "Admin123!");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CreateComponent_PersistsKind_OnGet()
    {
        var createRequest = new CreateComponentRequest
        {
            Description = "Amatista prueba",
            Kind = ProductComponentKind.Piedra,
        };

        var createResponse = await _adminClient!.PostAsJsonAsync("/api/product-components", createRequest);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await createResponse.Content.ReadFromJsonAsync<ComponentResponseDto>();
        created!.Kind.Should().Be(ProductComponentKind.Piedra);

        var getResponse = await _adminClient.GetAsync($"/api/product-components/{created.Id}");
        getResponse.EnsureSuccessStatusCode();

        var fetched = await getResponse.Content.ReadFromJsonAsync<ComponentResponseDto>();
        fetched!.Kind.Should().Be(ProductComponentKind.Piedra);
    }

    [Fact]
    public async Task UpdateComponent_PersistsKind()
    {
        var createResponse = await _adminClient!.PostAsJsonAsync(
            "/api/product-components",
            new CreateComponentRequest { Description = "Cadena prueba", Kind = ProductComponentKind.Material });
        createResponse.EnsureSuccessStatusCode();
        var created = await createResponse.Content.ReadFromJsonAsync<ComponentResponseDto>();

        var updateResponse = await _adminClient.PutAsJsonAsync(
            $"/api/product-components/{created!.Id}",
            new UpdateComponentRequest
            {
                Description = "Cadena prueba",
                IsActive = true,
                Kind = ProductComponentKind.Cadena,
            });

        updateResponse.EnsureSuccessStatusCode();
        var updated = await updateResponse.Content.ReadFromJsonAsync<ComponentResponseDto>();
        updated!.Kind.Should().Be(ProductComponentKind.Cadena);
    }
}