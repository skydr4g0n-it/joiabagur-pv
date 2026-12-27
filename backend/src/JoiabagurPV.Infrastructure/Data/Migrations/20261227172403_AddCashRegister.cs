using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoiabagurPV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCashRegister : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GiftCardExchangeOperations_GiftCardId_IdempotencyKey",
                table: "GiftCardExchangeOperations");

            migrationBuilder.AddColumn<bool>(
                name: "AllowCashRegister",
                table: "PointOfSales",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "IdempotencyKey",
                table: "GiftCardExchangeOperations",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);

            migrationBuilder.AddColumn<Guid>(
                name: "PaymentMethodId",
                table: "GiftCardExchangeOperations",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "PointOfSaleId",
                table: "GiftCardExchangeOperations",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "CashMovements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PointOfSaleId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    MovementType = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    MovementDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashMovements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CashMovements_PointOfSales_PointOfSaleId",
                        column: x => x.PointOfSaleId,
                        principalTable: "PointOfSales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CashMovements_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CashDiscrepancies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CashMovementId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExpectedAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CountedAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Difference = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashDiscrepancies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CashDiscrepancies_CashMovements_CashMovementId",
                        column: x => x.CashMovementId,
                        principalTable: "CashMovements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GiftCardExchangeOperations_GiftCardId_IdempotencyKey",
                table: "GiftCardExchangeOperations",
                columns: new[] { "GiftCardId", "IdempotencyKey" },
                unique: true,
                filter: "\"IdempotencyKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GiftCardExchangeOperations_PaymentMethodId",
                table: "GiftCardExchangeOperations",
                column: "PaymentMethodId");

            migrationBuilder.CreateIndex(
                name: "IX_GiftCardExchangeOperations_PointOfSaleId",
                table: "GiftCardExchangeOperations",
                column: "PointOfSaleId");

            migrationBuilder.CreateIndex(
                name: "IX_CashDiscrepancies_CashMovementId",
                table: "CashDiscrepancies",
                column: "CashMovementId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CashMovements_PointOfSaleId_MovementDate",
                table: "CashMovements",
                columns: new[] { "PointOfSaleId", "MovementDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CashMovements_SessionId",
                table: "CashMovements",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_CashMovements_UserId",
                table: "CashMovements",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_GiftCardExchangeOperations_PaymentMethods_PaymentMethodId",
                table: "GiftCardExchangeOperations",
                column: "PaymentMethodId",
                principalTable: "PaymentMethods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_GiftCardExchangeOperations_PointOfSales_PointOfSaleId",
                table: "GiftCardExchangeOperations",
                column: "PointOfSaleId",
                principalTable: "PointOfSales",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GiftCardExchangeOperations_PaymentMethods_PaymentMethodId",
                table: "GiftCardExchangeOperations");

            migrationBuilder.DropForeignKey(
                name: "FK_GiftCardExchangeOperations_PointOfSales_PointOfSaleId",
                table: "GiftCardExchangeOperations");

            migrationBuilder.DropTable(
                name: "CashDiscrepancies");

            migrationBuilder.DropTable(
                name: "CashMovements");

            migrationBuilder.DropIndex(
                name: "IX_GiftCardExchangeOperations_GiftCardId_IdempotencyKey",
                table: "GiftCardExchangeOperations");

            migrationBuilder.DropIndex(
                name: "IX_GiftCardExchangeOperations_PaymentMethodId",
                table: "GiftCardExchangeOperations");

            migrationBuilder.DropIndex(
                name: "IX_GiftCardExchangeOperations_PointOfSaleId",
                table: "GiftCardExchangeOperations");

            migrationBuilder.DropColumn(
                name: "AllowCashRegister",
                table: "PointOfSales");

            migrationBuilder.DropColumn(
                name: "PaymentMethodId",
                table: "GiftCardExchangeOperations");

            migrationBuilder.DropColumn(
                name: "PointOfSaleId",
                table: "GiftCardExchangeOperations");

            migrationBuilder.AlterColumn<string>(
                name: "IdempotencyKey",
                table: "GiftCardExchangeOperations",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_GiftCardExchangeOperations_GiftCardId_IdempotencyKey",
                table: "GiftCardExchangeOperations",
                columns: new[] { "GiftCardId", "IdempotencyKey" },
                unique: true);
        }
    }
}
