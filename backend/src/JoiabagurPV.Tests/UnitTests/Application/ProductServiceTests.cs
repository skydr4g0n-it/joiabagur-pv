using FluentAssertions;
using JoiabagurPV.Application.DTOs.Products;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Application.Services;
using JoiabagurPV.Domain.Constants;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Exceptions;
using JoiabagurPV.Domain.Interfaces.Repositories;
using JoiabagurPV.Domain.Interfaces.Services;
using JoiabagurPV.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using MockQueryable;
using Moq;

namespace JoiabagurPV.Tests.UnitTests.Application;

/// <summary>
/// Unit tests for ProductService.
/// </summary>
public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _productRepositoryMock;
    private readonly Mock<ICollectionRepository> _collectionRepositoryMock;
    private readonly Mock<IInventoryRepository> _inventoryRepositoryMock;
    private readonly Mock<IUserPointOfSaleService> _userPointOfSaleServiceMock;
    private readonly Mock<IFileStorageService> _fileStorageServiceMock;
    private readonly Mock<IRepository<ProductAiProfile>> _aiProfilesMock;
    private readonly Mock<IRepository<ProductCatalogClassification>> _catalogClassificationsMock;
    private readonly Mock<IRepository<JewelryPieceType>> _jewelryPieceTypesMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ILogger<ProductService>> _loggerMock;
    private readonly ProductService _sut;

    public ProductServiceTests()
    {
        _productRepositoryMock = new Mock<IProductRepository>();
        _collectionRepositoryMock = new Mock<ICollectionRepository>();
        _inventoryRepositoryMock = new Mock<IInventoryRepository>();
        _userPointOfSaleServiceMock = new Mock<IUserPointOfSaleService>();
        _fileStorageServiceMock = new Mock<IFileStorageService>();
        _aiProfilesMock = new Mock<IRepository<ProductAiProfile>>();
        _aiProfilesMock.Setup(r => r.GetAll()).Returns(Array.Empty<ProductAiProfile>().BuildMock());
        _catalogClassificationsMock = new Mock<IRepository<ProductCatalogClassification>>();
        _catalogClassificationsMock.Setup(r => r.GetAll()).Returns(Array.Empty<ProductCatalogClassification>().BuildMock());
        _jewelryPieceTypesMock = new Mock<IRepository<JewelryPieceType>>();
        _jewelryPieceTypesMock.Setup(r => r.GetAll()).Returns(Array.Empty<JewelryPieceType>().BuildMock());
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _loggerMock = new Mock<ILogger<ProductService>>();
        _fileStorageServiceMock
            .Setup(s => s.GetUrlAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync("https://test.example/products/blob");

        _sut = new ProductService(
            _productRepositoryMock.Object,
            _collectionRepositoryMock.Object,
            _inventoryRepositoryMock.Object,
            _userPointOfSaleServiceMock.Object,
            _fileStorageServiceMock.Object,
            _aiProfilesMock.Object,
            _catalogClassificationsMock.Object,
            _jewelryPieceTypesMock.Object,
            _unitOfWorkMock.Object,
            _loggerMock.Object);
    }

    #region GetAllAsync Tests

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllProducts()
    {
        // Arrange
        var products = TestDataGenerator.CreateProducts(3);
        _productRepositoryMock.Setup(x => x.GetAllAsync(true))
            .ReturnsAsync(products);

        // Act
        var result = await _sut.GetAllAsync();

        // Assert
        result.Should().HaveCount(3);
        result.Select(p => p.SKU).Should().BeEquivalentTo(products.Select(p => p.SKU));
    }

    [Fact]
    public async Task GetAllAsync_WithIncludeInactiveFalse_ShouldFilterInactiveProducts()
    {
        // Arrange
        var activeProducts = TestDataGenerator.CreateProducts(2, isActive: true);
        _productRepositoryMock.Setup(x => x.GetAllAsync(false))
            .ReturnsAsync(activeProducts);

        // Act
        var result = await _sut.GetAllAsync(includeInactive: false);

        // Assert
        result.Should().HaveCount(2);
        result.Should().OnlyContain(p => p.IsActive);
    }

    #endregion

    #region GetByIdAsync Tests

    [Fact]
    public async Task GetByIdAsync_WithValidId_ShouldReturnProduct()
    {
        // Arrange
        var product = TestDataGenerator.CreateProduct();
        _productRepositoryMock.Setup(x => x.GetWithPhotosAsync(product.Id))
            .ReturnsAsync(product);

        // Act
        var result = await _sut.GetByIdAsync(product.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(product.Id);
        result.SKU.Should().Be(product.SKU);
        result.Name.Should().Be(product.Name);
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ShouldReturnNull()
    {
        // Arrange
        var productId = Guid.NewGuid();
        _productRepositoryMock.Setup(x => x.GetWithPhotosAsync(productId))
            .ReturnsAsync((Product?)null);

        // Act
        var result = await _sut.GetByIdAsync(productId);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region CreateAsync Tests

    [Fact]
    public async Task CreateAsync_WithValidData_ShouldCreateProduct()
    {
        // Arrange
        var request = new CreateProductRequest
        {
            SKU = "JOY-NEW-001",
            Name = "New Gold Ring",
            Description = "Beautiful gold ring",
            Price = 299.99m
        };

        _productRepositoryMock.Setup(x => x.SkuExistsAsync(request.SKU, null))
            .ReturnsAsync(false);
        _productRepositoryMock.Setup(x => x.AddAsync(It.IsAny<Product>()))
            .ReturnsAsync((Product p) => p);

        // Act
        var result = await _sut.CreateAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.SKU.Should().Be(request.SKU);
        result.Name.Should().Be(request.Name);
        result.Price.Should().Be(request.Price);
        result.IsActive.Should().BeTrue();

        _productRepositoryMock.Verify(x => x.AddAsync(It.IsAny<Product>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithDuplicateSku_ShouldThrowDomainException()
    {
        // Arrange
        var request = new CreateProductRequest
        {
            SKU = "JOY-001",
            Name = "Gold Ring",
            Price = 299.99m
        };

        _productRepositoryMock.Setup(x => x.SkuExistsAsync(request.SKU, null))
            .ReturnsAsync(true);

        // Act
        var act = () => _sut.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*ya existe*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100.50)]
    public async Task CreateAsync_WithInvalidPrice_ShouldThrowDomainException(decimal price)
    {
        // Arrange
        var request = new CreateProductRequest
        {
            SKU = "JOY-001",
            Name = "Gold Ring",
            Price = price
        };

        _productRepositoryMock.Setup(x => x.SkuExistsAsync(request.SKU, null))
            .ReturnsAsync(false);

        // Act
        var act = () => _sut.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*mayor que cero*");
    }

    [Fact]
    public async Task CreateAsync_WithNonExistentCollection_ShouldThrowDomainException()
    {
        // Arrange
        var nonExistentCollectionId = Guid.NewGuid();
        var request = new CreateProductRequest
        {
            SKU = "JOY-001",
            Name = "Gold Ring",
            Price = 299.99m,
            CollectionId = nonExistentCollectionId
        };

        _productRepositoryMock.Setup(x => x.SkuExistsAsync(request.SKU, null))
            .ReturnsAsync(false);
        _collectionRepositoryMock.Setup(x => x.ExistsAsync(nonExistentCollectionId))
            .ReturnsAsync(false);

        // Act
        var act = () => _sut.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*no encontrad*");
    }

    #endregion

    #region UpdateAsync Tests

    [Fact]
    public async Task UpdateAsync_WithValidData_ShouldUpdateProduct()
    {
        // Arrange
        var product = TestDataGenerator.CreateProduct();
        var request = new UpdateProductRequest
        {
            Name = "Updated Gold Ring",
            Description = "Updated description",
            Price = 399.99m,
            IsActive = true
        };

        _productRepositoryMock.Setup(x => x.GetByIdAsync(product.Id))
            .ReturnsAsync(product);
        _productRepositoryMock.Setup(x => x.UpdateAsync(It.IsAny<Product>()))
            .ReturnsAsync((Product p) => p);

        // Act
        var result = await _sut.UpdateAsync(product.Id, request);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be(request.Name);
        result.Description.Should().Be(request.Description);
        result.Price.Should().Be(request.Price);

        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WithNonExistentProduct_ShouldThrowDomainException()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var request = new UpdateProductRequest
        {
            Name = "Updated Gold Ring",
            Price = 399.99m
        };

        _productRepositoryMock.Setup(x => x.GetByIdAsync(productId))
            .ReturnsAsync((Product?)null);

        // Act
        var act = () => _sut.UpdateAsync(productId, request);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*no encontrad*");
    }

    #endregion

    #region DeactivateAsync Tests

    [Fact]
    public async Task DeactivateAsync_WithValidProduct_ShouldSetIsActiveFalse()
    {
        // Arrange
        var product = TestDataGenerator.CreateProduct(isActive: true);
        _productRepositoryMock.Setup(x => x.GetByIdAsync(product.Id))
            .ReturnsAsync(product);

        // Act
        await _sut.DeactivateAsync(product.Id);

        // Assert
        product.IsActive.Should().BeFalse();
        _productRepositoryMock.Verify(x => x.UpdateAsync(It.Is<Product>(p => !p.IsActive)), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task DeactivateAsync_WithNonExistentProduct_ShouldThrowDomainException()
    {
        // Arrange
        var productId = Guid.NewGuid();
        _productRepositoryMock.Setup(x => x.GetByIdAsync(productId))
            .ReturnsAsync((Product?)null);

        // Act
        var act = () => _sut.DeactivateAsync(productId);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*no encontrad*");
    }

    #endregion

    #region GetProductsAsync Tests

    [Fact]
    public async Task GetProductsAsync_QueryWithClassificationFilter_ReturnsIntersection()
    {
        var pendingProduct = TestDataGenerator.CreateProduct(sku: "RING-P", name: "Anillo pendiente");
        var pendingOtherName = TestDataGenerator.CreateProduct(sku: "OTHER-1", name: "Anillo sin borrador");
        var noMatch = TestDataGenerator.CreateProduct(sku: "BRACE-1", name: "Pulsera pendiente");
        var products = new List<Product> { pendingProduct, pendingOtherName, noMatch };

        _productRepositoryMock.Setup(x => x.GetAllAsync(false)).ReturnsAsync(products);
        _inventoryRepositoryMock
            .Setup(x => x.FindByProductAsync(It.IsAny<Guid>(), true))
            .ReturnsAsync(new List<Inventory>());

        var pendingDraft = CatalogClassificationDraftFactory.Create(
            pendingProduct.Id,
            new string('c', 64),
            ProfileReviewStatus.Pending);
        _catalogClassificationsMock
            .Setup(r => r.GetAll())
            .Returns(new[] { pendingDraft }.BuildMock());

        var parameters = new CatalogQueryParameters
        {
            Page = 1,
            PageSize = 50,
            Query = "Anillo",
            ClassificationFilter = "pending",
        };

        var result = await _sut.GetProductsAsync(parameters, isAdmin: true);

        result.Items.Should().ContainSingle(item => item.Id == pendingProduct.Id);
        result.TotalCount.Should().Be(1);

        _catalogClassificationsMock
            .Setup(r => r.GetAll())
            .Returns(Array.Empty<ProductCatalogClassification>().BuildMock());
    }

    [Fact]
    public async Task GetProductsAsync_QueryPaginated_ReturnsSecondPage()
    {
        var products = Enumerable.Range(1, 55)
            .Select(i => TestDataGenerator.CreateProduct(sku: $"SKU-{i:D3}", name: $"Anillo {i}"))
            .ToList();

        _productRepositoryMock.Setup(x => x.GetAllAsync(false)).ReturnsAsync(products);
        _inventoryRepositoryMock
            .Setup(x => x.FindByProductAsync(It.IsAny<Guid>(), true))
            .ReturnsAsync(new List<Inventory>());

        var page1 = await _sut.GetProductsAsync(
            new CatalogQueryParameters { Page = 1, PageSize = 50, Query = "Anillo" },
            isAdmin: true);
        var page2 = await _sut.GetProductsAsync(
            new CatalogQueryParameters { Page = 2, PageSize = 50, Query = "Anillo" },
            isAdmin: true);

        page1.Items.Should().HaveCount(50);
        page2.Items.Should().HaveCount(5);
        page1.TotalCount.Should().Be(55);
        page2.TotalCount.Should().Be(55);
        page2.CurrentPage.Should().Be(2);
    }

    [Fact]
    public async Task GetProductsAsync_SkuExactMatchOrdersBeforeNameMatch()
    {
        var skuMatch = TestDataGenerator.CreateProduct(sku: "JOY-001", name: "Collar JOY");
        var nameMatchA = TestDataGenerator.CreateProduct(sku: "SKU-A", name: "Anillo JOY-001 lookalike");
        var nameMatchB = TestDataGenerator.CreateProduct(sku: "SKU-B", name: "Broche JOY-001 style");
        var products = new List<Product> { nameMatchB, nameMatchA, skuMatch };

        _productRepositoryMock.Setup(x => x.GetAllAsync(false)).ReturnsAsync(products);
        _inventoryRepositoryMock
            .Setup(x => x.FindByProductAsync(It.IsAny<Guid>(), true))
            .ReturnsAsync(new List<Inventory>());

        var result = await _sut.GetProductsAsync(
            new CatalogQueryParameters { Page = 1, PageSize = 50, Query = "JOY-001", SortBy = "name" },
            isAdmin: true);

        result.Items.Should().HaveCount(3);
        result.Items[0].Id.Should().Be(skuMatch.Id);
    }

    #endregion

    #region SearchProductsAsync Tests

    [Fact]
    public async Task Search_SystemProductSku_ReturnsEmpty()
    {
        _productRepositoryMock.Setup(x => x.GetAllAsync(false))
            .ReturnsAsync(new List<Product>());

        var result = await _sut.SearchProductsAsync(GiftCardConstants.SystemProductSku, isAdmin: true);

        result.Should().BeEmpty();
    }

    #endregion

    #region ActivateAsync Tests

    [Fact]
    public async Task ActivateAsync_WithValidProduct_ShouldSetIsActiveTrue()
    {
        // Arrange
        var product = TestDataGenerator.CreateProduct(isActive: false);
        _productRepositoryMock.Setup(x => x.GetByIdAsync(product.Id))
            .ReturnsAsync(product);

        // Act
        await _sut.ActivateAsync(product.Id);

        // Assert
        product.IsActive.Should().BeTrue();
        _productRepositoryMock.Verify(x => x.UpdateAsync(It.Is<Product>(p => p.IsActive)), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    #endregion
}




