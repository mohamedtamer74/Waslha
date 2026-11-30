using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFlagesInReturnOrderModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsRefunded",
                table: "ReturnOrderFinancials");

            migrationBuilder.RenameColumn(
                name: "IsOrderPaid",
                table: "ReturnOrders",
                newName: "IsRefunded");

            migrationBuilder.AddColumn<bool>(
                name: "IsExchangePaid",
                table: "ReturnOrders",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsExchangePaid",
                table: "ReturnOrders");

            migrationBuilder.RenameColumn(
                name: "IsRefunded",
                table: "ReturnOrders",
                newName: "IsOrderPaid");

            migrationBuilder.AddColumn<bool>(
                name: "IsRefunded",
                table: "ReturnOrderFinancials",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
