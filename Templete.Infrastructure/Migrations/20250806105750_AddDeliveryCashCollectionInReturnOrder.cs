using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryCashCollectionInReturnOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryCashCollection_Orders_OrderId",
                table: "DeliveryCashCollection");

            migrationBuilder.AlterColumn<int>(
                name: "OrderId",
                table: "DeliveryCashCollection",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "ReturnOrderId",
                table: "DeliveryCashCollection",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryCashCollection_ReturnOrderId",
                table: "DeliveryCashCollection",
                column: "ReturnOrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_DeliveryCashCollection_Orders_OrderId",
                table: "DeliveryCashCollection",
                column: "OrderId",
                principalTable: "Orders",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DeliveryCashCollection_ReturnOrders_ReturnOrderId",
                table: "DeliveryCashCollection",
                column: "ReturnOrderId",
                principalTable: "ReturnOrders",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryCashCollection_Orders_OrderId",
                table: "DeliveryCashCollection");

            migrationBuilder.DropForeignKey(
                name: "FK_DeliveryCashCollection_ReturnOrders_ReturnOrderId",
                table: "DeliveryCashCollection");

            migrationBuilder.DropIndex(
                name: "IX_DeliveryCashCollection_ReturnOrderId",
                table: "DeliveryCashCollection");

            migrationBuilder.DropColumn(
                name: "ReturnOrderId",
                table: "DeliveryCashCollection");

            migrationBuilder.AlterColumn<int>(
                name: "OrderId",
                table: "DeliveryCashCollection",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_DeliveryCashCollection_Orders_OrderId",
                table: "DeliveryCashCollection",
                column: "OrderId",
                principalTable: "Orders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
