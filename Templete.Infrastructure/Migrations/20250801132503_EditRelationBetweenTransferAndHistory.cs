using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EditRelationBetweenTransferAndHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TransferOrderId",
                table: "OrderTransferHistories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_OrderTransferHistories_TransferOrderId",
                table: "OrderTransferHistories",
                column: "TransferOrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderTransferHistories_TransferOrders_TransferOrderId",
                table: "OrderTransferHistories",
                column: "TransferOrderId",
                principalTable: "TransferOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrderTransferHistories_TransferOrders_TransferOrderId",
                table: "OrderTransferHistories");

            migrationBuilder.DropIndex(
                name: "IX_OrderTransferHistories_TransferOrderId",
                table: "OrderTransferHistories");

            migrationBuilder.DropColumn(
                name: "TransferOrderId",
                table: "OrderTransferHistories");
        }
    }
}
