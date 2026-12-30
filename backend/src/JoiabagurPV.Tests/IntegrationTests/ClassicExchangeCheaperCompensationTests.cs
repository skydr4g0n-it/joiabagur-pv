using FluentAssertions;
using JoiabagurPV.Application.DTOs.GiftCards;
using JoiabagurPV.Application.DTOs.Returns;
using JoiabagurPV.Application.DTOs.Sales;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Constants;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Infrastructure.Data;
using JoiabagurPV.Tests.TestHelpers.Mothers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class ClassicExchangeCheaperCompensationTests : IAsyncLifetime
{
    private readonly ApiWebApplicationFactory _factory;
    private PointOfSale _pos = null!;
    private User _operator = null!;
    private PaymentMethod _cash = null!;
    private PaymentMethod _bizum = null!;
    private PaymentMethod _giftPay = null!;
    private Product _product = null!;
    private Guid _adminId;

    public ClassicExchangeCheaperCompensationTests(ApiWebApplicationFactory factory) => _factory = factory;

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        using var mother = new TestDataMother(_factory.Services);
        _pos = await mother.PointOfSale().WithCode("CECC").WithName("Cheaper exchange POS").CreateAsync();
        _cash = await mother.Context.PaymentMethods.FirstAsync(pm => pm.Code == "CASH");
        _bizum = await mother.PaymentMethod().WithCode("BIZUM-CEC").WithName("Bizum CEC").CreateAsync();
        _giftPay = await mother.Context.PaymentMethods.FirstAsync(pm => pm.Code == GiftCardConstants.GiftCardPaymentMethodCode);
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
        await GiftCardSeedHelper.EnsureGiftCardMethodAssignedToPosAsync(mother.Context, _giftPay.Id, _pos.Id, NullLogger.Instance);
        _operator = await mother.User().WithUsername("ceccop").AsOperator().AssignedTo(_pos.Id).CreateAsync();
        _adminId = await mother.Context.Users.Where(u => u.Username == "admin").Select(u => u.Id).FirstAsync();
        _product = await mother.Product().WithSku("CEC-PRD").WithName("CEC product").WithPrice(40m).CreateAsync();
        await mother.Inventory().WithProduct(_product.Id).WithPointOfSale(_pos.Id).WithQuantity(20).CreateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static DateOnly ValidExpiry() => DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));

    private ReturnGiftCardSettlementRequest ValidGiftCardSettlement(string? holder = null) =>
        new() { ExpiryDate = ValidExpiry(), HolderName = holder };

    [Fact]
    public async Task CreateReturn_ExchangeCheaperNone_StoresDifferenceWithoutRefundOrCard()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-30", 30m);
        var result = await CreateExchangeAsync(sale.Id, replacement.Id,
            differenceCompensation: ClassicExchangeDifferenceCompensation.None);
        result.Success.Should().BeTrue();
        result.SettlementGiftCardId.Should().BeNull();
        result.ExchangeCashDue.Should().Be(0m);

        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var op = await ctx.ClassicExchangeOperations.FirstAsync(o => o.ReturnIdsCsv.Contains(result.Return!.Id.ToString()));
        op.DifferenceAmount.Should().Be(10m);
        op.DifferenceCompensation.Should().Be(ClassicExchangeDifferenceCompensation.None);
        op.DifferenceGiftCardId.Should().BeNull();
        op.DifferenceRefundPaymentMethodId.Should().BeNull();
        var ret = await ctx.Returns.FirstAsync(r => r.Id == result.Return.Id);
        ret.RefundPaymentMethodId.Should().BeNull();
        ret.SettlementGiftCardId.Should().BeNull();
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperOmittedCompensation_TreatedAsNone()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-30B", 30m);
        var result = await CreateExchangeAsync(sale.Id, replacement.Id, differenceCompensation: null);
        result.Success.Should().BeTrue();
        using var scope = _factory.Services.CreateScope();
        var op = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().ClassicExchangeOperations
            .FirstAsync(o => o.ReturnIdsCsv.Contains(result.Return!.Id.ToString()));
        op.DifferenceCompensation.Should().Be(ClassicExchangeDifferenceCompensation.None);
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperGiftCard_CreatesDifferenceCardWithoutSale()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-25", 25m);
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var sysProductId = await ctx.Products.Where(p => p.SystemProductKind == SystemProductKind.GiftCard)
            .Select(p => p.Id).FirstAsync();
        var issuanceBefore = await ctx.Sales.CountAsync(s => s.ProductId == sysProductId);

        var result = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.GiftCard, ValidGiftCardSettlement("Holder"));
        result.Success.Should().BeTrue();
        result.SettlementGiftCardId.Should().NotBeNull();
        (await ctx.Sales.CountAsync(s => s.ProductId == sysProductId)).Should().Be(issuanceBefore);
        var card = await ctx.GiftCards.FirstAsync(g => g.Id == result.SettlementGiftCardId);
        card.NominalAmount.Should().Be(15m);
        card.SpendableBalance.Should().Be(15m);
        card.IssuanceSaleId.Should().BeNull();
        card.Origin.Should().Be(GiftCardOrigin.Return);
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperGiftCard_AllowsNullHolder()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-28", 28m);
        var result = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.GiftCard, ValidGiftCardSettlement());
        result.Success.Should().BeTrue();
        using var scope = _factory.Services.CreateScope();
        var card = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().GiftCards
            .FirstAsync(g => g.Id == result.SettlementGiftCardId);
        card.HolderName.Should().BeNull();
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperGiftCard_OneCentDifference()
    {
        var product = await CreateProductAsync("CEC-40.01", 40.01m);
        var sale = await CreateCashSaleForProductAsync(product.Id);
        var replacement = await CreateProductAsync("CEC-40.00", 40.00m);
        var result = await CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            GiftCardSettlement = ValidGiftCardSettlement(),
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                DifferenceCompensation = ClassicExchangeDifferenceCompensation.GiftCard,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = replacement.Id, Quantity = 1 }]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Id, Quantity = 1 }]
        });
        result.Success.Should().BeTrue();
        using var scope = _factory.Services.CreateScope();
        var card = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().GiftCards
            .FirstAsync(g => g.Id == result.SettlementGiftCardId);
        card.NominalAmount.Should().Be(0.01m);
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperGiftCardMissingExpiry_Rejected()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-31", 31m);
        var result = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.GiftCard, giftCard: null);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Debe indicar los datos de la tarjeta regalo.");
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperGiftCardExpiryToday_Rejected()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-32", 32m);
        var result = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.GiftCard,
            new ReturnGiftCardSettlementRequest { ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow) });
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("La fecha de caducidad debe ser posterior a hoy.");
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperGiftCardHolderTooLong_Rejected()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-33", 33m);
        var result = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.GiftCard,
            new ReturnGiftCardSettlementRequest
            {
                ExpiryDate = ValidExpiry(),
                HolderName = new string('x', 101)
            });
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("El nombre del titular no puede exceder 100 caracteres.");
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperMoneyRefund_RefundsDifferenceOnly()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-22", 22m);
        var result = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.MoneyRefund,
            refundPaymentMethodId: _bizum.Id);
        result.Success.Should().BeTrue();
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var ret = await ctx.Returns.FirstAsync(r => r.Id == result.Return!.Id);
        ret.RefundPaymentMethodId.Should().Be(_bizum.Id);
        var op = await ctx.ClassicExchangeOperations.FirstAsync(o => o.Id == ret.ClassicExchangeOperationId);
        op.DifferenceAmount.Should().Be(18m);
        op.DifferenceRefundPaymentMethodId.Should().Be(_bizum.Id);
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperMoneyRefundMissingMethod_Rejected()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-21", 21m);
        var result = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.MoneyRefund, refundPaymentMethodId: null);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Debe seleccionar un método de pago para el reembolso.");
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperMoneyRefundGiftCardMethod_Rejected()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-20", 20m);
        var result = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.MoneyRefund, refundPaymentMethodId: _giftPay.Id);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("No se puede reembolsar con el método de tarjeta regalo.");
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperMoneyRefundInactiveMethod_Rejected()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-19", 19m);
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var link = await ctx.PointOfSalePaymentMethods.FirstAsync(a =>
            a.PointOfSaleId == _pos.Id && a.PaymentMethodId == _bizum.Id);
        link.IsActive = false;
        await ctx.SaveChangesAsync();
        try
        {
            var result = await CreateExchangeAsync(sale.Id, replacement.Id,
                ClassicExchangeDifferenceCompensation.MoneyRefund, refundPaymentMethodId: _bizum.Id);
            result.Success.Should().BeFalse();
        }
        finally
        {
            link.IsActive = true;
            await ctx.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task CreateReturn_ExchangeSamePriceCompensation_Rejected()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-40B", 40m);
        var result = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.GiftCard, ValidGiftCardSettlement());
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("No se puede compensar una diferencia cuando el cambio no es más barato.");
    }

    [Fact]
    public async Task CreateReturn_ExchangeDearerCompensation_Rejected()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-90", 90m);
        var result = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.MoneyRefund, refundPaymentMethodId: _cash.Id);
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("No se puede compensar una diferencia cuando el cambio no es más barato.");
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperMultiSale_CardUsesSnapshotSum()
    {
        var sale1 = await CreateCashSaleAsync();
        var sale2 = await CreateCashSaleAsync();
        using (var scope = _factory.Services.CreateScope())
        {
            var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var row = await ctx.Sales.FirstAsync(s => s.Id == sale2.Id);
            row.Price = 30m;
            await ctx.SaveChangesAsync();
        }

        var replacement = await CreateProductAsync("CEC-50", 50m);
        var result = await CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 2,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            GiftCardSettlement = ValidGiftCardSettlement(),
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                DifferenceCompensation = ClassicExchangeDifferenceCompensation.GiftCard,
                NewProducts = [new ClassicExchangeReplacementRequest { ProductId = replacement.Id, Quantity = 1 }]
            },
            SaleAssociations =
            [
                new SaleAssociationRequest { SaleId = sale1.Id, Quantity = 1 },
                new SaleAssociationRequest { SaleId = sale2.Id, Quantity = 1 }
            ]
        });
        result.Success.Should().BeTrue();
        using var check = _factory.Services.CreateScope();
        var card = await check.ServiceProvider.GetRequiredService<ApplicationDbContext>().GiftCards
            .FirstAsync(g => g.Id == result.SettlementGiftCardId);
        card.NominalAmount.Should().Be(20m);
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperTwoReplacements_RefundsCombinedDifference()
    {
        var sale = await CreateCashSaleAsync();
        var cheapA = await CreateProductAsync("CEC-8A", 8m);
        var cheapB = await CreateProductAsync("CEC-8B", 8m);
        var result = await CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            RefundPaymentMethodId = _cash.Id,
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                DifferenceCompensation = ClassicExchangeDifferenceCompensation.MoneyRefund,
                NewProducts =
                [
                    new ClassicExchangeReplacementRequest { ProductId = cheapA.Id, Quantity = 1 },
                    new ClassicExchangeReplacementRequest { ProductId = cheapB.Id, Quantity = 1 }
                ]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = sale.Id, Quantity = 1 }]
        });
        result.Success.Should().BeTrue();
        using var scope = _factory.Services.CreateScope();
        var op = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().ClassicExchangeOperations
            .FirstAsync(o => o.ReturnIdsCsv.Contains(result.Return!.Id.ToString()));
        op.DifferenceAmount.Should().Be(24m);
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaperFindingPrice_UsesPlannedTotal()
    {
        var world = await SeedPendantWorldAsync();
        var replacement = await CreateProductOnPosAsync(world.Pos.Id, "CEC-FND-R", 100m);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var origin = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = world.Product.Id,
            PointOfSaleId = world.Pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 1,
            ComponentId = world.Dearer.Id
        }, _adminId, true);
        origin.Success.Should().BeTrue(origin.ErrorMessage);

        var result = await CreateReturnAsAdminAsync(new CreateReturnRequest
        {
            ProductId = world.Product.Id,
            PointOfSaleId = world.Pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            GiftCardSettlement = ValidGiftCardSettlement(),
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                DifferenceCompensation = ClassicExchangeDifferenceCompensation.GiftCard,
                NewProducts =
                [
                    new ClassicExchangeReplacementRequest { ProductId = replacement.Id, Quantity = 1 }
                ]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = origin.Sale!.Id, Quantity = 1 }]
        });
        result.Success.Should().BeTrue(result.ErrorMessage);
        using var check = _factory.Services.CreateScope();
        var card = await check.ServiceProvider.GetRequiredService<ApplicationDbContext>().GiftCards
            .FirstAsync(g => g.Id == result.SettlementGiftCardId);
        card.NominalAmount.Should().Be(10m);
    }

    [Fact]
    public async Task CreateReturn_ExchangeCheaper_RestoresReturnedStockAndDecrementsReplacement()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-STK", 30m, initialQty: 5);
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var returnedBefore = await ctx.Inventories
            .Where(i => i.ProductId == _product.Id && i.PointOfSaleId == _pos.Id).Select(i => i.Quantity).FirstAsync();
        var replacementBefore = await ctx.Inventories
            .Where(i => i.ProductId == replacement.Id && i.PointOfSaleId == _pos.Id).Select(i => i.Quantity).FirstAsync();

        var result = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.None);
        result.Success.Should().BeTrue();

        var returnedAfter = await ctx.Inventories
            .Where(i => i.ProductId == _product.Id && i.PointOfSaleId == _pos.Id).Select(i => i.Quantity).FirstAsync();
        var replacementAfter = await ctx.Inventories
            .Where(i => i.ProductId == replacement.Id && i.PointOfSaleId == _pos.Id).Select(i => i.Quantity).FirstAsync();
        returnedAfter.Should().Be(returnedBefore + 1);
        replacementAfter.Should().Be(replacementBefore - 1);
    }

    [Fact]
    public async Task GetReturnsHistory_ExchangeCheaperGiftCard_IncludesCompensation()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-HIST", 25m);
        var created = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.GiftCard, ValidGiftCardSettlement());
        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var history = await returns.GetReturnsHistoryAsync(new ReturnsHistoryFilterRequest
        {
            Page = 1,
            PageSize = 20,
            PointOfSaleId = _pos.Id
        }, _operator.Id, false);
        var item = history.Returns.Should().ContainSingle(r => r.Id == created.Return!.Id).Subject;
        item.ExchangeDifferenceAmount.Should().Be(15m);
        item.ExchangeDifferenceCompensation.Should().Be(ClassicExchangeDifferenceCompensation.GiftCard);
        item.SettlementGiftCardId.Should().Be(created.SettlementGiftCardId);
    }

    [Fact]
    public async Task GetReturnById_ExchangeCheaperMoneyRefund_IncludesMethodAndDifference()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-DTL", 22m);
        var created = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.MoneyRefund, refundPaymentMethodId: _bizum.Id);
        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var detail = await returns.GetReturnByIdAsync(created.Return!.Id, _operator.Id, false);
        detail!.ExchangeDifferenceAmount.Should().Be(18m);
        detail.ExchangeDifferenceCompensation.Should().Be(ClassicExchangeDifferenceCompensation.MoneyRefund);
        detail.RefundPaymentMethodId.Should().Be(_bizum.Id);
        detail.RefundPaymentMethodName.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetReturnById_ExchangeCheaperNone_IncludesDifference()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-NONE", 35m);
        var created = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.None);
        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var detail = await returns.GetReturnByIdAsync(created.Return!.Id, _operator.Id, false);
        detail!.ExchangeDifferenceAmount.Should().Be(5m);
        detail.ExchangeDifferenceCompensation.Should().Be(ClassicExchangeDifferenceCompensation.None);
    }

    [Fact]
    public async Task Redeem_ExchangeDifferenceCard_SpendableGoesToZero()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-RDM", 30m);
        var created = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.GiftCard, ValidGiftCardSettlement());
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var code = await ctx.GiftCards.Where(g => g.Id == created.SettlementGiftCardId).Select(g => g.Code).FirstAsync();
        var redeemProduct = await CreateProductAsync("CEC-RDM-P", 10m);
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var bulk = await sales.CreateBulkSalesAsync(new CreateBulkSalesRequest
        {
            PointOfSaleId = _pos.Id,
            PaymentMethodId = _giftPay.Id,
            GiftCardCodes = [code],
            Lines = [new BulkSaleLineRequest { ProductId = redeemProduct.Id, Quantity = 1 }]
        }, _operator.Id, false);
        bulk.Success.Should().BeTrue();
        var balance = await ctx.GiftCards.Where(g => g.Id == created.SettlementGiftCardId)
            .Select(g => g.SpendableBalance).FirstAsync();
        balance.Should().Be(0m);
    }

    [Fact]
    public async Task GetGiftCard_ExchangeDifferenceCard_HasNoIssuanceSale()
    {
        var sale = await CreateCashSaleAsync();
        var replacement = await CreateProductAsync("CEC-GCD", 31m);
        var created = await CreateExchangeAsync(sale.Id, replacement.Id,
            ClassicExchangeDifferenceCompensation.GiftCard, ValidGiftCardSettlement());
        using var scope = _factory.Services.CreateScope();
        var giftCards = scope.ServiceProvider.GetRequiredService<IGiftCardService>();
        var detail = await giftCards.GetDetailAsync(created.SettlementGiftCardId!.Value, _operator.Id, false);
        detail!.IssuanceSaleId.Should().BeNull();
        detail.NominalAmount.Should().Be(9m);
    }

    private async Task<CreateReturnResult> CreateExchangeAsync(
        Guid saleId,
        Guid replacementProductId,
        ClassicExchangeDifferenceCompensation? differenceCompensation = null,
        ReturnGiftCardSettlementRequest? giftCard = null,
        Guid? refundPaymentMethodId = null) =>
        await CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = _product.Id,
            PointOfSaleId = _pos.Id,
            Quantity = 1,
            Category = ReturnCategory.Defectuoso,
            SettlementType = ReturnSettlementType.Exchange,
            RefundPaymentMethodId = refundPaymentMethodId,
            GiftCardSettlement = giftCard,
            Exchange = new ClassicExchangeSettlementRequest
            {
                PaymentMethodId = _cash.Id,
                DifferenceCompensation = differenceCompensation,
                NewProducts =
                [
                    new ClassicExchangeReplacementRequest { ProductId = replacementProductId, Quantity = 1 }
                ]
            },
            SaleAssociations = [new SaleAssociationRequest { SaleId = saleId, Quantity = 1 }]
        });

    private async Task<CreateReturnResult> CreateReturnAsync(CreateReturnRequest request)
    {
        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        return await returns.CreateReturnAsync(request, _operator.Id, false);
    }

    private async Task<CreateReturnResult> CreateReturnAsAdminAsync(CreateReturnRequest request)
    {
        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        return await returns.CreateReturnAsync(request, _adminId, true);
    }

    private async Task<Product> CreateProductAsync(string sku, decimal price, int initialQty = 10) =>
        await CreateProductOnPosAsync(_pos.Id, sku, price, initialQty);

    private async Task<Product> CreateProductOnPosAsync(Guid posId, string sku, decimal price, int initialQty = 10)
    {
        using var mother = new TestDataMother(_factory.Services);
        var product = await mother.Product().WithSku(sku).WithName(sku).WithPrice(price).CreateAsync();
        await mother.Inventory().WithProduct(product.Id).WithPointOfSale(posId).WithQuantity(initialQty).CreateAsync();
        return product;
    }

    private async Task<Sale> CreateCashSaleAsync() => await CreateCashSaleForProductAsync(_product.Id);

    private async Task<Sale> CreateCashSaleForProductAsync(Guid productId)
    {
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var result = await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = productId,
            PointOfSaleId = _pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = 1
        }, _operator.Id, false);
        result.Success.Should().BeTrue();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Sales
            .FirstAsync(s => s.Id == result.Sale!.Id);
    }

    private async Task<PendantWorld> SeedPendantWorldAsync()
    {
        using var mother = new TestDataMother(_factory.Services);
        var pos = await mother.PointOfSale().WithCode("CEC-PND").WithName("Pendant POS").CreateAsync();
        using (var scope = _factory.Services.CreateScope())
        {
            var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var stored = await ctx.PointOfSales.FirstAsync(p => p.Id == pos.Id);
            stored.AllowComponentSelection = true;
            ctx.PointOfSalePaymentMethods.Add(new PointOfSalePaymentMethod
            {
                PointOfSaleId = pos.Id,
                PaymentMethodId = _cash.Id,
                IsActive = true
            });
            await ctx.SaveChangesAsync();
        }

        using var scope2 = _factory.Services.CreateScope();
        var ctx2 = scope2.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var pieceId = await ctx2.JewelryPieceTypes.Where(t => t.Code == "colgante").Select(t => t.Id).FirstOrDefaultAsync();
        if (pieceId == Guid.Empty)
        {
            var pieceType = new JewelryPieceType
            {
                Code = "colgante",
                DisplayName = "Colgante",
                SortOrder = 1
            };
            ctx2.JewelryPieceTypes.Add(pieceType);
            await ctx2.SaveChangesAsync();
            pieceId = pieceType.Id;
        }
        var product = new Product
        {
            SKU = "CEC-COLG",
            Name = "Colgante CEC",
            Price = 100m,
            IsActive = true,
            JewelryPieceTypeId = pieceId
        };
        ctx2.Products.Add(product);
        await ctx2.SaveChangesAsync();
        await mother.Inventory().WithProduct(product.Id).WithPointOfSale(pos.Id).WithQuantity(5).CreateAsync();

        var defaultChain = new ProductComponent
        {
            Description = "Cadena base CEC",
            Kind = ProductComponentKind.Cadena,
            SalePrice = 0m,
            CostPrice = 1m,
            IsActive = true
        };
        var dearer = new ProductComponent
        {
            Description = "Cadena +10 CEC",
            Kind = ProductComponentKind.Cadena,
            SalePrice = 10m,
            CostPrice = 1m,
            IsActive = true
        };
        ctx2.ProductComponents.AddRange(defaultChain, dearer);
        await ctx2.SaveChangesAsync();
        ctx2.ProductComponentAssignments.AddRange(
            new ProductComponentAssignment
            {
                ProductId = product.Id,
                ComponentId = defaultChain.Id,
                Quantity = 1,
                CostPrice = 1m,
                SalePrice = 0m,
                IsDefault = true
            },
            new ProductComponentAssignment
            {
                ProductId = product.Id,
                ComponentId = dearer.Id,
                Quantity = 1,
                CostPrice = 1m,
                SalePrice = 10m,
                IsDefault = false
            });
        ctx2.ComponentInventories.AddRange(
            new ComponentInventory { ComponentId = defaultChain.Id, PointOfSaleId = pos.Id, Quantity = 5, IsActive = true },
            new ComponentInventory { ComponentId = dearer.Id, PointOfSaleId = pos.Id, Quantity = 5, IsActive = true });
        await ctx2.SaveChangesAsync();

        return new PendantWorld(pos, product, dearer);
    }

    private sealed record PendantWorld(PointOfSale Pos, Product Product, ProductComponent Dearer);
}