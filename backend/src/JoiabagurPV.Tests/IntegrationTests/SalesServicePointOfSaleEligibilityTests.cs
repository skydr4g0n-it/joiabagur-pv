using FluentAssertions;
using JoiabagurPV.Application.DTOs.GiftCards;
using JoiabagurPV.Application.DTOs.Sales;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Application.Services;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Tests.TestHelpers.Mothers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class SalesServicePointOfSaleEligibilityTests : IAsyncLifetime
{
    private readonly ApiWebApplicationFactory _factory;
    private Product _product = null!;
    private PaymentMethod _cash = null!;
    private User _operator = null!;
    private Guid _adminId;

    public SalesServicePointOfSaleEligibilityTests(ApiWebApplicationFactory factory) => _factory = factory;

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        using var mother = new TestDataMother(_factory.Services);
        _cash = await mother.Context.PaymentMethods.FirstAsync(pm => pm.Code == "CASH");
        _product = await mother.Product()
            .WithSku("ELIG-SKU")
            .WithName("Eligibility Product")
            .WithPrice(25m)
            .CreateAsync();
        _operator = await mother.User().WithUsername("eligop").AsOperator().CreateAsync();
        _adminId = await mother.Context.Users.Where(u => u.Username == "admin").Select(u => u.Id).FirstAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CreateSale_AdminInactivePos_ReturnsBadRequest()
    {
        var pos = await CreatePosAsync(inactive: true, allowAdminSale: true);
        await AssignOperatorAsync(pos.Id);
        await SeedInventoryAsync(pos.Id);

        var result = await CreateSaleAsync(pos.Id, _adminId, isAdmin: true);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(PointOfSaleSaleEligibility.InactiveMessage);
    }

    [Fact]
    public async Task CreateSale_AdminAllowAdminSaleFalse_ReturnsBadRequest()
    {
        var pos = await CreatePosAsync(allowAdminSale: false);
        await SeedInventoryAsync(pos.Id);

        var result = await CreateSaleAsync(pos.Id, _adminId, isAdmin: true);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(PointOfSaleSaleEligibility.AdminNotAllowedMessage);
    }

    [Fact]
    public async Task CreateSale_OperatorInactivePos_ReturnsBadRequest()
    {
        var pos = await CreatePosAsync(inactive: true);
        await AssignOperatorAsync(pos.Id);
        await SeedInventoryAsync(pos.Id);

        var result = await CreateSaleAsync(pos.Id, _operator.Id, isAdmin: false);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(PointOfSaleSaleEligibility.InactiveMessage);
    }

    [Fact]
    public async Task CreateSale_OperatorAllowAdminSaleFalse_CreatesSale()
    {
        var pos = await CreatePosAsync(allowAdminSale: false);
        await AssignOperatorAsync(pos.Id);
        await SeedInventoryAsync(pos.Id);

        var result = await CreateSaleAsync(pos.Id, _operator.Id, isAdmin: false);
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task CreateBulkSales_AdminInactivePos_ReturnsBadRequest()
    {
        var pos = await CreatePosAsync(inactive: true);
        await SeedInventoryAsync(pos.Id);

        var result = await CreateBulkAsync(pos.Id, _adminId, isAdmin: true);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(PointOfSaleSaleEligibility.InactiveMessage);
    }

    [Fact]
    public async Task CreateBulkSales_AdminAllowAdminSaleFalse_ReturnsBadRequest()
    {
        var pos = await CreatePosAsync(allowAdminSale: false);
        await SeedInventoryAsync(pos.Id);

        var result = await CreateBulkAsync(pos.Id, _adminId, isAdmin: true);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(PointOfSaleSaleEligibility.AdminNotAllowedMessage);
    }

    [Fact]
    public async Task CreateBulkSales_OperatorInactivePos_ReturnsBadRequest()
    {
        var pos = await CreatePosAsync(inactive: true);
        await AssignOperatorAsync(pos.Id);
        await SeedInventoryAsync(pos.Id);

        var result = await CreateBulkAsync(pos.Id, _operator.Id, isAdmin: false);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(PointOfSaleSaleEligibility.InactiveMessage);
    }

    [Fact]
    public async Task CreateBulkSales_OperatorAllowAdminSaleFalse_CreatesSale()
    {
        var pos = await CreatePosAsync(allowAdminSale: false);
        await AssignOperatorAsync(pos.Id);
        await SeedInventoryAsync(pos.Id);

        var result = await CreateBulkAsync(pos.Id, _operator.Id, isAdmin: false);
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task Issue_AdminInactivePos_ReturnsBadRequest()
    {
        var pos = await CreatePosAsync(inactive: true);
        var result = await IssueAsync(pos.Id, _adminId, isAdmin: true);
        result.Success.Should().BeFalse();
        result.IsForbidden.Should().BeFalse();
        result.ErrorMessage.Should().Be(PointOfSaleSaleEligibility.InactiveMessage);
    }

    [Fact]
    public async Task Issue_AdminAllowAdminSaleFalse_ReturnsBadRequest()
    {
        var pos = await CreatePosAsync(allowAdminSale: false);
        var result = await IssueAsync(pos.Id, _adminId, isAdmin: true);
        result.Success.Should().BeFalse();
        result.IsForbidden.Should().BeFalse();
        result.ErrorMessage.Should().Be(PointOfSaleSaleEligibility.AdminNotAllowedMessage);
    }

    [Fact]
    public async Task Issue_OperatorInactivePos_ReturnsBadRequest()
    {
        var pos = await CreatePosAsync(inactive: true);
        await AssignOperatorAsync(pos.Id);
        var result = await IssueAsync(pos.Id, _operator.Id, isAdmin: false);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(PointOfSaleSaleEligibility.InactiveMessage);
    }

    [Fact]
    public async Task Issue_OperatorAllowAdminSaleFalse_CreatesCard()
    {
        var pos = await CreatePosAsync(allowAdminSale: false);
        await AssignOperatorAsync(pos.Id);
        var result = await IssueAsync(pos.Id, _operator.Id, isAdmin: false);
        result.Success.Should().BeTrue();
        result.Card.Should().NotBeNull();
    }

    private async Task<PointOfSale> CreatePosAsync(bool inactive = false, bool allowAdminSale = true)
    {
        using var scope = _factory.Services.CreateScope();
        using var mother = new TestDataMother(scope.ServiceProvider);
        var builder = mother.PointOfSale().WithCode($"EL-{Guid.NewGuid():N}"[..8].ToUpperInvariant());
        if (inactive)
            builder = builder.Inactive();
        if (!allowAdminSale)
            builder = builder.WithAllowAdminSale(false);
        var pos = await builder.CreateAsync();
        mother.Context.PointOfSalePaymentMethods.Add(new PointOfSalePaymentMethod
        {
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            IsActive = true
        });
        await mother.Context.SaveChangesAsync();
        return pos;
    }

    private async Task AssignOperatorAsync(Guid posId)
    {
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<Infrastructure.Data.ApplicationDbContext>();
        ctx.UserPointOfSales.Add(new UserPointOfSale
        {
            UserId = _operator.Id,
            PointOfSaleId = posId,
            IsActive = true,
            AssignedAt = DateTime.UtcNow
        });
        await ctx.SaveChangesAsync();
    }

    private async Task SeedInventoryAsync(Guid posId)
    {
        using var scope = _factory.Services.CreateScope();
        using var mother = new TestDataMother(scope.ServiceProvider);
        await mother.Inventory().WithProduct(_product.Id).WithPointOfSale(posId).WithQuantity(10).CreateAsync();
    }

    private async Task<CreateSaleResult> CreateSaleAsync(Guid posId, Guid userId, bool isAdmin)
    {
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        return await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = posId,
            PaymentMethodId = _cash.Id,
            Quantity = 1
        }, userId, isAdmin);
    }

    private async Task<CreateBulkSalesResult> CreateBulkAsync(Guid posId, Guid userId, bool isAdmin)
    {
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        return await sales.CreateBulkSalesAsync(new CreateBulkSalesRequest
        {
            PointOfSaleId = posId,
            PaymentMethodId = _cash.Id,
            Lines = new List<BulkSaleLineRequest> { new() { ProductId = _product.Id, Quantity = 1 } }
        }, userId, isAdmin);
    }

    private async Task<IssueGiftCardResult> IssueAsync(Guid posId, Guid userId, bool isAdmin)
    {
        using var scope = _factory.Services.CreateScope();
        var giftCards = scope.ServiceProvider.GetRequiredService<IGiftCardService>();
        return await giftCards.IssueAsync(new IssueGiftCardRequest
        {
            PointOfSaleId = posId,
            PaymentMethodId = _cash.Id,
            NominalAmount = 50m,
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            HolderName = "Test"
        }, userId, isAdmin, idempotencyKey: null);
    }
}
