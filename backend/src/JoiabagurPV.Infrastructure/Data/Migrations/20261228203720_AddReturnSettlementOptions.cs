using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoiabagurPV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReturnSettlementOptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ClassicExchangeOperationId",
                table: "Returns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RefundPaymentMethodId",
                table: "Returns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SettlementGiftCardId",
                table: "Returns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SettlementType",
                table: "Returns",
                type: "integer",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "IssuanceSaleId",
                table: "GiftCards",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<int>(
                name: "Origin",
                table: "GiftCards",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "ClassicExchangeOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PointOfSaleId = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentMethodId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashDue = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    NewSaleIdsCsv = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    ReturnIdsCsv = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassicExchangeOperations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClassicExchangeOperations_PaymentMethods_PaymentMethodId",
                        column: x => x.PaymentMethodId,
                        principalTable: "PaymentMethods",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClassicExchangeOperations_PointOfSales_PointOfSaleId",
                        column: x => x.PointOfSaleId,
                        principalTable: "PointOfSales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Returns_ClassicExchangeOperationId",
                table: "Returns",
                column: "ClassicExchangeOperationId");

            migrationBuilder.CreateIndex(
                name: "IX_Returns_RefundPaymentMethodId",
                table: "Returns",
                column: "RefundPaymentMethodId");

            migrationBuilder.CreateIndex(
                name: "IX_Returns_SettlementGiftCardId",
                table: "Returns",
                column: "SettlementGiftCardId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassicExchangeOperations_PaymentMethodId",
                table: "ClassicExchangeOperations",
                column: "PaymentMethodId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassicExchangeOperations_PointOfSaleId",
                table: "ClassicExchangeOperations",
                column: "PointOfSaleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Returns_ClassicExchangeOperations_ClassicExchangeOperationId",
                table: "Returns",
                column: "ClassicExchangeOperationId",
                principalTable: "ClassicExchangeOperations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Returns_GiftCards_SettlementGiftCardId",
                table: "Returns",
                column: "SettlementGiftCardId",
                principalTable: "GiftCards",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Returns_PaymentMethods_RefundPaymentMethodId",
                table: "Returns",
                column: "RefundPaymentMethodId",
                principalTable: "PaymentMethods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Returns_ClassicExchangeOperations_ClassicExchangeOperationId",
                table: "Returns");

            migrationBuilder.DropForeignKey(
                name: "FK_Returns_GiftCards_SettlementGiftCardId",
                table: "Returns");

            migrationBuilder.DropForeignKey(
                name: "FK_Returns_PaymentMethods_RefundPaymentMethodId",
                table: "Returns");

            migrationBuilder.DropTable(
                name: "ClassicExchangeOperations");

            migrationBuilder.DropIndex(
                name: "IX_Returns_ClassicExchangeOperationId",
                table: "Returns");

            migrationBuilder.DropIndex(
                name: "IX_Returns_RefundPaymentMethodId",
                table: "Returns");

            migrationBuilder.DropIndex(
                name: "IX_Returns_SettlementGiftCardId",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "ClassicExchangeOperationId",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "RefundPaymentMethodId",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "SettlementGiftCardId",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "SettlementType",
                table: "Returns");

            migrationBuilder.DropColumn(
                name: "Origin",
                table: "GiftCards");

            migrationBuilder.AlterColumn<Guid>(
                name: "IssuanceSaleId",
                table: "GiftCards",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
