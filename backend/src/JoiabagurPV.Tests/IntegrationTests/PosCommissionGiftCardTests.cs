using FluentAssertions;
using JoiabagurPV.Application.DTOs.GiftCards;
using JoiabagurPV.Application.DTOs.Returns;
using JoiabagurPV.Application.DTOs.Sales;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Constants;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using JoiabagurPV.Infrastructure.Data;
using JoiabagurPV.Tests.TestHelpers.Mothers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class PosCommissionGiftCardTests : IAsyncLifetime
{
    private readonly ApiWebApplicationFactory _factory;
    private PointOfSale _pos = null!;
    private User _operator = null!;
    private PaymentMethod _cash = null!;
    private PaymentMethod _giftPay = null!;

    public PosCommissionGiftCardTests(ApiWebApplicationFactory factory) => _factory = factory;

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        using var mother = new TestDataMother(_factory.Services);
        _pos = await mother.PointOfSale().WithCode("COM-GC").WithName("Commission GC").CreateAsync();
        _cash = await mother.Context.PaymentMethods.FirstAsync(pm => pm.Code == "CASH");
        _giftPay = await mother.Context.PaymentMethods.FirstAsync(pm => pm.Code == GiftCardConstants.GiftCardPaymentMethodCode);
        await GiftCardSeedHelper.EnsureGiftCardMethodAssignedToPosAsync(mother.Context, _giftPay.Id, _pos.Id, NullLogger.Instance);
        if (!await mother.Context.PointOfSalePaymentMethods.AnyAsync(a => a.PointOfSaleId == _pos.Id && a.PaymentMethodId == _cash.Id))
        {
            mother.Context.PointOfSalePaymentMethods.Add(new PointOfSalePaymentMethod
            {
                PointOfSaleId = _pos.Id,
                PaymentMethodId = _cash.Id,
                IsActive = true
            });
            await mother.Context.SaveChangesAsync();
        }
        _operator = await mother.User().WithUsername("comgc").AsOperator().AssignedTo(_pos.Id).CreateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ComputeCommission_CoveredProduct_UsesCashPortion()
    {
        using var scope = _factory.Services.CreateScope();
        var giftCards = scope.ServiceProvider.GetRequiredService<IGiftCardService>();
        var issued = await giftCards.IssueAsync(new IssueGiftCardRequest
        {
            PointOfSaleId = _pos.Id,
            NominalAmount = 100m,
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            PaymentMethodId = _cash.Id
        }, _operator.Id, false, null);
        using var mother = new TestDataMother(_factory.Services);
        var product = await mother.Product().WithSku("COM-150").WithName("Product 150").WithPrice(150m).CreateAsync();
        await mother.Inventory().WithProduct(product.Id).WithPointOfSale(_pos.Id).WithQuantity(5).CreateAsync();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var bulk = await sales.CreateBulkSalesAsync(new CreateBulkSalesRequest
        {
            PointOfSaleId = _pos.Id,
            PaymentMethodId = _cash.Id,
            GiftCardCodes = new List<string> { issued.Card!.Code },
            Lines = new List<BulkSaleLineRequest> { new() { ProductId = product.Id, Quantity = 1 } }
        }, _operator.Id, false);
        var saleId = bulk.Sales![0].Id;
        var saleRepo = scope.ServiceProvider.GetRequiredService<ISaleRepository>();
        var lines = await saleRepo.GetSaleLinesForCommissionReportAsync(
            new[] { _pos.Id },
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow.AddDays(1));
        var coveredLine = lines.First(l => l.SaleId == saleId);
        coveredLine.Amount.Should().Be(50m);

        var uncovered = await mother.Product().WithSku("COM-200").WithName("Plain 200").WithPrice(200m).CreateAsync();
        await mother.Inventory().WithProduct(uncovered.Id).WithPointOfSale(_pos.Id).WithQuantity(5).CreateAsync();
        var plain = await sales.CreateBulkSalesAsync(new CreateBulkSalesRequest
        {
            PointOfSaleId = _pos.Id,
            PaymentMethodId = _cash.Id,
            Lines = new List<BulkSaleLineRequest> { new() { ProductId = uncovered.Id, Quantity = 1 } }
        }, _operator.Id, false);
        var plainLine = (await saleRepo.GetSaleLinesForCommissionReportAsync(
            new[] { _pos.Id },
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow.AddDays(1))).First(l => l.SaleId == plain.Sales![0].Id);
        plainLine.Amount.Should().Be(200m);
    }

    [Fact]
    public async Task Commission_ReturnOriginCard_AddsNothingUntilRedeemed()
    {
        using var scope = _factory.Services.CreateScope();
        using var mother = new TestDataMother(_factory.Services);
        var product = await mother.Product().WithSku("COM-RET").WithName("Return settle").WithPrice(75m).CreateAsync();
        await mother.Inventory().WithProduct(product.Id).WithPointOfSale(_pos.Id).WithQuantity(5).CreateAsync();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = product.Id,
            PointOfSaleId = _pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 1
        }, _operator.Id, false);
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.GiftCard,
            GiftCardSettlement = new ReturnGiftCardSettlementRequest
            {
                ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 1 }]
        }, _operator.Id, false);
        ret.Success.Should().BeTrue();
        var saleRepo = scope.ServiceProvider.GetRequiredService<ISaleRepository>();
        var linesAfterReturn = await saleRepo.GetSaleLinesForCommissionReportAsync(
            new[] { _pos.Id },
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow.AddDays(1));
        linesAfterReturn.Where(l => l.Amount == 75m && l.SaleId != sale.Sale!.Id).Should().BeEmpty();
    }
}
