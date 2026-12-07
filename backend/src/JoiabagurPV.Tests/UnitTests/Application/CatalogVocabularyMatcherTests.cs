using FluentAssertions;
using JoiabagurPV.Application.Services.CatalogClassification;
using Xunit;

namespace JoiabagurPV.Tests.UnitTests.Application;

public class CatalogVocabularyMatcherTests
{
    private static readonly CatalogVocabularyPhrase[] MaterialPhrases =
    [
        new("plata", "Plata"),
        new("plata de ley", "Plata"),
        new("925", "Plata"),
        new("oro", "Oro"),
        new("baño de oro", "Baño de oro"),
        new("chapado en oro", "Baño de oro"),
    ];

    private static readonly CatalogVocabularyPhrase[] StonePhrases =
    [
        new("amatista", "Amatista"),
        new("cuarzo", "Cuarzo"),
        new("piedra", "Piedra"),
    ];

    [Fact]
    public void MatchAll_925_resolves_to_Plata()
    {
        var materials = CatalogVocabularyMatcher.MatchAll(
            "Anillo 925",
            null,
            MaterialPhrases);

        materials.Should().Equal(["Plata"]);
    }

    [Fact]
    public void MatchAll_bano_de_oro_does_not_also_match_Oro()
    {
        var materials = CatalogVocabularyMatcher.MatchAll(
            "Colgante plata con baño de oro",
            null,
            MaterialPhrases);

        materials.Should().BeEquivalentTo(["Plata", "Baño de oro"]);
    }

    [Fact]
    public void MatchAll_extracts_multiple_stones_in_order_of_discovery()
    {
        var stones = CatalogVocabularyMatcher.MatchAll(
            "Anillo con amatista y cuarzo",
            null,
            StonePhrases);

        stones.Should().Equal(["Amatista", "Cuarzo"]);
    }

    [Fact]
    public void Fold_is_accent_insensitive()
    {
        var stones = CatalogVocabularyMatcher.MatchAll(
            "Piedra ámbar",
            null,
            [new("ambar", "Ámbar")]);

        stones.Should().Equal(["Ámbar"]);
    }
}