using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LinkFinancialSettlements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSettlementAdjustment",
                table: "Transactions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "DeliveryShareId",
                table: "DeliveryCashCollection",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "DeliveryCashCollection",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SettlementId",
                table: "DeliveryCashCollection",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_WalletId_CreateDate",
                table: "Transactions",
                columns: new[] { "WalletId", "CreateDate" },
                filter: "[IsSettled] = 0 AND [SettlementId] IS NULL");

            // تُطبق القيود على الكتابات الجديدة، وتظل السجلات القديمة متاحة للمراجعة.
            migrationBuilder.Sql("ALTER TABLE [DeliveryShare] WITH NOCHECK ADD CONSTRAINT [CK_DeliveryShare_OneFinancial] CHECK (([OrderFinancialId] IS NULL AND [ReturnOrderFinancialId] IS NOT NULL) OR ([OrderFinancialId] IS NOT NULL AND [ReturnOrderFinancialId] IS NULL));");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryCashCollection_DeliveryId_CollectionDate",
                table: "DeliveryCashCollection",
                columns: new[] { "DeliveryId", "CollectionDate" },
                filter: "[IsSettled] = 0 AND [SettlementId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryCashCollection_DeliveryShareId",
                table: "DeliveryCashCollection",
                column: "DeliveryShareId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryCashCollection_SettlementId",
                table: "DeliveryCashCollection",
                column: "SettlementId");

            migrationBuilder.Sql("ALTER TABLE [DeliveryCashCollection] WITH NOCHECK ADD CONSTRAINT [CK_DeliveryCashCollection_OneOrder] CHECK (([OrderId] IS NULL AND [ReturnOrderId] IS NOT NULL) OR ([OrderId] IS NOT NULL AND [ReturnOrderId] IS NULL));");

            migrationBuilder.AddForeignKey(
                name: "FK_DeliveryCashCollection_DeliveryShare_DeliveryShareId",
                table: "DeliveryCashCollection",
                column: "DeliveryShareId",
                principalTable: "DeliveryShare",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DeliveryCashCollection_Settlements_SettlementId",
                table: "DeliveryCashCollection",
                column: "SettlementId",
                principalTable: "Settlements",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryCashCollection_DeliveryShare_DeliveryShareId",
                table: "DeliveryCashCollection");

            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryCashCollection_Settlements_SettlementId",
                table: "DeliveryCashCollection");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_WalletId_CreateDate",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DeliveryShare_OneFinancial",
                table: "DeliveryShare");

            migrationBuilder.DropIndex(
                name: "IX_DeliveryCashCollection_DeliveryId_CollectionDate",
                table: "DeliveryCashCollection");

            migrationBuilder.DropIndex(
                name: "IX_DeliveryCashCollection_DeliveryShareId",
                table: "DeliveryCashCollection");

            migrationBuilder.DropIndex(
                name: "IX_DeliveryCashCollection_SettlementId",
                table: "DeliveryCashCollection");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DeliveryCashCollection_OneOrder",
                table: "DeliveryCashCollection");

            migrationBuilder.DropColumn(
                name: "IsSettlementAdjustment",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "DeliveryShareId",
                table: "DeliveryCashCollection");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "DeliveryCashCollection");

            migrationBuilder.DropColumn(
                name: "SettlementId",
                table: "DeliveryCashCollection");
        }
    }
}
