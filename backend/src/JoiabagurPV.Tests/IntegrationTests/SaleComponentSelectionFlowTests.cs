using FluentAssertions;
using JoiabagurPV.Application.DTOs.GiftCards;
using JoiabagurPV.Application.DTOs.Inventory;
using JoiabagurPV.Application.DTOs.Returns;
using JoiabagurPV.Application.DTOs.Sales;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Infrastructure.Data;
using JoiabagurPV.Tests.TestHelpers.Mothers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public class SaleComponentSelectionFlowTests : IAsyncLifetime
{
    private readonly ApiWebApplicationFactory _factory;
    private PaymentMethod _cash = null!;
    private Guid _adminId;

    public SaleComponentSelectionFlowTests(ApiWebApplicationFactory factory) => _factory = factory;

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        _cash = await ctx.PaymentMethods.FirstAsync(pm => pm.Code == "CASH");
        _adminId = await ctx.Users.Where(u => u.Username == "admin").Select(u => u.Id).FirstAsync();
        if (!await ctx.JewelryPieceTypes.AnyAsync())
        {
            ctx.JewelryPieceTypes.AddRange(
                new JewelryPieceType { Code = "anillo", DisplayName = "Anillo", SortOrder = 1 },
                new JewelryPieceType { Code = "pulsera", DisplayName = "Pulsera", SortOrder = 2 },
                new JewelryPieceType { Code = "colgante", DisplayName = "Colgante", SortOrder = 3 },
                new JewelryPieceType { Code = "pendientes", DisplayName = "Pendientes", SortOrder = 4 });
            await ctx.SaveChangesAsync();
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CreateSale_WithChain_DecrementsComponentAndSnapshotsDelta()
    {
        var world = await SeedPendantAsync(selection: true, productQty: 5, defaultQty: 5, dearerQty: 5, official: 100m, defaultSale: 10m, dearerSale: 20m);

        var result = await SellAsync(world, world.Dearer.Id, 2, declined: false);

        result.Success.Should().BeTrue(result.ErrorMessage);
        result.Sale!.Price.Should().Be(110m);
        result.Sale.ComponentId.Should().Be(world.Dearer.Id);
        result.Sale.ComponentPriceDelta.Should().Be(10m);
        (await ComponentQty(world.Pos.Id, world.Dearer.Id)).Should().Be(3);
        (await ProductQty(world.Pos.Id, world.Product.Id)).Should().Be(3);
    }

    [Fact]
    public async Task CreateSale_NoChain_SubtractsDefaultAndSkipsComponentStock()
    {
        var world = await SeedPendantAsync(selection: true, productQty: 4, defaultQty: 4, dearerQty: 4, official: 100m, defaultSale: 10m, dearerSale: 20m);
        var before = await ComponentQty(world.Pos.Id, world.DefaultChain.Id);

        var result = await SellAsync(world, null, 1, declined: true);

        result.Success.Should().BeTrue(result.ErrorMessage);
        result.Sale!.Price.Should().Be(90m);
        result.Sale.ComponentId.Should().BeNull();
        result.Sale.ComponentPriceDelta.Should().Be(-10m);
        (await ComponentQty(world.Pos.Id, world.DefaultChain.Id)).Should().Be(before);
    }

    [Fact]
    public async Task CreateSale_FlagOff_DecrementsOnlyFinding()
    {
        var world = await SeedBraceletAsync(selection: false, productQty: 5, threadQty: 5, isDefault: false, official: 25m);

        var result = await SellAsync(world.Pos, world.Product, null, 2, declined: false);

        result.Success.Should().BeTrue(result.ErrorMessage);
        result.Sale!.Price.Should().Be(25m);
        result.Sale.ComponentId.Should().Be(world.Thread.Id);
        result.Sale.ComponentPriceDelta.Should().Be(0m);
        (await ComponentQty(world.Pos.Id, world.Thread.Id)).Should().Be(3);
        (await ProductQty(world.Pos.Id, world.Product.Id)).Should().Be(3);
    }

    [Fact]
    public async Task Sell_SeveralThreadsAndNoDefault_NamesBraceletFinding()
    {
        var world = await SeedBraceletAsync(selection: false, productQty: 4, threadQty: 4, isDefault: false, official: 25m, threadName: "Hilo A");
        await AddFindingAsync(world.Product, world.Pos, ProductComponentKind.Hilo, "Hilo B", 5m, 4, false);
        var productBefore = await ProductQty(world.Pos.Id, world.Product.Id);
        var threadBefore = await ComponentQty(world.Pos.Id, world.Thread.Id);

        var result = await SellAsync(world.Pos, world.Product, world.Thread.Id, 1, declined: false);

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be($"El producto '{world.Product.Name}' tiene más de un componente de tipo Fornitura de pulsera/tobillera y ninguno está marcado como predeterminado.");
        (await ProductQty(world.Pos.Id, world.Product.Id)).Should().Be(productBefore);
        (await ComponentQty(world.Pos.Id, world.Thread.Id)).Should().Be(threadBefore);
    }

    [Fact]
    public async Task CreateSale_FlagOffSeveralWithoutDefault_ReturnsSpecificError()
    {
        var world = await SeedPendantAsync(selection: false, productQty: 4, defaultQty: 4, dearerQty: 4, official: 100m, defaultSale: 10m, dearerSale: 20m, markDefault: false, productName: "Colgante X");
        var productBefore = await ProductQty(world.Pos.Id, world.Product.Id);
        var chainBefore = await ComponentQty(world.Pos.Id, world.DefaultChain.Id);

        var result = await SellAsync(world, world.DefaultChain.Id, 1, declined: false);

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("El producto 'Colgante X' tiene más de un componente de tipo Fornitura de colgante y ninguno está marcado como predeterminado.");
        (await ProductQty(world.Pos.Id, world.Product.Id)).Should().Be(productBefore);
        (await ComponentQty(world.Pos.Id, world.DefaultChain.Id)).Should().Be(chainBefore);
    }

    [Fact]
    public async Task CreateSale_ShortComponent_ReturnsSpecificErrorAndRollsBack()
    {
        var world = await SeedBraceletAsync(selection: false, productQty: 5, threadQty: 1, isDefault: false, official: 25m, threadName: "Hilo rojo");
        var productBefore = await ProductQty(world.Pos.Id, world.Product.Id);

        var result = await SellAsync(world.Pos, world.Product, null, 2, declined: false);

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Stock insuficiente de 'Hilo rojo'. Disponible: 1, Solicitado: 2.");
        (await ProductQty(world.Pos.Id, world.Product.Id)).Should().Be(productBefore);
        (await ComponentQty(world.Pos.Id, world.Thread.Id)).Should().Be(1);
        await using var scope = _factory.Services.CreateAsyncScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await ctx.Sales.CountAsync(s => s.ProductId == world.Product.Id)).Should().Be(0);
    }

    [Fact]
    public async Task CreateBulk_ShortComponent_PersistsNothing()
    {
        var world = await SeedPendantAsync(selection: true, productQty: 5, defaultQty: 5, dearerQty: 1, official: 100m, defaultSale: 10m, dearerSale: 20m);
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        var result = await sales.CreateBulkSalesAsync(new CreateBulkSalesRequest
        {
            PointOfSaleId = world.Pos.Id,
            PaymentMethodId = _cash.Id,
            Lines =
            [
                new() { ProductId = world.Product.Id, Quantity = 1, ComponentId = world.DefaultChain.Id },
                new() { ProductId = world.Product.Id, Quantity = 2, ComponentId = world.Dearer.Id }
            ]
        }, _adminId, true);

        result.Success.Should().BeFalse();
        (await ProductQty(world.Pos.Id, world.Product.Id)).Should().Be(5);
        (await ComponentQty(world.Pos.Id, world.DefaultChain.Id)).Should().Be(5);
        (await ComponentQty(world.Pos.Id, world.Dearer.Id)).Should().Be(1);
        await using var check = _factory.Services.CreateAsyncScope();
        var ctx = check.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        (await ctx.Sales.CountAsync(s => s.ProductId == world.Product.Id)).Should().Be(0);
    }

    [Fact]
    public async Task CreateReturn_Partial_RestoresSameComponentQuantity()
    {
        var world = await SeedPendantAsync(selection: true, productQty: 5, defaultQty: 5, dearerQty: 1, official: 100m, defaultSale: 10m, dearerSale: 20m);
        var sale = await SellAsync(world, world.DefaultChain.Id, 3, declined: false);
        sale.Success.Should().BeTrue(sale.ErrorMessage);

        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var result = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = world.Product.Id,
            PointOfSaleId = world.Pos.Id,
            SettlementType = ReturnSettlementType.MoneyRefund,
            RefundPaymentMethodId = _cash.Id,
            Quantity = 2,
            Category = ReturnCategory.Defectuoso,
            SaleAssociations = [new() { SaleId = sale.Sale!.Id, Quantity = 2 }]
        }, _adminId, true);

        result.Success.Should().BeTrue(result.ErrorMessage);
        (await ProductQty(world.Pos.Id, world.Product.Id)).Should().Be(4);
        (await ComponentQty(world.Pos.Id, world.DefaultChain.Id)).Should().Be(4);
    }

    [Fact]
    public async Task CreateReturn_TwoSales_RestoresEachComponent()
    {
        var world = await SeedBraceletAsync(selection: true, productQty: 5, threadQty: 3, isDefault: true, official: 25m, threadName: "Hilo A");
        var hiloB = await AddFindingAsync(world.Product, world.Pos, ProductComponentKind.Hilo, "Hilo B", 3m, 3, false);
        var saleA = await SellAsync(world.Pos, world.Product, world.Thread.Id, 1, false);
        var saleB = await SellAsync(world.Pos, world.Product, hiloB.Id, 1, false);
        saleA.Success.Should().BeTrue(saleA.ErrorMessage);
        saleB.Success.Should().BeTrue(saleB.ErrorMessage);

        using var scope = _factory.Services.CreateScope();
        var returns = scope.ServiceProvider.GetRequiredService<IReturnService>();
        var result = await returns.CreateReturnAsync(new CreateReturnRequest
        {
            ProductId = world.Product.Id,
            PointOfSaleId = world.Pos.Id,
            SettlementType = ReturnSettlementType.MoneyRefund,
            RefundPaymentMethodId = _cash.Id,
            Quantity = 2,
            Category = ReturnCategory.Defectuoso,
            SaleAssociations =
            [
                new() { SaleId = saleA.Sale!.Id, Quantity = 1 },
                new() { SaleId = saleB.Sale!.Id, Quantity = 1 }
            ]
        }, _adminId, true);

        result.Success.Should().BeTrue(result.ErrorMessage);
        (await ComponentQty(world.Pos.Id, world.Thread.Id)).Should().Be(3);
        (await ComponentQty(world.Pos.Id, hiloB.Id)).Should().Be(3);
    }

    [Fact]
    public async Task Transfer_Pendant_MovesDefaultChain()
    {
        var world = await SeedPendantAsync(selection: false, productQty: 4, defaultQty: 5, dearerQty: 0, official: 100m, defaultSale: 10m, dearerSale: 20m);
        var destination = await CreatePosAsync("DEST-P", false);
        await AssignPayment(destination.Id);

        var result = await TransferAsync(world.Pos.Id, destination.Id, world.Product.Id, 2);

        result.Success.Should().BeTrue(result.ErrorMessage);
        (await ProductQty(world.Pos.Id, world.Product.Id)).Should().Be(2);
        (await ProductQty(destination.Id, world.Product.Id)).Should().Be(2);
        (await ComponentQty(world.Pos.Id, world.DefaultChain.Id)).Should().Be(3);
        (await ComponentQty(destination.Id, world.DefaultChain.Id)).Should().Be(2);
    }

    [Fact]
    public async Task Transfer_OnlyThreadNotMarkedDefault_MovesThatThread()
    {
        var world = await SeedBraceletAsync(selection: false, productQty: 3, threadQty: 3, isDefault: false, official: 25m);
        var destination = await CreatePosAsync("DEST-H", false);

        var result = await TransferAsync(world.Pos.Id, destination.Id, world.Product.Id, 1);

        result.Success.Should().BeTrue(result.ErrorMessage);
        (await ComponentQty(world.Pos.Id, world.Thread.Id)).Should().Be(2);
        (await ComponentQty(destination.Id, world.Thread.Id)).Should().Be(1);
    }

    [Fact]
    public async Task Transfer_ShortComponent_ReturnsSpecificErrorAndRollsBack()
    {
        var world = await SeedPendantAsync(selection: false, productQty: 4, defaultQty: 1, dearerQty: 0, official: 100m, defaultSale: 10m, dearerSale: 20m, productName: "Colgante X", chainName: "Cadena A");
        var destination = await CreatePosAsync("DEST-S", false);
        var productBefore = await ProductQty(world.Pos.Id, world.Product.Id);

        var result = await TransferAsync(world.Pos.Id, destination.Id, world.Product.Id, 2);

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("No hay stock suficiente de 'Cadena A' para trasladar 'Colgante X'. Disponible: 1, Solicitado: 2.");
        (await ProductQty(world.Pos.Id, world.Product.Id)).Should().Be(productBefore);
        (await ComponentQty(world.Pos.Id, world.DefaultChain.Id)).Should().Be(1);
        (await ProductQty(destination.Id, world.Product.Id)).Should().Be(0);
    }

    [Fact]
    public async Task Exchange_RestoresOriginalChain()
    {
        var world = await SeedPendantAsync(selection: true, productQty: 4, defaultQty: 4, dearerQty: 1, official: 40m, defaultSale: 10m, dearerSale: 20m, chainName: "Cadena A");
        var sale = await SellAsync(world, world.DefaultChain.Id, 1, false);
        sale.Success.Should().BeTrue(sale.ErrorMessage);
        var replacement = await CreateProductAsync("Anillo cambio", "anillo", 30m);
        await AddProductStock(replacement.Id, world.Pos.Id, 2);
        var cardId = await LinkGiftCardAsync(world.Pos.Id, sale.Sale!.Id);

        using var scope = _factory.Services.CreateScope();
        var giftCards = scope.ServiceProvider.GetRequiredService<IGiftCardService>();
        var before = await ComponentQty(world.Pos.Id, world.DefaultChain.Id);
        var result = await giftCards.ExchangeAsync(cardId, new ExchangeGiftCardRequest
        {
            PointOfSaleId = world.Pos.Id,
            PaymentMethodId = _cash.Id,
            ReturnCategory = ReturnCategory.Defectuoso,
            ReturnLines = [new() { SaleId = sale.Sale.Id, Quantity = 1 }],
            NewProducts = [new() { ProductId = replacement.Id, Quantity = 1 }]
        }, _adminId, true, null);

        result.Success.Should().BeTrue(result.ErrorMessage);
        (await ComponentQty(world.Pos.Id, world.DefaultChain.Id)).Should().Be(before + 1);
    }

    [Fact]
    public async Task Exchange_NewPendantWithDearerChain_ChargesDeltaAndDecrementsStock()
    {
        var returned = await CreateProductAsync("Anillo origen", "anillo", 50m);
        var pos = await CreatePosAsync("EX-NEW", true);
        await AssignPayment(pos.Id);
        await AddProductStock(returned.Id, pos.Id, 3);
        var originSale = await SellAsync(pos, returned, null, 1, false);
        originSale.Success.Should().BeTrue(originSale.ErrorMessage);

        var pendant = await SeedPendantOnPosAsync(pos, productQty: 3, defaultQty: 3, dearerQty: 3, official: 100m, defaultSale: 10m, dearerSale: 20m);
        var cardId = await LinkGiftCardAsync(pos.Id, originSale.Sale!.Id);

        using var scope = _factory.Services.CreateScope();
        var giftCards = scope.ServiceProvider.GetRequiredService<IGiftCardService>();
        var result = await giftCards.ExchangeAsync(cardId, new ExchangeGiftCardRequest
        {
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            ReturnCategory = ReturnCategory.Defectuoso,
            ReturnLines = [new() { SaleId = originSale.Sale.Id, Quantity = 1 }],
            NewProducts = [new() { ProductId = pendant.Product.Id, Quantity = 1, ComponentId = pendant.Dearer.Id }]
        }, _adminId, true, null);

        result.Success.Should().BeTrue(result.ErrorMessage);
        await using var check = _factory.Services.CreateAsyncScope();
        var ctx = check.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var newSale = await ctx.Sales.SingleAsync(s => s.Id == result.NewSaleIds.Single());
        newSale.Price.Should().Be(110m);
        newSale.ComponentId.Should().Be(pendant.Dearer.Id);
        newSale.ComponentPriceDelta.Should().Be(10m);
        (await ComponentQty(pos.Id, pendant.Dearer.Id)).Should().Be(2);
    }

    private async Task<CreateSaleResult> SellAsync(PendantWorld world, Guid? componentId, int quantity, bool declined) =>
        await SellAsync(world.Pos, world.Product, componentId, quantity, declined);

    private async Task<CreateSaleResult> SellAsync(PointOfSale pos, Product product, Guid? componentId, int quantity, bool declined)
    {
        using var scope = _factory.Services.CreateScope();
        var sales = scope.ServiceProvider.GetRequiredService<ISalesService>();
        return await sales.CreateSaleAsync(new CreateSaleRequest
        {
            ProductId = product.Id,
            PointOfSaleId = pos.Id,
            PaymentMethodId = _cash.Id,
            Quantity = quantity,
            ComponentId = componentId,
            DeclinedFinding = declined
        }, _adminId, true);
    }

    private async Task<StockTransferResult> TransferAsync(Guid origin, Guid destination, Guid productId, int quantity)
    {
        using var scope = _factory.Services.CreateScope();
        var inventory = scope.ServiceProvider.GetRequiredService<IInventoryService>();
        return await inventory.TransferAsync(new StockTransferRequest
        {
            OriginPointOfSaleId = origin,
            DestinationPointOfSaleId = destination,
            Lines = [new() { ProductId = productId, Quantity = quantity }]
        }, _adminId);
    }

    private async Task<PendantWorld> SeedPendantAsync(
        bool selection,
        int productQty,
        int defaultQty,
        int dearerQty,
        decimal official,
        decimal defaultSale,
        decimal dearerSale,
        bool markDefault = true,
        string? productName = null,
        string? chainName = null)
    {
        var pos = await CreatePosAsync(Guid.NewGuid().ToString("N")[..8], selection);
        await AssignPayment(pos.Id);
        return await SeedPendantOnPosAsync(pos, productQty, defaultQty, dearerQty, official, defaultSale, dearerSale, markDefault, productName, chainName);
    }

    private async Task<PendantWorld> SeedPendantOnPosAsync(
        PointOfSale pos,
        int productQty,
        int defaultQty,
        int dearerQty,
        decimal official,
        decimal defaultSale,
        decimal dearerSale,
        bool markDefault = true,
        string? productName = null,
        string? chainName = null)
    {
        productName ??= "Colgante " + Guid.NewGuid().ToString("N")[..6];
        chainName ??= "Cadena " + Guid.NewGuid().ToString("N")[..6];
        var product = await CreateProductAsync(productName, "colgante", official);
        await AddProductStock(product.Id, pos.Id, productQty);
        var chain = await AddFindingAsync(product, pos, ProductComponentKind.Cadena, chainName, defaultSale, defaultQty, markDefault);
        var dearer = await AddFindingAsync(product, pos, ProductComponentKind.Cadena, "B " + Guid.NewGuid().ToString("N")[..6], dearerSale, dearerQty, false);
        return new PendantWorld(pos, product, chain, dearer);
    }

    private async Task<BraceletWorld> SeedBraceletAsync(
        bool selection,
        int productQty,
        int threadQty,
        bool isDefault,
        decimal official,
        string? threadName = null)
    {
        var pos = await CreatePosAsync(Guid.NewGuid().ToString("N")[..8], selection);
        await AssignPayment(pos.Id);
        threadName ??= "Hilo " + Guid.NewGuid().ToString("N")[..6];
        var product = await CreateProductAsync("Pulsera " + Guid.NewGuid().ToString("N")[..4], "pulsera", official);
        await AddProductStock(product.Id, pos.Id, productQty);
        var thread = await AddFindingAsync(product, pos, ProductComponentKind.Hilo, threadName, 4m, threadQty, isDefault);
        return new BraceletWorld(pos, product, thread);
    }

    private async Task<PointOfSale> CreatePosAsync(string code, bool selection)
    {
        using var mother = new TestDataMother(_factory.Services);
        return await mother.PointOfSale().WithCode(code).WithName(code).CreateAsync()
            .ContinueWith(async t =>
            {
                var pos = await t;
                using var scope = _factory.Services.CreateScope();
                var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var stored = await ctx.PointOfSales.FirstAsync(p => p.Id == pos.Id);
                stored.AllowComponentSelection = selection;
                await ctx.SaveChangesAsync();
                return stored;
            }).Unwrap();
    }

    private async Task AssignPayment(Guid posId)
    {
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        ctx.PointOfSalePaymentMethods.Add(new PointOfSalePaymentMethod
        {
            PointOfSaleId = posId,
            PaymentMethodId = _cash.Id,
            IsActive = true
        });
        await ctx.SaveChangesAsync();
    }

    private async Task<Product> CreateProductAsync(string name, string pieceCode, decimal price)
    {
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var pieceId = await ctx.JewelryPieceTypes.Where(t => t.Code == pieceCode).Select(t => t.Id).FirstAsync();
        var product = new Product
        {
            SKU = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant(),
            Name = name,
            Price = price,
            IsActive = true,
            JewelryPieceTypeId = pieceId
        };
        ctx.Products.Add(product);
        await ctx.SaveChangesAsync();
        return product;
    }

    private async Task AddProductStock(Guid productId, Guid posId, int quantity)
    {
        using var mother = new TestDataMother(_factory.Services);
        await mother.Inventory().WithProduct(productId).WithPointOfSale(posId).WithQuantity(quantity).CreateAsync();
    }

    private async Task<ProductComponent> AddFindingAsync(
        Product product,
        PointOfSale pos,
        ProductComponentKind kind,
        string description,
        decimal salePrice,
        int quantity,
        bool isDefault)
    {
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var component = new ProductComponent
        {
            Description = description,
            Kind = kind,
            SalePrice = salePrice,
            CostPrice = 1m,
            IsActive = true
        };

        ctx.ProductComponents.Add(component);
        ctx.ProductComponentAssignments.Add(new ProductComponentAssignment
        {
            ProductId = product.Id,
            ComponentId = component.Id,
            Quantity = 1,
            CostPrice = 1m,
            SalePrice = salePrice,
            IsDefault = isDefault
        });
        if (quantity >= 0)
        {
            ctx.ComponentInventories.Add(new ComponentInventory
            {
                ComponentId = component.Id,
                PointOfSaleId = pos.Id,
                Quantity = quantity,
                IsActive = true
            });
        }

        await ctx.SaveChangesAsync();
        return component;
    }

    private async Task<Guid> LinkGiftCardAsync(Guid posId, Guid saleId)
    {
        using var scope = _factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var card = new GiftCard
        {
            Code = "GC-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            PointOfSaleId = posId,
            NominalAmount = 200m,
            SpendableBalance = 0m,
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            IssuanceSaleId = saleId,
            IssuedByUserId = _adminId
        };
        ctx.GiftCards.Add(card);
        ctx.GiftCardCoverageEntries.Add(new GiftCardCoverageEntry
        {
            GiftCard = card,
            SaleId = saleId,
            EntryType = GiftCardCoverageEntryType.Apply,
            Amount = 10m,
            EntryDate = DateTime.UtcNow
        });
        await ctx.SaveChangesAsync();
        return card.Id;
    }

    private async Task<int> ComponentQty(Guid posId, Guid componentId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await ctx.ComponentInventories
            .Where(i => i.PointOfSaleId == posId && i.ComponentId == componentId)
            .Select(i => (int?)i.Quantity)
            .FirstOrDefaultAsync() ?? 0;
    }

    private async Task<int> ProductQty(Guid posId, Guid productId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await ctx.Inventories
            .Where(i => i.PointOfSaleId == posId && i.ProductId == productId)
            .Select(i => (int?)i.Quantity)
            .FirstOrDefaultAsync() ?? 0;
    }

    private sealed record PendantWorld(PointOfSale Pos, Product Product, ProductComponent DefaultChain, ProductComponent Dearer);
    private sealed record BraceletWorld(PointOfSale Pos, Product Product, ProductComponent Thread);
}
