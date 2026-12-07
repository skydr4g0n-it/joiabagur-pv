using System.Net;
using System.Net.Http.Json;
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
using System.Text.Json;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class CatalogClassificationReviewControllerTests : IAsyncLifetime
{
    private const string QueueEndpoint = "/api/products/catalog-classification/review-queue";
    private const string ReviewsEndpoint = "/api/products/catalog-classification/reviews";
    private const string RejectedEndpoint = "/api/products/catalog-classification/reviews/rejected";
    private const string RestoreEndpoint = "/api/products/catalog-classification/reviews/restore";

    private readonly ApiWebApplicationFactory _factory;

    private Product _product = null!;
    private Guid _anilloPieceTypeId;
    private Guid _plataId;
    private Guid _banoId;
    private Guid _amatistaId;

    public CatalogClassificationReviewControllerTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public async Task InitializeAsync()
    {
        _factory.CreateClient().Dispose();
        await _factory.ResetDatabaseAsync();

        using var mother = new TestDataMother(_factory.Services);

        var pos = await mother.PointOfSale()
            .WithCode("CLASS-POS")
            .WithName("Classification Review POS")
            .WithAddress("Test Address")
            .WithPhone("600123456")
            .CreateAsync();

        _product = await mother.Product()
            .WithSku("CLASS-1")
            .WithName("Anillo plata con amatista")
            .WithDescription("Anillo en plata de ley.")
            .CreateAsync();

        await mother.User()
            .WithUsername("classoperator")
            .AsOperator()
            .AssignedTo(pos.Id)
            .CreateAsync();

        using (var scope = _factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var anillo = await context.JewelryPieceTypes
                .FirstOrDefaultAsync(pt => pt.Code == "anillo");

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

            _plataId = await EnsureComponentAsync(context, "Plata", ProductComponentKind.Material);
            _banoId = await EnsureComponentAsync(context, "Baño de oro", ProductComponentKind.Material);
            _amatistaId = await EnsureComponentAsync(context, "Amatista", ProductComponentKind.Piedra);
        }

        await SeedDraftAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public static TheoryData<string, string> EveryRoute() => new()
    {
        { HttpMethod.Get.Method, QueueEndpoint },
        { HttpMethod.Post.Method, ReviewsEndpoint },
        { HttpMethod.Get.Method, RejectedEndpoint },
        { HttpMethod.Post.Method, RestoreEndpoint },
    };

    [Theory]
    [MemberData(nameof(EveryRoute))]
    public async Task ClassificationReview_OperatorRole_Returns403(string method, string endpoint)
    {
        var operatorClient = await AuthenticateAsync("classoperator", "Test123!");
        var response = await SendAsync(operatorClient, method, endpoint, _product.Id);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await AssertDraftUntouchedAsync();
    }

    [Theory]
    [MemberData(nameof(EveryRoute))]
    public async Task ClassificationReview_Unauthenticated_Returns401(string method, string endpoint)
    {
        var response = await SendAsync(_factory.CreateClient(), method, endpoint, _product.Id);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ClassificationReview_Queue_ReturnsPendingDraftForAdministrator()
    {
        var admin = await AuthenticateAsync("admin", "Admin123!");

        var response = await admin.GetAsync(QueueEndpoint);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<CatalogClassificationQueueDto>();
        body!.Items.Should().ContainSingle().Which.Sku.Should().Be("CLASS-1");
        body.Items[0].MaterialTags.Should().NotBeEmpty();
    }

    [Fact]
    public async Task ClassificationReview_QueuePageSizeAboveFifty_IsRejected()
    {
        var admin = await AuthenticateAsync("admin", "Admin123!");
        var response = await admin.GetAsync($"{QueueEndpoint}?pageSize=500");
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ClassificationReview_IndividualWithoutDuration_IsRejectedByTheRoute()
    {
        var admin = await AuthenticateAsync("admin", "Admin123!");

        var response = await admin.PostAsJsonAsync(ReviewsEndpoint, new RecordCatalogClassificationReviewRequest
        {
            ProductId = _product.Id,
            Verdict = "approved",
            ReviewDurationMs = null,
            MaterialIds = [_plataId],
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await AssertDraftUntouchedAsync();
    }

    [Fact]
    public async Task ClassificationReview_Individual_StampsReviewerServerSide()
    {
        var admin = await AuthenticateAsync("admin", "Admin123!");
        var snapshotBefore = await ReadProposedSnapshotAsync();

        var response = await admin.PostAsJsonAsync(ReviewsEndpoint, new RecordCatalogClassificationReviewRequest
        {
            ProductId = _product.Id,
            Verdict = "approved",
            ReviewDurationMs = 18_000,
            JewelryPieceTypeId = _anilloPieceTypeId,
            MaterialIds = [_plataId, _banoId],
            StoneIds = [_amatistaId],
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stored = await context.ProductCatalogClassifications
            .AsNoTracking()
            .SingleAsync(draft => draft.ProductId == _product.Id);

        stored.ReviewedByUserId.Should().NotBeNull();
        stored.ReviewDurationMs.Should().Be(18_000);
        stored.ReviewOrigin.Should().Be(ProfileReviewOrigin.Human);
        JsonSerializer.Deserialize<List<Guid>>(stored.MaterialsJson).Should().Contain(_banoId);
        stored.ProposedSnapshotJson.Should().Be(snapshotBefore);
    }

    private async Task SeedDraftAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        context.ProductCatalogClassifications.Add(
            CatalogClassificationDraftFactory.Create(
                _product.Id,
                new string('a', 64),
                ProfileReviewStatus.Pending,
                materialsJson: JsonSerializer.Serialize(new[] { _plataId }),
                stonesJson: JsonSerializer.Serialize(new[] { _amatistaId }),
                proposedSnapshot: """{"materials":["Plata"],"stones":["Amatista"]}""",
                pieceTypeId: _anilloPieceTypeId));

        await context.SaveChangesAsync();
    }

    private async Task<string> ReadProposedSnapshotAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stored = await context.ProductCatalogClassifications
            .AsNoTracking()
            .SingleAsync(draft => draft.ProductId == _product.Id);
        return stored.ProposedSnapshotJson;
    }

    private async Task AssertDraftUntouchedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stored = await context.ProductCatalogClassifications
            .AsNoTracking()
            .SingleAsync(draft => draft.ProductId == _product.Id);

        stored.ReviewOrigin.Should().Be(ProfileReviewOrigin.AutoBulk);
        stored.ReviewedByUserId.Should().BeNull();
        stored.ReviewDurationMs.Should().BeNull();
    }

    private static async Task<Guid> EnsureComponentAsync(
        ApplicationDbContext context,
        string description,
        ProductComponentKind kind)
    {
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

    private Task<HttpResponseMessage> SendAsync(
        HttpClient client, string method, string endpoint, Guid productId) =>
        method == HttpMethod.Get.Method
            ? client.GetAsync(endpoint)
            : client.PostAsJsonAsync(endpoint, BodyFor(endpoint, productId));

    private object BodyFor(string endpoint, Guid productId) => endpoint switch
    {
        RestoreEndpoint => new RestoreRejectedCatalogClassificationRequest { ProductId = productId },
        _ => new RecordCatalogClassificationReviewRequest
        {
            ProductId = productId,
            Verdict = "approved",
            ReviewDurationMs = 1_000,
            MaterialIds = [_plataId],
        },
    };

    private Task<HttpClient> AuthenticateAsync(string username, string password) =>
        AuthenticateAgainstAsync(_factory, username, password);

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
}