using FluentAssertions;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Tests.TestHelpers;
using Npgsql;
using Xunit;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(RepositoryTestCollection.Name)]
public class ProductCatalogClassificationSchemaTests
{
    private const string DraftTable = "ProductCatalogClassifications";

    private readonly TestDatabaseFixture _fixture;

    public ProductCatalogClassificationSchemaTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Migration_ProductIdIsUnique()
    {
        await using var schema = await SchemaAssert.OpenAsync(_fixture.ConnectionString);

        var isUnique = await schema.IndexIsUniqueAsync("IX_ProductCatalogClassifications_ProductId");

        isUnique.Should().BeTrue("one draft per product is enforced in the database");
    }

    [Theory]
    [InlineData("FK_ProductCatalogClassifications_Products_ProductId")]
    // EF default name exceeds PostgreSQL's 63-char identifier limit; migration stores the truncated name.
    [InlineData("FK_ProductCatalogClassifications_JewelryPieceTypes_JewelryPiec~")]
    [InlineData("FK_ProductCatalogClassifications_Users_ReviewedByUserId")]
    [InlineData("FK_Products_JewelryPieceTypes_JewelryPieceTypeId")]
    public async Task Migration_DeleteTargets_UseRestrict(string constraint)
    {
        await using var schema = await SchemaAssert.OpenAsync(_fixture.ConnectionString);

        var rule = await schema.ForeignKeyDeleteRuleAsync(constraint);

        rule.Should().Be("RESTRICT");
    }

    [Theory]
    [InlineData("MaterialsJson")]
    [InlineData("StonesJson")]
    [InlineData("ChainComponentIdsJson")]
    [InlineData("ThreadComponentIdsJson")]
    [InlineData("ArosComponentIdsJson")]
    [InlineData("ProposedSnapshotJson")]
    public async Task Migration_JsonColumnsAreJsonb(string column)
    {
        await using var schema = await SchemaAssert.OpenAsync(_fixture.ConnectionString);

        var type = await schema.ColumnTypeAsync(DraftTable, column);

        type.Should().Be("jsonb");
    }

    [Fact]
    public async Task Migration_SeedsReferenceData()
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();

        async Task<int> CountAsync(string table, string? where = null)
        {
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = where is null
                ? $"SELECT COUNT(*) FROM \"{table}\""
                : $"SELECT COUNT(*) FROM \"{table}\" WHERE {where}";
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        (await CountAsync("JewelryPieceTypes")).Should().Be(12);
        (await CountAsync("JewelryPieceTypeSynonyms")).Should().Be(8);

        (await CountAsync("CatalogVocabularyTerms", $"\"Domain\" = {(int)CatalogVocabularyDomain.Material}"))
            .Should().Be(8, "material perla was removed from the vocabulary");
        (await CountAsync("CatalogVocabularyTerms", $"\"Domain\" = {(int)CatalogVocabularyDomain.Stone}"))
            .Should().Be(33);
        (await CountAsync("CatalogVocabularyTerms", $"\"Domain\" = {(int)CatalogVocabularyDomain.Chain}"))
            .Should().Be(1);
        (await CountAsync("CatalogVocabularyTerms", $"\"Domain\" = {(int)CatalogVocabularyDomain.Thread}"))
            .Should().Be(1);

        (await CountAsync("CatalogVocabularySynonyms")).Should().Be(32);

        await using var check = connection.CreateCommand();
        check.CommandText = """
            SELECT COUNT(*) FROM "CatalogVocabularyTerms"
            WHERE "CanonicalCode" IN ('oro', 'baño de oro')
            """;
        Convert.ToInt32(await check.ExecuteScalarAsync()).Should().Be(2);
    }

    [Fact]
    public void Migration_OtrosKind_IsStoredAsFive()
    {
        ProductComponentKind.Otros.Should().Be((ProductComponentKind)5);
    }

    [Fact]
    public async Task Migration_CollarProductsPointAtColgante()
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT COUNT(*) FROM "Products" p
            INNER JOIN "JewelryPieceTypes" t ON t."Id" = p."JewelryPieceTypeId"
            WHERE t."Code" = 'collar'
            """;
        var collarCount = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        collarCount.Should().Be(0, "collar products are migrated to colgante");

        cmd.CommandText = """
            SELECT COUNT(*) FROM "JewelryPieceTypeSynonyms" s
            INNER JOIN "JewelryPieceTypes" t ON t."Id" = s."PieceTypeId"
            WHERE t."Code" = 'colgante'
              AND s."SynonymText" IN ('collar', 'gargantilla')
            """;
        Convert.ToInt32(await cmd.ExecuteScalarAsync()).Should().BeGreaterOrEqualTo(1);
    }
}