using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Templete.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EditModuleReturnOrderAndFinancialAndAddFlages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DriverCashDeliveryDate",
                table: "ReturnOrderFinancials",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDriverCashDelivered",
                table: "ReturnOrderFinancials",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DriverCashDeliveryDate",
                table: "ReturnOrderFinancials");

            migrationBuilder.DropColumn(
                name: "IsDriverCashDelivered",
                table: "ReturnOrderFinancials");
        }
    }
}
