using System.Text.Json;
using FluentAssertions;
using JoiabagurPV.Application.DTOs.CatalogClassification;
using JoiabagurPV.Application.Interfaces;
using JoiabagurPV.Application.Services;
using JoiabagurPV.Application.Services.CatalogClassification;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using JoiabagurPV.Tests.TestHelpers;
using Microsoft.Extensions.Logging.Abstractions;
using MockQueryable;
using Moq;

namespace JoiabagurPV.Tests.UnitTests.Application;

public class CatalogClassificationServiceTests
{
    private static readonly Guid AnilloPieceTypeId = Guid.Parse("aaaaaaaa-0001-4000-8000-000000000001");
    private static readonly Guid ColgantePieceTypeId = Guid.Parse("aaaaaaaa-0005-4000-8000-000000000005");

    private readonly Mock<ICatalogVocabularySnapshotProvider> _vocabulary = new();
    private readonly Mock<IRepository<Product>> _products = new();
    private readonly Mock<IRepository<ProductCatalogClassification>> _drafts = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly FakeCatalogClassificationComponentEnsurer _ensurer = new();
    private readonly List<ProductCatalogClassification> _saved = [];

    private CatalogClassificationService CreateService(
        IEnumerable<Product> products,
        IEnumerable<ProductCatalogClassification>? existing = null,
        ICatalogClassificationComponentEnsurer? ensurer = null,
        CatalogVocabularySnapshot? snapshot = null)
    {
        _products.Setup(r => r.GetAll()).Returns(products.ToList().BuildMock());
        _drafts.Setup(r => r.GetAll())
            .Returns((existing ?? []).ToList().BuildMock());

        _drafts.Setup(r => r.AddAsync(It.IsAny<ProductCatalogClassification>()))
            .Callback<ProductCatalogClassification>(_saved.Add)
            .ReturnsAsync((ProductCatalogClassification d) => d);
        _drafts.Setup(r => r.UpdateAsync(It.IsAny<ProductCatalogClassification>()))
            .Callback<ProductCatalogClassification>(d => _saved.Add(d))
            .ReturnsAsync((ProductCatalogClassification d) => d);

        _uowMock();
        _vocabulary.Setup(v => v.GetSnapshotAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot ?? TestSnapshot());

        return new CatalogClassificationService(
            _vocabulary.Object,
            _products.Object,
            _drafts.Object,
            ensurer ?? _ensurer,
            _unitOfWork.Object,
            NullLogger<CatalogClassificationService>.Instance);
    }

    private void _uowMock() =>
        _unitOfWork.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

    private static CatalogVocabularySnapshot TestSnapshot(
        bool includePerlaMaterial = false,
        bool includeCollarPhrase = false)
    {
        var materialPhrases = new List<CatalogVocabularyPhrase>
        {
            new("plata", "Plata"),
            new("baño de oro", "Baño de oro"),
        };
        if (includePerlaMaterial)
        {
            materialPhrases.Add(new CatalogVocabularyPhrase("perla", "Perla"));
        }

        var stonePhrases = new List<CatalogVocabularyPhrase>
        {
            new("amatista", "Amatista"),
            new("perla", "Perla"),
        };

        var piecePhrases = new List<(string, string)>
        {
            ("anillo", "anillo"),
            ("colgante", "colgante"),
        };
        if (includeCollarPhrase)
        {
            piecePhrases.Add(("collar", "colgante"));
        }

        return new CatalogVocabularySnapshot
        {
            PieceTypeIdByCode = new Dictionary<string, Guid>(StringComparer.Ordinal)
            {
                ["anillo"] = AnilloPieceTypeId,
                ["colgante"] = ColgantePieceTypeId,
                ["collar"] = ColgantePieceTypeId,
            },
            PieceTypePhrases = piecePhrases,
            MaterialPhrases = materialPhrases,
            StonePhrases = stonePhrases,
            ChainPhrases = [new CatalogVocabularyPhrase("cadena", "Cadena")],
            ThreadPhrases = [],
        };
    }

    private static Product AProduct(string? name = null, Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        SKU = "RING-01",
        Name = name ?? "Anillo de plata con amatista",
        Description = null,
    };

  private static List<Guid> DeserializeIds(string json) =>
        JsonSerializer.Deserialize<List<Guid>>(json) ?? [];

    [Fact]
    public async Task AnalyzeBatch_PersistsPendingDraftWithComponentIds()
    {
        var product = AProduct();
        var service = CreateService([product]);

        var response = await service.AnalyzeBatchAsync(
            new AnalyzeClassificationBatchRequest { ProductIds = [product.Id] });

        response.Analyzed.Should().Be(1);
        var draft = _saved.Single();
        draft.JewelryPieceTypeId.Should().Be(AnilloPieceTypeId);
        DeserializeIds(draft.MaterialsJson).Should().ContainSingle();
        DeserializeIds(draft.StonesJson).Should().ContainSingle();
    }

    [Fact]
    public async Task Analyze_MissingStone_CreatesComponent()
    {
        var product = AProduct();
        var service = CreateService([product]);

        await service.AnalyzeBatchAsync(
            new AnalyzeClassificationBatchRequest { ProductIds = [product.Id] });

        _ensurer.IdFor("Amatista", ProductComponentKind.Piedra).Should().NotBeEmpty();
    }

    [Fact]
    public async Task Analyze_InactiveSameKind_Reactivates()
    {
        var ensurer = new FakeCatalogClassificationComponentEnsurer();
        var product = AProduct();
        var service = CreateService([product], ensurer: ensurer);

        await service.AnalyzeBatchAsync(
            new AnalyzeClassificationBatchRequest { ProductIds = [product.Id] });

        var first = ensurer.IdFor("Plata", ProductComponentKind.Material);
        _saved.Clear();
        await service.AnalyzeBatchAsync(
            new AnalyzeClassificationBatchRequest { ProductIds = [product.Id], Force = true });

        ensurer.IdFor("Plata", ProductComponentKind.Material).Should().Be(first);
    }

    [Fact]
    public async Task Analyze_DifferentKind_FailsProduct()
    {
        _ensurer.SetKindConflict("Perla", ProductComponentKind.Material);

        var product = AProduct(name: "Anillo con perla");
        var service = CreateService(
            [product],
            snapshot: TestSnapshot(includePerlaMaterial: true));

        var response = await service.AnalyzeBatchAsync(
            new AnalyzeClassificationBatchRequest { ProductIds = [product.Id] });

        response.Failed.Should().Be(1);
        response.Analyzed.Should().Be(0);
        _saved.Should().BeEmpty();
    }

    [Fact]
    public async Task Analyze_CollarText_ProposesColgante()
    {
        var product = AProduct(name: "Collar de plata");
        var service = CreateService(
            [product],
            snapshot: TestSnapshot(includeCollarPhrase: true));

        await service.AnalyzeBatchAsync(
            new AnalyzeClassificationBatchRequest { ProductIds = [product.Id] });

        _saved.Single().JewelryPieceTypeId.Should().Be(ColgantePieceTypeId);
    }

    [Fact]
    public async Task Analyze_Perla_StoneOnly()
    {
        var product = AProduct(name: "Anillo con perla");
        var service = CreateService([product]);

        await service.AnalyzeBatchAsync(
            new AnalyzeClassificationBatchRequest { ProductIds = [product.Id] });

        var draft = _saved.Single();
        DeserializeIds(draft.StonesJson).Should().Contain(
            _ensurer.IdFor("Perla", ProductComponentKind.Piedra));
        DeserializeIds(draft.MaterialsJson).Should().BeEmpty();
    }

    [Fact]
    public async Task AnalyzeBatch_5001Ids_Returns400()
    {
        var service = CreateService([]);
        var ids = Enumerable.Range(0, AnalyzeClassificationBatchRequest.MaxBatchSize + 1)
            .Select(_ => Guid.NewGuid())
            .ToList();

        var act = () => service.AnalyzeBatchAsync(
            new AnalyzeClassificationBatchRequest { ProductIds = ids });

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task AnalyzeBatch_WhenSourceHashUnchanged_SkipsWithoutPersisting()
    {
        var product = AProduct();
        var existing = CatalogClassificationDraftFactory.Create(
            product.Id,
            ProductEnrichmentSourceHash.Compute(product, null),
            ProfileReviewStatus.Approved);

        var service = CreateService([product], [existing]);

        var response = await service.AnalyzeBatchAsync(
            new AnalyzeClassificationBatchRequest { ProductIds = [product.Id] });

        response.SkippedUnchanged.Should().Be(1);
        _saved.Should().BeEmpty();
    }

    [Fact]
    public async Task AnalyzeBatch_Anillo_DoesNotProposeChain()
    {
        var product = AProduct("Anillo plata con cadena decorativa");
        var service = CreateService([product]);

        await service.AnalyzeBatchAsync(
            new AnalyzeClassificationBatchRequest { ProductIds = [product.Id] });

        DeserializeIds(_saved.Single().ChainComponentIdsJson).Should().BeEmpty();
    }

    [Fact]
    public async Task AnalyzeBatch_Colgante_MayProposeChain()
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            SKU = "PEND-01",
            Name = "Colgante plata con cadena",
        };
        var service = CreateService([product]);

        await service.AnalyzeBatchAsync(
            new AnalyzeClassificationBatchRequest { ProductIds = [product.Id] });

        DeserializeIds(_saved.Single().ChainComponentIdsJson).Should().ContainSingle();
    }
}