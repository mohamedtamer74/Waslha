using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDriverInReturnOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DeliveryId",
                table: "ReturnOrderStatusHistories",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DeliveryId",
                table: "ReturnOrders",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrderStatusHistories_DeliveryId",
                table: "ReturnOrderStatusHistories",
                column: "DeliveryId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnOrders_DeliveryId",
                table: "ReturnOrders",
                column: "DeliveryId");

            migrationBuilder.AddForeignKey(
                name: "FK_ReturnOrders_Users_DeliveryId",
                table: "ReturnOrders",
                column: "DeliveryId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ReturnOrderStatusHistories_Users_DeliveryId",
                table: "ReturnOrderStatusHistories",
                column: "DeliveryId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReturnOrders_Users_DeliveryId",
                table: "ReturnOrders");

            migrationBuilder.DropForeignKey(
                name: "FK_ReturnOrderStatusHistories_Users_DeliveryId",
                table: "ReturnOrderStatusHistories");

            migrationBuilder.DropIndex(
                name: "IX_ReturnOrderStatusHistories_DeliveryId",
                table: "ReturnOrderStatusHistories");

            migrationBuilder.DropIndex(
                name: "IX_ReturnOrders_DeliveryId",
                table: "ReturnOrders");

            migrationBuilder.DropColumn(
                name: "DeliveryId",
                table: "ReturnOrderStatusHistories");

            migrationBuilder.DropColumn(
                name: "DeliveryId",
                table: "ReturnOrders");
        }
    }
}
