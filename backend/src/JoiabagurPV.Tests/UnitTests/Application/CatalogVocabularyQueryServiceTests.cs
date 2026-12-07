using FluentAssertions;
using JoiabagurPV.Application.Services.CatalogClassification;
using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Domain.Interfaces.Repositories;
using MockQueryable;
using Moq;

namespace JoiabagurPV.Tests.UnitTests.Application;

/// <summary>
/// Vocabulary API returns the same canonical display labels as migration seeds.
/// </summary>
public class CatalogVocabularyQueryServiceTests
{
  private static readonly Guid PlataTermId = Guid.Parse("bbbbbbbb-0001-4000-8000-000000000001");
    private static readonly Guid BanoDeOroTermId = Guid.Parse("bbbbbbbb-0002-4000-8000-000000000002");

    [Fact]
    public async Task GetVocabulary_ReturnsSeededCanonicalDisplayLabels()
    {
        var pieceTypes = new List<JewelryPieceType>
        {
            new() { Id = Guid.NewGuid(), Code = "anillo", DisplayName = "Anillo", SortOrder = 1 },
        };

        var terms = new List<CatalogVocabularyTerm>
        {
            new()
            {
                Id = PlataTermId,
                Domain = CatalogVocabularyDomain.Material,
                CanonicalCode = "plata",
                DisplayLabel = "Plata",
                SortOrder = 1,
            },
            new()
            {
                Id = BanoDeOroTermId,
                Domain = CatalogVocabularyDomain.Material,
                CanonicalCode = "baño de oro",
                DisplayLabel = "Baño de oro",
                SortOrder = 2,
            },
        };

        var pieceTypeRepo = new Mock<IRepository<JewelryPieceType>>();
        pieceTypeRepo.Setup(r => r.GetAll()).Returns(pieceTypes.BuildMock());

        var termRepo = new Mock<IRepository<CatalogVocabularyTerm>>();
        termRepo.Setup(r => r.GetAll()).Returns(terms.BuildMock());

        var service = new CatalogVocabularyQueryService(pieceTypeRepo.Object, termRepo.Object);

        var vocabulary = await service.GetVocabularyAsync();

        vocabulary.PieceTypes.Should().ContainSingle().Which.DisplayName.Should().Be("Anillo");
        vocabulary.Materials.Select(m => m.DisplayLabel)
            .Should().Equal(["Plata", "Baño de oro"]);
        vocabulary.Materials.Select(m => m.CanonicalCode)
            .Should().Equal(["plata", "baño de oro"]);
    }
}