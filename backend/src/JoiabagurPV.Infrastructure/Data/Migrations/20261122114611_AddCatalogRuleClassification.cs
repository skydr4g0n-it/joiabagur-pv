using System;
using JoiabagurPV.Infrastructure.Data.Seeding;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoiabagurPV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogRuleClassification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "JewelryPieceTypeId",
                table: "Products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "ProductComponents",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "CatalogVocabularyTerms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Domain = table.Column<int>(type: "integer", nullable: false),
                    CanonicalCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DisplayLabel = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogVocabularyTerms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "JewelryPieceTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JewelryPieceTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CatalogVocabularySynonyms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TermId = table.Column<Guid>(type: "uuid", nullable: false),
                    SynonymText = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogVocabularySynonyms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CatalogVocabularySynonyms_CatalogVocabularyTerms_TermId",
                        column: x => x.TermId,
                        principalTable: "CatalogVocabularyTerms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JewelryPieceTypeSynonyms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PieceTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    SynonymText = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JewelryPieceTypeSynonyms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JewelryPieceTypeSynonyms_JewelryPieceTypes_PieceTypeId",
                        column: x => x.PieceTypeId,
                        principalTable: "JewelryPieceTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductCatalogClassifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    JewelryPieceTypeId = table.Column<Guid>(type: "uuid", nullable: true),
                    MaterialsJson = table.Column<string>(type: "jsonb", nullable: false),
                    StonesJson = table.Column<string>(type: "jsonb", nullable: false),
                    ChainTerm = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ThreadTerm = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ProposedSnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
                    SourceHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ReviewStatus = table.Column<int>(type: "integer", nullable: false),
                    ReviewOrigin = table.Column<int>(type: "integer", nullable: false),
                    ReviewedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReviewDurationMs = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductCatalogClassifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductCatalogClassifications_JewelryPieceTypes_JewelryPiec~",
                        column: x => x.JewelryPieceTypeId,
                        principalTable: "JewelryPieceTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductCatalogClassifications_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductCatalogClassifications_Users_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Products_JewelryPieceTypeId",
                table: "Products",
                column: "JewelryPieceTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductComponents_Kind",
                table: "ProductComponents",
                column: "Kind");

            migrationBuilder.CreateIndex(
                name: "IX_CatalogVocabularySynonyms_SynonymText",
                table: "CatalogVocabularySynonyms",
                column: "SynonymText",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CatalogVocabularySynonyms_TermId",
                table: "CatalogVocabularySynonyms",
                column: "TermId");

            migrationBuilder.CreateIndex(
                name: "IX_CatalogVocabularyTerms_Domain_CanonicalCode",
                table: "CatalogVocabularyTerms",
                columns: new[] { "Domain", "CanonicalCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JewelryPieceTypes_Code",
                table: "JewelryPieceTypes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JewelryPieceTypeSynonyms_PieceTypeId",
                table: "JewelryPieceTypeSynonyms",
                column: "PieceTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_JewelryPieceTypeSynonyms_SynonymText",
                table: "JewelryPieceTypeSynonyms",
                column: "SynonymText",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductCatalogClassifications_JewelryPieceTypeId",
                table: "ProductCatalogClassifications",
                column: "JewelryPieceTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductCatalogClassifications_ProductId",
                table: "ProductCatalogClassifications",
                column: "ProductId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductCatalogClassifications_ReviewedByUserId",
                table: "ProductCatalogClassifications",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductCatalogClassifications_ReviewStatus",
                table: "ProductCatalogClassifications",
                column: "ReviewStatus");

            migrationBuilder.AddForeignKey(
                name: "FK_Products_JewelryPieceTypes_JewelryPieceTypeId",
                table: "Products",
                column: "JewelryPieceTypeId",
                principalTable: "JewelryPieceTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            CatalogClassificationSeedData.Apply(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_JewelryPieceTypes_JewelryPieceTypeId",
                table: "Products");

            migrationBuilder.DropTable(
                name: "CatalogVocabularySynonyms");

            migrationBuilder.DropTable(
                name: "JewelryPieceTypeSynonyms");

            migrationBuilder.DropTable(
                name: "ProductCatalogClassifications");

            migrationBuilder.DropTable(
                name: "CatalogVocabularyTerms");

            migrationBuilder.DropTable(
                name: "JewelryPieceTypes");

            migrationBuilder.DropIndex(
                name: "IX_Products_JewelryPieceTypeId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_ProductComponents_Kind",
                table: "ProductComponents");

            migrationBuilder.DropColumn(
                name: "JewelryPieceTypeId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "ProductComponents");
        }
    }
}
