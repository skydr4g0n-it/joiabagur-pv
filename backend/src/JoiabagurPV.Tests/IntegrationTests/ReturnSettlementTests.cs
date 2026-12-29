using FluentAssertions;
using JoiabagurPV.Application.DTOs.Returns;
using JoiabagurPV.Application.DTOs.Sales;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Constants;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Returns;
using JoiabagurPV.Infrastructure.Data;
using JoiabagurPV.Tests.TestHelpers;
using JoiabagurPV.Tests.TestHelpers.Mothers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class ReturnSettlementTests : IAsyncLifetime
{
    private readonly ApiWebApplicationFactory _factory;
    private PointOfSale _pos = null!;
    private User _operator = null!;
    private PaymentMethod _cash = null!;
    private PaymentMethod _bizum = null!;
    private Product _product = null!;

    public ReturnSettlementTests(ApiWebApplicationFactory factory) => _factory = factory;

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        using var mother = new TestDataMother(_factory.Services);
        _pos = await mother.PointOfSale().WithCode("RSTL").WithName("Settlement POS").CreateAsync();
        _cash = await mother.Context.PaymentMethods.FirstAsync(pm => pm.Code == "CASH");
        _bizum = await mother.PaymentMethod().WithCode("BIZUM-RST").WithName("Bizum").CreateAsync();
        foreach (var pm in new[] { _cash, _bizum })
        {
            if (!await mother.Context.PointOfSalePaymentMethods.AnyAsync(a => a.PointOfSaleId == _pos.Id && a.PaymentMethodId == pm.Id))
            {
                mother.Context.PointOfSalePaymentMethods.Add(new PointOfSalePaymentMethod
                {
                    PointOfSaleId = _pos.Id,
                    PaymentMethodId = pm.Id,
                    IsActive = true
                });
            }
        }

        await mother.Context.SaveChangesAsync();
        var giftPay = await mother.Context.PaymentMethods.FirstAsync(pm => pm.Code == GiftCardConstants.GiftCardPaymentMethodCode);
        await GiftCardSeedHelper.EnsureGiftCardMethodAssignedToPosAsync(mother.Context, giftPay.Id, _pos.Id, NullLogger.Instance);
        _operator = await mother.User().WithUsername("rstlop").AsOperator().AssignedTo(_pos.Id).CreateAsync();
        _product = await mother.Product().WithSku("RST-PRD").WithName("Settlement product").WithPrice(40m).CreateAsync();
        await mother.Inventory().WithProduct(_product.Id).WithPointOfSale(_pos.Id).WithQuantity(10).CreateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CreateReturn_MoneyRefund_StoresMethod()
    {
        var sale = await CreateCashSaleAsync(40m);
        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var result = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.MoneyRefund,
            RefundPaymentMethodId = _bizum.Id,
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Id, Quantity = 1 }]
        }, _operator.Id, false);
        result.Success.Should().BeTrue();
        var stored = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Returns
            .Where(r => r.Id == result.Return!.Id)
            .Select(r => new { r.SettlementType, r.RefundPaymentMethodId })
            .FirstAsync();
        stored.SettlementType.Should().Be(ReturnSettlementType.MoneyRefund);
        stored.RefundPaymentMethodId.Should().Be(_bizum.Id);
    }

    [Fact]
    public async Task CreateReturn_MixedCoverage_Rejected()
    {
        var uncovered = await CreateCashSaleAsync(40m);
        var covered = await CreateCoveredSaleAsync();
        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var result = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 2,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.MoneyRefund,
            RefundPaymentMethodId = _cash.Id,
            SaleAssociations =
            [
                new SaleAssociationRequest { SaleId = uncovered.Id, Quantity = 1 },
                new SaleAssociationRequest { SaleId = covered, Quantity = 1 }
            ]
        }, _operator.Id, false);
        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task GetReturnById_GiftCardSettlement_IncludesCardId()
    {
        var sale = await CreateCashSaleAsync(75m);
        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var created = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.GiftCard,
            GiftCardSettlement = new ReturnGiftCardSettlementRequest
            {
                ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
                HolderName = "Ana"
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Id, Quantity = 1 }]
        }, _operator.Id, false);
        created.Success.Should().BeTrue();
        var detail = await returns.GetReturnByIdAsync(created.Return!.Id, _operator.Id, false);
        detail!.SettlementType.Should().Be(ReturnSettlementType.GiftCard);
        detail.SettlementGiftCardId.Should().NotBeNull();
        var card = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().GiftCards
            .FirstAsync(g => g.Id == detail.SettlementGiftCardId);
        card.IssuanceSaleId.Should().BeNull();
        card.Origin.Should().Be(GiftCardOrigin.Return);
    }

    [Fact]
    public async Task CreateReturn_GiftCardSettlement_CreatesCardWithoutSale()
    {
        var sale = await CreateCashSaleAsync(75m);
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var sysProductId = await ctx.Products.Where(p => p.SystemProductKind == SystemProductKind.GiftCard)
            .Select(p => p.Id).FirstAsync();
        var issuanceSalesBefore = await ctx.Sales.CountAsync(s => s.ProductId == sysProductId);
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var result = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.GiftCard,
            GiftCardSettlement = new ReturnGiftCardSettlementRequest
            {
                ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5))
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Id, Quantity = 1 }]
        }, _operator.Id, false);
        result.Success.Should().BeTrue();
        result.SettlementGiftCardId.Should().NotBeNull();
        (await ctx.Sales.CountAsync(s => s.ProductId == sysProductId)).Should().Be(issuanceSalesBefore);
    }

    [Fact]
    public async Task CreateReturn_ZeroDaysRemaining_ExpiryTomorrow()
    {
        var sale = await CreateCashSaleAsync(40m);
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var row = await ctx.Sales.FirstAsync(s => s.Id == sale.Id);
        var cutoff = DateTime.UtcNow.AddDays(-30);
        row.SaleDate = cutoff.AddMinutes(5);
        await ctx.SaveChangesAsync();

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var eligible = await returns.GetEligibleSalesAsync(_product.Id, _pos.Id, _operator.Id, false);
        var days = eligible!.EligibleSales.Single(s => s.SaleId == sale.Id).DaysRemaining;
        days.Should().Be(0);
        var expiry = ReturnGiftCardSettlementDefaults.ComputeDefaultExpiry([days]);
        expiry.Should().Be(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)));

        var result = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.GiftCard,
            GiftCardSettlement = new ReturnGiftCardSettlementRequest { ExpiryDate = expiry },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Id, Quantity = 1 }]
        }, _operator.Id, false);
        result.Success.Should().BeTrue();
        var card = await ctx.GiftCards.FirstAsync(g => g.Id == result.SettlementGiftCardId);
        card.ExpiryDate.Should().Be(expiry);
    }

    [Fact]
    public async Task CreateReturn_ExchangeSamePrice_CashDueZero()
    {
        var sale = await CreateCashSaleAsync(40m);
        var replacement = await CreateProductAsync("RST-40B", 40m);
        var result = await ExchangeReturnAsync(sale.Id, replacement.Id);
        result.Success.Should().BeTrue();
        result.ExchangeCashDue.Should().Be(0m);
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaper_NoRefund()
    {
        var sale = await CreateCashSaleAsync(40m);
        var replacement = await CreateProductAsync("RST-30B", 30m);
        var result = await ExchangeReturnAsync(sale.Id, replacement.Id);
        result.Success.Should().BeTrue();
        result.ExchangeCashDue.Should().Be(0m);
    }

    [Fact]
    public async Task CreateReturn_ExchangeDearer_ChargesDifference()
    {
        var sale = await CreateCashSaleAsync(40m);
        var replacement = await CreateProductAsync("RST-80B", 80m);
        var result = await ExchangeReturnAsync(sale.Id, replacement.Id);
        result.Success.Should().BeTrue();
        result.ExchangeCashDue.Should().Be(40m);
    }

    [Fact]
    public async Task CreateReturn_ExchangeSameProduct_Rejected()
    {
        var sale = await CreateCashSaleAsync(40m);
        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var result = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = _product.Id, Quantity = 1 }]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Id, Quantity = 1 }]
        }, _operator.Id, false);
        result.Success.Should().BeFalse();
    }

    [Fact]
    public async Task Redeem_ReturnOriginCard_SpendableGoesToZero()
    {
        var sale = await CreateCashSaleAsync(50m);
        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var created = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.GiftCard,
            GiftCardSettlement = new ReturnGiftCardSettlementRequest
            {
                ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Id, Quantity = 1 }]
        }, _operator.Id, false);
        created.Success.Should().BeTrue();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var code = await ctx.GiftCards.Where(g => g.Id == created.SettlementGiftCardId).Select(g => g.Code).FirstAsync();
        var redeemProduct = await CreateProductAsync("RST-RDM", 40m);
        var giftPay = await ctx.PaymentMethods.FirstAsync(pm => pm.Code == GiftCardConstants.GiftCardPaymentMethodCode);
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var bulk = await sales.CreateBulkSalesAsync(new CreateBulkSalesRequest
        {
            PointOfSaleId = _pos.Id,
            PaymentMethodId = giftPay.Id,
            GiftCardCodes = [code],
            Lines = [new BulkSaleLineRequest { ProductId = redeemProduct.Id, Quantity = 1 }]
        }, _operator.Id, false);
        bulk.Success.Should().BeTrue();
        var balance = await ctx.GiftCards.Where(g => g.Id == created.SettlementGiftCardId).Select(g => g.SpendableBalance).FirstAsync();
        balance.Should().Be(0m);
    }

    private async Task<CreateReturnResult> ExchangeReturnAsync(Guid saleId, Guid replacementProductId)
    {
        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        return await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                NewProducts =
                [
                    new ClassicExchangeReplacementRequest { ProductId = replacementProductId, Quantity = 1 }
                ]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = saleId, Quantity = 1 }]
        }, _operator.Id, false);
    }

    private async Task<Product> CreateProductAsync(string sku, decimal price)
    {
        using var mother = new TestDataMother(_factory.Services);
        var product = await mother.Product().WithSku(sku).WithName(sku).WithPrice(price).CreateAsync();
        await mother.Inventory().WithProduct(product.Id).WithPointOfSale(_pos.Id).WithQuantity(10).CreateAsync();
        return product;
    }

    private async Task<Sale> CreateCashSaleAsync(decimal _)
    {
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var result = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = _pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 1
        }, _operator.Id, false);
        result.Success.Should().BeTrue();
        return (await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Sales
            .FirstAsync(s => s.Id == result.Sale!.Id));
    }

    private async Task<Guid> CreateCoveredSaleAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var giftCards = scope.ServiceProvider.GetRequiredService<IGiftCardService>();
        var issued = await giftCards.IssueAsync(new Application.DTOs.GiftCards.IssueGiftCardRequest
        {
            PointOfSaleId = _pos.Id,
            NominalAmount = 100m,
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            PaymentMethodId = _cash.Id
        }, _operator.Id, false, null);
        var giftPay = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .PaymentMethods.FirstAsync(pm => pm.Code == GiftCardConstants.GiftCardPaymentMethodCode);
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var bulk = await sales.CreateBulkSalesAsync(new CreateBulkSalesRequest
        {
            PointOfSaleId = _pos.Id,
            PaymentMethodId = giftPay.Id,
            GiftCardCodes = [issued.Card!.Code],
            Lines = [new BulkSaleLineRequest { ProductId = _product.Id, Quantity = 1 }]
        }, _operator.Id, false);
        bulk.Success.Should().BeTrue();
        return bulk.Sales![0].Id;
    }
}