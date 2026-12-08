using System.Net;
using System.Net.Http.Json;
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

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class CatalogClassificationAcceptTests : IAsyncLifetime
{
    private const string ReviewsEndpoint = "/api/products/catalog-classification/reviews";
    private const string AcceptEndpoint = "/api/products/catalog-classification/reviews/accept";

    private readonly ApiWebApplicationFactory _factory;

    private Guid _anilloPieceTypeId;

    public CatalogClassificationAcceptTests(ApiWebApplicationFactory factory)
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
        if (anillo is not null)
        {
            _anilloPieceTypeId = anillo.Id;
        }
        else
        {
            _anilloPieceTypeId = Guid.NewGuid();
            context.JewelryPieceTypes.Add(new JewelryPieceType
            {
                Id = _anilloPieceTypeId,
                Code = "anillo",
                DisplayName = "Anillo",
                SortOrder = 1,
            });
            await context.SaveChangesAsync();
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Accept_KeptAssignment_PreservesOverrides()
    {
        var product = await SeedProductWithDraftAsync("ACCEPT-KEEP", withManualLabor: false);
        Guid plataId;
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            plataId = await EnsureComponentAsync(context, "Plata", ProductComponentKind.Material);
            context.ProductComponentAssignments.Add(new ProductComponentAssignment
            {
                ProductId = product.Id,
                ComponentId = plataId,
                Quantity = 3,
                CostPrice = 9m,
                SalePrice = 19m,
                DisplayOrder = 0,
            });
            await context.SaveChangesAsync();
        }

        var admin = await AuthenticateAsync("admin", "Admin123!");
        await ApproveAndAcceptAsync(admin, product.Id, _anilloPieceTypeId, [plataId]);

        using var verifyScope = _factory.Services.CreateScope();
        var assignment = await verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .ProductComponentAssignments
            .SingleAsync(a => a.ProductId == product.Id && a.ComponentId == plataId);

        assignment.Quantity.Should().Be(3);
        assignment.CostPrice.Should().Be(9m);
        assignment.SalePrice.Should().Be(19m);
    }

    [Fact]
    public async Task Accept_ClearedMaterial_DeletesAssignmentAndKeepsOtros()
    {
        var product = await SeedProductWithDraftAsync("ACCEPT-CLEAR", withManualLabor: true);
        Guid plataId;
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            plataId = await EnsureComponentAsync(context, "Plata", ProductComponentKind.Material);
            context.ProductComponentAssignments.Add(new ProductComponentAssignment
            {
                ProductId = product.Id,
                ComponentId = plataId,
                Quantity = 1,
                CostPrice = 1m,
                SalePrice = 2m,
                DisplayOrder = 1,
            });
            await context.SaveChangesAsync();
        }

        var admin = await AuthenticateAsync("admin", "Admin123!");
        await ApproveAsync(admin, product.Id, _anilloPieceTypeId, materialIds: []);
        var accept = await admin.PostAsJsonAsync(AcceptEndpoint, new AcceptCatalogClassificationRequest
        {
            ProductId = product.Id,
            MaterialIds = [],
            StoneIds = [],
        });
        accept.EnsureSuccessStatusCode();

        using var verifyScope = _factory.Services.CreateScope();
        var verifyContext = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var assignments = await verifyContext.ProductComponentAssignments
            .Include(a => a.Component)
            .Where(a => a.ProductId == product.Id)
            .ToListAsync();

        assignments.Should().ContainSingle(a => a.Component!.Kind == ProductComponentKind.Otros);
        assignments.Should().NotContain(a => a.ComponentId == plataId);
    }

    [Fact]
    public async Task Accept_UnknownId_Returns400()
    {
        var product = await SeedProductWithDraftAsync("ACCEPT-UNK", withManualLabor: false);
        var admin = await AuthenticateAsync("admin", "Admin123!");
        await ApproveAsync(admin, product.Id, _anilloPieceTypeId, []);

        var response = await admin.PostAsJsonAsync(AcceptEndpoint, new AcceptCatalogClassificationRequest
        {
            ProductId = product.Id,
            MaterialIds = [Guid.NewGuid()],
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Accept_ChainOnAnillo_ReturnsBadRequest()
    {
        var product = await SeedProductWithDraftAsync("ACCEPT-C", withManualLabor: false);
        Guid cadenaId;
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            cadenaId = await EnsureComponentAsync(context, "Cadena", ProductComponentKind.Cadena);
            var draft = await context.ProductCatalogClassifications.SingleAsync(d => d.ProductId == product.Id);
            draft.ReviewStatus = ProfileReviewStatus.Approved;
            draft.ChainComponentIdsJson = JsonSerializer.Serialize(new[] { cadenaId });
            await context.SaveChangesAsync();
        }

        var admin = await AuthenticateAsync("admin", "Admin123!");
        var response = await admin.PostAsJsonAsync(AcceptEndpoint, new AcceptCatalogClassificationRequest
        {
            ProductId = product.Id,
            ChainIds = [cadenaId],
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Accept_Pendientes_FirstArosIsDefault()
    {
        Guid pendientesId;
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var pendientes = await context.JewelryPieceTypes.FirstOrDefaultAsync(pt => pt.Code == "pendientes");
            if (pendientes is null)
            {
                pendientes = new JewelryPieceType
                {
                    Code = "pendientes",
                    DisplayName = "Pendientes",
                    SortOrder = 4,
                };
                context.JewelryPieceTypes.Add(pendientes);
                await context.SaveChangesAsync();
            }
            pendientesId = pendientes.Id;
        }

        var product = await SeedProductWithDraftAsync("ACCEPT-AROS", withManualLabor: false);
        Guid shortId;
        Guid longId;
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            shortId = await EnsureComponentAsync(context, "Aros cortos", ProductComponentKind.Aros);
            longId = await EnsureComponentAsync(context, "Aros largos", ProductComponentKind.Aros);
        }

        var admin = await AuthenticateAsync("admin", "Admin123!");
        await ApproveAsync(admin, product.Id, pendientesId, []);
        var accept = await admin.PostAsJsonAsync(AcceptEndpoint, new AcceptCatalogClassificationRequest
        {
            ProductId = product.Id,
            ArosIds = [shortId, longId],
        });
        accept.EnsureSuccessStatusCode();

        using var verifyScope = _factory.Services.CreateScope();
        var assignments = await verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .ProductComponentAssignments
            .Where(a => a.ProductId == product.Id)
            .ToListAsync();

        assignments.Single(a => a.ComponentId == shortId).IsDefault.Should().BeTrue();
        assignments.Single(a => a.ComponentId == longId).IsDefault.Should().BeFalse();
    }

    [Fact]
    public async Task Accept_ArosOnAnillo_ReturnsBadRequest()
    {
        var product = await SeedProductWithDraftAsync("ACCEPT-AROS-AN", withManualLabor: false);
        Guid arosId;
        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            arosId = await EnsureComponentAsync(context, "Aros anillo", ProductComponentKind.Aros);
            var draft = await context.ProductCatalogClassifications.SingleAsync(d => d.ProductId == product.Id);
            draft.ReviewStatus = ProfileReviewStatus.Approved;
            await context.SaveChangesAsync();
        }

        var admin = await AuthenticateAsync("admin", "Admin123!");
        var response = await admin.PostAsJsonAsync(AcceptEndpoint, new AcceptCatalogClassificationRequest
        {
            ProductId = product.Id,
            ArosIds = [arosId],
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task ApproveAndAcceptAsync(
        HttpClient admin,
        Guid productId,
        Guid pieceTypeId,
        IReadOnlyList<Guid> materialIds)
    {
        await ApproveAsync(admin, productId, pieceTypeId, materialIds);
        var accept = await admin.PostAsJsonAsync(AcceptEndpoint, new AcceptCatalogClassificationRequest
        {
            ProductId = productId,
            MaterialIds = [.. materialIds],
        });
        accept.EnsureSuccessStatusCode();
    }

    private async Task ApproveAsync(
        HttpClient admin,
        Guid productId,
        Guid pieceTypeId,
        IReadOnlyList<Guid> materialIds)
    {
        var approve = await admin.PostAsJsonAsync(ReviewsEndpoint, new RecordCatalogClassificationReviewRequest
        {
            ProductId = productId,
            Verdict = "approved",
            ReviewDurationMs = 2_000,
            JewelryPieceTypeId = pieceTypeId,
            MaterialIds = [.. materialIds],
        });
        approve.EnsureSuccessStatusCode();
    }

    private async Task<Product> SeedProductWithDraftAsync(string sku, bool withManualLabor)
    {
        using var motherScope = _factory.Services.CreateScope();
        using var mother = new TestDataMother(motherScope.ServiceProvider);

        var product = await mother.Product()
            .WithSku(sku)
            .WithName($"Product {sku}")
            .WithDescription("Descripción de prueba.")
            .CreateAsync();

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (withManualLabor)
        {
            var manualId = await EnsureComponentAsync(context, "Hora trabajo", ProductComponentKind.Otros);
            context.ProductComponentAssignments.Add(new ProductComponentAssignment
            {
                ProductId = product.Id,
                ComponentId = manualId,
                Quantity = 2,
                CostPrice = 12.5m,
                SalePrice = 25m,
                DisplayOrder = 0,
            });
        }

        context.ProductCatalogClassifications.Add(
            CatalogClassificationDraftFactory.Create(
                product.Id,
                Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"),
                ProfileReviewStatus.Pending,
                pieceTypeId: _anilloPieceTypeId));

        await context.SaveChangesAsync();
        return product;
    }

    private static async Task<Guid> EnsureComponentAsync(
        ApplicationDbContext context,
        string description,
        ProductComponentKind kind)
    {
        var existing = await context.ProductComponents
            .FirstOrDefaultAsync(c => c.Description.ToUpper() == description.ToUpper());
        if (existing is not null)
        {
            return existing.Id;
        }

        var created = new ProductComponent
        {
            Description = description,
            Kind = kind,
            IsActive = true,
        };
        context.ProductComponents.Add(created);
        await context.SaveChangesAsync();
        return created.Id;
    }

    private Task<HttpClient> AuthenticateAsync(string username, string password) =>
        AuthenticateAsync(_factory, username, password);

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