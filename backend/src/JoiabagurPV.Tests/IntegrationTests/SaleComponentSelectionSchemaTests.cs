using FluentAssertions;
using JoiabagurPV.Domain.Enums;
using JoiabagurPV.Tests.TestHelpers;
using Npgsql;
using Xunit;

namespace JoiabagurPV.Tests.IntegrationTests;

[Collection(RepositoryTestCollection.Name)]
public class SaleComponentSelectionSchemaTests
{
    private readonly TestDatabaseFixture _fixture;

    public SaleComponentSelectionSchemaTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public void Kind_Aros_IsStoredAsSix()
    {
        ProductComponentKind.Aros.Should().Be((ProductComponentKind)6);
    }

    [Fact]
    public async Task Migration_ColumnsAndDefaults_Exist()
    {
        await using var schema = await SchemaAssert.OpenAsync(_fixture.ConnectionString);

        (await schema.ColumnTypeAsync("PointOfSales", "AllowComponentSelection")).Should().Be("boolean");
        (await schema.ColumnIsNullableAsync("PointOfSales", "AllowComponentSelection")).Should().BeFalse();
        (await ColumnDefaultAsync("PointOfSales", "AllowComponentSelection")).Should().Be("false");

        (await schema.ColumnTypeAsync("ProductComponentAssignments", "IsDefault")).Should().Be("boolean");
        (await schema.ColumnIsNullableAsync("ProductComponentAssignments", "IsDefault")).Should().BeFalse();
        (await ColumnDefaultAsync("ProductComponentAssignments", "IsDefault")).Should().Be("false");

        (await schema.ColumnTypeAsync("Sales", "ComponentId")).Should().Be("uuid");
        (await schema.ColumnIsNullableAsync("Sales", "ComponentId")).Should().BeTrue();
        (await ColumnDefaultAsync("Sales", "ComponentId")).Should().BeNull();

        (await schema.ColumnTypeAsync("Sales", "ComponentPriceDelta")).Should().Be("numeric");
        (await schema.ColumnIsNullableAsync("Sales", "ComponentPriceDelta")).Should().BeTrue();
        (await ColumnDefaultAsync("Sales", "ComponentPriceDelta")).Should().BeNull();
        (await NumericScaleAsync("Sales", "ComponentPriceDelta")).Should().Be(2);

        (await schema.ColumnTypeAsync("ComponentInventories", "Quantity")).Should().Be("integer");
        (await schema.ColumnTypeAsync("ComponentInventoryMovements", "QuantityChange")).Should().Be("integer");
    }

    [Fact]
    public async Task Migration_ComponentAndPosIndex_IsUnique()
    {
        await using var schema = await SchemaAssert.OpenAsync(_fixture.ConnectionString);

        var unique = await schema.IndexIsUniqueAsync("IX_ComponentInventories_ComponentId_PointOfSaleId");
        unique.Should().BeTrue();

        var columns = await schema.IndexColumnsAsync("IX_ComponentInventories_ComponentId_PointOfSaleId");
        columns.Should().Equal("ComponentId", "PointOfSaleId");
    }

    [Theory]
    [InlineData("FK_Sales_ProductComponents_ComponentId")]
    [InlineData("FK_ComponentInventories_ProductComponents_ComponentId")]
    [InlineData("FK_ComponentInventories_PointOfSales_PointOfSaleId")]
    [InlineData("FK_ComponentInventoryMovements_Sales_SaleId")]
    [InlineData("FK_ComponentInventoryMovements_Returns_ReturnId")]
    [InlineData("FK_ComponentInventoryMovements_Users_UserId")]
    public async Task Migration_RestrictForeignKeys(string constraint)
    {
        await using var schema = await SchemaAssert.OpenAsync(_fixture.ConnectionString);

        var rule = await schema.ForeignKeyDeleteRuleAsync(constraint);

        rule.Should().Be("RESTRICT");
    }

    private async Task<string?> ColumnDefaultAsync(string table, string column)
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT column_default FROM information_schema.columns
            WHERE table_name = @table AND column_name = @column
            """;
        command.Parameters.AddWithValue("table", table);
        command.Parameters.AddWithValue("column", column);
        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull ? null : (string)result;
    }

    private async Task<int?> NumericScaleAsync(string table, string column)
    {
        await using var connection = new NpgsqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT numeric_scale FROM information_schema.columns
            WHERE table_name = @table AND column_name = @column
            """;
        command.Parameters.AddWithValue("table", table);
        command.Parameters.AddWithValue("column", column);
        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull ? null : Convert.ToInt32(result);
    }
}
