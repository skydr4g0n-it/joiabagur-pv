using FluentAssertions;
using JoiabagurPV.Application.DTOs.CashRegister;
using JoiabagurPV.Application.DTOs.GiftCards;
using JoiabagurPV.Application.DTOs.Returns;
using JoiabagurPV.Application.DTOs.Sales;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Constants;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Exceptions;
using JoiabagurPV.Infrastructure.Data;
using JoiabagurPV.Tests.TestHelpers.Mothers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class CashRegisterTests : IAsyncLifetime
{
    private readonly ApiWebApplicationFactory _factory;
    private PaymentMethod _cash = null!;
    private PaymentMethod _card = null!;
    private PaymentMethod _giftPay = null!;
    private Product _product = null!;
    private User _operator = null!;
    private Guid _adminId;
    private PointOfSale _otherPos = null!;

    public CashRegisterTests(ApiWebApplicationFactory factory) => _factory = factory;

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        using var mother = new TestDataMother(_factory.Services);
        _cash = await mother.Context.PaymentMethods.FirstAsync(pm => pm.Code == "CASH");
        _card = await mother.Context.PaymentMethods.FirstAsync(pm => pm.Code == "CARD_OWN");
        _giftPay = await mother.Context.PaymentMethods.FirstAsync(pm => pm.Code == GiftCardConstants.GiftCardPaymentMethodCode);
        _product = await mother.Product().WithSku("CR-SKU").WithName("Cash Product").WithPrice(20m).CreateAsync();
        _operator = await mother.User().WithUsername("crop").AsOperator().CreateAsync();
        _adminId = await mother.Context.Users.Where(u => u.Username == "admin").Select(u => u.Id).FirstAsync();
        _otherPos = await mother.PointOfSale().WithCode("CR-OTHER").WithName("Other POS").CreateAsync();
        await EnsureCashAssignedAsync(mother.Context, _otherPos.Id, _cash.Id);
        await GiftCardSeedHelper.EnsureGiftCardMethodAssignedToPosAsync(
            mother.Context, _giftPay.Id, _otherPos.Id, NullLogger.Instance);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Open_FirstSession_AcceptsCountedAmount()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        var status = await sut.OpenAsync(pos.Id, new CashCountRequest { CountedAmount = 80m }, _operator.Id, false);
        status.IsOpen.Should().BeTrue();
        status.CurrentCash.Should().Be(80m);
    }

    [Fact]
    public async Task Open_CountDiffersFromLastCloseWithoutComment_BadRequest()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenAndCloseAsync(pos.Id, 100m, 100m);
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        var act409 = () => sut.OpenAsync(pos.Id, new CashCountRequest { CountedAmount = 95m }, _operator.Id, false);
        await act409.Should().ThrowAsync<CashRegisterDiscrepancyException>();
        var act400 = () => sut.OpenAsync(pos.Id, new CashCountRequest
        {
            CountedAmount = 95m,
            ConfirmDiscrepancy = true,
            Comment = "   "
        }, _operator.Id, false);
        await act400.Should().ThrowAsync<DomainException>()
            .WithMessage(CashRegisterConstants.DiscrepancyCommentRequiredMessage);
    }

    [Fact]
    public async Task Open_CountDiffersFromLastCloseWithComment_StoresDiscrepancyAndKeepsCount()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenAndCloseAsync(pos.Id, 100m, 100m);
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        var status = await sut.OpenAsync(pos.Id, new CashCountRequest
        {
            CountedAmount = 95m,
            ConfirmDiscrepancy = true,
            Comment = "Faltan 5 euros"
        }, _operator.Id, false);
        status.CurrentCash.Should().Be(95m);
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await ctx.CashDiscrepancies.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Adjust_WhenClosed_BadRequest()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        var act = () => sut.AdjustAsync(pos.Id, new CashAdjustmentRequest { Amount = 10m, Reason = "Cambio" }, _operator.Id, false);
        await act.Should().ThrowAsync<DomainException>().WithMessage(CashRegisterConstants.RegisterClosedMessage);
    }

    [Fact]
    public async Task Close_CountDiffersWithoutComment_BadRequest()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        var act409 = () => sut.CloseAsync(pos.Id, new CashCountRequest { CountedAmount = 5m }, _operator.Id, false);
        await act409.Should().ThrowAsync<CashRegisterDiscrepancyException>();
    }

    [Fact]
    public async Task GetMovements_AfterDiscrepancy_IncludesAmounts()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 100m);
        await CloseSessionWithDiscrepancyAsync(pos.Id, 155m, "Cierre con descuadre de prueba");
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        await sut.OpenAsync(pos.Id, new CashCountRequest
        {
            CountedAmount = 100m,
            ConfirmDiscrepancy = true,
            Comment = "Test descuadre history"
        }, _operator.Id, false);

        var list = await sut.GetMovementsAsync(pos.Id, 1, 20, _operator.Id, false);
        var item = list.Items.Should().ContainSingle(m =>
            m.HasDiscrepancy && m.DiscrepancyComment == "Test descuadre history").Subject;
        item.DiscrepancyExpectedAmount.Should().Be(155m);
        item.DiscrepancyCountedAmount.Should().Be(100m);
        item.DiscrepancyDifference.Should().Be(-55m);
    }

    [Fact]
    public async Task GetHistory_OperatorUnassignedPos_Forbidden()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        var otherPos = await CreatePosAsync(cashRegister: true, codeSuffix: "B");
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        var act = () => sut.GetMovementsAsync(otherPos.Id, 1, 20, _operator.Id, false);
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage(CashRegisterConstants.NoAccessMessage);
        await AssignOperatorAsync(pos.Id);
        var list = await sut.GetMovementsAsync(pos.Id, 1, 20, _operator.Id, false);
        list.Should().NotBeNull();
    }

    [Fact]
    public async Task ExpectedCash_CashRemainderAfterGiftCard_AddsRemainderOnly()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        var expensive = await CreateProductAsync(120m, "CR-120");
        await OpenAndCloseWithIssueAsync(pos.Id, 100m);
        var issued = await GetIssuedCardAsync();
        await OpenSessionAfterCloseAsync(pos.Id, 0m);
        var bulk = await BulkSaleAsync(pos.Id, expensive.Id, issued.Code, fullyCovered: false);
        bulk.Success.Should().BeTrue();
        var status = await GetStatusAsync(pos.Id);
        status.ExpectedCash.Should().Be(20m);
        status.CurrentCash.Should().Be(20m);
    }

    [Fact]
    public async Task ExpectedCash_CashIssuance_AddsFaceValue()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await IssueGiftCardAsync(pos.Id, 100m);
        var status = await GetStatusAsync(pos.Id);
        status.ExpectedCash.Should().Be(100m);
    }

    [Fact]
    public async Task ExpectedCash_CashExchangeDue_AddsCashDueOnly()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenAndCloseWithIssueAsync(pos.Id, 100m);
        var issued = await GetIssuedCardAsync();
        await OpenSessionAfterCloseAsync(pos.Id, 0m);
        var product = await CreateProductAsync(100m, "CR-100");
        (await BulkSaleAsync(pos.Id, product.Id, issued.Code, fullyCovered: true)).Success.Should().BeTrue();
        var replacement = await CreateProductAsync(120m, "CR-120X");
        await SeedInventoryForProductAsync(pos.Id, replacement.Id);
        using var scope = _factory.Services.CreateScope();
        var giftCards = scope.ServiceProvider.GetRequiredService<IGiftCardService>();
        var detail = await giftCards.GetDetailAsync(issued.Id, _operator.Id, false);
        var exchange = await giftCards.ExchangeAsync(issued.Id, new ExchangeGiftCardRequest
        {
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            ReturnCategory = ReturnCategory.Defectuoso,
            ReturnLines = [new GiftCardExchangeLineRequest { SaleId = detail!.LinkedProducts[0].SaleId, Quantity = 1 }],
            NewProducts = [new GiftCardExchangeNewProductRequest { ProductId = replacement.Id, Quantity = 1 }]
        }, _operator.Id, false, null);
        exchange.Success.Should().BeTrue();
        exchange.CashDue.Should().Be(20m);
        var status = await GetStatusAsync(pos.Id);
        status.ExpectedCash.Should().Be(20m);
    }

    [Fact]
    public async Task ExpectedCash_CardSale_DoesNotAdd()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 40m);
        await SeedInventoryAsync(pos.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var result = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _card.Id,
            Quantity = 1
        }, _operator.Id, false);
        result.Success.Should().BeTrue();
        var status = await GetStatusAsync(pos.Id);
        status.ExpectedCash.Should().Be(40m);
    }

    [Fact]
    public async Task ExpectedCash_ClassicGiftCardSettlement_Unchanged()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 2
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.GiftCard,
            GiftCardSettlement = new ReturnGiftCardSettlementRequest
            {
                ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5))
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 1 }]
        }, _operator.Id, false);
        ret.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);
    }

    [Fact]
    public async Task ExpectedCash_ClassicCashRefund_Decreases()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 2
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.MoneyRefund,
            RefundPaymentMethodId = _cash.Id,
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 1 }]
        }, _operator.Id, false);
        ret.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(20m);
    }

    [Fact]
    public async Task ExpectedCash_ClassicExchangeCashDue_AddsDifference()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        var dearer = await CreateProductAsync(80m, "CR-80");
        await SeedInventoryForProductAsync(pos.Id, dearer.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 2
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 2,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = dearer.Id, Quantity = 1 }]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 2 }]
        }, _operator.Id, false);
        ret.Success.Should().BeTrue();
        ret.ExchangeCashDue.Should().Be(40m);
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(80m);
    }

    [Fact]
    public async Task CreateReturn_CashRefundExceedsExpected_Rejected()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _card.Id,
            Quantity = 1
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(0m);

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.MoneyRefund,
            RefundPaymentMethodId = _cash.Id,
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 1 }]
        }, _operator.Id, false);
        ret.Success.Should().BeFalse();
        ret.ErrorMessage.Should().Be(CashRegisterConstants.InsufficientCashForRefundMessage);
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(0m);
    }

    [Fact]
    public async Task ExpectedCash_SecondSessionSameDay_IgnoresFirstSessionSales()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 50m);
        await SeedInventoryAsync(pos.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        (await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 1
        }, _operator.Id, false)).Success.Should().BeTrue();
        using (var closeScope = _factory.Services.CreateScope())
        {
            var cash = closeScope.ServiceProvider.GetRequiredService<ICashRegisterService>();
            await cash.CloseAsync(pos.Id, new CashCountRequest { CountedAmount = 70m }, _operator.Id, false);
        }
        await OpenSessionAsync(pos.Id, 70m);
        var secondProduct = await CreateProductAsync(10m, "CR-10");
        await SeedInventoryForProductAsync(pos.Id, secondProduct.Id);
        (await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = secondProduct.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 1
        }, _operator.Id, false)).Success.Should().BeTrue();
        var status = await GetStatusAsync(pos.Id);
        status.ExpectedCash.Should().Be(80m);
    }

    [Fact]
    public async Task CreateSale_CashRegisterClosed_BadRequest()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await AssignOperatorAsync(pos.Id);
        await SeedInventoryAsync(pos.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var result = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 1
        }, _operator.Id, false);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(CashRegisterConstants.ClosedGateMessage);
    }

    [Fact]
    public async Task CreateSale_Admin_CashRegisterClosed_BadRequest()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await SeedInventoryAsync(pos.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var result = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 1
        }, _adminId, true);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(CashRegisterConstants.ClosedGateMessage);
    }

    [Fact]
    public async Task CreateSale_CashRegisterFlagOff_Succeeds()
    {
        var pos = await CreatePosAsync(cashRegister: false);
        await AssignOperatorAsync(pos.Id);
        await SeedInventoryAsync(pos.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var result = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 1
        }, _operator.Id, false);
        result.Success.Should().BeTrue();
    }

    [Fact]
    public async Task CreateBulkSales_CashRegisterClosed_BadRequest()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await AssignOperatorAsync(pos.Id);
        await SeedInventoryAsync(pos.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var result = await sales.CreateBulkSalesAsync(new CreateBulkSalesRequest
        {
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Lines = [new BulkSaleLineRequest { ProductId = _product.Id, Quantity = 1 }]
        }, _operator.Id, false);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(CashRegisterConstants.ClosedGateMessage);
    }

    [Fact]
    public async Task Issue_CashRegisterClosed_BadRequest()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        using var scope = _factory.Services.CreateScope();
        var giftCards = scope.ServiceProvider.GetRequiredService<IGiftCardService>();
        var result = await giftCards.IssueAsync(new IssueGiftCardRequest
        {
            PointOfSaleId = pos.Id,
            NominalAmount = 50m,
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            PaymentMethodId = _cash.Id
        }, _operator.Id, false, null);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(CashRegisterConstants.ClosedGateMessage);
    }

    [Fact]
    public async Task Exchange_CashRegisterClosed_BadRequest()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        var issued = await IssueGiftCardAsync(pos.Id, 100m);
        var product = await CreateProductAsync(50m, "CR-EX-50");
        await SeedInventoryForProductAsync(pos.Id, product.Id);
        (await BulkSaleAsync(pos.Id, product.Id, issued.Code, fullyCovered: true)).Success.Should().BeTrue();
        var replacement = await CreateProductAsync(60m, "CR-EX-60");
        await SeedInventoryForProductAsync(pos.Id, replacement.Id);
        await CloseSessionAsync(pos.Id, 100m);
        using var scope = _factory.Services.CreateScope();
        var giftCards = scope.ServiceProvider.GetRequiredService<IGiftCardService>();
        var detail = await giftCards.GetDetailAsync(issued.Id, _operator.Id, false);
        var result = await giftCards.ExchangeAsync(issued.Id, new ExchangeGiftCardRequest
        {
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            ReturnCategory = ReturnCategory.Defectuoso,
            ReturnLines = [new GiftCardExchangeLineRequest { SaleId = detail!.LinkedProducts[0].SaleId, Quantity = 1 }],
            NewProducts = [new GiftCardExchangeNewProductRequest { ProductId = replacement.Id, Quantity = 1 }]
        }, _operator.Id, false, null);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(CashRegisterConstants.ClosedGateMessage);
    }

    [Fact]
    public async Task CreateReturn_CashRegisterClosed_BadRequest()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 1
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        await CloseSessionAsync(pos.Id, 20m);
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var result = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.MoneyRefund,
            RefundPaymentMethodId = _cash.Id,
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 1 }]
        }, _operator.Id, false);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be(CashRegisterConstants.ClosedGateMessage);
    }

    [Fact]
    public async Task Reassign_CashRegisterClosed_Succeeds()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        var issued = await IssueGiftCardAsync(pos.Id, 50m);
        await CloseSessionAsync(pos.Id, 50m);
        using var scope = _factory.Services.CreateScope();
        var giftCards = scope.ServiceProvider.GetRequiredService<IGiftCardService>();
        var result = await giftCards.ReassignAsync(issued.Id, new ReassignGiftCardRequest { ToPointOfSaleId = _otherPos.Id }, _adminId, true);
        result.Success.Should().BeTrue();
        result.Card!.PointOfSaleId.Should().Be(_otherPos.Id);
    }

    [Fact]
    public async Task ExpectedCash_SameSessionSamePriceExchange_KeepsOriginalCashSale()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        var replacement = await CreateProductAsync(20m, "CR-EX-SAME");
        await SeedInventoryForProductAsync(pos.Id, replacement.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 2
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 2,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = replacement.Id, Quantity = 1 }]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 2 }]
        }, _operator.Id, false);
        ret.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);
    }

    [Fact]
    public async Task ExpectedCash_SameSessionDearerCashExchange_AddsOnlyCashDue()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        var dearer = await CreateProductAsync(60m, "CR-EX-DEAR");
        await SeedInventoryForProductAsync(pos.Id, dearer.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 2
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 2,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = dearer.Id, Quantity = 1 }]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 2 }]
        }, _operator.Id, false);
        ret.Success.Should().BeTrue();
        ret.ExchangeCashDue.Should().Be(20m);
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(60m);
    }

    [Fact]
    public async Task ExpectedCash_CheaperExchangeNone_Unchanged()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        var cheaper = await CreateProductAsync(10m, "CR-EX-CH-N");
        await SeedInventoryForProductAsync(pos.Id, cheaper.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 2
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 2,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                DifferenceCompensation = ClassicExchangeDifferenceCompensation.None,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = cheaper.Id, Quantity = 1 }]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 2 }]
        }, _operator.Id, false);
        ret.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);
    }

    [Fact]
    public async Task ExpectedCash_CheaperExchangeGiftCard_Unchanged()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        var cheaper = await CreateProductAsync(10m, "CR-EX-CH-GC");
        await SeedInventoryForProductAsync(pos.Id, cheaper.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 2
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 2,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            GiftCardSettlement = new ReturnGiftCardSettlementRequest
            {
                ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5))
            },
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                DifferenceCompensation = ClassicExchangeDifferenceCompensation.GiftCard,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = cheaper.Id, Quantity = 1 }]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 2 }]
        }, _operator.Id, false);
        ret.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);
    }

    [Fact]
    public async Task ExpectedCash_PreviousSessionCheaperExchangeNone_Unchanged()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 2
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        await CloseSessionAsync(pos.Id, 40m);
        await OpenSessionAsync(pos.Id, 40m);
        var cheaper = await CreateProductAsync(10m, "CR-EX-PREV");
        await SeedInventoryForProductAsync(pos.Id, cheaper.Id);
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 2,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                DifferenceCompensation = ClassicExchangeDifferenceCompensation.None,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = cheaper.Id, Quantity = 1 }]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 2 }]
        }, _operator.Id, false);
        ret.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);
    }

    [Fact]
    public async Task ExpectedCash_CheaperExchangeCashRefund_DecreasesByDifferenceOnly()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        var cheaper = await CreateProductAsync(20m, "CR-EX-CRF");
        await SeedInventoryForProductAsync(pos.Id, cheaper.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 2
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 2,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            RefundPaymentMethodId = _cash.Id,
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                DifferenceCompensation = ClassicExchangeDifferenceCompensation.MoneyRefund,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = cheaper.Id, Quantity = 1 }]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 2 }]
        }, _operator.Id, false);
        ret.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(20m);
    }

    [Fact]
    public async Task CreateReturn_CheaperExchangeCashRefundExceedsExpected_Rejected()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        var cheaper = await CreateProductAsync(10m, "CR-EX-INSF");
        await SeedInventoryForProductAsync(pos.Id, cheaper.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _card.Id,
            Quantity = 1
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(0m);

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            RefundPaymentMethodId = _cash.Id,
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                DifferenceCompensation = ClassicExchangeDifferenceCompensation.MoneyRefund,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = cheaper.Id, Quantity = 1 }]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 1 }]
        }, _operator.Id, false);
        ret.Success.Should().BeFalse();
        ret.ErrorMessage.Should().Be(CashRegisterConstants.InsufficientCashForRefundMessage);
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(0m);
    }

    [Fact]
    public async Task ExpectedCash_CheaperExchangeNonCashRefund_Unchanged()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        var cheaper = await CreateProductAsync(10m, "CR-EX-NCR");
        await SeedInventoryForProductAsync(pos.Id, cheaper.Id);
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cardMethod = await ctx.PaymentMethods.FirstAsync(pm => pm.Code == "CARD_OWN");
        if (!await ctx.PointOfSalePaymentMethods.AnyAsync(a => a.PointOfSaleId == pos.Id && a.PaymentMethodId == cardMethod.Id))
        {
            ctx.PointOfSalePaymentMethods.Add(new PointOfSalePaymentMethod
            {
                PointOfSaleId = pos.Id,
                PaymentMethodId = cardMethod.Id,
                IsActive = true
            });
            await ctx.SaveChangesAsync();
        }

        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 2
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 2,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            RefundPaymentMethodId = cardMethod.Id,
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                DifferenceCompensation = ClassicExchangeDifferenceCompensation.MoneyRefund,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = cheaper.Id, Quantity = 1 }]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 2 }]
        }, _operator.Id, false);
        ret.Success.Should().BeTrue();
        (await GetStatusAsync(pos.Id)).ExpectedCash.Should().Be(40m);
    }

    [Fact]
    public async Task CreateReturn_CheaperExchangeGiftCardClosedRegister_Rejected()
    {
        var pos = await CreatePosWithCashRegisterAsync();
        await OpenSessionAsync(pos.Id, 0m);
        await SeedInventoryAsync(pos.Id);
        var cheaper = await CreateProductAsync(10m, "CR-EX-CL-GC");
        await SeedInventoryForProductAsync(pos.Id, cheaper.Id);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var sale = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 1
        }, _operator.Id, false);
        sale.Success.Should().BeTrue();
        await CloseSessionAsync(pos.Id, 20m);

        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var ret = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            GiftCardSettlement = new ReturnGiftCardSettlementRequest
            {
                ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5))
            },
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                DifferenceCompensation = ClassicExchangeDifferenceCompensation.GiftCard,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = cheaper.Id, Quantity = 1 }]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Sale!.Id, Quantity = 1 }]
        }, _operator.Id, false);
        ret.Success.Should().BeFalse();
        ret.ErrorMessage.Should().Be(CashRegisterConstants.ClosedGateMessage);
    }

    private async Task<PointOfSale> CreatePosWithCashRegisterAsync(string codeSuffix = "A")
    {
        var pos = await CreatePosAsync(cashRegister: true, codeSuffix);
        await AssignOperatorAsync(pos.Id);
        return pos;
    }

    private async Task<PointOfSale> CreatePosAsync(bool cashRegister, string codeSuffix = "A")
    {
        using var scope = _factory.Services.CreateScope();
        using var mother = new TestDataMother(scope.ServiceProvider);
        var pos = await mother.PointOfSale()
            .WithCode($"CR-{codeSuffix}-{Guid.NewGuid():N}"[..10].ToUpperInvariant())
            .WithAllowCashRegister(cashRegister)
            .CreateAsync();
        mother.Context.PointOfSalePaymentMethods.Add(new PointOfSalePaymentMethod
        {
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            IsActive = true
        });
        mother.Context.PointOfSalePaymentMethods.Add(new PointOfSalePaymentMethod
        {
            PointOfSaleId = pos.Id,
            PaymentMethodId = _card.Id,
            IsActive = true
        });
        await GiftCardSeedHelper.EnsureGiftCardMethodAssignedToPosAsync(
            mother.Context, _giftPay.Id, pos.Id, NullLogger.Instance);
        await mother.Context.SaveChangesAsync();
        return pos;
    }

    private static async Task EnsureCashAssignedAsync(ApplicationDbContext ctx, Guid posId, Guid cashId)
    {
        if (!await ctx.PointOfSalePaymentMethods.AnyAsync(a => a.PointOfSaleId == posId && a.PaymentMethodId == cashId))
        {
            ctx.PointOfSalePaymentMethods.Add(new PointOfSalePaymentMethod
            {
                PointOfSaleId = posId,
                PaymentMethodId = cashId,
                IsActive = true
            });
            await ctx.SaveChangesAsync();
        }
    }

    private async Task<CashRegisterStatusDto> GetStatusAsync(Guid posId)
    {
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        return await sut.GetStatusAsync(posId, _operator.Id, false);
    }

    private async Task<Product> CreateProductAsync(decimal price, string sku)
    {
        using var mother = new TestDataMother(_factory.Services);
        return await mother.Product().WithSku(sku).WithName($"Product {sku}").WithPrice(price).CreateAsync();
    }

    private async Task<GiftCardDetailDto> IssueGiftCardAsync(Guid posId, decimal nominal)
    {
        using var scope = _factory.Services.CreateScope();
        var giftCards = scope.ServiceProvider.GetRequiredService<IGiftCardService>();
        var result = await giftCards.IssueAsync(new IssueGiftCardRequest
        {
            PointOfSaleId = posId,
            NominalAmount = nominal,
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            PaymentMethodId = _cash.Id
        }, _operator.Id, false, null);
        result.Success.Should().BeTrue(result.ErrorMessage);
        return result.Card!;
    }

    private async Task<CreateBulkSalesResult> BulkSaleAsync(
        Guid posId,
        Guid productId,
        string cardCode,
        bool fullyCovered)
    {
        using var scope = _factory.Services.CreateScope();
        using var mother = new TestDataMother(scope.ServiceProvider);
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (!await ctx.Inventories.AnyAsync(i => i.ProductId == productId && i.PointOfSaleId == posId))
            await mother.Inventory().WithProduct(productId).WithPointOfSale(posId).WithQuantity(10).CreateAsync();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        return await sales.CreateBulkSalesAsync(new CreateBulkSalesRequest
        {
            PointOfSaleId = posId,
            PaymentMethodId = fullyCovered ? _giftPay.Id : _cash.Id,
            GiftCardCodes = [cardCode],
            Lines = [new BulkSaleLineRequest { ProductId = productId, Quantity = 1 }]
        }, _operator.Id, false);
    }

    private async Task AssignOperatorAsync(Guid posId)
    {
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var exists = await ctx.UserPointOfSales.AnyAsync(u => u.UserId == _operator.Id && u.PointOfSaleId == posId);
        if (!exists)
        {
            ctx.UserPointOfSales.Add(new UserPointOfSale
            {
                UserId = _operator.Id,
                PointOfSaleId = posId,
                IsActive = true,
                AssignedAt = DateTime.UtcNow
            });
            await ctx.SaveChangesAsync();
        }
    }

    private async Task SeedInventoryAsync(Guid posId)
    {
        await SeedInventoryForProductAsync(posId, _product.Id);
    }

    private async Task SeedInventoryForProductAsync(Guid posId, Guid productId)
    {
        using var scope = _factory.Services.CreateScope();
        using var mother = new TestDataMother(scope.ServiceProvider);
        await mother.Inventory().WithProduct(productId).WithPointOfSale(posId).WithQuantity(10).CreateAsync();
    }

    private async Task OpenSessionAsync(Guid posId, decimal amount)
    {
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        await sut.OpenAsync(posId, new CashCountRequest { CountedAmount = amount }, _operator.Id, false);
    }

    private async Task OpenSessionAfterCloseAsync(Guid posId, decimal amount)
    {
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        var request = new CashCountRequest { CountedAmount = amount };
        try
        {
            await sut.OpenAsync(posId, request, _operator.Id, false);
        }
        catch (CashRegisterDiscrepancyException)
        {
            request.ConfirmDiscrepancy = true;
            request.Comment = "Apertura con contaje distinto al cierre anterior";
            await sut.OpenAsync(posId, request, _operator.Id, false);
        }
    }

    private async Task OpenAndCloseAsync(Guid posId, decimal openAmount, decimal closeAmount)
    {
        await OpenSessionAsync(posId, openAmount);
        await CloseSessionAsync(posId, closeAmount);
    }

    private async Task CloseSessionAsync(Guid posId, decimal closeAmount)
    {
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        await sut.CloseAsync(posId, new CashCountRequest { CountedAmount = closeAmount }, _operator.Id, false);
    }

    private async Task CloseSessionWithDiscrepancyAsync(Guid posId, decimal closeAmount, string comment)
    {
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        await sut.CloseAsync(posId, new CashCountRequest
        {
            CountedAmount = closeAmount,
            ConfirmDiscrepancy = true,
            Comment = comment
        }, _operator.Id, false);
    }

    private async Task OpenAndCloseWithIssueAsync(Guid posId, decimal nominal)
    {
        await OpenSessionAsync(posId, 0m);
        await IssueGiftCardAsync(posId, nominal);
        using var scope = _factory.Services.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<ICashRegisterService>();
        await sut.CloseAsync(posId, new CashCountRequest { CountedAmount = nominal }, _operator.Id, false);
    }

    private async Task<GiftCardDetailDto> GetIssuedCardAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cardId = await ctx.GiftCards.OrderByDescending(g => g.CreatedAt).Select(g => g.Id).FirstAsync();
        var giftCards = scope.ServiceProvider.GetRequiredService<IGiftCardService>();
        return (await giftCards.GetDetailAsync(cardId, _operator.Id, false))!;
    }
}