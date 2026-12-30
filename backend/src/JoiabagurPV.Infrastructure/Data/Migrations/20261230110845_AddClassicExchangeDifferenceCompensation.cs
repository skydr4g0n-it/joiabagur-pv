using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoiabagurPV.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddClassicExchangeDifferenceCompensation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DifferenceAmount",
                table: "ClassicExchangeOperations",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "DifferenceCompensation",
                table: "ClassicExchangeOperations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "DifferenceGiftCardId",
                table: "ClassicExchangeOperations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DifferenceRefundPaymentMethodId",
                table: "ClassicExchangeOperations",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassicExchangeOperations_DifferenceGiftCardId",
                table: "ClassicExchangeOperations",
                column: "DifferenceGiftCardId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassicExchangeOperations_DifferenceRefundPaymentMethodId",
                table: "ClassicExchangeOperations",
                column: "DifferenceRefundPaymentMethodId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassicExchangeOperations_GiftCards_DifferenceGiftCardId",
                table: "ClassicExchangeOperations",
                column: "DifferenceGiftCardId",
                principalTable: "GiftCards",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ClassicExchangeOperations_PaymentMethods_DifferenceRefundPa~",
                table: "ClassicExchangeOperations",
                column: "DifferenceRefundPaymentMethodId",
                principalTable: "PaymentMethods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClassicExchangeOperations_GiftCards_DifferenceGiftCardId",
                table: "ClassicExchangeOperations");

            migrationBuilder.DropForeignKey(
                name: "FK_ClassicExchangeOperations_PaymentMethods_DifferenceRefundPa~",
                table: "ClassicExchangeOperations");

            migrationBuilder.DropIndex(
                name: "IX_ClassicExchangeOperations_DifferenceGiftCardId",
                table: "ClassicExchangeOperations");

            migrationBuilder.DropIndex(
                name: "IX_ClassicExchangeOperations_DifferenceRefundPaymentMethodId",
                table: "ClassicExchangeOperations");

            migrationBuilder.DropColumn(
                name: "DifferenceAmount",
                table: "ClassicExchangeOperations");

            migrationBuilder.DropColumn(
                name: "DifferenceCompensation",
                table: "ClassicExchangeOperations");

            migrationBuilder.DropColumn(
                name: "DifferenceGiftCardId",
                table: "ClassicExchangeOperations");

            migrationBuilder.DropColumn(
                name: "DifferenceRefundPaymentMethodId",
                table: "ClassicExchangeOperations");
        }
    }
}
