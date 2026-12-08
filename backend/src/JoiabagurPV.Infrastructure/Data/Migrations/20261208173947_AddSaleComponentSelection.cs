using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoiabagurPV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleComponentSelection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ComponentId",
                table: "Sales",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ComponentPriceDelta",
                table: "Sales",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDefault",
                table: "ProductComponentAssignments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "AllowComponentSelection",
                table: "PointOfSales",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ComponentInventories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ComponentId = table.Column<Guid>(type: "uuid", nullable: false),
                    PointOfSaleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComponentInventories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComponentInventories_PointOfSales_PointOfSaleId",
                        column: x => x.PointOfSaleId,
                        principalTable: "PointOfSales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComponentInventories_ProductComponents_ComponentId",
                        column: x => x.ComponentId,
                        principalTable: "ProductComponents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComponentInventoryMovements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ComponentInventoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    MovementType = table.Column<int>(type: "integer", nullable: false),
                    QuantityChange = table.Column<int>(type: "integer", nullable: false),
                    QuantityBefore = table.Column<int>(type: "integer", nullable: false),
                    QuantityAfter = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReturnId = table.Column<Guid>(type: "uuid", nullable: true),
                    TransferId = table.Column<Guid>(type: "uuid", nullable: true),
                    MovementDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComponentInventoryMovements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComponentInventoryMovements_ComponentInventories_ComponentI~",
                        column: x => x.ComponentInventoryId,
                        principalTable: "ComponentInventories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ComponentInventoryMovements_Returns_ReturnId",
                        column: x => x.ReturnId,
                        principalTable: "Returns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComponentInventoryMovements_Sales_SaleId",
                        column: x => x.SaleId,
                        principalTable: "Sales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComponentInventoryMovements_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sales_ComponentId",
                table: "Sales",
                column: "ComponentId");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentInventories_ComponentId_PointOfSaleId",
                table: "ComponentInventories",
                columns: new[] { "ComponentId", "PointOfSaleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComponentInventories_PointOfSaleId",
                table: "ComponentInventories",
                column: "PointOfSaleId");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentInventoryMovements_ComponentInventoryId",
                table: "ComponentInventoryMovements",
                column: "ComponentInventoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentInventoryMovements_ComponentInventoryId_MovementDa~",
                table: "ComponentInventoryMovements",
                columns: new[] { "ComponentInventoryId", "MovementDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ComponentInventoryMovements_MovementDate",
                table: "ComponentInventoryMovements",
                column: "MovementDate");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentInventoryMovements_ReturnId",
                table: "ComponentInventoryMovements",
                column: "ReturnId");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentInventoryMovements_SaleId",
                table: "ComponentInventoryMovements",
                column: "SaleId");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentInventoryMovements_TransferId",
                table: "ComponentInventoryMovements",
                column: "TransferId");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentInventoryMovements_UserId",
                table: "ComponentInventoryMovements",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Sales_ProductComponents_ComponentId",
                table: "Sales",
                column: "ComponentId",
                principalTable: "ProductComponents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Sales_ProductComponents_ComponentId",
                table: "Sales");

            migrationBuilder.DropTable(
                name: "ComponentInventoryMovements");

            migrationBuilder.DropTable(
                name: "ComponentInventories");

            migrationBuilder.DropIndex(
                name: "IX_Sales_ComponentId",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "ComponentId",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "ComponentPriceDelta",
                table: "Sales");

            migrationBuilder.DropColumn(
                name: "IsDefault",
                table: "ProductComponentAssignments");

            migrationBuilder.DropColumn(
                name: "AllowComponentSelection",
                table: "PointOfSales");
        }
    }
}
