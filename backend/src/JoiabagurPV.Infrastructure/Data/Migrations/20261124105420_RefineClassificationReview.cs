using JoiabagurPV.Domain.Enums;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoiabagurPV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class RefineClassificationReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChainComponentIdsJson",
                table: "ProductCatalogClassifications",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "ThreadComponentIdsJson",
                table: "ProductCatalogClassifications",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.DropColumn(
                name: "ChainTerm",
                table: "ProductCatalogClassifications");

            migrationBuilder.DropColumn(
                name: "ThreadTerm",
                table: "ProductCatalogClassifications");

            migrationBuilder.Sql(
                """
                UPDATE "Products" p
                SET "JewelryPieceTypeId" = colgante."Id"
                FROM "JewelryPieceTypes" collar, "JewelryPieceTypes" colgante
                WHERE p."JewelryPieceTypeId" = collar."Id"
                  AND collar."Code" = 'collar'
                  AND colgante."Code" = 'colgante';
                """);

            migrationBuilder.Sql(
                """
                UPDATE "JewelryPieceTypeSynonyms" syn
                SET "PieceTypeId" = colgante."Id"
                FROM "JewelryPieceTypes" colgante
                WHERE colgante."Code" = 'colgante'
                  AND syn."SynonymText" IN ('gargantilla', 'collar');
                """);

            migrationBuilder.Sql(
                $"""
                DELETE FROM "CatalogVocabularySynonyms" s
                USING "CatalogVocabularyTerms" t
                WHERE s."TermId" = t."Id"
                  AND t."Domain" = {(int)CatalogVocabularyDomain.Material}
                  AND t."CanonicalCode" = 'perla';

                DELETE FROM "CatalogVocabularyTerms" t
                WHERE t."Domain" = {(int)CatalogVocabularyDomain.Material}
                  AND t."CanonicalCode" = 'perla';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChainTerm",
                table: "ProductCatalogClassifications",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ThreadTerm",
                table: "ProductCatalogClassifications",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.DropColumn(
                name: "ChainComponentIdsJson",
                table: "ProductCatalogClassifications");

            migrationBuilder.DropColumn(
                name: "ThreadComponentIdsJson",
                table: "ProductCatalogClassifications");
        }
    }
}